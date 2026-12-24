const assert = require("node:assert/strict");
const { chromium } = require(process.env.PLAYWRIGHT_PACKAGE || "playwright");

(async () => {
  const browser = await chromium.launch({ headless: true });
  const context = await browser.newContext();
  const page = await context.newPage();
  const errors = [];
  page.on("pageerror", error => errors.push(error.message));
  page.on("console", message => { if (message.type() === "error") errors.push(message.text()); });

  try {
    const response = await page.goto("http://127.0.0.1:4173/fabrication-yard/", {
      waitUntil: "networkidle",
      timeout: 120000
    });
    assert(response && response.ok(), "Fabrication Yard must load before browser storage acceptance");

    const created = await page.evaluate(async () => {
      const storage = await import("./js/corridor-route-plans.js");
      const ledgerJson = JSON.stringify({ schemaVersion: 1, fixture: "route-plan-browser-storage-smoke", revision: 1 });
      const digest = async value => {
        const bytes = await crypto.subtle.digest("SHA-256", new TextEncoder().encode(value));
        return Array.from(new Uint8Array(bytes), byte => byte.toString(16).padStart(2, "0")).join("").toUpperCase();
      };
      const plan = {
        identitySchemaVersion: 1,
        planId: "browser-storage-smoke",
        displayName: "Browser storage smoke",
        ledgerSchemaVersion: 1,
        ledgerJson,
        digest: await digest(ledgerJson)
      };
      await storage.create(plan);
      const loaded = await storage.load(plan.planId);
      const listed = await storage.list();
      return { plan, loaded, listed };
    });

    assert.deepEqual(created.loaded, created.plan, "create/load must preserve the exact plan document");
    assert(created.listed.some(item => item.planId === created.plan.planId),
      "list must expose the named plan identity");

    const duplicate = await page.evaluate(async plan => {
      const storage = await import("./js/corridor-route-plans.js");
      try {
        await storage.create(plan);
        return null;
      } catch (error) {
        return error.message;
      }
    }, created.plan);
    assert(duplicate, "create-only must reject a duplicate plan ID");

    const updated = await page.evaluate(async plan => {
      const storage = await import("./js/corridor-route-plans.js");
      const ledgerJson = JSON.stringify({ schemaVersion: 1, fixture: "route-plan-browser-storage-smoke", revision: 2 });
      const bytes = await crypto.subtle.digest("SHA-256", new TextEncoder().encode(ledgerJson));
      const digest = Array.from(new Uint8Array(bytes), byte => byte.toString(16).padStart(2, "0")).join("").toUpperCase();
      const candidate = { ...plan, ledgerJson, digest };
      await storage.compareAndSave(plan.planId, plan.digest, candidate);
      return candidate;
    }, created.plan);

    await page.reload({ waitUntil: "networkidle" });
    const resumed = await page.evaluate(async planId => {
      const storage = await import("./js/corridor-route-plans.js");
      return await storage.load(planId);
    }, created.plan.planId);
    assert.deepEqual(resumed, updated, "the saved plan must survive a page reload");

    const stale = await page.evaluate(async ({ planId, expectedDigest, candidate }) => {
      const storage = await import("./js/corridor-route-plans.js");
      try {
        await storage.compareAndSave(planId, expectedDigest, candidate);
        return null;
      } catch (error) {
        return error.message;
      }
    }, {
      planId: created.plan.planId,
      expectedDigest: created.plan.digest,
      candidate: { ...updated, displayName: "Stale overwrite attempt" }
    });
    assert.match(stale ?? "", /Stale route-plan writer/,
      "compare-and-save must reject a stale writer without overwriting the newer document");

    const finalDocument = await page.evaluate(async planId => {
      const storage = await import("./js/corridor-route-plans.js");
      return await storage.load(planId);
    }, created.plan.planId);
    assert.deepEqual(finalDocument, updated, "a rejected stale writer must leave the current document unchanged");
    assert.deepEqual(errors, [], "browser storage acceptance must not produce browser errors");
    console.log("PASS: IndexedDB named route plans create, list, load, survive reload, reject duplicates, and reject stale writers.");
  } finally {
    await context.close();
    await browser.close();
  }
})().catch(error => {
  console.error(error);
  process.exitCode = 1;
});
