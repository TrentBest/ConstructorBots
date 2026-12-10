const assert = require("node:assert/strict");
const { chromium } = require(process.env.PLAYWRIGHT_PACKAGE || "playwright");

async function readText(page, selector) {
  return (await page.locator(selector).textContent()).trim();
}

async function advanceUntilComplete(page, statusSelector, buttonSelector, label) {
  for (let operation = 0; operation < 24; operation++) {
    if (await readText(page, statusSelector) === "COMPLETED") return;
    const button = page.locator(buttonSelector);
    assert.equal(await button.isDisabled(), false, label + " advance control unexpectedly disabled");
    await button.click();
    await page.waitForTimeout(35);
  }
  assert.equal(await readText(page, statusSelector), "COMPLETED", label + " order did not complete");
}

(async () => {
  const browser = await chromium.launch({ headless: true });
  const page = await browser.newPage({ viewport: { width: 1440, height: 1000 } });
  const browserErrors = [];
  page.on("pageerror", error => browserErrors.push(error.message));
  page.on("requestfailed", request => browserErrors.push(request.url() + ": " + request.failure()?.errorText));
  page.on("console", message => {
    if (message.type() === "error") browserErrors.push(message.text());
  });

  try {
    const response = await page.goto("http://127.0.0.1:4173/fabrication-yard/", {
      waitUntil: "networkidle",
      timeout: 120000
    });
    assert(response && response.ok(), "Fabrication Yard route did not return HTTP success");
    await page.locator("h1").waitFor({ state: "visible", timeout: 120000 });
    const heading = await page.locator("h1").innerText();
    console.log("Fabrication Yard heading:", heading);
    assert(heading.toLowerCase().includes("build the road"), "unexpected Fabrication Yard heading: " + heading);
    await page.screenshot({ path: "_site/fabrication-yard/smoke-start.png", fullPage: true });

    await page.locator('[data-testid="dispatch-bridgekit"]').click();
    await page.locator('[data-testid="dispatch-rawore"]').click();
    await advanceUntilComplete(page, '[data-testid="bridgekit-status"]', '[data-testid="advance-bridgekit"]', "BridgeKit");

    await page.locator('[data-testid="advance-construction"]').click();
    assert.equal(await readText(page, '[data-testid="project-state"]'), "WaitingForMaterials",
      "construction must hold while the RawOre manifest line is absent");
    await page.screenshot({ path: "_site/fabrication-yard/smoke-manifest-hold.png", fullPage: true });

    await advanceUntilComplete(page, '[data-testid="rawore-status"]', '[data-testid="advance-rawore"]', "RawOre");
    for (let unit = 0; unit < 3; unit++) {
      await page.locator('[data-testid="advance-construction"]').click();
    }
    assert.equal(await readText(page, '[data-testid="project-state"]'), "WorkComplete");
    assert.equal(await readText(page, '[data-testid="lane-surface"]'), "Pavement");

    await page.locator('[data-testid="assign-hauler"]').click();
    await page.locator('[data-testid="deliver-ore"]').click();
    assert.equal(await readText(page, '[data-testid="yard-rawore"]'), "1");

    assert.deepEqual(browserErrors, [], "browser reported runtime or console errors");
    await page.screenshot({ path: "_site/fabrication-yard/smoke-preview.png", fullPage: true });
    console.log("PASS: Chromium captured the initial yard, material-hold checkpoint, and completed yard after the full dispatch/construction/delivery flow.");
  } finally {
    await browser.close();
  }
})().catch(error => {
  console.error(error);
  process.exitCode = 1;
});
