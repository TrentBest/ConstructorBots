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
  const context = await browser.newContext({ viewport: { width: 1440, height: 1000 } });
  const page = await context.newPage();
  const browserErrors = [];
  const lifecycleErrors = [];
  let contextClosed = false;
  let intentionalShutdown = false;
  context.on("close", () => {
    contextClosed = true;
    if (!intentionalShutdown) {
      lifecycleErrors.push("browser context closed before test cleanup");
      console.error("BROWSER LIFECYCLE: context closed before test cleanup");
    }
  });
  page.on("framenavigated", frame => console.log("BROWSER FRAME NAVIGATED:", frame.url()));
  page.on("crash", () => { lifecycleErrors.push("page crashed"); console.error("BROWSER LIFECYCLE: page crashed"); });
  page.on("close", () => { if (!intentionalShutdown) { lifecycleErrors.push("page closed before test cleanup"); console.error("BROWSER LIFECYCLE: page closed before test cleanup"); } });
  browser.on("disconnected", () => { if (!intentionalShutdown) { lifecycleErrors.push("browser disconnected before test cleanup"); console.error("BROWSER LIFECYCLE: browser disconnected before test cleanup"); } });
  page.on("pageerror", error => { browserErrors.push(error.message); console.error("BROWSER PAGE ERROR:", error.message); });
  page.on("requestfailed", request => browserErrors.push(request.url() + ": " + request.failure()?.errorText));
  page.on("console", message => {
    if (message.type() === "error") { browserErrors.push(message.text()); console.error("BROWSER CONSOLE ERROR:", message.text()); }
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
    const developmentNotice = await readText(page, '[data-testid="development-notice"]');
    assert(developmentNotice.includes("UNDER DEVELOPMENT — THIS IS WHAT WE HAVE SO FAR"),
      "the playable handoff must clearly identify the current experience as under development");
    assert(developmentNotice.includes("bounded, local, in-memory simulation"),
      "the playable handoff must disclose the current local/volatile experience boundary");
    const botFleetState = await readText(page, '[data-testid="constructor-bot-fleet-state"]');
    assert(botFleetState.includes("FSM Staged"),
      "the yard fleet must identify its commissioned constructor bot and staged FSM_API work state");
    await page.screenshot({ path: "_site/fabrication-yard/smoke-start.png", fullPage: true });

    await page.locator('[data-testid="corridor-via-x"]').fill("1");
    await page.locator('[data-testid="corridor-via-y"]').fill("1");
    await page.locator('[data-testid="corridor-end-x"]').fill("2");
    await page.locator('[data-testid="corridor-end-y"]').fill("0");
    await page.locator('[data-testid="corridor-technology-input"]').selectOption("Asphalt");
    await page.locator('[data-testid="corridor-lanes-input"]').fill("2");
    await page.locator('[data-testid="draft-corridor"]').click();
    assert.equal(await readText(page, '[data-testid="corridor-revision"]'), "REVISION 1");
    assert.equal(await readText(page, '[data-testid="corridor-segment-count"]'), "2");
    assert.equal(await readText(page, '[data-testid="corridor-technology"]'), "Asphalt");
    assert((await readText(page, '[data-testid="corridor-design-state"]')).includes("DESIGN INTENT ONLY"));
    assert.equal(await page.locator('[data-testid="corridor-preview"]').locator("circle").count(), 3);
    const firstCorridorPreview = await page.locator('[data-testid="corridor-preview-line"]').getAttribute("points");
    assert(firstCorridorPreview && firstCorridorPreview.split(" ").length === 3,
      "the authored alignment must render three ordered waypoint markers");
    assert.equal(await readText(page, '[data-testid="live-track-count"]'), "LIVE NETWORK / 3 NODES · 2 SEGMENTS");
    assert.equal(await readText(page, '[data-testid="corridor-instruction-state"]'), "NOT AUTHORED");
    await page.locator('[data-testid="corridor-span-1-function"]').selectOption("Curve");
    await page.locator('[data-testid="corridor-span-1-grade"]').fill("-1.5");
    await page.locator('[data-testid="corridor-span-2-function"]').selectOption("Straight");
    await page.locator('[data-testid="corridor-span-2-grade"]').fill("2.5");
    await page.locator('[data-testid="author-corridor-instructions"]').click();
    assert.equal(await readText(page, '[data-testid="corridor-instruction-state"]'), "AUTHORED / REV 1");
    assert.equal(await page.locator('[data-testid="corridor-instruction-list"] li').count(), 2);
    assert((await readText(page, '[data-testid="corridor-instruction-list"]')).toUpperCase().includes("CURVE"));
    assert((await readText(page, '[data-testid="corridor-instruction-list"]')).toUpperCase().includes("STRAIGHT"));
    assert((await readText(page, '[data-testid="corridor-instruction-list"]')).includes("GRADE -1.5%"));
    assert((await readText(page, '[data-testid="corridor-instruction-list"]')).includes("GRADE 2.5%"));

    await page.locator('[data-testid="corridor-via-y"]').fill("2");
    await page.locator('[data-testid="corridor-end-y"]').fill("1");
    await page.locator('[data-testid="corridor-technology-input"]').selectOption("MagLev");
    await page.locator('[data-testid="corridor-lanes-input"]').fill("3");
    await page.locator('[data-testid="draft-corridor"]').click();
    assert.equal(await readText(page, '[data-testid="corridor-revision"]'), "REVISION 2");
    assert.equal(await readText(page, '[data-testid="corridor-technology"]'), "MagLev");
    assert.equal(await readText(page, '[data-testid="corridor-segment-count"]'), "2");
    assert.equal(await readText(page, '[data-testid="corridor-instruction-state"]'), "NOT AUTHORED",
      "a new geometry revision must invalidate the prior instruction set");
    assert.equal(await page.locator('[data-testid="corridor-instruction-list"]').count(), 0);
    await page.locator('[data-testid="author-corridor-instructions"]').click();
    assert.equal(await readText(page, '[data-testid="corridor-instruction-state"]'), "AUTHORED / REV 2");
    assert.equal(await page.locator('[data-testid="corridor-instruction-list"] li').count(), 2);
    assert.notEqual(await page.locator('[data-testid="corridor-preview-line"]').getAttribute("points"), firstCorridorPreview,
      "revising waypoints must update the visual design projection");
    assert.equal(await readText(page, '[data-testid="live-track-count"]'), "LIVE NETWORK / 3 NODES · 2 SEGMENTS");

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

    await page.locator('[data-testid="create-second-lane"]').click();
    assert.equal(await readText(page, '[data-testid="second-lane-project-state"]'), "WaitingForEquipment");
    assert.equal(await readText(page, '[data-testid="second-lane-surface"]'), "Dirt");
    await page.locator('[data-testid="advance-second-lane-construction"]').click();
    assert.equal(await readText(page, '[data-testid="second-lane-project-state"]'), "WaitingForMaterials",
      "the second lane project must wait for its own independent material manifest");

    await page.locator('[data-testid="dispatch-second-bridgekit"]').click();
    await page.locator('[data-testid="dispatch-second-rawore"]').click();
    await advanceUntilComplete(page, '[data-testid="second-lane-bridgekit-status"]', '[data-testid="advance-second-bridgekit"]', "second-lane BridgeKit");
    await page.locator('[data-testid="advance-second-lane-construction"]').click();
    assert.equal(await readText(page, '[data-testid="second-lane-project-state"]'), "WaitingForMaterials",
      "one delivered resource must not release the second lane project");
    await advanceUntilComplete(page, '[data-testid="second-lane-rawore-status"]', '[data-testid="advance-second-rawore"]', "second-lane RawOre");

    await page.locator('[data-testid="advance-second-lane-construction"]').click();
    assert.equal(await readText(page, '[data-testid="second-lane-project-state"]'), "InProgress");
    assert.equal(await readText(page, '[data-testid="second-lane-surface"]'), "Dirt",
      "the second lane must remain dirt during its first work unit");
    await page.locator('[data-testid="advance-second-lane-construction"]').click();
    assert.equal(await readText(page, '[data-testid="second-lane-project-state"]'), "WorkComplete");
    assert.equal(await readText(page, '[data-testid="second-lane-surface"]'), "Pavement");
    await page.locator('[data-testid="assign-second-hauler"]').click();
    assert.equal(await readText(page, '[data-testid="mine-level"]'), "2");
    assert.equal(await page.locator(".mine-route-secondary").count(), 1);

    await page.locator('[data-testid="start-dual-lane"]').click();
    assert.equal(await readText(page, '[data-testid="yard-rawore"]'), "1");
    await page.locator('[data-testid="advance-all-lanes"]').click();
    assert.equal(await page.locator('[data-testid="advance-all-lanes"]').isDisabled(), false,
      "both lane trips must remain active after their outbound shared tick");
    assert.equal(await readText(page, '[data-testid="dual-lane-delivered"]'), "0");
    await page.locator('[data-testid="advance-all-lanes"]').click();
    assert.equal(await readText(page, '[data-testid="dual-lane-delivered"]'), "2");
    assert.equal(await readText(page, '[data-testid="yard-rawore"]'), "3");
    assert.equal(await readText(page, '[data-testid="mine-level"]'), "2");
    assert.equal(await page.locator('[data-testid="dual-lane-results"] li').count(), 2);
    assert.equal(await page.locator('[data-testid="advance-all-lanes"]').isDisabled(), true,
      "both lanes must release their active trip state after the shared return tick");
    await page.screenshot({ path: "_site/fabrication-yard/smoke-dual-lane-expansion.png", fullPage: true });

    for (const vehicle of ["convoy-01", "convoy-02", "convoy-03"]) {
      await page.locator('[data-testid="queue-' + vehicle + '"]').click();
    }
    await page.locator('[data-testid="advance-bridge-tick"]').click();
    assert.equal(await readText(page, '[data-testid="bridge-occupant"]'), "convoy-01 / 2 TICKS");
    assert.equal(await readText(page, '[data-testid="bridge-queued-count"]'), "2");
    await page.locator('[data-testid="request-vessel"]').click();
    assert.equal(await readText(page, '[data-testid="bridge-state"]'), "DRAININGTRAFFIC");
    assert.equal(await page.locator(".bridge-span").getAttribute("data-state"), "DrainingTraffic");
    assert((await page.locator(".bridge-span").getAttribute("class")).includes("drainingtraffic"),
      "the live span must visibly enter its draining treatment");
    await page.locator(".bridge-control").screenshot({ path: "_site/fabrication-yard/smoke-lift-bridge-draining.png" });
    await page.locator('[data-testid="advance-bridge-tick"]').click();
    await page.locator('[data-testid="advance-bridge-tick"]').click();
    assert.equal(await readText(page, '[data-testid="bridge-state"]'), "RAISEDOPENTOVESSEL");
    assert.equal(await page.locator(".bridge-span").getAttribute("data-state"), "RaisedOpenToVessel");
    assert((await page.locator(".bridge-span").getAttribute("class")).includes("raisedopentovessel"),
      "the live span must visibly raise for vessel passage");
    await page.locator(".bridge-control").screenshot({ path: "_site/fabrication-yard/smoke-lift-bridge-raised.png" });
    assert.equal(await readText(page, '[data-testid="bridge-occupant"]'), "SPAN CLEAR");
    assert.equal(await readText(page, '[data-testid="bridge-east-count"]'), "1");
    assert.equal(await page.locator('[data-testid="advance-bridge-tick"]').isDisabled(), true,
      "traffic ticks must not advance while the bridge is raised for vessel passage");
    await page.locator('[data-testid="complete-vessel"]').click();
    assert.equal(await readText(page, '[data-testid="bridge-state"]'), "LOWERINGTOTRAFFIC");
    await page.locator('[data-testid="advance-bridge-tick"]').click();
    await page.locator('[data-testid="advance-bridge-tick"]').click();
    assert.equal(await readText(page, '[data-testid="bridge-occupant"]'), "convoy-02 / 2 TICKS");
    await page.locator('[data-testid="advance-bridge-tick"]').click();
    await page.locator('[data-testid="advance-bridge-tick"]').click();
    await page.locator('[data-testid="advance-bridge-tick"]').click();
    assert.equal(await readText(page, '[data-testid="bridge-occupant"]'), "convoy-03 / 2 TICKS");
    await page.locator('[data-testid="advance-bridge-tick"]').click();
    await page.locator('[data-testid="advance-bridge-tick"]').click();
    assert.equal(await readText(page, '[data-testid="bridge-east-count"]'), "3");
    assert.equal(await readText(page, '[data-testid="bridge-queued-count"]'), "0");
    await page.screenshot({ path: "_site/fabrication-yard/smoke-lift-bridge.png", fullPage: true });

    await page.locator('a[href="garage"]').click();
    await page.locator('[data-testid="garage-status"]').waitFor({ state: "visible", timeout: 30000 });
    assert((await readText(page, '[data-testid="garage-vehicle-build-state"]')).includes("DESIGN PREVIEW"),
      "the Garage must distinguish a preview from a registered vehicle");
    assert.equal(await readText(page, '[data-testid="garage-vehicle-step"]'), "0 / 2 ACCEPTED");
    assert.equal(await page.locator('[data-testid="garage-vehicle-visual"] .vehicle-rig').count(), 1,
      "the player-facing bay must render its vehicle configuration");
    await page.locator('[data-testid="garage-powertrain"]').selectOption("utility-motor");
    await page.locator('[data-testid="garage-build"]').click();
    assert((await readText(page, '[data-testid="garage-status"]')).includes("BUILD REJECTED"),
      "underpowered configuration must be rejected before registration");
    await page.locator('[data-testid="garage-powertrain"]').selectOption("hauler-motor");
    await page.locator('[data-testid="garage-mobility"]').selectOption("heavy-wheels");
    await page.locator('[data-testid="garage-build"]').click();
    assert((await readText(page, '[data-testid="garage-status"]')).includes("READY TO PROVE"),
      "valid modular build must create a player-owned vehicle");
    assert.equal(await readText(page, '[data-testid="garage-dry-mass"]'), "58");
    assert.equal(await readText(page, '[data-testid="garage-propulsion"]'), "24");
    assert.equal(await readText(page, '[data-testid="garage-commissioning"]'), "LOCKED");
    assert((await readText(page, '[data-testid="garage-vehicle-build-state"]')).includes("ASSEMBLED"),
      "the visual bay must reflect the successfully registered architecture");
    assert.equal(await readText(page, '[data-testid="garage-vehicle-step"]'), "0 / 2 ACCEPTED");
    await page.screenshot({ path: "_site/fabrication-yard/smoke-garage-built.png", fullPage: true });
    await page.locator('[data-testid="garage-prove"]').click();
    assert.equal(await readText(page, '[data-testid="garage-checkpoints"]'), "1 / 2");
    assert.equal(await readText(page, '[data-testid="garage-commissioning"]'), "LOCKED",
      "one checkpoint cannot commission the vehicle");
    assert.equal(await readText(page, '[data-testid="garage-vehicle-step"]'), "1 / 2 ACCEPTED",
      "the visual vehicle position must follow only accepted Simulation checkpoints");
    await page.locator('[data-testid="garage-prove"]').click();
    assert.equal(await readText(page, '[data-testid="garage-checkpoints"]'), "2 / 2");
    assert.equal(await readText(page, '[data-testid="garage-commissioning"]'), "RECEIPT CONSUMED");
    assert.equal(await readText(page, '[data-testid="garage-position"]'), "construction-site",
      "the second proving checkpoint must stage the same vehicle at the live Yard mine endpoint");
    assert.equal(await readText(page, '[data-testid="garage-vehicle-step"]'), "2 / 2 ACCEPTED");
    await page.screenshot({ path: "_site/fabrication-yard/smoke-garage-commissioned.png", fullPage: true });
    const runtimeTools = await readText(page, '[data-testid="garage-tools"]');
    assert(runtimeTools.includes("MiningDrill") && runtimeTools.includes("CargoHandling"),
      "the browser architecture must derive runtime tools from mounted Drill and CargoManipulator transactors");
    const mineStockBeforePlayerDuty = Number(await readText(page, '[data-testid="garage-mine-stock"]'));
    const yardOreBeforePlayerDuty = Number(await readText(page, '[data-testid="garage-yard-ore"]'));
    assert.equal(await page.locator('[data-testid="garage-assign-mine-duty"]').isDisabled(), false,
      "the already paved and staffed Yard lane must admit the commissioned player vehicle");
    await page.locator('[data-testid="garage-assign-mine-duty"]').click();
    assert((await readText(page, '[data-testid="garage-duty-status"]')).includes("PLAYER VEHICLE / PRODUCTION LANE"),
      "production admission must hand the lane from its idle scenario fixture to the player vehicle");
    await page.locator('[data-testid="garage-deliver-ore"]').click();
    assert.equal(await readText(page, '[data-testid="garage-delivered"]'), "1");
    assert.equal(Number(await readText(page, '[data-testid="garage-mine-stock"]')), mineStockBeforePlayerDuty - 1);
    assert.equal(Number(await readText(page, '[data-testid="garage-yard-ore"]')), yardOreBeforePlayerDuty + 1);
    await page.locator('[data-testid="garage-deliver-ore"]').click();
    assert.equal(await readText(page, '[data-testid="garage-delivered"]'), "2",
      "the same commissioned player vehicle must complete a second production delivery cycle");
    assert.equal(Number(await readText(page, '[data-testid="garage-mine-stock"]')), mineStockBeforePlayerDuty - 2);
    assert.equal(Number(await readText(page, '[data-testid="garage-yard-ore"]')), yardOreBeforePlayerDuty + 2);
    await page.locator('[data-testid="garage-recall"]').click();
    assert.equal(await readText(page, '[data-testid="garage-position"]'), "yard",
      "ordinary operational movement should return the commissioned vehicle to the shared Yard node");
    assert((await readText(page, '[data-testid="garage-status"]')).includes("OPERATIONAL / RECALLED"));
    await page.locator('a[aria-label="Return to Fabrication Yard"]').click();
    await page.locator(".reset-button").waitFor({ state: "visible", timeout: 30000 });
    await page.screenshot({ path: "_site/fabrication-yard/smoke-modular-garage.png", fullPage: true });
    assert.deepEqual(browserErrors, [], "modular garage produced browser/runtime/network errors");
    console.log("PASS: Chromium validated architecture assembly, transactor-derived tools, exact commissioning, fixture handoff, production mine delivery, and recall.");

    assert.deepEqual(browserErrors, [], "browser reported runtime or console errors");
    await page.screenshot({ path: "_site/fabrication-yard/smoke-preview.png", fullPage: true });

    await page.setViewportSize({ width: 390, height: 844 });
    const hasHorizontalOverflow = await page.evaluate(() =>
      document.documentElement.scrollWidth > document.documentElement.clientWidth);
    assert.equal(hasHorizontalOverflow, false, "mobile layout must not introduce horizontal page overflow");

    await page.locator(".reset-button").click();
    await page.waitForLoadState("networkidle");
    assert.equal(await readText(page, '[data-testid="bridgekit-status"]'), "NOT DISPATCHED",
      "reset must create a fresh volatile simulation session");
    assert((await readText(page, '[data-testid="corridor-design-state"]')).includes("NO DESIGN"),
      "reset must discard the browser-local corridor draft as well as simulation state");
    assert.equal(await readText(page, '[data-testid="bridge-state"]'), "LOWEREDOPENTOTRAFFIC",
      "reset must create a fresh lift-bridge simulation session");
    assert.equal(await readText(page, '[data-testid="bridge-queued-count"]'), "0",
      "reset must discard every bridge transit reservation");
    assert.equal(await page.locator('[data-testid="create-second-lane"]').isDisabled(), true,
      "reset must discard the second project and its second mine lane");
    assert.deepEqual(browserErrors, [], "browser reported runtime or console errors");

    await page.goto("http://127.0.0.1:4173/fabrication-yard/", { waitUntil: "networkidle" });
    await page.locator('a[href="navigation-probe"]').click();
    await page.locator("h1").waitFor({ state: "visible", timeout: 30000 });
    assert((await page.locator("h1").innerText()).includes("First-person navigation probe"),
      "the Yard must expose the browser navigation adapter probe");
    await page.locator('.navigation-probe[data-input-ready="true"]').waitFor({ state: "visible", timeout: 30000 });
    const textEntry = await page.evaluate(() => {
      const input = document.createElement("input");
      input.setAttribute("aria-label", "Host text-entry regression probe");
      document.body.append(input);
      input.focus();
      const down = new KeyboardEvent("keydown", { key: "w", bubbles: true, cancelable: true });
      input.dispatchEvent(down);
      const up = new KeyboardEvent("keyup", { key: "w", bubbles: true, cancelable: true });
      input.dispatchEvent(up);
      input.remove();
      return { keydownPrevented: down.defaultPrevented, keyupPrevented: up.defaultPrevented };
    });
    assert.equal(textEntry.keydownPrevented, false,
      "WASD navigation must not prevent text entry in a focused input");
    assert.equal(textEntry.keyupPrevented, false,
      "keyup in a text field must not be consumed by the navigation adapter");
    await page.evaluate(() => {
      if (document.activeElement instanceof HTMLElement) document.activeElement.blur();
    });
    const readPosition = async () => (await page.locator('[data-testid="navigation-position"]').textContent()).trim().split("/").map(value => Number(value));
    const startPosition = await readPosition();
    await page.keyboard.down("w");
    await page.waitForFunction(() => {
      const axes = document.querySelector('[data-testid="navigation-axes"]')?.textContent ?? "";
      return Number(axes.split("/")[0]) > 0.9;
    }, null, { timeout: 5000 });
    await page.waitForFunction(startZ => {
      const position = document.querySelector('[data-testid="navigation-position"]')?.textContent ?? "";
      const z = Number(position.split("/")[1]);
      return Number.isFinite(z) && z < startZ;
    }, startPosition[1], { timeout: 5000 });
    await page.keyboard.up("w");
    await page.waitForFunction(() => {
      const axes = document.querySelector('[data-testid="navigation-axes"]')?.textContent ?? "";
      return Math.abs(Number(axes.split("/")[0])) < 0.01;
    }, null, { timeout: 5000 });
    const keyboardPosition = await readPosition();
    assert(keyboardPosition[1] < startPosition[1], "browser keyboard input must move the host-neutral player session");
    const touchRight = page.locator('button[data-nav-key="d"]');
    assert(await touchRight.isVisible(), "touch movement control must be visible");
    await page.evaluate(async () => {
      const button = document.querySelector('button[data-nav-key="d"]');
      const pointer = type => new PointerEvent(type, {
        bubbles: true, cancelable: true, pointerId: 78, pointerType: "touch", clientX: 24, clientY: 24
      });
      button.dispatchEvent(pointer("pointerdown"));
      await new Promise(resolve => setTimeout(resolve, 350));
      button.dispatchEvent(pointer("pointerup"));
    });
    await page.waitForTimeout(250);
    const touchPosition = await readPosition();
    assert(touchPosition[0] > keyboardPosition[0], "touch directional input must feed the same player session");
    const yawBeforeTouchLook = Number((await page.locator(".telemetry dd").nth(1).textContent()).replace("°", "").trim());
    await page.evaluate(() => {
      const surface = document.querySelector("[data-look-surface]");
      const bounds = surface.getBoundingClientRect();
      const x = bounds.left + bounds.width / 2;
      const y = bounds.top + bounds.height / 2;
      surface.dispatchEvent(new PointerEvent("pointerdown", {
        bubbles: true, cancelable: true, pointerId: 77, pointerType: "touch", clientX: x, clientY: y
      }));
      document.dispatchEvent(new PointerEvent("pointermove", {
        bubbles: true, cancelable: true, pointerId: 77, pointerType: "touch", clientX: x + 40, clientY: y
      }));
      document.dispatchEvent(new PointerEvent("pointerup", {
        bubbles: true, cancelable: true, pointerId: 77, pointerType: "touch", clientX: x + 40, clientY: y
      }));
    });
    await page.waitForTimeout(250);
    const yawAfterTouchLook = Number((await page.locator(".telemetry dd").nth(1).textContent()).replace("°", "").trim());
    assert.notEqual(yawAfterTouchLook, yawBeforeTouchLook,
      "touch dragging on the look surface must update yaw independently of movement");

    await page.keyboard.down("w");
    await page.evaluate(() => window.dispatchEvent(new Event("blur")));
    await page.waitForTimeout(250);
    assert.equal((await page.locator(".telemetry dd").nth(3).textContent()).trim(), "0.00 / 0.00",
      "browser focus loss must release held movement axes");
    assert.deepEqual(browserErrors, [], "navigation probe produced browser/runtime/network errors");
    console.log("PASS: Chromium exercised the host-neutral navigation session through browser keyboard, touch controls, and focus-loss release.");

    const reportResponse = await page.goto("http://127.0.0.1:4173/", {
      waitUntil: "domcontentloaded",
      timeout: 30000
    });
    assert(reportResponse && reportResponse.ok(), "main scenario report did not return HTTP success");
    await page.locator('button[data-screen="2"]').click();
    await page.locator("#workcells").waitFor({ state: "visible", timeout: 30000 });
    await page.locator('[data-testid="junction-recovery-timeline"]').waitFor({ state: "visible", timeout: 30000 });
    const recoveryText = await readText(page, '[data-testid="junction-recovery-timeline"]');
    assert(recoveryText.includes("CANCELLED") && recoveryText.includes("RE-REQUESTED")
      && recoveryText.includes("Granted / vehicle enters junction") && recoveryText.includes("RESUMED"),
      "main Pages report must expose cancellation, safe grant, and reservation recovery stages");
    assert.equal(await page.locator('[data-testid="junction-recovery-timeline"] li').count(), 4);
    await page.locator('[data-testid="mine-expansion-timeline"]').waitFor({ state: "attached", timeout: 30000 });
    const expansionText = await readText(page, '[data-testid="mine-expansion-timeline"]');
    assert(expansionText.includes("2 PAVED / STAFFED LANES") && expansionText.includes("2 RAWORE DELIVERED"),
      "main Pages report must expose the C#-derived second-lane and mine-level-two payoff");
    assert.equal(await page.locator('[data-testid="mine-expansion-timeline"] li').count(), 5);
    const recipePanel = page.locator(".scenario-recipe-panel");
    await recipePanel.waitFor({ state: "visible", timeout: 30000 });
    const recipeText = await readText(page, ".scenario-recipe-panel");
    assert(recipeText.includes("BATCH INPUTS") && recipeText.includes("PRIMARY OUTPUTS")
      && recipeText.includes("BYPRODUCTS") && recipeText.includes("FAILURES PRESERVE INVENTORY"),
      "main Pages report must expose the source-derived multi-input/output/byproduct recipe and atomicity evidence");
    const portPanel = page.locator(".scenario-port-panel");
    await portPanel.waitFor({ state: "visible", timeout: 30000 });
    const portText = await readText(page, ".scenario-port-panel");
    assert(portText.includes("TYPED FACILITY PORTS") && portText.includes("READY")
      && portText.includes("ore-supplier/ore-out") && portText.includes("refinery/ore-in")
      && portText.includes("BATCH COMMITTED") && portText.includes("RefinedAlloy × 2")
      && portText.includes("RawOre × 1") && portText.includes("0 CARGO RECEIPTS CREATED")
      && portText.includes("NO PRODUCTION CLOCK"),
      "main Pages report must expose the committed C# batch receipt, resulting inventory, and physical-transfer boundary");
    await page.locator(".junction-recovery-scene").screenshot({ path: "_site/fabrication-yard/smoke-junction-recovery-exhibit.png" });
    await page.locator(".mine-expansion-scene").screenshot({ path: "_site/fabrication-yard/smoke-mine-level-two-exhibit.png" });
    // Exercise the new browser semantic-input adapter independently of the existing Yard scenario.
    await page.goto("http://127.0.0.1:4173/fabrication-yard/navigation-probe/", { waitUntil: "networkidle" });
    await page.locator("h1").waitFor({ state: "visible", timeout: 30000 });
    assert.equal(await page.locator("h1").innerText(), "First-person navigation probe");
    assert((await page.locator(".status").innerText()).includes("UNDER DEVELOPMENT — THIS IS WHAT WE HAVE SO FAR"),
      "navigation probe must disclose that the rendered first-person worksite is not yet implemented");
    await page.keyboard.down("w");
    await page.waitForTimeout(550);
    await page.keyboard.up("w");
    await page.waitForTimeout(250);
    const positionText = await page.locator(".telemetry dd").nth(0).innerText();
    const positionParts = positionText.split(" / ").map(Number);
    assert(positionParts.length === 2 && positionParts[1] < -0.5,
      "W input must travel forward through the semantic adapter and advance the host-owned player session");
    const axesText = await page.locator(".telemetry dd").nth(3).innerText();
    assert.equal(axesText, "0.00 / 0.00", "key release must clear held movement axes");

    const beforeTouch = Number(positionParts[1]);
    await page.evaluate(async () => {
      const button = document.querySelector('[data-nav-key="w"]');
      const pointer = (type, x, y) => new PointerEvent(type, {
        bubbles: true, cancelable: true, pointerId: 42, pointerType: "touch", clientX: x, clientY: y
      });
      button.dispatchEvent(pointer("pointerdown", 20, 20));
      await new Promise(resolve => setTimeout(resolve, 350));
      button.dispatchEvent(pointer("pointerup", 20, 20));
    });
    await page.waitForTimeout(250);
    const navigationTouchPosition = (await page.locator(".telemetry dd").nth(0).innerText()).split(" / ").map(Number);
    assert(navigationTouchPosition.length === 2 && navigationTouchPosition[1] < beforeTouch - 0.5,
      "touch directional input must advance the same host-owned player session");

    // Independent touch-look yaw is asserted on the same adapter above, before
    // the long-running Yard/report journey. Keep this deep-link pass focused on
    // direct-route loading plus keyboard and touch movement, avoiding a second
    // synthetic look gesture after the report has exercised the browser runtime.
    assert.deepEqual(lifecycleErrors, [], "browser lifecycle failed during direct navigation-probe acceptance");

    assert.deepEqual(browserErrors, [], "main scenario report produced browser/runtime/network errors");
    console.log("PASS: Chromium authored/revised a corridor, completed the live simulation, verified mobile layout/reset, and rendered the source-derived junction interruption/recovery timeline.");


  } finally {
    if (lifecycleErrors.length) console.error("Unexpected browser lifecycle events:", JSON.stringify(lifecycleErrors));
    if (browserErrors.length) console.error("Browser/runtime errors:", JSON.stringify(browserErrors));
    intentionalShutdown = true;
    await browser.close();
  }
})().catch(error => {
  console.error(error);
  process.exitCode = 1;
});
