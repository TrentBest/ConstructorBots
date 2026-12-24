const assert = require("node:assert/strict");
const { chromium } = require(process.env.PLAYWRIGHT_PACKAGE || "playwright");

async function text(page, selector) {
  return (await page.locator(selector).textContent()).trim();
}

async function advanceOrder(page, selector, statusSelector, label) {
  const button = page.locator(selector);
  for (let operation = 0; operation < 24; operation++) {
    if (await button.isDisabled()) break;
    await button.click();
    await page.waitForTimeout(40);
  }
  assert.equal(await button.isDisabled(), true, label + " order did not reach its terminal state");
  assert.equal(await text(page, statusSelector), "Completed",
    label + " order must be completed by the authoritative Simulation");
}

(async () => {
  const browser = await chromium.launch({
    headless: true,
    args: [
      "--enable-unsafe-webgpu",
      "--enable-unsafe-swiftshader",
      "--enable-features=Vulkan",
      "--enable-gpu",
      "--use-angle=swiftshader",
      "--use-vulkan=swiftshader",
      "--use-webgpu-adapter=swiftshader"
    ]
  });
  const page = await browser.newPage({ viewport: { width: 1440, height: 1000 }, deviceScaleFactor: 1 });
  const errors = [];
  page.on("pageerror", error => errors.push(error.message));
  page.on("console", message => { if (message.type() === "error") errors.push(message.text()); });
  page.on("requestfailed", request => errors.push(request.url() + ": " + request.failure()?.errorText));

  try {
    const response = await page.goto("http://127.0.0.1:4173/fabrication-yard/worksite/", {
      waitUntil: "networkidle",
      timeout: 120000
    });
    assert(response && response.ok(), "3D worksite route must return HTTP success");
    const canvas = page.locator('[data-testid="worksite-canvas"]');
    try {
      await page.waitForFunction(() => document.querySelector("[data-testid='worksite-canvas']")?.dataset.ready === "true",
        null, { timeout: 60000 });
    } catch (error) {
      const diagnostics = await page.evaluate(() => ({
        canvas: Object.fromEntries(["host", "ready", "drawCalls", "renderStatus", "observerX", "observerZ"].map(key =>
          [key, document.querySelector("[data-testid='worksite-canvas']")?.dataset[key] ?? null])),
        renderStatus: document.querySelector("[data-testid='worksite-render-status']")?.textContent ?? null,
        physicsStatus: document.querySelector("[data-testid='worksite-physics-status']")?.textContent ?? null
      }));
      throw new Error("Worksite WebGPU did not become ready: " + JSON.stringify({ diagnostics, browserErrors: errors, cause: error.message }));
    }
    assert.equal(await canvas.getAttribute("data-host"), "constructorbots-worksite");
    assert(Number(await canvas.getAttribute("data-draw-calls")) >= 10,
      "Visualize must submit the authored worksite geometry through WebGPU");
    assert.equal(await canvas.getAttribute("data-source-revision"), "1");
    assert((await text(page, '[data-testid="worksite-boundary"]')).includes("not surveyed Physics terrain"));
    await page.waitForFunction(
      () => {
        const status = document.querySelector("[data-testid='worksite-physics-status']")?.textContent ?? "";
        return status.includes("SUPPORT Supported") && status.includes("WORLD REV 5");
      },
      null,
      { timeout: 15000 }
    );

    const construxEditor = page.locator('[data-testid="construx-editor"]');
    assert.equal(await construxEditor.isVisible(), true,
      "the first-person worksite must expose its in-world Construx editor");
    const initialDesignCountText = await text(page, '[data-testid="construx-design-count"]');
    const initialDesignCounts = initialDesignCountText.match(/^(\\d+) PIECES \/ (\\d+) LINKS/);
    assert(initialDesignCounts, "the loaded Construx assembly must expose its piece and connection counts");
    const initialPieceCount = Number(initialDesignCounts[1]);
    const initialLinkCount = Number(initialDesignCounts[2]);
    assert(initialPieceCount >= 40 && initialLinkCount >= 30,
      "the worksite must begin with the full multi-part Starbase assembly, not an empty editor");
    await page.locator('[data-testid="construx-place"]').click();
    await page.waitForFunction(
      () => document.querySelector('[data-testid="construx-design-status"]')?.textContent?.includes("PLACED piece-0001"),
      null, { timeout: 10000 }
    );
    await page.locator('[data-testid="construx-shape"]').selectOption("construx.joint.corner");
    await page.locator('[data-testid="construx-place"]').click();
    await page.waitForFunction(
      () => document.querySelector('[data-testid="construx-design-status"]')?.textContent?.includes("PLACED piece-0002"),
      null, { timeout: 10000 }
    );
    await page.locator('[data-testid="construx-piece"]').selectOption("piece-0001");
    await page.locator('[data-testid="construx-connect"]').click();
    await page.waitForFunction(
      () => document.querySelector('[data-testid="construx-design-status"]')?.textContent?.includes("DESIGN LINK RECORDED"),
      null, { timeout: 10000 }
    );
    await page.locator('[data-testid="construx-rotate"]').click();
    await page.locator('[data-testid="construx-move"]').click();
    assert((await text(page, '[data-testid="construx-design-status"]')).includes("SNAPPED TO 0.5M GRID"),
      "the editor must report the grid-snapped placement transform");
    await page.locator('[data-testid="construx-save"]').click();
    await page.waitForFunction(
      () => document.querySelector('[data-testid="construx-design-status"]')?.textContent?.includes("SAVED IN THIS BROWSER PROFILE"),
      null, { timeout: 10000 }
    );
    assert((await text(page, '[data-testid="construx-design-status"]')).includes("SAVED IN THIS BROWSER PROFILE"),
      "Construx design must save to browser-local IndexedDB");
    const savedDesignCountText = await text(page, '[data-testid="construx-design-count"]');
    const savedDesignCounts = savedDesignCountText.match(/^(\\d+) PIECES \/ (\\d+) LINKS/);
    assert(savedDesignCounts, "the edited Construx assembly must expose its persisted counts");
    const savedPieceCount = Number(savedDesignCounts[1]);
    const savedLinkCount = Number(savedDesignCounts[2]);
    assert.equal(savedPieceCount, initialPieceCount + 2,
      "adding two parts must preserve every original Starbase component");
    assert.equal(savedLinkCount, initialLinkCount + 1,
      "the new connection must be additive to the Starbase's original connection graph");

    const routeTerminal = page.locator('[data-testid="route-plan-terminal"]');
    assert.equal(await routeTerminal.locator('[data-testid^="route-segment-"]').count(), 3,
      "the worksite must render a named route as three individually selectable 3D spans");
    await page.waitForFunction(
      () => document.querySelector('[data-testid="route-segment-2"]')?.getAttribute("aria-pressed") === "true",
      null, { timeout: 10000 }
    );
    assert.equal(await page.locator('[data-testid="route-segment-2"]').getAttribute("aria-pressed"), "true",
      "the interior route span must be selected by its exact revision-scoped identity");
    await page.locator('[data-testid="route-offset-selected"]').click();
    await page.waitForFunction(
      () => document.querySelector('[data-testid="route-plan-status"]')?.textContent?.includes("DESIGN REVISION 2"),
      null, { timeout: 10000 }
    );
    assert.equal(await routeTerminal.locator('[data-testid^="route-segment-"]').count(), 5,
      "editing one interior span must project its three-span dogleg into the 3D route plan");
    await page.locator('[data-testid="route-keep-plan"]').click();
    await page.waitForFunction(
      () => document.querySelector('[data-testid="route-plan-status"]')?.textContent?.includes("PLAN KEPT"),
      null, { timeout: 10000 }
    );
    await page.locator('[data-testid="route-save-plan"]').click();
    await page.waitForFunction(
      () => document.querySelector('[data-testid="route-plan-status"]')?.textContent?.includes("SAVED REVISION 2"),
      null, { timeout: 10000 }
    );
    await page.reload({ waitUntil: "networkidle" });
    await page.waitForFunction(() => document.querySelector("[data-testid='worksite-canvas']")?.dataset.ready === "true",
      null, { timeout: 60000 });
    await page.waitForFunction(
      () => document.querySelector('[data-testid="construx-design-status"]')?.textContent?.includes("RESUMED REVISION"),
      null, { timeout: 10000 }
    );
    const resumedDesignCountText = await text(page, '[data-testid="construx-design-count"]');
    const resumedDesignCounts = resumedDesignCountText.match(/^(\\d+) PIECES \/ (\\d+) LINKS/);
    assert(resumedDesignCounts, "the resumed Construx assembly must expose its piece and connection counts");
    assert.equal(Number(resumedDesignCounts[1]), savedPieceCount,
      "browser reload must restore every saved Construx piece, including the original Starbase");
    assert.equal(Number(resumedDesignCounts[2]), savedLinkCount,
      "browser reload must restore the saved connector graph");
    assert.equal(await page.locator('[data-testid="construx-piece"] option[value="spine-main"]').count(), 1,
      "browser reload must retain a stable original Starbase component identity");
    await page.waitForFunction(
      () => document.querySelector('[data-testid="route-resume-plan"]')?.disabled === false,
      null, { timeout: 10000 }
    );
    await page.locator('[data-testid="route-resume-plan"]').click();
    await page.waitForFunction(
      () => document.querySelector('[data-testid="route-plan-status"]')?.textContent?.includes("RESUMED")
        && document.querySelector('[data-testid="route-plan-status"]')?.textContent?.includes("REVISION 2"),
      null, { timeout: 10000 }
    );
    assert.equal(await page.locator('[data-testid="route-plan-terminal"] [data-testid^="route-segment-"]').count(), 5,
      "Resume must restore the persisted route geometry and complete revision chain after browser reload");

    const initialZ = Number(await canvas.getAttribute("data-observer-z"));
    await page.keyboard.down("w");
    await page.waitForTimeout(400);
    await page.keyboard.up("w");
    await page.waitForFunction(
      initial => Number(document.querySelector("[data-testid='worksite-canvas']").dataset.observerZ) < initial - 0.5,
      initialZ,
      { timeout: 15000 }
    );

    await page.locator('[data-testid="inspect-nearest"]').click();
    assert((await text(page, '[data-testid="worksite-inspection"]')).includes("INSPECTED / Yard dispatch"),
      "the host-neutral Inspect intent must accept a nearby Yard station");
    await page.locator('[data-testid="worksite-dispatch-bridgekit"]').click();
    await page.locator('[data-testid="worksite-dispatch-rawore"]').click();
    await advanceOrder(page, '[data-testid="worksite-advance-bridgekit"]', '[data-testid="worksite-bridgekit-status"]', "BridgeKit");
    await advanceOrder(page, '[data-testid="worksite-advance-rawore"]', '[data-testid="worksite-rawore-status"]', "RawOre");

    await page.keyboard.down("d");
    await page.waitForTimeout(1900);
    const wallContactX = Number(await canvas.getAttribute("data-observer-x"));
    const wallPhysicsStatus = await text(page, '[data-testid="worksite-physics-status"]');
    await page.keyboard.up("d");
    await page.waitForTimeout(250);
    assert(wallContactX > 6.3 && wallContactX < 6.8,
      "Physics swept-AABB response must stop the visitor at the fabrication-site wall");
    assert(wallPhysicsStatus.includes("MOVE StoppedAtImpact"),
      "the host must preserve Physics-owned first-contact evidence");

    await page.keyboard.down("s");
    await page.waitForTimeout(350);
    await page.keyboard.up("s");
    await page.waitForTimeout(150);
    // The first retreat clears the fabrication wall but leaves the visitor aligned
    // with the resource-deposit AABB. Continue around the deposit's south side
    // before moving east toward the construction workcell.
    await page.keyboard.down("s");
    await page.waitForTimeout(300);
    await page.keyboard.up("s");
    await page.waitForTimeout(150);
    await page.keyboard.down("d");
    await page.waitForTimeout(1100);
    await page.keyboard.up("d");
    await page.waitForTimeout(250);
    assert(Number(await canvas.getAttribute("data-observer-x")) > 10.5,
      "the visitor must navigate around the static obstacle rather than pass through it");
    const yawBeforeLook = Number(await canvas.getAttribute("data-yaw"));
    await page.evaluate(() => {
      const surface = document.querySelector("[data-look-surface]");
      const bounds = surface.getBoundingClientRect();
      const x = bounds.left + bounds.width / 2;
      const y = bounds.top + bounds.height / 2;
      const pointer = (type, px) => new PointerEvent(type, {
        bubbles: true, cancelable: true, pointerId: 119, pointerType: "touch", clientX: px, clientY: y
      });
      surface.dispatchEvent(pointer("pointerdown", x));
      document.dispatchEvent(pointer("pointermove", x + 40));
      document.dispatchEvent(pointer("pointerup", x + 40));
    });
    await page.waitForFunction(
      yaw => Number(document.querySelector("[data-testid='worksite-canvas']").dataset.yaw) !== yaw,
      yawBeforeLook,
      { timeout: 15000 }
    );
    await page.locator('[data-testid="inspect-nearest"]').click();
    assert((await text(page, '[data-testid="worksite-inspection"]')).includes("INSPECTED / Crane / mine / bot workcell"),
      "the player must reach and inspect the construction-site station in the 3D worksite");

    const botStatus = '[data-testid="worksite-construction-bot-status"]';
    assert((await text(page, botStatus)).includes("Staged"), "the commissioned constructor bot must be visible before dispatch");
    assert.equal(await text(page, '[data-testid="worksite-bot-stock"]'), "0",
      "the bot workcell must start empty and require a real logistics delivery");
    assert.equal(await page.locator('[data-testid="worksite-dispatch-constructor-bot"]').isDisabled(), true,
      "the host must not offer machine dispatch until the workcell material manifest is delivered");
    await page.locator('[data-testid="worksite-dispatch-bot-rawore"]').click();
    await advanceOrder(page, '[data-testid="worksite-advance-bot-rawore"]', '[data-testid="worksite-bot-rawore-order-status"]', "ConstructorBot workcell RawOre");
    assert.equal(await text(page, '[data-testid="worksite-bot-stock"]'), "1",
      "the Simulation delivery must stock the dedicated ConstructorBot workcell before dispatch");
    assert.equal(await page.locator('[data-testid="worksite-dispatch-constructor-bot"]').isDisabled(), false,
      "the host may offer machine dispatch only after the workcell stock is available");
    await page.locator('[data-testid="worksite-dispatch-constructor-bot"]').click();
    await page.waitForFunction(
      selector => document.querySelector(selector)?.textContent?.includes("Working"),
      botStatus,
      { timeout: 7000 }
    );
    await page.waitForFunction(
      selector => document.querySelector(selector)?.textContent?.includes("Completed"),
      botStatus,
      { timeout: 7000 }
    );
    assert((await text(page, botStatus)).includes("3/3"),
      "the FSM_API constructor bot must complete all Simulation work units");
    assert.equal(await text(page, '[data-testid="worksite-bot-stock"]'), "0",
      "the constructor bot must consume its RawOre workcell manifest");
    assert((await text(page, '[data-testid="worksite-bot-output"]')).includes("REALIZED / Refinery"),
      "completed bot work must explicitly realize its Simulation refinery output");

    const construction = page.locator('[data-testid="worksite-advance-construction"]');
    for (let unit = 0; unit < 8 && await text(page, '[data-testid="worksite-project-state"]') !== "WorkComplete"; unit++) {
      assert.equal(await construction.isDisabled(), false, "crane work must remain available until completion");
      await construction.click();
    }
    assert.equal(await text(page, '[data-testid="worksite-project-state"]'), "WorkComplete");
    assert.equal(await text(page, '[data-testid="worksite-lane"]'), "Pavement");
    await page.locator('[data-testid="worksite-assign-hauler"]').click();
    await page.locator('[data-testid="worksite-deliver-ore"]').click();
    assert(Number(await text(page, '[data-testid="worksite-yard-rawore"]')) > 0,
      "the inspected worksite must complete a Simulation-backed mine delivery");
    assert(Number(await canvas.getAttribute("data-source-revision")) > 1,
      "Simulation commands must advance the source revision and refresh the Visualize frame");

    await page.screenshot({ path: "_site/fabrication-yard/worksite-3d-smoke.png", fullPage: true });
    assert.deepEqual(errors, [], "the 3D worksite produced browser, WebGPU, or network errors");
    console.log("PASS: Renderer → Visualize WebGPU worksite rendered; host-neutral movement/look/inspection and live Simulation-backed material, crane, and mine operations completed.");
  } finally {
    await browser.close();
  }
})().catch(error => {
  console.error(error);
  process.exitCode = 1;
});
