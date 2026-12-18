const stations = [
  {
    title: "Mine & extraction",
    copy: "A mining vehicle extracts a fixture-defined resource load and follows a constrained track route to a resource dump. Cargo is tangible, countable inventory with an inspectable location and owner.",
    question: "What can this vehicle extract, carry, and deliver?"
  },
  {
    title: "Route & battery",
    copy: "Vehicles follow planned routes rather than moving freely. Battery capacity and energy use constrain range; chassis, tools, cargo capacity, and modules make vehicle customization a strategic choice.",
    question: "Can this loadout complete the route with its cargo and energy constraints?"
  },
  {
    title: "Transfer & freight",
    copy: "A transfer vehicle collects cargo at the dump and moves it to a freight interchange. A freight vehicle or train carries it onward. Each handoff changes explicit facility and vehicle inventories.",
    question: "Where does cargo wait, transfer, and move next—and what limits throughput?"
  },
  {
    title: "Refine & store",
    copy: "The refinery applies immutable, scenario-defined recipes with multiple material inputs, primary outputs, and byproducts. Typed input/output ports declare resource envelopes and connect only across a currently open track route. Batch readiness is a read-only preflight; vehicles and delivery orders still own physical cargo movement.",
    question: "Which materials enter the batch, which products and byproducts emerge, and can the whole result fit?"
  },
  {
    title: "Bridge & expand",
    copy: "Track routes can cross at different vertical layers. The upper route requires a bridge, additional construction resources, and completion before traffic can use it. Logistics funds the next expansion.",
    question: "Is the crossing buildable, affordable, complete, and safe for the planned route?"
  },
  {
    title: "Treasury & project finance",
    copy: "Economy owns fictional currency, treasury balances, and journal-backed receipts. ConstructorBots applies game policy to an approved project budget; a supplier transfer is financial settlement, not proof that material has arrived.",
    question: "How much capital is available, what has been allocated, and which physical deliveries still have to happen?"
  },
  {
    title: "At-grade right-of-way",
    copy: "Two haul approaches share an explicitly registered surface node. Collinear multi-leg crossings must be registered before route planning can use them; ordinary route forks remain distinct. Vehicles request reservations, A goes first, and B follows only after full tick-stepped clearance.",
    question: "Who owns the conflict zone now, which queue waits next, and has the current vehicle fully cleared?"
  }
];


const number = document.querySelector("#detail-number");
const title = document.querySelector("#detail-title");
const copy = document.querySelector("#detail-copy");
const question = document.querySelector("#detail-question");
const conceptTag = document.querySelector("#concept-tag");
const previous = document.querySelector("#previous-stage");
const next = document.querySelector("#next-stage");
const buttons = [...document.querySelectorAll(".station")];
let current = 0;

function showStation(index) {
  current = Math.max(0, Math.min(stations.length - 1, index));
  const item = stations[current];
  number.textContent = `STATION ${String(current + 1).padStart(2, "0")} / ${String(stations.length).padStart(2, "0")}`;
  title.textContent = item.title;
  copy.textContent = item.copy;
  question.textContent = item.question;
  conceptTag.textContent = current === 6 ? "IMPLEMENTED / DETERMINISTIC FIXTURE" : "CONCEPTUAL";
  previous.disabled = current === 0;
  next.disabled = current === stations.length - 1;
  next.textContent = current === stations.length - 1 ? "END OF MODEL" : "NEXT STATION →";

  buttons.forEach((button, index) => {
    const active = index === current;
    button.classList.toggle("active", active);
    button.setAttribute("aria-pressed", String(active));
  });
}

function appendMineRoadScene(root, mineRoads) {
  if (!mineRoads || !Array.isArray(mineRoads.mines) || !Array.isArray(mineRoads.lanes)
      || !Array.isArray(mineRoads.deliveries) || !mineRoads.vehicle || !mineRoads.transferInventory) {
    throw new Error("Mine-road visual projection is incomplete");
  }

  const mine = mineRoads.mines[0];
  if (!mine) throw new Error("Mine-road visual projection has no registered mine");
  const operationalLanes = mineRoads.lanes.filter(lane => lane.isOperational);
  const delivered = mineRoads.deliveries.reduce((total, item) => total + item.delivered, 0);
  const travelTicks = mineRoads.deliveries.reduce((total, item) => total + item.travelTicks, 0);
  const rawOre = mineRoads.transferInventory.RawOre ?? 0;
  const lane = operationalLanes[0] ?? mineRoads.lanes[0];

  const figure = document.createElement("figure");
  figure.className = "scenario-scene";
  const header = document.createElement("div");
  header.className = "scenario-scene-heading";
  const title = document.createElement("strong");
  title.textContent = "MINE ROAD / PHYSICAL MATERIAL FLOW";
  const classification = document.createElement("span");
  classification.textContent = "SOURCE-DERIVED FIXTURE";
  header.append(title, classification);
  figure.append(header);

  const svg = document.createElementNS("http://www.w3.org/2000/svg", "svg");
  svg.setAttribute("viewBox", "0 0 1040 280");
  svg.setAttribute("role", "img");
  svg.setAttribute("aria-labelledby", "mine-road-scene-title mine-road-scene-description");
  const add = (tag, attributes = {}, content = null) => {
    const element = document.createElementNS("http://www.w3.org/2000/svg", tag);
    Object.entries(attributes).forEach(([name, value]) => element.setAttribute(name, String(value)));
    if (content !== null) element.textContent = content;
    svg.append(element);
    return element;
  };
  add("title", { id: "mine-road-scene-title" }, "Source-derived mine, operational haul lanes, vehicle, and transfer inventory");
  add("desc", { id: "mine-road-scene-description" },
    mine.id + ": " + mine.remainingStock + " units remain. " + operationalLanes.length
    + " operational lanes. " + delivered + " raw ore units delivered in " + mineRoads.deliveries.length
    + " trips; " + rawOre + " remain in transfer inventory.");
  add("rect", { x: 1, y: 1, width: 1038, height: 278, rx: 12, class: "scene-backdrop" });
  add("path", { d: "M258 130 H405 M635 130 H782", class: "scene-flow-line" });
  add("path", { d: "M393 120 L407 130 L393 140 M770 120 L784 130 L770 140", class: "scene-flow-arrow" });
  add("line", { x1: 258, y1: 187, x2: 782, y2: 187, class: "scene-road-bed" });
  add("line", { x1: 258, y1: 198, x2: 782, y2: 198, class: "scene-road-bed scene-road-bed-secondary" });

  [[34, 62], [407, 62], [780, 62]].forEach(([x, y]) =>
    add("rect", { x, y, width: 226, height: 142, rx: 10, class: "scene-node" }));

  add("path", { d: "M62 151 L91 111 L116 143 L139 119 L168 151", class: "scene-mine-icon" });
  add("path", { d: "M70 151 H169 M84 162 H155", class: "scene-icon-detail" });
  add("text", { x: 146, y: 91, class: "scene-kicker", "text-anchor": "middle" }, "FINITE MINE");
  add("text", { x: 146, y: 177, class: "scene-value", "text-anchor": "middle" }, mine.remainingStock + " REMAINING");
  add("text", { x: 146, y: 193, class: "scene-meta", "text-anchor": "middle" }, "LEVEL " + mine.level + " · " + mine.id.toUpperCase());

  add("rect", { x: 439, y: 112, width: 74, height: 31, rx: 5, class: "scene-hauler-body" });
  add("path", { d: "M513 122 H536 L548 143 H513 Z", class: "scene-hauler-cab" });
  add("circle", { cx: 458, cy: 149, r: 8, class: "scene-wheel" });
  add("circle", { cx: 526, cy: 149, r: 8, class: "scene-wheel" });
  add("text", { x: 520, y: 91, class: "scene-kicker", "text-anchor": "middle" }, "ASSIGNED HAULER");
  add("text", { x: 520, y: 177, class: "scene-value", "text-anchor": "middle" }, mineRoads.deliveries.length + " TRIPS · " + delivered + " UNITS");
  add("text", { x: 520, y: 193, class: "scene-meta", "text-anchor": "middle" }, "AT " + mineRoads.vehicle.nodeId.toUpperCase());

  add("path", { d: "M819 112 H928 V157 H819 Z M819 112 L873 82 L928 112", class: "scene-warehouse-icon" });
  add("path", { d: "M842 157 V128 H865 V157 M881 157 V128 H904 V157", class: "scene-icon-detail" });
  add("text", { x: 893, y: 91, class: "scene-kicker", "text-anchor": "middle" }, "TRANSFER BUFFER");
  add("text", { x: 893, y: 177, class: "scene-value", "text-anchor": "middle" }, "RAW ORE × " + rawOre);
  add("text", { x: 893, y: 193, class: "scene-meta", "text-anchor": "middle" }, travelTicks + " FIXTURE TRAVEL TICKS");

  add("text", { x: 520, y: 231, class: "scene-lane-label", "text-anchor": "middle" },
    operationalLanes.length + " OPERATIONAL LANES · " + (lane?.surface?.toUpperCase() ?? "SURFACE UNSPECIFIED"));
  add("text", { x: 520, y: 250, class: "scene-lane-meta", "text-anchor": "middle" },
    lane ? "PAYLOAD " + lane.maximumPayloadWeight + " · GROSS " + lane.maximumGrossWeight + " · " + lane.travelTicksOneWay + " TICKS / LEG" : "NO LANE CAPACITY EVIDENCE");
  figure.append(svg);

  const caption = document.createElement("figcaption");
  caption.textContent = "Process schematic, not a spatial map. Quantities, lane status, and trip totals are read from the deterministic mine-road fixture shown alongside this exhibit.";
  figure.append(caption);
  root.append(figure);
}


function appendResourceDeliveryOrderScene(root, order) {
  if (!order || order.status !== "Completed" || !Array.isArray(order.steps)
      || !order.receiptId || order.plannedQuantity <= 0) {
    throw new Error("Completed resource-delivery order projection is incomplete");
  }

  const figure = document.createElement("figure");
  figure.className = "scenario-scene";
  const header = document.createElement("div");
  header.className = "scenario-scene-heading";
  const title = document.createElement("strong");
  title.textContent = "DISPATCH ORDER / CLOSED-LOOP DELIVERY";
  const classification = document.createElement("span");
  classification.textContent = "SIMULATION + ASSERTION DERIVED";
  header.append(title, classification);
  figure.append(header);

  const svg = document.createElementNS("http://www.w3.org/2000/svg", "svg");
  svg.setAttribute("viewBox", "0 0 1040 250");
  svg.setAttribute("role", "img");
  svg.setAttribute("aria-labelledby", "delivery-order-title delivery-order-description");
  const add = (tag, attributes = {}, content = null) => {
    const element = document.createElementNS("http://www.w3.org/2000/svg", tag);
    Object.entries(attributes).forEach(([name, value]) => element.setAttribute(name, String(value)));
    if (content !== null) element.textContent = content;
    svg.append(element);
    return element;
  };

  add("title", { id: "delivery-order-title" }, "Bounded mine-to-warehouse order with physical delivery receipt and vehicle return");
  add("desc", { id: "delivery-order-description" },
    order.orderId + " completed. " + order.acquiredQuantity + " units acquired and delivered; "
    + order.sourceRemaining + " remain at the source. Vehicle returned to " + order.vehicleNode + ".");
  add("rect", { x: 1, y: 1, width: 1038, height: 248, rx: 12, class: "scene-backdrop" });

  const nodes = [
    { x: 150, title: "YARD / ORIGIN", detail: "RETURN POINT" },
    { x: 405, title: "FINITE MINE", detail: order.sourceRemaining + " REMAINING" },
    { x: 660, title: "WAREHOUSE", detail: "RECEIPT " + order.receiptId },
    { x: 915, title: "YARD / COMPLETE", detail: "ENERGY " + order.energyRemaining }
  ];
  add("path", { d: "M150 111 H915", class: "scene-road-bed" });
  add("path", { d: "M150 119 H915", class: "scene-road-bed scene-road-bed-secondary" });
  [[150,405],[405,660],[660,915]].forEach(([from,to]) => {
    add("path", { d: "M" + (from + 18) + " 115 H" + (to - 18), class: "scene-flow-line" });
    add("path", { d: "M" + (to - 29) + " 106 L" + (to - 17) + " 115 L" + (to - 29) + " 124", class: "scene-flow-arrow" });
  });
  nodes.forEach((node, index) => {
    add("rect", { x: node.x - 105, y: 53, width: 210, height: 126, rx: 9, class: "scene-node" });
    add("circle", { cx: node.x, cy: 115, r: 20, class: "scene-node" });
    add("text", { x: node.x, y: 91, class: "scene-kicker", "text-anchor": "middle" }, "0" + (index + 1));
    add("text", { x: node.x, y: 155, class: "scene-value", "text-anchor": "middle" }, node.title);
    add("text", { x: node.x, y: 169, class: "scene-meta", "text-anchor": "middle" }, node.detail);
  });
  add("rect", { x: 855, y: 104, width: 43, height: 18, rx: 4, class: "scene-hauler-body" });
  add("path", { d: "M898 108 H911 L920 122 H898 Z", class: "scene-hauler-cab" });
  add("circle", { cx: 866, cy: 125, r: 5, class: "scene-wheel" });
  add("circle", { cx: 906, cy: 125, r: 5, class: "scene-wheel" });
  add("text", { x: 520, y: 211, class: "scene-lane-label", "text-anchor": "middle" },
    order.acquiredQuantity + " / " + order.plannedQuantity + " UNITS · " + order.status.toUpperCase());
  add("text", { x: 520, y: 229, class: "scene-lane-meta", "text-anchor": "middle" },
    order.steps.map(step => step.operation + ": " + step.status).join("  /  "));

  figure.append(svg);
  const caption = document.createElement("figcaption");
  caption.textContent = "Deterministic execution fixture: bounded acquisition, replay-safe advances, one typed receiver receipt, and return to origin. This is a process schematic, not a live player session; controlled-junction routes are explicitly outside this first executor.";
  figure.append(caption);
  root.append(figure);
}


function appendResourceDeliveryJunctionScene(root, junction) {
  if (!junction || junction.schema !== "constructorbots.delivery-order-junction.v1"
      || junction.status !== "Completed" || junction.vehicleNode !== "junction-start"
      || junction.deliveredQuantity <= 0 || !Array.isArray(junction.reservations)
      || junction.reservations.length !== 2 || !Array.isArray(junction.routeActions)
      || !Array.isArray(junction.steps)) {
    throw new Error("Completed controlled-junction delivery projection is incomplete");
  }
  if (junction.reservations.some(item => item.status !== "Cleared")
      || junction.routeActions.filter(item => item.kind === "IntersectionPassage").length !== 2) {
    throw new Error("Controlled-junction delivery must show two cleared through-passages");
  }

  const figure = document.createElement("figure");
  figure.className = "scenario-scene";
  const header = document.createElement("div");
  header.className = "scenario-scene-heading";
  const title = document.createElement("strong");
  title.textContent = "RIGHT-OF-WAY / RESERVED DELIVERY CIRCUIT";
  const classification = document.createElement("span");
  classification.textContent = "SIMULATION + ASSERTION DERIVED";
  header.append(title, classification);
  figure.append(header);

  const svg = document.createElementNS("http://www.w3.org/2000/svg", "svg");
  svg.setAttribute("viewBox", "0 0 1040 290");
  svg.setAttribute("role", "img");
  svg.setAttribute("aria-labelledby", "junction-order-title junction-order-description");
  const add = (tag, attributes = {}, content = null) => {
    const element = document.createElementNS("http://www.w3.org/2000/svg", tag);
    Object.entries(attributes).forEach(([name, value]) => element.setAttribute(name, String(value)));
    if (content !== null) element.textContent = content;
    svg.append(element);
    return element;
  };

  add("title", { id: "junction-order-title" }, "Delivery and return through one controlled junction");
  add("desc", { id: "junction-order-description" },
    junction.orderId + " completed with " + junction.deliveredQuantity
    + " units delivered. Both reserved passages cleared and the vehicle returned to its origin.");
  add("rect", { x: 1, y: 1, width: 1038, height: 288, rx: 12, class: "scene-backdrop" });

  add("path", { d: "M105 118 H935", class: "scene-road-bed" });
  add("path", { d: "M105 126 H935", class: "scene-road-bed scene-road-bed-secondary" });
  add("path", { d: "M520 34 V222", class: "scene-road-bed" });
  add("path", { d: "M528 34 V222", class: "scene-road-bed scene-road-bed-secondary" });
  add("path", { d: "M170 106 H442", class: "scene-flow-line" });
  add("path", { d: "M430 97 L444 106 L430 115", class: "scene-flow-arrow" });
  add("path", { d: "M870 146 H598", class: "scene-flow-line" });
  add("path", { d: "M610 137 L596 146 L610 155", class: "scene-flow-arrow" });

  const stations = [
    { x: 165, title: "SOURCE APPROACH", detail: "INCOMING / DELIVERY" },
    { x: 520, title: "CONTROLLED JUNCTION", detail: "EXCLUSIVE CONFLICT ZONE" },
    { x: 875, title: "RECEIVER APPROACH", detail: "OUTGOING / DELIVERY" }
  ];
  stations.forEach((station, index) => {
    add("rect", { x: station.x - 105, y: 69, width: 210, height: 94, rx: 8, class: "scene-node" });
    add("text", { x: station.x, y: 91, class: "scene-kicker", "text-anchor": "middle" }, "0" + (index + 1));
    add("text", { x: station.x, y: 128, class: "scene-value", "text-anchor": "middle" }, station.title);
    add("text", { x: station.x, y: 146, class: "scene-meta", "text-anchor": "middle" }, station.detail);
  });
  add("circle", { cx: 524, cy: 116, r: 24, class: "scene-node" });
  add("text", { x: 524, y: 120, class: "scene-lane-label", "text-anchor": "middle" }, "2×");
  add("text", { x: 520, y: 197, class: "scene-lane-label", "text-anchor": "middle" },
    junction.reservations.length + " RESERVATIONS / ALL CLEARED");
  add("text", { x: 520, y: 218, class: "scene-lane-meta", "text-anchor": "middle" },
    "DELIVERY → RECEIVER  /  RETURN ← ORIGIN");

  const cards = junction.reservations.map((item, index) => {
    const x = index === 0 ? 255 : 785;
    add("rect", { x: x - 112, y: 235, width: 224, height: 42, rx: 6, class: "scene-node" });
    add("text", { x, y: 251, class: "scene-kicker", "text-anchor": "middle" },
      item.direction + " · " + item.status.toUpperCase());
    add("text", { x, y: 266, class: "scene-meta", "text-anchor": "middle" },
      item.incomingSegmentId + " → " + item.outgoingSegmentId);
    return item;
  });

  figure.append(svg);
  const caption = document.createElement("figcaption");
  caption.textContent = "The same deterministic simulation fixture executes two complete reserved through-passages: delivery into the receiver, then return to origin. Reservation requests, multi-tick occupancy, clearance, and operation-ID replay are asserted. This is a source-derived process view, not live traffic telemetry or a playable world.";
  figure.append(caption);
  root.append(figure);
}


function appendJunctionInterruptionRecoveryScene(root, recovery) {
  if (!recovery || recovery.firstReservationStatus !== "Cancelled"
      || recovery.cancellationObservedPendingId !== null
      || !recovery.firstReservationId || !recovery.replacementReservationId
      || recovery.firstReservationId === recovery.replacementReservationId
      || recovery.grantedReservationStatus !== "Occupied" || recovery.vehicleNodeAfterGrant !== "interrupt-center"
      || recovery.finalStatus !== "Completed" || recovery.finalVehicleNode !== "interrupt-start"
      || recovery.deliveredQuantity <= 0
      || recovery.cargoDuringCancellation !== recovery.deliveredQuantity
      || recovery.sourceRemainingDuringCancellation < 0
      || recovery.energyDuringCancellation <= 0
      || !Array.isArray(recovery.reservations)
      || recovery.reservations.length !== 3
      || recovery.reservations.filter(item => item.status === "Cancelled").length !== 1
      || recovery.reservations.filter(item => item.status === "Cleared").length !== 2) {
    throw new Error("Controlled-junction interruption recovery projection is incomplete");
  }

  const figure = document.createElement("figure");
  figure.className = "scenario-scene junction-recovery-scene";
  const header = document.createElement("div");
  header.className = "scenario-scene-heading";
  const title = document.createElement("strong");
  title.textContent = "INTERRUPTION / RE-REQUEST / RESUME";
  const classification = document.createElement("span");
  classification.textContent = "SIMULATION + ASSERTION DERIVED";
  header.append(title, classification);
  figure.append(header);

  const timeline = document.createElement("ol");
  timeline.className = "junction-recovery-timeline";
  timeline.setAttribute("data-testid", "junction-recovery-timeline");
  timeline.setAttribute("aria-label", "Controlled-junction reservation interruption and recovery stages");
  const stages = [
    { label: "REQUESTED", detail: recovery.firstReservationId, note: "Right-of-way requested" },
    { label: "CANCELLED", detail: "Cancelled before grant", note: "Vehicle and cargo remain held" },
    { label: "RE-REQUESTED", detail: recovery.replacementReservationId, note: "Granted / vehicle enters junction" },
    { label: "RESUMED", detail: "2 passages cleared", note: "Delivery and return completed" }
  ];
  stages.forEach((stage, index) => {
    const item = document.createElement("li");
    item.className = "junction-recovery-step";
    const number = document.createElement("span");
    number.className = "junction-recovery-step-index";
    number.textContent = "0" + (index + 1);
    const label = document.createElement("strong");
    label.textContent = stage.label;
    const detail = document.createElement("span");
    detail.className = "junction-recovery-step-detail";
    detail.textContent = stage.detail;
    const note = document.createElement("small");
    note.textContent = stage.note;
    item.append(number, label, detail, note);
    timeline.append(item);
  });
  figure.append(timeline);

  const proof = document.createElement("div");
  proof.className = "junction-recovery-proof";
  const metrics = [
    ["CARGO PRESERVED", recovery.cargoDuringCancellation + " RAWORE"],
    ["SOURCE REMAINING", recovery.sourceRemainingDuringCancellation + " UNITS"],
    ["VEHICLE HELD AT", recovery.vehicleNodeDuringCancellation],
    ["ENERGY UNCHANGED", recovery.energyDuringCancellation],
    ["FINAL DELIVERY", recovery.deliveredQuantity + " RAWORE"]
  ];
  metrics.forEach(([label, value]) => {
    const cell = document.createElement("div");
    cell.className = "junction-recovery-metric";
    const caption = document.createElement("span");
    caption.textContent = label;
    const strong = document.createElement("strong");
    strong.textContent = String(value);
    cell.append(caption, strong);
    proof.append(cell);
  });
  figure.append(proof);

  const caption = document.createElement("figcaption");
  caption.textContent = "The first reservation was cancelled while still Requested, before any traffic tick granted it. The order retained its delivery phase, acquired cargo, source debit, vehicle position, and energy; it then requested a fresh reservation. A traffic tick granted and occupied the conflict zone, moving the vehicle to the junction center and charging the incoming segment. Cancellation was then rejected; traversal had to clear normally before delivery and return. This is source-derived recovery evidence, not live traffic telemetry.";
  figure.append(caption);
  root.append(figure);
}


function appendFabricationYardExpansionScene(root, expansion) {
  const laneOne = expansion?.lanes?.find(item => item.id === "yard-mine-lane");
  const laneTwo = expansion?.lanes?.find(item => item.id === "yard-mine-lane-2");
  const deliveries = expansion?.deliveries;
  if (!expansion || expansion.fixture !== "fabrication-yard-session-second-lane-expansion"
      || expansion.secondLaneProject?.state !== "WorkComplete"
      || expansion.secondLaneProject.materialsCommitted !== true
      || expansion.secondLaneProject.workCompleted !== expansion.secondLaneProject.workRequired
      || !laneOne || !laneTwo
      || laneOne.surface !== "Pavement" || laneTwo.surface !== "Pavement"
      || laneOne.operational !== true || laneTwo.operational !== true
      || expansion.mine?.level !== 2 || expansion.mine.stock !== 7
      || expansion.warehouse?.rawOre !== 3
      || expansion.deliveredQuantity !== 2
      || !Array.isArray(deliveries) || deliveries.length !== 2
      || deliveries.reduce((sum, item) => sum + item.delivered, 0) !== 2
      || !String(expansion.semantics).includes("not surveyed road geometry")) {
    throw new Error("Fabrication Yard second-lane expansion projection is incomplete");
  }

  const figure = document.createElement("figure");
  figure.className = "scenario-scene mine-expansion-scene";
  figure.setAttribute("data-testid", "mine-level-two-expansion");
  const header = document.createElement("div");
  header.className = "scenario-scene-heading";
  const title = document.createElement("strong");
  title.textContent = "MINE LEVEL TWO / SECOND-LANE EXPANSION";
  const classification = document.createElement("span");
  classification.textContent = "C# SESSION ASSERTION / SOURCE DERIVED";
  header.append(title, classification);
  figure.append(header);

  const svg = document.createElementNS("http://www.w3.org/2000/svg", "svg");
  svg.setAttribute("viewBox", "0 0 720 190");
  svg.setAttribute("class", "mine-expansion-route-svg");
  svg.setAttribute("role", "img");
  svg.setAttribute("aria-label", "Two paved and staffed logical mine-road service lanes carry ore from a level-two mine to the yard warehouse.");
  const svgTitle = document.createElementNS("http://www.w3.org/2000/svg", "title");
  svgTitle.textContent = "Two-lane mine-road expansion process schematic";
  svg.append(svgTitle);
  const add = (tag, attributes, textValue) => {
    const node = document.createElementNS("http://www.w3.org/2000/svg", tag);
    Object.entries(attributes).forEach(([key, value]) => node.setAttribute(key, String(value)));
    if (textValue !== undefined) node.textContent = textValue;
    svg.append(node);
    return node;
  };
  add("line", { x1: 112, y1: 55, x2: 588, y2: 55, stroke: "#79d9ce", "stroke-width": 7, "stroke-linecap": "round" });
  add("line", { x1: 112, y1: 132, x2: 588, y2: 132, stroke: "#79d9ce", "stroke-width": 7, "stroke-linecap": "round" });
  add("circle", { cx: 72, cy: 94, r: 34, fill: "#0c2730", stroke: "#79d9ce", "stroke-width": 2 });
  add("text", { x: 72, y: 90, fill: "#e1f0eb", "font-size": 11, "text-anchor": "middle", "font-family": "monospace" }, "MINE");
  add("text", { x: 72, y: 106, fill: "#79d9ce", "font-size": 9, "text-anchor": "middle", "font-family": "monospace" }, "LEVEL " + expansion.mine.level);
  add("rect", { x: 588, y: 63, width: 100, height: 62, rx: 7, fill: "#142e36", stroke: "#d0a46c", "stroke-width": 2 });
  add("text", { x: 638, y: 88, fill: "#f0e4d0", "font-size": 10, "text-anchor": "middle", "font-family": "monospace" }, "YARD");
  add("text", { x: 638, y: 104, fill: "#d0a46c", "font-size": 9, "text-anchor": "middle", "font-family": "monospace" }, "RAWORE " + expansion.warehouse.rawOre);
  add("rect", { x: 272, y: 36, width: 116, height: 38, rx: 6, fill: "#102d35", stroke: "#79d9ce" });
  add("text", { x: 330, y: 59, fill: "#e1f0eb", "font-size": 9, "text-anchor": "middle", "font-family": "monospace" }, "HAULER 01");
  add("rect", { x: 272, y: 113, width: 116, height: 38, rx: 6, fill: "#102d35", stroke: "#79d9ce" });
  add("text", { x: 330, y: 136, fill: "#e1f0eb", "font-size": 9, "text-anchor": "middle", "font-family": "monospace" }, "HAULER 02");
  add("text", { x: 450, y: 43, fill: "#9cc4bc", "font-size": 8, "text-anchor": "middle", "font-family": "monospace" }, laneOne.id.toUpperCase() + " / PAVED");
  add("text", { x: 450, y: 166, fill: "#9cc4bc", "font-size": 8, "text-anchor": "middle", "font-family": "monospace" }, laneTwo.id.toUpperCase() + " / PAVED");
  figure.append(svg);

  const timeline = document.createElement("ol");
  timeline.className = "mine-expansion-timeline";
  timeline.setAttribute("data-testid", "mine-expansion-timeline");
  timeline.setAttribute("aria-label", "Verified second-lane construction and commissioning stages");
  const stages = [
    ["01 / PROJECT", expansion.secondLaneProject.id, "Approved second-lane project"],
    ["02 / MANIFEST", "1 BRIDGEKIT + 1 RAWORE", "Separate orders; partial manifest held"],
    ["03 / PAVING", expansion.secondLaneProject.workCompleted + "/" + expansion.secondLaneProject.workRequired + " WORK", "Lane two paved at WorkComplete"],
    ["04 / STAFFING", "2 PAVED / STAFFED LANES", "Mine level derived as " + expansion.mine.level],
    ["05 / SHARED TICK", expansion.deliveredQuantity + " RAWORE DELIVERED", "Both lane trips completed"]
  ];
  stages.forEach(([label, detail, note]) => {
    const item = document.createElement("li");
    const strong = document.createElement("strong");
    strong.textContent = label;
    const value = document.createElement("span");
    value.textContent = detail;
    const small = document.createElement("small");
    small.textContent = note;
    item.append(strong, value, small);
    timeline.append(item);
  });
  figure.append(timeline);

  const metrics = document.createElement("div");
  metrics.className = "mine-expansion-metrics";
  const metricValues = [
    ["MINE LEVEL", expansion.mine.level],
    ["ACTIVE LANES", expansion.lanes.length],
    ["ORE DELIVERED", expansion.deliveredQuantity],
    ["MINE REMAINING", expansion.mine.stock],
    ["YARD RAWORE", expansion.warehouse.rawOre],
    ["PROJECT WORK", expansion.secondLaneProject.workCompleted + "/" + expansion.secondLaneProject.workRequired]
  ];
  metricValues.forEach(([label, value]) => {
    const cell = document.createElement("div");
    const caption = document.createElement("span");
    caption.textContent = label;
    const strong = document.createElement("strong");
    strong.textContent = String(value);
    cell.append(caption, strong);
    metrics.append(cell);
  });
  figure.append(metrics);

  const caption = document.createElement("figcaption");
  caption.textContent = "Two separately staffed, paved logical service lanes each completed one mine-to-warehouse delivery through the shared MineRoadSystem tick coordinator. The second project used its own BridgeKit/RawOre manifest and reused the crane after the first project completed. This is a deterministic C# session projection, not live telemetry, surveyed road geometry, or a collision/junction scheduler.";
  figure.append(caption);
  root.append(figure);
}


function appendConstructionDeliveryScene(root, project) {
  if (!project || project.orderStatus !== "Completed"
      || project.projectState !== "WorkComplete" || project.laneSurface !== "Pavement"
      || project.mineLevel !== 1 || project.deliveredMaterial !== 0
      || !project.materialManifest || project.materialManifest.bridgeKit !== 2
      || project.materialManifest.rawOre !== 1 || project.materialManifest.committed !== true
      || project.rawOreSourceRemaining < 0 || project.mineDeliveryQuantity <= 0
      || !Array.isArray(project.projectCrew)
      || project.projectCrew.length === 0) {
    throw new Error("Completed construction-delivery payoff projection is incomplete");
  }

  const figure = document.createElement("figure");
  figure.className = "scenario-scene";
  const header = document.createElement("div");
  header.className = "scenario-scene-heading";
  const title = document.createElement("strong");
  title.textContent = "MATERIAL DELIVERY / CONSTRUCTION PAYOFF";
  const classification = document.createElement("span");
  classification.textContent = "SIMULATION + ASSERTION DERIVED";
  header.append(title, classification);
  figure.append(header);

  const svg = document.createElementNS("http://www.w3.org/2000/svg", "svg");
  svg.setAttribute("viewBox", "0 0 1080 286");
  svg.setAttribute("role", "img");
  svg.setAttribute("aria-labelledby", "construction-order-title construction-order-description");
  const add = (tag, attributes = {}, content = null) => {
    const element = document.createElementNS("http://www.w3.org/2000/svg", tag);
    Object.entries(attributes).forEach(([name, value]) => element.setAttribute(name, String(value)));
    if (content !== null) element.textContent = content;
    svg.append(element);
    return element;
  };

  add("title", { id: "construction-order-title" }, "Finite resource delivery funds a real mine-road construction upgrade");
  add("desc", { id: "construction-order-description" },
    project.orderId + " delivered the approved material manifest to " + project.projectId
    + ". The crane completed the project, the lane became pavement, and the mine reached level "
    + project.mineLevel + " after an ore delivery.");
  add("rect", { x: 1, y: 1, width: 1078, height: 284, rx: 12, class: "scene-backdrop" });

  const nodes = [
    { x: 120, title: "FINITE DEPOSITS", detail: "BRIDGE KIT " + project.sourceRemaining + " / RAW ORE " + project.rawOreSourceRemaining },
    { x: 330, title: "APPROVED SITE", detail: "2 BRIDGE KIT + 1 RAW ORE" },
    { x: 540, title: "CONSTRUCTION", detail: "MANIFEST COMMITTED / CRANE" },
    { x: 750, title: "MINE SERVICE", detail: "PAVEMENT / LEVEL " + project.mineLevel },
    { x: 960, title: "WAREHOUSE", detail: project.yardRawOre + " ORE DELIVERED" }
  ];
  add("path", { d: "M120 112 H960", class: "scene-road-bed" });
  add("path", { d: "M120 120 H960", class: "scene-road-bed scene-road-bed-secondary" });
  [[120,330],[330,540],[540,750],[750,960]].forEach(([from,to]) => {
    add("path", { d: "M" + (from + 16) + " 116 H" + (to - 16), class: "scene-flow-line" });
    add("path", { d: "M" + (to - 27) + " 107 L" + (to - 14) + " 116 L" + (to - 27) + " 125", class: "scene-flow-arrow" });
  });
  nodes.forEach((node, index) => {
    add("rect", { x: node.x - 96, y: 58, width: 192, height: 118, rx: 8, class: "scene-node" });
    add("text", { x: node.x, y: 82, class: "scene-kicker", "text-anchor": "middle" }, "0" + (index + 1));
    add("text", { x: node.x, y: 127, class: "scene-value", "text-anchor": "middle" }, node.title);
    add("text", { x: node.x, y: 146, class: "scene-meta", "text-anchor": "middle" }, node.detail);
  });
  add("rect", { x: 520, y: 97, width: 40, height: 19, rx: 4, class: "scene-hauler-body" });
  add("path", { d: "M560 100 H571 L579 116 H560 Z", class: "scene-hauler-cab" });
  add("circle", { cx: 530, cy: 120, r: 4, class: "scene-wheel" });
  add("circle", { cx: 565, cy: 120, r: 4, class: "scene-wheel" });

  add("text", { x: 540, y: 210, class: "scene-lane-label", "text-anchor": "middle" },
    "ORDER " + project.orderStatus.toUpperCase() + " · PROJECT " + project.projectState.toUpperCase());
  add("text", { x: 540, y: 231, class: "scene-lane-meta", "text-anchor": "middle" },
    project.materialManifest.bridgeKit + " BRIDGE KIT + " + project.materialManifest.rawOre
    + " RAW ORE COMMITTED · " + project.mineDeliveryQuantity
    + " ORE MOVED AFTER PAVING · CREW " + project.projectCrew.join(", "));
  add("text", { x: 540, y: 258, class: "scene-lane-meta", "text-anchor": "middle" },
    "DIRT → APPROVED WORK → PAVEMENT → OPERATIONAL LANE");

  figure.append(svg);
  const caption = document.createElement("figcaption");
  caption.textContent = "A deterministic end-to-end fixture: a finite-source order supplies an approved project manifest; the existing ConstructionSystem consumes the material and crew; the mine-road adapter changes surface only at WorkComplete; an eligible hauler then delivers ore. This is a process view, not a spatial map, live save, or player session.";
  figure.append(caption);
  root.append(figure);
}

function appendConstructionTimeline(root, project) {
  if (!project || !Array.isArray(project.timeline) || project.timeline.length < 6) {
    throw new Error("Verified construction timeline is missing or incomplete");
  }
  const stages = project.timeline;
  const expectedStageIds = ["dispatch", "bridge-kit", "manifest-block", "manifest-ready",
    "work-started", "paved", "operational"];
  if (stages.length !== expectedStageIds.length
      || stages.some((stage, index) => stage.id !== expectedStageIds[index])) {
    throw new Error("Verified construction timeline is not the expected ordered seven-stage contract");
  }
  const required = ["id", "title", "detail", "orderStatus", "projectState", "laneSurface", "workCompleted",
    "mineLevel", "bridgeKitAtSite", "rawOreAtSite", "bridgeKitSourceRemaining",
    "rawOreSourceRemaining", "yardRawOre", "materialsCommitted"];
  if (stages.some(stage => required.some(key => !(key in stage)))) {
    throw new Error("Verified construction timeline contains an incomplete stage");
  }

  const panel = document.createElement("section");
  panel.className = "construction-replay-panel";
  const header = document.createElement("div");
  header.className = "construction-replay-heading";
  const heading = document.createElement("div");
  const eyebrow = document.createElement("span");
  eyebrow.className = "eyebrow";
  eyebrow.textContent = "FABRICATION YARD / VERIFIED SCENARIO REPLAY";
  const title = document.createElement("h3");
  title.textContent = "Run the build sequence";
  heading.append(eyebrow, title);
  const classification = document.createElement("span");
  classification.className = "construction-replay-classification";
  classification.textContent = "C# ASSERTION SNAPSHOTS";
  header.append(heading, classification);
  panel.append(header);

  const progress = document.createElement("div");
  progress.className = "construction-replay-progress";
  const progressLabel = document.createElement("span");
  const progressTrack = document.createElement("div");
  progressTrack.setAttribute("role", "progressbar");
  progressTrack.setAttribute("aria-label", "Verified scenario replay progress");
  progressTrack.setAttribute("aria-valuemin", "1");
  progressTrack.setAttribute("aria-valuemax", String(stages.length));
  const progressFill = document.createElement("span");
  progressTrack.append(progressFill);
  progress.append(progressLabel, progressTrack);
  panel.append(progress);

  const stageTitle = document.createElement("h4");
  stageTitle.className = "construction-replay-stage-title";
  const detail = document.createElement("p");
  detail.className = "construction-replay-detail";
  panel.append(stageTitle, detail);

  const metrics = document.createElement("div");
  metrics.className = "construction-replay-metrics";
  const metricDefinitions = [
    ["PROJECT", stage => stage.projectState],
    ["WORK UNITS", stage => String(stage.workCompleted)],
    ["LANE", stage => stage.laneSurface],
    ["BRIDGE KIT AT SITE", stage => String(stage.bridgeKitAtSite)],
    ["RAW ORE AT SITE", stage => String(stage.rawOreAtSite)],
    ["MINE LEVEL", stage => String(stage.mineLevel)],
    ["YARD ORE", stage => String(stage.yardRawOre)],
    ["MATERIALS COMMITTED", stage => stage.materialsCommitted ? "YES" : "NO"]
  ];
  const metricValues = metricDefinitions.map(([label]) => {
    const card = document.createElement("div");
    const value = document.createElement("strong");
    const caption = document.createElement("span");
    value.textContent = "—";
    caption.textContent = label;
    card.append(value, caption);
    metrics.append(card);
    return value;
  });
  panel.append(metrics);

  const sourceLedger = document.createElement("p");
  sourceLedger.className = "construction-replay-ledger";
  panel.append(sourceLedger);

  const controls = document.createElement("div");
  controls.className = "construction-replay-controls";
  const previous = document.createElement("button");
  previous.type = "button";
  previous.textContent = "← PREVIOUS";
  const next = document.createElement("button");
  next.type = "button";
  next.textContent = "NEXT STAGE →";
  const reset = document.createElement("button");
  reset.type = "button";
  reset.textContent = "RESTART";
  controls.append(previous, next, reset);
  panel.append(controls);

  const boundary = document.createElement("p");
  boundary.className = "construction-replay-boundary";
  boundary.textContent = "This is an interactive replay of snapshots captured by the passing C# assertion scenario. Controls change the viewed checkpoint only; they do not issue simulation commands, mutate a live world, or save a session.";
  panel.append(boundary);

  let current = 0;
  function render(index, focusHeading = false) {
    current = Math.max(0, Math.min(stages.length - 1, index));
    const stage = stages[current];
    progressLabel.textContent = "CHECKPOINT " + String(current + 1).padStart(2, "0")
      + " / " + String(stages.length).padStart(2, "0");
    progressFill.style.width = ((current + 1) / stages.length * 100) + "%";
    progressTrack.setAttribute("aria-valuenow", String(current + 1));
    stageTitle.textContent = stage.title;
    detail.textContent = stage.detail;
    metricDefinitions.forEach(([, read], i) => { metricValues[i].textContent = read(stage); });
    sourceLedger.textContent = "FINITE SOURCES REMAINING · BRIDGE KIT " + stage.bridgeKitSourceRemaining
      + " / RAW ORE " + stage.rawOreSourceRemaining + " · ORDER " + stage.orderStatus;
    previous.disabled = current === 0;
    next.disabled = current === stages.length - 1;
    reset.disabled = current === 0;
    if (focusHeading) stageTitle.focus({ preventScroll: true });
  }
  stageTitle.tabIndex = -1;
  stageTitle.setAttribute("aria-live", "polite");
  stageTitle.setAttribute("aria-atomic", "true");
  previous.addEventListener("click", () => render(current - 1, true));
  next.addEventListener("click", () => render(current + 1, true));
  reset.addEventListener("click", () => render(0, true));
  panel.addEventListener("keydown", event => {
    if (event.altKey || event.ctrlKey || event.metaKey) return;
    if (event.target.closest("button")) return;
    if (event.key === "ArrowRight") { event.preventDefault(); render(current + 1); }
    if (event.key === "ArrowLeft") { event.preventDefault(); render(current - 1); }
  });
  render(0);
  root.append(panel);
}

function loadScenarioProjection() {
  const root = document.querySelector("#scenario-snapshot");
  if (!root) return;

  fetch("./scenario.json")
    .then((response) => {
      if (!response.ok) throw new Error("Scenario report unavailable");
      return response.json();
    })
    .then((report) => {
      if (report.schema !== "constructorbots.scenario-report.v1" || report.status !== "completed") {
        throw new Error("Scenario report has an unsupported shape");
      }

      const warehouse = report.facilities.find((facility) => facility.id === "warehouse");
      const alloy = warehouse?.inventory?.RefinedAlloy ?? 0;
      const financial = report.financial;
      if (!financial || financial.classification !== "fictional-currency-process-local-ledger") {
        throw new Error("Economy financial proof is missing or has an unsupported classification");
      }
      const plannedRoute = report.plannedRoute ?? [];
      const plannedSegments = new Set(plannedRoute);
      const cargoTransfers = [
        ...(report.cargoTransfers ?? []).map((receipt) => ({ ...receipt, scope: "MINE-TO-WAREHOUSE" })),
        ...(report.mineRoads?.cargoTransfers ?? []).map((receipt) => ({ ...receipt, scope: "MINE-ROAD SERVICE" }))
      ];
      const recipeProcessing = report.recipeProcessing;
      if (!recipeProcessing || recipeProcessing.schema !== "constructorbots.recipe-processing-projection.v1"
          || recipeProcessing.fixture !== "atomic-multi-resource-refinery-batch"
          || !recipeProcessing.inputs || !recipeProcessing.primaryOutputs || !recipeProcessing.byproducts
          || !recipeProcessing.resultingInventory
          || recipeProcessing.insufficientInputFailurePreservedInventory !== true
          || recipeProcessing.outputCapacityFailurePreservedInventory !== true) {
        throw new Error("Atomic recipe-processing projection is missing or failed its inventory-preservation checks");
      }
      const facilityProductionPorts = report.facilityProductionPorts;
      if (!facilityProductionPorts || facilityProductionPorts.schema !== "constructorbots.facility-production-ports.v1"
          || facilityProductionPorts.fixture !== "two-supplier-refinery-with-primary-output-and-byproduct"
          || facilityProductionPorts.ready?.canStartBatch !== true
          || facilityProductionPorts.blockedByInputs?.canStartBatch !== false
          || facilityProductionPorts.blockedByOutputBuffer?.canStartBatch !== false
          || facilityProductionPorts.processedBatch?.receiptCount !== 1
          || facilityProductionPorts.processedBatch?.replayedOperation !== true
          || facilityProductionPorts.blockedInputBatchPreservedInventory !== true
          || facilityProductionPorts.blockedOutputBatchPreservedInventory !== true
          || facilityProductionPorts.cargoReceiptsCreated !== 0) {
        throw new Error("Typed facility-port projection is missing or failed its readiness/boundary checks");
      }
      const designPlan = report.designPlan ?? { elements: [], connections: [], footprintConflicts: [] };
      const construction = report.construction ?? { factories: [], units: [], projects: [] };
      const designElements = designPlan.elements ?? [];
      const designById = new Map(designElements.map((element) => [element.id, element]));
      const conflictedDesignIds = new Set((designPlan.footprintConflicts ?? []).flatMap((conflict) => [conflict.firstElementId, conflict.secondElementId]));
      const metrics = [
        { label: "WAREHOUSE / REFINED ALLOY", value: String(alloy) },
        { label: "RECORDED EVENTS", value: String(report.eventCount) },
        { label: "VEHICLES IN FIXTURE", value: String(report.vehicles.length) },
        { label: "TREASURY BALANCE · " + financial.currency.symbol, value: financial.treasury.balance.toFixed(2) },
        { label: "IDEMPOTENT REPLAYS", value: String(financial.operationReceipts.filter((receipt) => receipt.replay).length) },
        { label: "PHYSICAL HANDOFFS", value: String(cargoTransfers.length) }
      ];

      root.replaceChildren();
      const heading = document.createElement("div");
      heading.className = "scenario-snapshot-heading";
      const eyebrow = document.createElement("span");
      eyebrow.className = "eyebrow";
      eyebrow.textContent = "SOURCE-DERIVED SCENARIO SNAPSHOT";
      const status = document.createElement("span");
      status.className = "scenario-status";
      status.textContent = "COMPLETED · " + report.scenarioId.toUpperCase();
      heading.append(eyebrow, status);
      root.append(heading);
      appendMineRoadScene(root, report.mineRoads);
      appendResourceDeliveryOrderScene(root, report.resourceDeliveryOrder);
      appendResourceDeliveryJunctionScene(root, report.resourceDeliveryOrderJunction);
      appendJunctionInterruptionRecoveryScene(root, report.resourceDeliveryOrderJunction.interruptionRecovery);
      appendConstructionDeliveryScene(root, report.constructionDeliveryOrder);
      appendConstructionTimeline(root, report.constructionDeliveryOrder);
      appendFabricationYardExpansionScene(root, report.fabricationYardExpansion);

      const grid = document.createElement("div");
      grid.className = "scenario-metrics";
      metrics.forEach((metric) => {
        const cell = document.createElement("div");
        cell.className = "scenario-metric";
        const value = document.createElement("strong");
        value.textContent = metric.value;
        const label = document.createElement("span");
        label.textContent = metric.label;
        cell.append(value, label);
        grid.append(cell);
      });
      root.append(grid);

      const detailGrid = document.createElement("div");
      detailGrid.className = "scenario-detail-grid";
      const facilityPanel = document.createElement("section");
      facilityPanel.className = "scenario-detail-panel";
      const facilityHeading = document.createElement("h4");
      facilityHeading.textContent = "FACILITY INVENTORY";
      facilityPanel.append(facilityHeading);
      report.facilities.forEach((facility) => {
        const row = document.createElement("div");
        row.className = "scenario-entity-row";
        const name = document.createElement("strong");
        name.textContent = facility.id;
        const meta = document.createElement("span");
        meta.textContent = facility.kind + " · " + facility.nodeId;
        const stock = document.createElement("small");
        const stockItems = Object.entries(facility.inventory);
        stock.textContent = stockItems.length
          ? stockItems.map(([resource, quantity]) => resource + " × " + quantity).join(" · ")
          : "EMPTY";
        row.append(name, meta, stock);
        facilityPanel.append(row);
      });
      const vehiclePanel = document.createElement("section");
      vehiclePanel.className = "scenario-detail-panel";
      const vehicleHeading = document.createElement("h4");
      vehicleHeading.textContent = "VEHICLE LOADOUT & STATE";
      vehiclePanel.append(vehicleHeading);
      report.vehicles.forEach((vehicle) => {
        const row = document.createElement("div");
        row.className = "scenario-entity-row";
        const name = document.createElement("strong");
        name.textContent = vehicle.id;
        const meta = document.createElement("span");
        meta.textContent = vehicle.role + " · " + vehicle.nodeId + " · " + vehicle.tools;
        const cargoItems = Object.entries(vehicle.cargo);
        const cargo = cargoItems.length
          ? cargoItems.map(([resource, quantity]) => resource + " × " + quantity).join(" · ")
          : "EMPTY";
        const state = document.createElement("small");
        state.textContent = "ENERGY " + vehicle.energy + "/" + vehicle.batteryCapacity
          + " · CARGO " + vehicle.cargoCapacity + " · " + cargo;
        row.append(name, meta, state);
        vehiclePanel.append(row);
      });
      const financePanel = document.createElement("section");
      financePanel.className = "scenario-detail-panel scenario-finance-panel";
      const financeHeading = document.createElement("h4");
      financeHeading.textContent = "ECONOMY / TREASURY & PROJECT FINANCE";
      financePanel.append(financeHeading);
      const financeRows = [
        ["INITIAL CAPITAL", financial.currency.symbol + " " + financial.initialCapital.toFixed(2)],
        ["TREASURY REMAINING", financial.currency.symbol + " " + financial.treasury.balance.toFixed(2)],
        ["APPROVED PROJECT BUDGET", financial.currency.symbol + " " + financial.project.approvedBudget.toFixed(2)],
        ["ALLOCATED TO PROJECT", financial.currency.symbol + " " + financial.project.allocated.toFixed(2)],
        ["PROJECT ESCROW BALANCE", financial.currency.symbol + " " + financial.project.balance.toFixed(2)],
        ["SUPPLIER TRANSFERS", financial.currency.symbol + " " + financial.project.supplierPaid.toFixed(2)],
        ["LEDGER ENTRIES", String(financial.ledgerEntryCount)]
      ];
      financeRows.forEach(([label, value]) => {
        const row = document.createElement("div");
        row.className = "scenario-finance-row";
        const name = document.createElement("span");
        name.textContent = label;
        const amount = document.createElement("strong");
        amount.textContent = value;
        row.append(name, amount);
        financePanel.append(row);
      });
      const financeNote = document.createElement("p");
      financeNote.className = "scenario-finance-note";
      financeNote.textContent = "FICTIONAL CURRENCY · PROCESS-LOCAL LEDGER · EXACT RETRIES REPLAY WITHOUT NEW ENTRIES · PAYMENT DOES NOT DELIVER MATERIAL";
      financePanel.append(financeNote);
      const receiptList = document.createElement("div");
      receiptList.className = "scenario-receipts";
      financial.operationReceipts.forEach((receipt) => {
        const row = document.createElement("div");
        row.className = "scenario-receipt";
        const operation = document.createElement("code");
        operation.textContent = receipt.kind + " · " + receipt.operationId;
        const amount = document.createElement("span");
        amount.textContent = financial.currency.symbol + " " + receipt.amount.toFixed(2) + (receipt.replay ? " · REPLAY" : "");
        row.append(operation, amount);
        receiptList.append(row);
      });
      financePanel.append(receiptList);
      const cargoPanel = document.createElement("section");
      cargoPanel.className = "scenario-detail-panel scenario-cargo-panel";
      const cargoHeading = document.createElement("h4");
      cargoHeading.textContent = "PHYSICAL CARGO HANDOFFS · " + cargoTransfers.length;
      cargoPanel.append(cargoHeading);
      cargoTransfers.forEach((receipt) => {
        const row = document.createElement("div");
        row.className = "scenario-receipt";
        const operation = document.createElement("code");
        operation.textContent = receipt.scope + " · " + receipt.id + " · " + receipt.carrierId;
        const endpoints = document.createElement("span");
        endpoints.textContent = receipt.source.kind + ":" + receipt.source.id
          + " → " + receipt.destination.kind + ":" + receipt.destination.id;
        const manifest = document.createElement("small");
        manifest.textContent = Object.entries(receipt.manifest)
          .map(([resource, quantity]) => resource + " × " + quantity).join(" · ")
          + " · TOTAL " + receipt.totalQuantity;
        row.append(operation, endpoints, manifest);
        cargoPanel.append(row);
      });
      const cargoNote = document.createElement("p");
      cargoNote.className = "scenario-finance-note";
      cargoNote.textContent = "PHYSICAL INVENTORY HANDOFFS · MODE-NEUTRAL MANIFEST · NOT FINANCIAL SETTLEMENT";
      cargoPanel.append(cargoNote);
      const recipePanel = document.createElement("section");
      recipePanel.className = "scenario-detail-panel scenario-recipe-panel";
      const recipeHeading = document.createElement("h4");
      recipeHeading.textContent = "INDUSTRIAL PROCESSING / MULTI-RESOURCE RECIPE";
      recipePanel.append(recipeHeading);
      const recipeRows = [
        ["BATCH INPUTS", recipeProcessing.inputs],
        ["PRIMARY OUTPUTS", recipeProcessing.primaryOutputs],
        ["BYPRODUCTS", recipeProcessing.byproducts],
        ["RESULTING REFINERY STOCK", recipeProcessing.resultingInventory]
      ];
      recipeRows.forEach(([label, manifest]) => {
        const row = document.createElement("div");
        row.className = "scenario-finance-row";
        const name = document.createElement("span");
        name.textContent = label;
        const value = document.createElement("strong");
        value.textContent = Object.entries(manifest).map(([resource, quantity]) => resource + " × " + quantity).join(" · ") || "NONE";
        row.append(name, value);
        recipePanel.append(row);
      });
      const recipeNote = document.createElement("p");
      recipeNote.className = "scenario-finance-note";
      recipeNote.textContent = "BATCH " + recipeProcessing.batches
        + " · ALL INPUTS PREFLIGHTED · PRIMARY OUTPUTS + BYPRODUCTS COMMITTED ATOMICALLY"
        + " · INSUFFICIENT INPUT AND OUTPUT-CAPACITY FAILURES PRESERVE INVENTORY";
      recipePanel.append(recipeNote);
      const portPanel = document.createElement("section");
      portPanel.className = "scenario-detail-panel scenario-port-panel";
      const portHeading = document.createElement("h4");
      portHeading.textContent = "INDUSTRIAL NETWORK / TYPED FACILITY PORTS";
      portPanel.append(portHeading);
      const portStatus = document.createElement("div");
      portStatus.className = "scenario-finance-row";
      const portStatusName = document.createElement("span");
      portStatusName.textContent = "REFINERY BATCH READINESS";
      const portStatusValue = document.createElement("strong");
      portStatusValue.textContent = facilityProductionPorts.ready.canStartBatch ? "READY · 1 BATCH" : "IDLE";
      portStatus.append(portStatusName, portStatusValue);
      portPanel.append(portStatus);
      facilityProductionPorts.connections.forEach((connection) => {
        const row = document.createElement("div");
        row.className = "scenario-finance-row";
        const endpoints = document.createElement("span");
        endpoints.textContent = connection.from + " → " + connection.to;
        const route = document.createElement("strong");
        route.textContent = connection.resource + " · LIMIT " + connection.transferLimitPerOperation
          + " · " + (connection.routeSegmentIds.join(" / ") || "CO-LOCATED");
        row.append(endpoints, route);
        portPanel.append(row);
      });
      const blockerRow = document.createElement("div");
      blockerRow.className = "scenario-finance-row";
      const blockerLabel = document.createElement("span");
      blockerLabel.textContent = "IDLE WHEN INPUTS / OUTPUTS BLOCK";
      const blockerValue = document.createElement("strong");
      blockerValue.textContent = facilityProductionPorts.blockedByInputs.blockers.join(" · ")
        + " / " + facilityProductionPorts.blockedByOutputBuffer.blockers.join(" · ");
      blockerRow.append(blockerLabel, blockerValue);
      portPanel.append(blockerRow);
      const batch = facilityProductionPorts.processedBatch;
      const batchHeading = document.createElement("h5");
      batchHeading.textContent = "EXPLICIT REFINERY BATCH / COMMITTED INVENTORY RECEIPT";
      portPanel.append(batchHeading);
      [
        ["CONSUMED INPUTS", batch.consumedInputs],
        ["PRIMARY OUTPUTS", batch.primaryOutputs],
        ["BYPRODUCTS", batch.byproducts],
        ["RESULTING INVENTORY", batch.resultingInventory]
      ].forEach(([label, manifest]) => {
        const row = document.createElement("div");
        row.className = "scenario-finance-row";
        const name = document.createElement("span");
        name.textContent = label;
        const value = document.createElement("strong");
        value.textContent = Object.entries(manifest).map(([resource, quantity]) => resource + " × " + quantity).join(" · ") || "NONE";
        row.append(name, value);
        portPanel.append(row);
      });
      const batchStatus = document.createElement("p");
      batchStatus.className = "scenario-finance-note";
      batchStatus.textContent = "BATCH COMMITTED · " + batch.operationId
        + " · " + batch.batches + " BATCH · REPLAY RETURNS ORIGINAL RECEIPT";
      portPanel.append(batchStatus);
      const portNote = document.createElement("p");
      portNote.className = "scenario-finance-note";
      portNote.textContent = "BLOCKED INPUT / OUTPUT BATCHES PRESERVE INVENTORY · 0 CARGO RECEIPTS CREATED · NO PRODUCTION CLOCK OR QUEUE · VEHICLE DELIVERY REMAINS AUTHORITATIVE";
      portPanel.append(portNote);
      detailGrid.append(facilityPanel, vehiclePanel, financePanel, cargoPanel, recipePanel, portPanel);
      root.append(detailGrid);

      const traffic = report.atGradeTraffic;
      if (!traffic || traffic.schema !== "constructorbots.at-grade-traffic-projection.v1"
          || traffic.fixture !== "deterministic-two-approach-alternation") {
        throw new Error("At-grade traffic projection is missing or has an unsupported shape");
      }
      const trafficPanel = document.createElement("section");
      trafficPanel.className = "scenario-detail-panel scenario-intersection-panel";
      const trafficHeading = document.createElement("h4");
      trafficHeading.textContent = "AT-GRADE RIGHT-OF-WAY · " + traffic.intersectionId.toUpperCase();
      trafficPanel.append(trafficHeading);
      const trafficIntro = document.createElement("p");
      trafficIntro.className = "scenario-intersection-intro";
      trafficIntro.textContent = "REGISTERED JUNCTION / " + traffic.nodeId
        + " · SINGLE EXCLUSIVE CONFLICT ZONE · " + traffic.traversalTicks + " CLEARANCE TICKS";
      trafficPanel.append(trafficIntro);
      const trafficMetrics = document.createElement("div");
      trafficMetrics.className = "scenario-intersection-metrics";
      [
        ["OCCUPANT", traffic.occupant ?? "CLEAR"],
        ["A / WAITING", String(traffic.queuedA)],
        ["B / WAITING", String(traffic.queuedB)]
      ].forEach(([label, value]) => {
        const metric = document.createElement("div");
        const valueNode = document.createElement("strong");
        valueNode.textContent = value;
        const labelNode = document.createElement("small");
        labelNode.textContent = label;
        metric.append(valueNode, labelNode);
        trafficMetrics.append(metric);
      });
      trafficPanel.append(trafficMetrics);
      const reservationList = document.createElement("div");
      reservationList.className = "scenario-intersection-reservations";
      traffic.reservations.forEach((reservation) => {
        const row = document.createElement("div");
        row.className = "scenario-intersection-reservation";
        const identity = document.createElement("code");
        identity.textContent = reservation.direction + " · " + reservation.vehicleId;
        const state = document.createElement("strong");
        state.textContent = reservation.status + (reservation.remainingTicks > 0 ? " · " + reservation.remainingTicks + " TICKS" : "");
        const route = document.createElement("small");
        route.textContent = reservation.incomingSegmentId + " → " + reservation.outgoingSegmentId;
        row.append(identity, state, route);
        reservationList.append(row);
      });
      trafficPanel.append(reservationList);
      const trafficTrace = document.createElement("p");
      trafficTrace.className = "scenario-intersection-trace";
      trafficTrace.textContent = "EVENT TRACE / " + traffic.events.map(event => event.replace("intersection.", "")).join("  ·  ");
      trafficPanel.append(trafficTrace);
      const trafficNote = document.createElement("p");
      trafficNote.className = "scenario-finance-note";
      trafficNote.textContent = "SOURCE-DERIVED DETERMINISTIC FIXTURE · A THEN B AFTER CLEARANCE · EMPTY QUEUES SKIPPED · NOT A LIVE TRAFFIC MONITOR";
      trafficPanel.append(trafficNote);
      root.append(trafficPanel);

      const worldProjection = report.worldMaps;
      if (!worldProjection || worldProjection.schema !== "constructorbots.world-map-projection.v1"
          || worldProjection.fixture !== "deterministic-map-session-test") {
        throw new Error("World-map session projection is missing or has an unsupported shape");
      }
      const worldsPanel = document.createElement("section");
      worldsPanel.className = "scenario-detail-panel scenario-worlds-panel";
      const worldsHeading = document.createElement("h4");
      worldsHeading.textContent = "WORLD REGISTRY · " + worldProjection.maps.length + " INDEPENDENT MAP SESSIONS";
      worldsPanel.append(worldsHeading);
      const worldsIntro = document.createElement("p");
      worldsIntro.className = "scenario-worlds-intro";
      worldsIntro.textContent = "ACTIVE SESSION / " + worldProjection.activeMapId + " · INACTIVE WORLDS RETAIN THEIR OWN FIXTURE STATE";
      worldsPanel.append(worldsIntro);
      worldProjection.maps.forEach((world) => {
        const row = document.createElement("div");
        row.className = "scenario-world-row" + (world.isActive ? " is-active" : "");
        const identity = document.createElement("div");
        identity.className = "scenario-world-identity";
        const name = document.createElement("strong");
        name.textContent = world.displayName;
        const id = document.createElement("code");
        id.textContent = world.id;
        identity.append(name, id);
        const access = document.createElement("span");
        access.className = "scenario-world-access";
        access.textContent = world.accessMode.toUpperCase() + " · " + world.availability.toUpperCase()
          + (world.isActive ? " · ACTIVE" : " · INACTIVE")
          + " · " + (world.accessEvidence || "NO ACCESS EVIDENCE").toUpperCase();
        const inventory = document.createElement("small");
        const items = Object.entries(world.retainedInventory ?? {});
        inventory.textContent = items.length
          ? items.map(([resource, quantity]) => resource + " × " + quantity).join(" · ")
          : "NO INVENTORY IN THIS FIXTURE";
        row.append(identity, access, inventory);
        worldsPanel.append(row);
      });
      const worldsNote = document.createElement("p");
      worldsNote.className = "scenario-finance-note";
      worldsNote.textContent = "DETERMINISTIC TEST FIXTURE · IN-MEMORY SESSION RETENTION · NOT A DISK SAVE · NOT A LIVE STORE OR PAYMENT";
      worldsPanel.append(worldsNote);
      root.append(worldsPanel);

      const corridor = report.corridor;
      if (!corridor || corridor.schema !== "constructorbots.corridor-design-projection.v1"
          || corridor.fixture !== "deterministic-corridor-design-test"
          || corridor.evaluation !== "NotEvaluated"
          || corridor.constructionState !== "DesignIntentOnly"
          || corridor.segmentSemantics !== "Adjacent waypoint spans in design coordinates only; no physical length, grade, or terrain evaluation."
          || !corridor.world || !Array.isArray(corridor.waypoints) || corridor.waypoints.length < 2
          || !Array.isArray(corridor.segments) || corridor.segments.length !== corridor.waypoints.length - 1) {
        throw new Error("Corridor design projection is missing, unsupported, or incorrectly classified");
      }
      const corridorPanel = document.createElement("section");
      corridorPanel.className = "scenario-detail-panel scenario-corridor-panel";
      const corridorHeading = document.createElement("h4");
      corridorHeading.textContent = "WORLD FOUNDRY · CORRIDOR DESIGN INTENT / FIXTURE";
      corridorPanel.append(corridorHeading);
      const corridorStatus = document.createElement("p");
      corridorStatus.className = "scenario-corridor-status";
      corridorStatus.textContent = "DESIGN INTENT ONLY · TERRAIN / GRADE / CROSSINGS NOT EVALUATED · NOT BUILDABLE";
      corridorPanel.append(corridorStatus);
      const corridorIdentity = document.createElement("p");
      corridorIdentity.className = "scenario-corridor-identity";
      corridorIdentity.textContent = corridor.id + " · " + corridor.mode.toUpperCase()
        + " · DESIGN REVISION " + corridor.revision
        + " · " + corridor.startPortId + " → " + corridor.endPortId;
      corridorPanel.append(corridorIdentity);
      const corridorWorld = document.createElement("div");
      corridorWorld.className = "scenario-corridor-world";
      [
        ["WORLD / REGION", corridor.world.worldId + " / " + corridor.world.regionId],
        ["PINNED SNAPSHOT", corridor.world.snapshotId + " · REV " + corridor.world.revision],
        ["COORDINATE FRAME", corridor.world.coordinateFrameId],
        ["LENGTH UNIT", corridor.world.lengthUnitId],
        ["ELEVATION DATUM", corridor.world.elevationDatumId],
        ["POSITIVE VERTICAL AXIS", String(corridor.world.positiveVerticalAxis)]
      ].forEach(([label, value]) => {
        const row = document.createElement("div");
        const name = document.createElement("span");
        name.textContent = label;
        const detail = document.createElement("code");
        detail.textContent = value;
        row.append(name, detail);
        corridorWorld.append(row);
      });
      corridorPanel.append(corridorWorld);
      const corridorWaypoints = document.createElement("ol");
      corridorWaypoints.className = "scenario-corridor-waypoints";
      corridor.waypoints.forEach((point, index) => {
        const item = document.createElement("li");
        item.textContent = String(index + 1).padStart(2, "0") + " · X " + point.x
          + " / Y " + point.y + " / Z " + point.z;
        corridorWaypoints.append(item);
      });
      corridorPanel.append(corridorWaypoints);
      const segmentHeading = document.createElement("h5");
      segmentHeading.textContent = "ORDERED DESIGN SEGMENTS · " + corridor.segments.length;
      corridorPanel.append(segmentHeading);
      const segmentList = document.createElement("ol");
      segmentList.className = "scenario-corridor-waypoints";
      corridor.segments.forEach((segment, index) => {
        if (segment.corridorId !== corridor.id || segment.corridorRevision !== corridor.revision
            || segment.ordinal !== index + 1
            || segment.startWaypointIndex !== index
            || segment.endWaypointIndex !== index + 1) {
          throw new Error("Corridor segment identity or adjacency does not match its source revision");
        }
        const item = document.createElement("li");
        item.textContent = segment.id + " · P" + (segment.startWaypointIndex + 1)
          + " → P" + (segment.endWaypointIndex + 1);
        segmentList.append(item);
      });
      corridorPanel.append(segmentList);
      const segmentNote = document.createElement("p");
      segmentNote.className = "scenario-finance-note";
      segmentNote.textContent = corridor.segmentSemantics.toUpperCase();
      corridorPanel.append(segmentNote);
      const corridorNote = document.createElement("p");
      corridorNote.className = "scenario-finance-note";
      corridorNote.textContent = "DETERMINISTIC DESIGN FIXTURE · INTEGER GAMEPLAY COORDINATES · NO IMPLIED METRE CONVERSION · PHYSICS MEASUREMENTS PENDING";
      corridorPanel.append(corridorNote);
      root.append(corridorPanel);

      const liftBridge = report.liftBridgeOperations;
      if (!liftBridge || liftBridge.schema !== "constructorbots.lift-bridge-operations.v1"
          || liftBridge.fixture !== "synthetic-gameplay-span-drain"
          || liftBridge.state !== "DrainingTraffic"
          || !liftBridge.occupant || !Array.isArray(liftBridge.queued)
          || liftBridge.queued.length !== 2 || !liftBridge.evidenceBoundary) {
        throw new Error("Lift-bridge operations projection is missing, unsupported, or incorrectly classified");
      }
      const bridgePanel = document.createElement("section");
      bridgePanel.className = "scenario-detail-panel scenario-lift-bridge-panel";
      const bridgeHeading = document.createElement("h4");
      bridgeHeading.textContent = "RIVER CROSSING · LIFT-BRIDGE OPERATIONS / FIXTURE";
      bridgePanel.append(bridgeHeading);
      const bridgeStatus = document.createElement("p");
      bridgeStatus.className = "scenario-lift-bridge-status";
      bridgeStatus.textContent = "DRAINING TRAFFIC · NEW SPAN ENTRY CLOSED · VESSEL PASSAGE PENDING";
      bridgePanel.append(bridgeStatus);
      const bridgeSummary = document.createElement("p");
      bridgeSummary.className = "scenario-lift-bridge-summary";
      bridgeSummary.textContent = liftBridge.bridgeId + " · " + liftBridge.segmentId
        + " · OCCUPANT " + liftBridge.occupant.vehicleId
        + " · " + liftBridge.occupant.remainingTicks + " TICK(S) TO CLEAR";
      bridgePanel.append(bridgeSummary);
      const bridgeQueue = document.createElement("div");
      bridgeQueue.className = "scenario-lift-bridge-queue";
      const queueTitle = document.createElement("strong");
      queueTitle.textContent = "SAFE HOLDING QUEUE / FIFO";
      bridgeQueue.append(queueTitle);
      liftBridge.queued.forEach((item, index) => {
        const row = document.createElement("p");
        row.textContent = String(index + 1).padStart(2, "0") + " · " + item.vehicleId
          + " · HOLD " + item.originNodeId + " → " + item.destinationNodeId;
        bridgeQueue.append(row);
      });
      bridgePanel.append(bridgeQueue);
      const bridgeBoundary = document.createElement("p");
      bridgeBoundary.className = "scenario-lift-bridge-boundary";
      bridgeBoundary.textContent = "SYNTHETIC GAMEPLAY FIXTURE · NO PHYSICS WATERWAY / NAVIGABILITY / STRUCTURAL CLEARANCE CLAIM · RAISED-REBUILD OPTION NOT YET IMPLEMENTED";
      bridgePanel.append(bridgeBoundary);
      const bridgeEvents = document.createElement("details");
      const bridgeEventsSummary = document.createElement("summary");
      bridgeEventsSummary.textContent = "INSPECT DETERMINISTIC EVENT TRACE";
      bridgeEvents.append(bridgeEventsSummary);
      const bridgeEventList = document.createElement("ol");
      liftBridge.events.forEach(event => {
        const item = document.createElement("li");
        item.textContent = event;
        bridgeEventList.append(item);
      });
      bridgeEvents.append(bridgeEventList);
      bridgePanel.append(bridgeEvents);
      root.append(bridgePanel);

      const crossingStrategy = report.crossingStrategy;
      if (!crossingStrategy || crossingStrategy.schema !== "constructorbots.crossing-strategy-assessment.v1"
          || crossingStrategy.fixtureId !== "yard-river-crossing-costs.v1"
          || crossingStrategy.currencyUnitId !== "scenario-credit"
          || crossingStrategy.options?.length !== 2
          || crossingStrategy.options[0]?.strategy !== "LiftBridge"
          || crossingStrategy.options[1]?.strategy !== "PermanentRaisedRebuild") {
        throw new Error("Crossing strategy assessment is missing or incorrectly classified");
      }
      const strategyPanel = document.createElement("section");
      strategyPanel.className = "scenario-detail-panel scenario-crossing-strategy-panel";
      const strategyHeading = document.createElement("h4");
      strategyHeading.textContent = "CROSSING DESIGN · CAPITAL VS CONTINUITY";
      strategyPanel.append(strategyHeading);
      const strategyIntro = document.createElement("p");
      strategyIntro.className = "scenario-finance-note";
      strategyIntro.textContent = crossingStrategy.fixtureId.toUpperCase()
        + " · NAMED SCENARIO COSTS · " + crossingStrategy.currencyUnitId.toUpperCase();
      strategyPanel.append(strategyIntro);
      crossingStrategy.options.forEach(option => {
        const row = document.createElement("div");
        row.className = "scenario-crossing-option";
        const title = document.createElement("strong");
        title.textContent = option.strategy === "LiftBridge"
          ? "01 · LIFT BRIDGE / LOWER CAPITAL"
          : "02 · PERMANENT RAISED REBUILD / HIGHER CAPITAL";
        row.append(title);
        const cost = document.createElement("p");
        cost.textContent = option.capitalCost + " " + crossingStrategy.currencyUnitId
          + " · " + (option.available ? "AVAILABLE IN FIXTURE" : "UNAVAILABLE");
        row.append(cost);
        const reason = document.createElement("p");
        reason.textContent = option.availabilityReason;
        row.append(reason);
        strategyPanel.append(row);
      });
      const strategyBoundary = document.createElement("p");
      strategyBoundary.className = "scenario-lift-bridge-boundary";
      strategyBoundary.textContent = crossingStrategy.evidenceBoundary
        + " DECISION ONLY · NO CONSTRUCTION / INVENTORY / WORK / TREASURY MUTATION.";
      strategyPanel.append(strategyBoundary);
      root.append(strategyPanel);


      const visualFixture = report.corridorVisualFixture;
      if (!visualFixture || visualFixture.schema !== "constructorbots.corridor-visual-fixture.v1"
          || visualFixture.fixture !== "execution-yard-four-state-road-review"
          || visualFixture.evidenceKind !== "owner-authored-deterministic-visual-contract-fixture"
          || visualFixture.topologyRevision !== 1
          || visualFixture.nodes?.length !== 5 || visualFixture.segments?.length !== 4
          || visualFixture.comparison?.treatments?.length !== 2
          || visualFixture.junction?.kind !== "AtGrade"
          || visualFixture.vehicleOccupancy?.included !== true
          || visualFixture.vehicleOccupancy?.occupant?.status !== "Occupied"
          || visualFixture.vehicleOccupancy?.waiting?.length !== 1) {
        throw new Error("Corridor visual contract fixture is missing or incorrectly classified");
      }
      const visualPanel = document.createElement("section");
      visualPanel.className = "scenario-detail-panel scenario-corridor-visual-panel";
      const visualHeading = document.createElement("h4");
      visualHeading.textContent = "ROAD DESIGN REVIEW · SHARED SOURCE FIXTURE";
      visualPanel.append(visualHeading);
      const visualNote = document.createElement("p");
      visualNote.className = "scenario-finance-note";
      visualNote.textContent = "ONE TOPOLOGY · FOUR OWNER-DEFINED STATE SAMPLES · NO PHYSICAL DIMENSIONS OR TERRAIN VERDICT";
      visualPanel.append(visualNote);
      const occupancyNote = document.createElement("p");
      occupancyNote.className = "scenario-corridor-status";
      occupancyNote.textContent = "JUNCTION OCCUPIED · " + visualFixture.vehicleOccupancy.occupant.vehicleId
        + " · " + visualFixture.vehicleOccupancy.occupant.remainingTicks + " TICKS REMAINING"
        + " · QUEUED: " + visualFixture.vehicleOccupancy.waiting.map(item => item.vehicleId).join(", ");
      visualPanel.append(occupancyNote);
      const stateList = document.createElement("ol");
      stateList.className = "scenario-corridor-visual-states";
      visualFixture.segments.forEach((segment) => {
        const item = document.createElement("li");
        const swatch = document.createElement("span");
        swatch.className = "scenario-corridor-state-swatch";
        swatch.dataset.state = segment.constructionState;
        swatch.dataset.token = segment.visualTreatmentToken;
        const detail = document.createElement("span");
        const identity = document.createElement("strong");
        identity.textContent = segment.id;
        const meta = document.createElement("small");
        meta.textContent = segment.roadClass + " · " + segment.constructionState
          + " · " + segment.startNodeId + " → " + segment.endNodeId;
        detail.append(identity, meta);
        item.append(swatch, detail);
        stateList.append(item);
      });
      visualPanel.append(stateList);
      const treatmentList = document.createElement("div");
      treatmentList.className = "scenario-corridor-treatments";
      visualFixture.comparison.treatments.forEach((treatment) => {
        const item = document.createElement("div");
        const name = document.createElement("strong");
        name.textContent = treatment.label;
        const status = document.createElement("small");
        status.textContent = "RENDER COMPARISON PENDING · SAME FIXTURE REVISION";
        item.append(name, status);
        treatmentList.append(item);
      });
      visualPanel.append(treatmentList);
      const visualBoundary = document.createElement("p");
      visualBoundary.className = "scenario-finance-note";
      visualBoundary.textContent = visualFixture.boundary
        + " Renderer owns observer-facing semantics; Visualize owns backend manifestation and deterministic captures.";
      visualPanel.append(visualBoundary);
      root.append(visualPanel);

      const layoutMove = report.layoutReconfiguration;
      if (!layoutMove || layoutMove.schema !== "constructorbots.layout-reconfiguration-projection.v1"
          || layoutMove.fixture !== "deterministic-time-only-layout-move"
          || layoutMove.evidenceKind !== "deterministic-simulation-fixture"
          || layoutMove.costModel !== "Work only; no materials, factory stock, or crew are consumed."
          || layoutMove.stages?.length !== 3
          || layoutMove.stages[0].state.state !== "Planned"
          || layoutMove.stages[1].state.state !== "InProgress"
          || layoutMove.stages[2].state.state !== "Complete") {
        throw new Error("Layout reconfiguration projection is missing or incorrectly classified");
      }
      const layoutPanel = document.createElement("section");
      layoutPanel.className = "scenario-detail-panel scenario-layout-reconfiguration-panel";
      const layoutHeading = document.createElement("h4");
      layoutHeading.textContent = "WORKSITE RECONFIGURATION · TIME-ONLY MOVE";
      layoutPanel.append(layoutHeading);
      const layoutStatus = document.createElement("p");
      layoutStatus.className = "scenario-corridor-status";
      layoutStatus.textContent = "DETERMINISTIC FIXTURE · DESIGN INTENT ONLY · NO MATERIALS OR CREW CONSUMED";
      layoutPanel.append(layoutStatus);
      const layoutIdentity = document.createElement("p");
      layoutIdentity.className = "scenario-corridor-identity";
      layoutIdentity.textContent = layoutMove.elementId + " · " + layoutMove.archetypeId
        + " · " + layoutMove.footprint.width + " × " + layoutMove.footprint.height
        + " · " + layoutMove.projectId;
      layoutPanel.append(layoutIdentity);
      const layoutStages = document.createElement("ol");
      layoutStages.className = "scenario-dispatch-stages";
      const layoutStageNames = {
        planned: "01 / ORIGINAL FOOTPRINT",
        "partial-work": "02 / DISMANTLE + REBUILD WORK",
        completed: "03 / NEW LAYOUT APPLIED"
      };
      layoutMove.stages.forEach((stage) => {
        const item = document.createElement("li");
        const title = document.createElement("strong");
        title.textContent = layoutStageNames[stage.id] || stage.id.toUpperCase();
        const detail = document.createElement("span");
        detail.textContent = "POSITION " + stage.state.x + "," + stage.state.y
          + " · WORK " + stage.state.workCompleted + "/" + stage.state.workRequired
          + " · " + stage.state.state;
        item.append(title, detail);
        layoutStages.append(item);
      });
      layoutPanel.append(layoutStages);
      const layoutBoundary = document.createElement("p");
      layoutBoundary.className = "scenario-finance-note";
      layoutBoundary.textContent = layoutMove.scope.toUpperCase()
        + " · SOURCE-SNAPSHOT CHECKS PREVENT STALE MOVES FROM OVERWRITING NEWER DESIGN.";
      layoutPanel.append(layoutBoundary);
      root.append(layoutPanel);

      const roadMove = report.mineRoadReconfiguration;
      if (!roadMove || roadMove.schema !== "constructorbots.mine-road-reconfiguration-projection.v1"
          || roadMove.fixture !== "deterministic-time-only-mine-road-endpoint-rebuild"
          || roadMove.evidenceKind !== "deterministic-simulation-fixture"
          || roadMove.costModel !== "Work only; no materials, factory stock, or crew are consumed."
          || roadMove.stages?.length !== 3
          || roadMove.stages[0].state.state !== "Planned"
          || roadMove.stages[1].state.state !== "InProgress"
          || roadMove.stages[2].state.state !== "Complete") {
        throw new Error("Mine-road reconfiguration projection is missing or incorrectly classified");
      }
      const roadMovePanel = document.createElement("section");
      roadMovePanel.className = "scenario-detail-panel scenario-road-reconfiguration-panel";
      const roadMoveHeading = document.createElement("h4");
      roadMoveHeading.textContent = "MINE-ROAD REBUILD · RECEIVER RECONFIGURATION";
      roadMovePanel.append(roadMoveHeading);
      const roadMoveStatus = document.createElement("p");
      roadMoveStatus.className = "scenario-corridor-status";
      roadMoveStatus.textContent = "TIME ONLY · LANE CLOSED DURING WORK · NO MATERIALS OR CREW CONSUMED";
      roadMovePanel.append(roadMoveStatus);
      const roadMoveIdentity = document.createElement("p");
      roadMoveIdentity.className = "scenario-corridor-identity";
      roadMoveIdentity.textContent = roadMove.laneId + " · " + roadMove.sourceTransferPointId
        + " → " + roadMove.targetTransferPointId + " · DESTINATION " + roadMove.targetDestinationId;
      roadMovePanel.append(roadMoveIdentity);
      const roadMoveStages = document.createElement("ol");
      roadMoveStages.className = "scenario-dispatch-stages";
      const roadMoveNames = {
        planned: "01 / EXISTING RECEIVER",
        "partial-work": "02 / REBUILD IN PROGRESS",
        completed: "03 / NEW RECEIVER CONNECTED"
      };
      roadMove.stages.forEach((stage) => {
        const item = document.createElement("li");
        const title = document.createElement("strong");
        title.textContent = roadMoveNames[stage.id] || stage.id.toUpperCase();
        const detail = document.createElement("span");
        detail.textContent = stage.state.transferPointId + " @ " + stage.state.transferNodeId
          + " · WORK " + stage.state.workCompleted + "/" + stage.state.workRequired
          + " · " + stage.state.state;
        item.append(title, detail);
        roadMoveStages.append(item);
      });
      roadMovePanel.append(roadMoveStages);
      const roadMoveBoundary = document.createElement("p");
      roadMoveBoundary.className = "scenario-finance-note";
      roadMoveBoundary.textContent = roadMove.boundary.toUpperCase()
        + " · ACTIVE TRIPS AND ASSIGNED HAULERS BLOCK RECONFIGURATION.";
      roadMovePanel.append(roadMoveBoundary);
      root.append(roadMovePanel);

      const operationalMove = report.operationalRelocation;
      if (!operationalMove || operationalMove.schema !== "constructorbots.operational-relocation-projection.v1"
          || operationalMove.fixture !== "deterministic-time-only-facility-and-factory-relocation"
          || operationalMove.evidenceKind !== "deterministic-simulation-fixture"
          || operationalMove.costModel !== "Work only; no materials, inventory, factory stock, or crew are consumed."
          || operationalMove.facility?.stages?.length !== 3
          || operationalMove.factory?.stages?.length !== 2
          || operationalMove.connectedRoadLane?.endpointReboundWithFacility !== true) {
        throw new Error("Operational asset relocation projection is missing or incorrectly classified");
      }
      const operationalPanel = document.createElement("section");
      operationalPanel.className = "scenario-detail-panel scenario-operational-relocation-panel";
      const operationalHeading = document.createElement("h4");
      operationalHeading.textContent = "INDUSTRIAL SITE RELOCATION · PALLET + FOUNDRY";
      operationalPanel.append(operationalHeading);
      const operationalStatus = document.createElement("p");
      operationalStatus.className = "scenario-corridor-status";
      operationalStatus.textContent = "WORK ONLY · INVENTORY STAYS WITH THE ASSET · VEHICLES ARE NOT TELEPORTED";
      operationalPanel.append(operationalStatus);
      const operationalIdentity = document.createElement("p");
      operationalIdentity.className = "scenario-corridor-identity";
      operationalIdentity.textContent = "FACILITY " + operationalMove.facility.id.toUpperCase()
        + " · FACTORY " + operationalMove.factory.id.toUpperCase()
        + " · CONNECTED LANE " + operationalMove.connectedRoadLane.id;
      operationalPanel.append(operationalIdentity);
      const operationalStages = document.createElement("div");
      operationalStages.className = "scenario-operational-relocation-stages";
      [
        { title: "PALLET / FACILITY", stages: operationalMove.facility.stages },
        { title: "WAREHOUSE / FACILITY", stages: operationalMove.warehouse.stages },
        { title: "CONSTRUCTION FOUNDRY", stages: operationalMove.factory.stages }
      ].forEach((group) => {
        const groupBlock = document.createElement("div");
        const groupTitle = document.createElement("strong");
        groupTitle.textContent = group.title;
        groupBlock.append(groupTitle);
        const list = document.createElement("ol");
        list.className = "scenario-dispatch-stages";
        group.stages.forEach((stage) => {
          const item = document.createElement("li");
          const title = document.createElement("strong");
          title.textContent = stage.id.toUpperCase().replaceAll("-", " ");
          const detail = document.createElement("span");
          detail.textContent = "NODE " + stage.state.nodeId
            + ("destinationNodeId" in stage.state ? " · ROAD NODE " + stage.state.destinationNodeId : "")
            + " · WORK " + stage.state.workCompleted + "/" + stage.state.workRequired
            + " · " + stage.state.state;
          item.append(title, detail);
          list.append(item);
        });
        groupBlock.append(list);
        operationalStages.append(groupBlock);
      });
      operationalPanel.append(operationalStages);
      const operationalBoundary = document.createElement("p");
      operationalBoundary.className = "scenario-finance-note";
      operationalBoundary.textContent = operationalMove.costModel.toUpperCase()
        + " · " + operationalMove.boundary.toUpperCase();
      operationalPanel.append(operationalBoundary);
      root.append(operationalPanel);

      const nodeById = new Map(report.nodes.map((node) => [node.id, node]));
      const minX = Math.min(...report.nodes.map((node) => node.x), ...designElements.map((element) => element.x));
      const maxX = Math.max(...report.nodes.map((node) => node.x), ...designElements.map((element) => element.x + element.width));
      const minY = Math.min(...report.nodes.map((node) => node.y), ...designElements.map((element) => element.y));
      const maxY = Math.max(...report.nodes.map((node) => node.y), ...designElements.map((element) => element.y + element.height));
      const padding = 1;
      const map = document.createElementNS("http://www.w3.org/2000/svg", "svg");
      map.classList.add("scenario-topology-map");
      map.setAttribute("viewBox", `${minX - padding} ${minY - padding} ${Math.max(1, maxX - minX + padding * 2)} ${Math.max(1, maxY - minY + padding * 2)}`);
      map.setAttribute("role", "img");
      map.setAttribute("aria-label", "Source-derived operational track topology with a separate dashed outline for unrealized planned structures and their intended connections.");
      const mapTitle = document.createElementNS("http://www.w3.org/2000/svg", "title");
      mapTitle.textContent = "Source-derived spatial track topology";
      map.append(mapTitle);
      const corridorLine = document.createElementNS("http://www.w3.org/2000/svg", "polyline");
      corridorLine.setAttribute("points", corridor.waypoints.map(point => point.x + "," + point.y).join(" "));
      corridorLine.classList.add("scenario-corridor-alignment");
      const corridorLineTitle = document.createElementNS("http://www.w3.org/2000/svg", "title");
      corridorLineTitle.textContent = corridor.id + " · " + corridor.mode + " · DESIGN INTENT ONLY · TERRAIN NOT EVALUATED";
      corridorLine.append(corridorLineTitle);
      map.append(corridorLine);

      report.tracks.forEach((track) => {
        const from = nodeById.get(track.from);
        const to = nodeById.get(track.to);
        if (!from || !to) return;
        const line = document.createElementNS("http://www.w3.org/2000/svg", "line");
        line.setAttribute("x1", String(from.x));
        line.setAttribute("y1", String(from.y));
        line.setAttribute("x2", String(to.x));
        line.setAttribute("y2", String(to.y));
        line.setAttribute("data-layer", String(track.layer));
        line.classList.add("scenario-track-line");
        if (track.requiresBridge) line.classList.add("is-bridge", track.isOpen ? "is-open" : "is-closed");
        if (plannedSegments.has(track.id)) line.classList.add("is-planned");
        const lineTitle = document.createElementNS("http://www.w3.org/2000/svg", "title");
        lineTitle.textContent = track.id + " · layer " + track.layer + (track.requiresBridge ? " · bridge " + track.bridgeWorkCompleted + "/" + track.bridgeWorkRequired : "");
        line.append(lineTitle);
        map.append(line);
      });
      designPlan.connections.forEach((connection) => {
        const from = designById.get(connection.fromElementId);
        const to = designById.get(connection.toElementId);
        if (!from || !to) return;
        const line = document.createElementNS("http://www.w3.org/2000/svg", "line");
        line.setAttribute("x1", String(from.x + from.width / 2));
        line.setAttribute("y1", String(from.y + from.height / 2));
        line.setAttribute("x2", String(to.x + to.width / 2));
        line.setAttribute("y2", String(to.y + to.height / 2));
        line.classList.add("scenario-design-link");
        const lineTitle = document.createElementNS("http://www.w3.org/2000/svg", "title");
        lineTitle.textContent = connection.id + " · PLANNED " + connection.fromPortId + " → " + connection.toPortId;
        line.append(lineTitle);
        map.append(line);
      });
      designElements.forEach((element) => {
        const footprint = document.createElementNS("http://www.w3.org/2000/svg", "rect");
        footprint.setAttribute("x", String(element.x));
        footprint.setAttribute("y", String(element.y));
        footprint.setAttribute("width", String(element.width));
        footprint.setAttribute("height", String(element.height));
        footprint.setAttribute("rx", "0.12");
        footprint.classList.add("scenario-design-footprint");
        if (conflictedDesignIds.has(element.id)) footprint.classList.add("has-conflict");
        const footprintTitle = document.createElementNS("http://www.w3.org/2000/svg", "title");
        footprintTitle.textContent = element.id + " · " + element.archetypeId + " · PLANNED / NOT REALIZED";
        footprint.append(footprintTitle);
        map.append(footprint);
        const label = document.createElementNS("http://www.w3.org/2000/svg", "text");
        label.setAttribute("x", String(element.x + 0.12));
        label.setAttribute("y", String(element.y + 0.42));
        label.classList.add("scenario-design-label");
        label.textContent = element.id;
        map.append(label);
      });
      report.nodes.forEach((node) => {
        const point = document.createElementNS("http://www.w3.org/2000/svg", "circle");
        point.setAttribute("cx", String(node.x));
        point.setAttribute("cy", String(node.y));
        point.setAttribute("r", "0.16");
        point.classList.add("scenario-track-node");
        map.append(point);
        const label = document.createElementNS("http://www.w3.org/2000/svg", "text");
        label.setAttribute("x", String(node.x + 0.22));
        label.setAttribute("y", String(node.y - 0.18));
        label.classList.add("scenario-track-label");
        label.textContent = node.id;
        map.append(label);
      });
      root.append(map);

      const designSummary = document.createElement("p");
      designSummary.className = "scenario-design-summary";
      designSummary.textContent = "LEGISLATIVE DESIGN · REVISION " + String(designPlan.revision ?? "UNAVAILABLE") + " · "
        + designElements.length + " UNREALIZED STRUCTURES · "
        + (designPlan.connections ?? []).length + " PLANNED CONNECTIONS · "
        + (designPlan.footprintConflicts ?? []).length + " RETAINED FOOTPRINT CONFLICTS · NOT OPERATIONAL";
      root.append(designSummary);

      const designDetails = document.createElement("details");
      designDetails.className = "scenario-events";
      const designDetailsSummary = document.createElement("summary");
      designDetailsSummary.textContent = "INSPECT UNREALIZED DESIGN · " + designElements.length + " ELEMENTS";
      const designList = document.createElement("ul");
      designElements.forEach((element) => {
        const item = document.createElement("li");
        item.textContent = element.id + " · " + element.archetypeId + " · FOOTPRINT "
          + element.width + "×" + element.height + " · PORTS " + element.ports.join(", ");
        designList.append(item);
      });
      (designPlan.connections ?? []).forEach((connection) => {
        const item = document.createElement("li");
        item.textContent = connection.id + " · " + connection.fromElementId + "." + connection.fromPortId
          + " → " + connection.toElementId + "." + connection.toPortId + " · PLANNED ONLY";
        designList.append(item);
      });
      (designPlan.footprintConflicts ?? []).forEach((conflict) => {
        const item = document.createElement("li");
        item.textContent = "RETAINED CONFLICT · " + conflict.firstElementId + " overlaps " + conflict.secondElementId + " · DESIGN NOT DISCARDED";
        designList.append(item);
      });
      designDetails.append(designDetailsSummary, designList);
      root.append(designDetails);

      const constructionDetails = document.createElement("details");
      constructionDetails.className = "scenario-events";
      const constructionSummary = document.createElement("summary");
      const completedProjects = construction.projects.filter((project) => project.state === "WorkComplete").length;
      const approvedProjects = construction.projects.filter((project) => project.isApproved).length;
      const waitingProjects = construction.projects.filter((project) => project.state === "WaitingForEquipment").length;
      const projectByAssignedUnit = new Map();
      construction.projects.forEach((project) => (project.assignedUnitIds ?? []).forEach((unitId) => projectByAssignedUnit.set(unitId, project.id)));
      constructionSummary.textContent = "INSPECT CONSTRUCTION YARD · " + construction.units.length + " MANUFACTURED UNITS · " + approvedProjects + "/" + construction.projects.length + " APPROVED · " + completedProjects + " WORK COMPLETE · " + waitingProjects + " WAITING FOR EQUIPMENT";
      const constructionList = document.createElement("ul");
      construction.factories.forEach((factory) => {
        const item = document.createElement("li");
        item.textContent = "FACTORY · " + factory.id + " · " + factory.nodeId;
        constructionList.append(item);
      });
      construction.projects.forEach((project) => {
        const item = document.createElement("li");
        const manifest = Object.entries(project.requiredUnits).map(([kind, quantity]) => kind + " × " + quantity).join(" · ");
        const snapshot = project.designSnapshot;
        const approval = project.isApproved
          ? " · APPROVED SNAPSHOT REV " + project.approvedDesignPlanRevision
          : " · AWAITING EXPLICIT APPROVAL";
        const blueprint = snapshot
          ? " · CAPTURED " + snapshot.archetypeId + " · FOOTPRINT " + snapshot.x + "," + snapshot.y + " " + snapshot.width + "×" + snapshot.height + " · PLAN REV " + project.designPlanRevision
          : " · BLUEPRINT SNAPSHOT UNAVAILABLE";
        const assigned = project.assignedUnitIds ?? [];
        item.textContent = "PROJECT " + project.id + " · " + project.state + approval + " · WORK " + project.workCompleted + "/" + project.workRequired + " · SITE " + project.siteFacilityId + blueprint + " · CREW " + manifest + " · RESERVED " + assigned.length + " MACHINES" + (assigned.length ? " · " + assigned.join(", ") : " · NO CREW RESERVED");
        constructionList.append(item);
      });
      construction.units.forEach((unit) => {
        const item = document.createElement("li");
        const reservation = projectByAssignedUnit.get(unit.vehicleId);
        item.textContent = "DELIVERED MACHINE · " + unit.vehicleId + " · " + unit.kind + " · NODE " + unit.nodeId
          + (reservation ? " · EXCLUSIVELY RESERVED BY " + reservation : " · NOT RESERVED");
        constructionList.append(item);
      });
      const contention = construction.fleetContention;
      if (contention) {
        const contentionItem = document.createElement("li");
        contentionItem.textContent = "FLEET CONTENTION SNAPSHOT · " + contention.reservedProjectId
          + " RESERVED " + contention.reservedUnitIds.length + " MACHINES [" + contention.reservedUnitIds.join(", ") + "] · "
          + contention.waitingProjectId + " " + contention.waitingProjectState
          + " · RESERVED " + contention.waitingAssignedUnitIds.length + " MACHINES";
        constructionList.append(contentionItem);
      }
      constructionDetails.append(constructionSummary, constructionList);
      root.append(constructionDetails);

      const mineRoadDetails = document.createElement("details");
      mineRoadDetails.className = "scenario-events";
      const mineRoadSummary = document.createElement("summary");
      const mine = report.mineRoads.mines[0];
      const lane = report.mineRoads.lanes[0];
      mineRoadSummary.textContent = "INSPECT MINE ROAD · " + lane.surface.toUpperCase()
        + " · " + mine.remainingStock + " RESOURCE REMAINING";
      const mineRoadList = document.createElement("ul");
      const mineLine = document.createElement("li");
      mineLine.textContent = "MINE · " + mine.id + " · LEVEL " + mine.level + " · " + mine.resource
        + " · EXTRACTION " + mine.extractionPerCycle + "/CYCLE · STOCK " + mine.remainingStock;
      mineRoadList.append(mineLine);
      const laneLine = document.createElement("li");
      laneLine.textContent = "SERVICE LANE · " + lane.id + " · " + lane.surface
        + " · " + (lane.isOperational ? "OPERATIONAL" : "NOT OPERATIONAL")
        + " · GROSS LIMIT " + lane.maximumGrossWeight + " · PAYLOAD LIMIT " + lane.maximumPayloadWeight
        + " · ONE-WAY TRAVEL " + lane.travelTicksOneWay + " TICKS";
      mineRoadList.append(laneLine);
      report.mineRoads.lanes.slice(1).forEach((serviceLane) => {
        const item = document.createElement("li");
        item.textContent = "SERVICE LANE · " + serviceLane.id + " · " + serviceLane.surface
          + " · " + (serviceLane.isOperational ? "OPERATIONAL" : "NOT OPERATIONAL")
          + " · GROSS LIMIT " + serviceLane.maximumGrossWeight
          + " · PAYLOAD LIMIT " + serviceLane.maximumPayloadWeight
          + " · ONE-WAY TRAVEL " + serviceLane.travelTicksOneWay + " TICKS";
        mineRoadList.append(item);
      });
      const receiverLine = document.createElement("li");
      receiverLine.textContent = "TRANSFER POINT · " + lane.transferPointId + " · RECEIVER LIMIT "
        + lane.receiverThroughputPerCycle + "/CYCLE · DELIVERED "
        + (report.mineRoads.transferInventory.RawOre ?? 0) + " RAW ORE";
      mineRoadList.append(receiverLine);
      report.mineRoads.deliveries.forEach((delivery, index) => {
        const item = document.createElement("li");
        item.textContent = "ROUND TRIP " + (index + 1) + " · " + delivery.delivered
          + " RESOURCE · " + delivery.travelTicks + " TICKS · MINE REMAINING " + delivery.remainingMineStock;
        mineRoadList.append(item);
      });
      const caveat = document.createElement("li");
      caveat.textContent = "MODEL BOUNDARY · tick-stepped single-lane trips; no concurrent traffic scheduler or intermediate road geometry";
      mineRoadList.append(caveat);
      const eventLine = document.createElement("li");
      eventLine.textContent = "TICK-STEPPED TRACE · " + report.mineRoads.events.length + " mine-road events";
      mineRoadList.append(eventLine);
      report.mineRoads.events.filter((event) => event.startsWith("road.trip.") || event.startsWith("road.vehicle."))
        .forEach((event) => {
          const item = document.createElement("li");
          item.textContent = "LANE EVENT · " + event;
          mineRoadList.append(item);
        });
      mineRoadDetails.append(mineRoadSummary, mineRoadList);
      root.append(mineRoadDetails);

      const roadContention = report.mineRoadContention;
      if (!roadContention || roadContention.schema !== "constructorbots.mine-road-fleet-contention.v1"
          || roadContention.fixture !== "deterministic-mine-road-contention-test"
          || roadContention.evidenceKind !== "deterministic-simulation-fixture"
          || roadContention.stages?.length !== 3) {
        throw new Error("Mine-road fleet contention projection is missing or incorrectly classified");
      }
      const dispatchPanel = document.createElement("section");
      dispatchPanel.className = "scenario-detail-panel scenario-dispatch-panel";
      const dispatchHeading = document.createElement("h4");
      dispatchHeading.textContent = "FLEET DISPATCH · TWO-LANE PAVEMENT PROGRAM";
      dispatchPanel.append(dispatchHeading);
      const dispatchStatus = document.createElement("p");
      dispatchStatus.className = "scenario-dispatch-status";
      dispatchStatus.textContent = "DETERMINISTIC TEST RECORD · ONE SHARED CRANE · NOT LIVE DISPATCH TELEMETRY";
      dispatchPanel.append(dispatchStatus);
      const dispatchIdentity = document.createElement("p");
      dispatchIdentity.className = "scenario-dispatch-identity";
      dispatchIdentity.textContent = roadContention.projectAId + " → " + roadContention.laneAId
        + "  /  " + roadContention.projectBId + " → " + roadContention.laneBId
        + "  ·  SHARED MACHINE " + roadContention.sharedUnitId;
      dispatchPanel.append(dispatchIdentity);
      const dispatchStages = document.createElement("ol");
      dispatchStages.className = "scenario-dispatch-stages";
      const stageTitles = {
        "exclusive-reservation": "01 / RESERVATION",
        "release-and-reassign": "02 / CREW RELEASE + REASSIGNMENT",
        "independent-completion": "03 / INDEPENDENT COMPLETION"
      };
      roadContention.stages.forEach((stage) => {
        const item = document.createElement("li");
        const title = document.createElement("strong");
        title.textContent = stageTitles[stage.id] || stage.id.toUpperCase();
        const state = stage.state;
        const detail = document.createElement("span");
        detail.textContent = "PROJECT A · " + state.projectAState + " · " + state.laneASurface
          + "  /  PROJECT B · " + state.projectBState + " · " + state.laneBSurface
          + "  /  CRANE OWNER · " + (state.projectAAssignedUnitIds.includes(roadContention.sharedUnitId)
            ? roadContention.projectAId
            : state.projectBAssignedUnitIds.includes(roadContention.sharedUnitId)
              ? roadContention.projectBId : "UNASSIGNED");
        item.append(title, detail);
        dispatchStages.append(item);
      });
      dispatchPanel.append(dispatchStages);
      const dispatchBoundary = document.createElement("p");
      dispatchBoundary.className = "scenario-dispatch-boundary";
      dispatchBoundary.textContent = "SURFACE TRANSITIONS ARE PROJECT-BOUND: LANE A changes only when A reaches WorkComplete; lane B remains dirt until B independently completes. This fixture demonstrates reservation and reuse, not autonomous dispatch, traffic simulation, or machine productivity.";
      dispatchPanel.append(dispatchBoundary);
      root.append(dispatchPanel);


      const mobility = report.vehicleMobility;
      if (!mobility || mobility.schema !== "constructorbots.vehicle-mobility-projection.v1"
          || mobility.fixture !== "owner-defined-dirt-large-wheel-compatibility"
          || mobility.evidenceKind !== "deterministic-simulation-fixture"
          || !Array.isArray(mobility.cases) || mobility.cases.length !== 3) {
        throw new Error("Vehicle mobility projection is missing or has an unsupported shape");
      }
      const mobilityPanel = document.createElement("section");
      mobilityPanel.className = "scenario-detail-panel scenario-mobility-panel";
      const mobilityHeading = document.createElement("h4");
      mobilityHeading.textContent = "ROAD GATE / VEHICLE MOBILITY COMPATIBILITY";
      mobilityPanel.append(mobilityHeading);
      const mobilityStatus = document.createElement("p");
      mobilityStatus.className = "scenario-dispatch-status";
      mobilityStatus.textContent = "OWNER-DEFINED RULE · DETERMINISTIC SIMULATION FIXTURE · NOT LIVE TELEMETRY";
      mobilityPanel.append(mobilityStatus);
      const mobilityRule = document.createElement("p");
      mobilityRule.className = "scenario-dispatch-identity";
      mobilityRule.textContent = mobility.road.technology + " ROAD · REQUIRED " + mobility.road.requiredInterface
        + " · ACCEPTED SIZE " + mobility.road.acceptedSizes.join(", ");
      mobilityPanel.append(mobilityRule);
      const mobilityCases = document.createElement("ol");
      mobilityCases.className = "scenario-dispatch-stages";
      mobility.cases.forEach((item) => {
        const row = document.createElement("li");
        const title = document.createElement("strong");
        title.textContent = item.vehicleId + " · " + item.outcome;
        const detail = document.createElement("span");
        detail.textContent = item.interfaceKind + "/" + item.size
          + " · LANE MUTATION " + (item.laneMutation ? "YES" : "NO")
          + " · ASSIGNMENT EVENT " + (item.assignmentEvent ? "YES" : "NO");
        row.append(title, detail);
        mobilityCases.append(row);
      });
      mobilityPanel.append(mobilityCases);
      const mobilityBoundary = document.createElement("p");
      mobilityBoundary.className = "scenario-dispatch-boundary";
      mobilityBoundary.textContent = mobility.boundary;
      mobilityPanel.append(mobilityBoundary);
      root.append(mobilityPanel);

      const acquisition = report.resourceAcquisition;
      if (!acquisition || acquisition.schema !== "constructorbots.resource-acquisition-projection.v1"
          || acquisition.fixture !== "three-method-finite-source-capture-comparison"
          || acquisition.evidenceKind !== "deterministic-simulation-fixture"
          || !Array.isArray(acquisition.cases) || acquisition.cases.length !== 3) {
        throw new Error("Resource-acquisition projection is missing or has an unsupported shape");
      }
      const acquisitionPanel = document.createElement("section");
      acquisitionPanel.className = "scenario-detail-panel scenario-mobility-panel";
      acquisitionPanel.id = "scenario-resource-acquisition-panel";
      const acquisitionHeading = document.createElement("h4");
      acquisitionHeading.textContent = "WORLD SOURCES / THREE ACQUISITION WORK LOOPS";
      acquisitionPanel.append(acquisitionHeading);
      const acquisitionStatus = document.createElement("p");
      acquisitionStatus.className = "scenario-dispatch-status";
      acquisitionStatus.textContent = "DETERMINISTIC FINITE-SOURCE FIXTURE · NOT LIVE WORLD TELEMETRY";
      acquisitionPanel.append(acquisitionStatus);
      const acquisitionCases = document.createElement("ol");
      acquisitionCases.className = "scenario-dispatch-stages";
      acquisition.cases.forEach((item) => {
        const row = document.createElement("li");
        const title = document.createElement("strong");
        title.textContent = item.method.toUpperCase() + " · " + item.sourceId;
        const detail = document.createElement("span");
        detail.textContent = item.tool + " · " + item.workTicksPerCycle + " WORK TICKS · CAPTURED "
          + item.captured + " · SOURCE REMAINING " + item.remainingSourceStock
          + " · INVENTORY " + item.destinationInventory;
        row.append(title, detail);
        acquisitionCases.append(row);
      });
      acquisitionPanel.append(acquisitionCases);
      const acquisitionBoundary = document.createElement("p");
      acquisitionBoundary.className = "scenario-dispatch-boundary";
      acquisitionBoundary.textContent = acquisition.boundary;
      acquisitionPanel.append(acquisitionBoundary);
      root.append(acquisitionPanel);

      const worldAcquisition = report.worldResourceAcquisition;
      if (!worldAcquisition || worldAcquisition.schema !== "constructorbots.world-resource-acquisition-projection.v1"
          || worldAcquisition.fixture !== "registered-track-node-vehicle-cargo-retry"
          || worldAcquisition.evidenceKind !== "deterministic-simulation-fixture"
          || !Array.isArray(worldAcquisition.stages) || worldAcquisition.stages.length !== 3) {
        throw new Error("Registered world-resource acquisition projection is missing or has an unsupported shape");
      }
      const worldAcquisitionPanel = document.createElement("section");
      worldAcquisitionPanel.className = "scenario-detail-panel scenario-mobility-panel";
      worldAcquisitionPanel.id = "scenario-world-resource-acquisition-panel";
      const worldAcquisitionHeading = document.createElement("h4");
      worldAcquisitionHeading.textContent = "REGISTERED SOURCE / VEHICLE CARGO INTEGRATION";
      worldAcquisitionPanel.append(worldAcquisitionHeading);
      const worldAcquisitionStatus = document.createElement("p");
      worldAcquisitionStatus.className = "scenario-dispatch-status";
      worldAcquisitionStatus.textContent = "DETERMINISTIC SIMULATION FIXTURE · TRACK NODE + EQUIPPED VEHICLE · NOT LIVE TELEMETRY";
      worldAcquisitionPanel.append(worldAcquisitionStatus);
      const worldAcquisitionDetail = document.createElement("p");
      worldAcquisitionDetail.textContent = worldAcquisition.sourceId + " @ " + worldAcquisition.sourceNode
        + " · " + worldAcquisition.vehicleId + " · " + worldAcquisition.equippedTools
        + " · CARGO CAPACITY " + worldAcquisition.cargoCapacity;
      worldAcquisitionPanel.append(worldAcquisitionDetail);
      const worldAcquisitionStages = document.createElement("ol");
      worldAcquisitionStages.className = "scenario-dispatch-stages";
      worldAcquisition.stages.forEach((item) => {
        const row = document.createElement("li");
        const title = document.createElement("strong");
        title.textContent = item.state.toUpperCase();
        const detail = document.createElement("span");
        detail.textContent = item.state === "BlockedAtCapacity"
          ? "CAPTURE REJECTED " + (item.rejected ? "AS EXPECTED" : "UNEXPECTEDLY") + " · SOURCE REMAINING " + item.sourceRemaining
          : "CAPTURED " + item.quantity + " · CARGO " + item.cargo + " · SOURCE REMAINING " + item.sourceRemaining;
        row.append(title, detail);
        worldAcquisitionStages.append(row);
      });
      worldAcquisitionPanel.append(worldAcquisitionStages);
      const worldAcquisitionBoundary = document.createElement("p");
      worldAcquisitionBoundary.className = "scenario-dispatch-boundary";
      worldAcquisitionBoundary.textContent = worldAcquisition.boundary;
      worldAcquisitionPanel.append(worldAcquisitionBoundary);
      root.append(worldAcquisitionPanel);

      const crane = report.craneHandling;
      if (!crane || crane.schema !== "constructorbots.crane-unloading-projection.v1"
          || crane.fixture !== "four-block-one-receipt-per-pick-place"
          || crane.evidenceKind !== "deterministic-simulation-fixture"
          || !Array.isArray(crane.stages) || crane.stages.length !== 4
          || crane.transferReceiptCount !== 4
          || crane.stages.some((stage, index) => stage.step !== index + 1
            || stage.quantity !== 1 || !stage.receiptId)) {
        throw new Error("Receipt-backed crane unloading projection is missing or incomplete");
      }
      const cranePanel = document.createElement("section");
      cranePanel.className = "scenario-detail-panel scenario-mobility-panel";
      cranePanel.id = "scenario-crane-unloading-panel";
      const craneHeading = document.createElement("h4");
      craneHeading.textContent = "STORAGE CRANE / INDIVIDUAL BLOCK HANDLING";
      cranePanel.append(craneHeading);
      const craneStatus = document.createElement("p");
      craneStatus.className = "scenario-dispatch-status";
      craneStatus.textContent = "FOUR COMMITTED PICK-AND-PLACE OPERATIONS · ONE PHYSICAL TRANSFER RECEIPT EACH";
      cranePanel.append(craneStatus);
      const craneIdentity = document.createElement("p");
      craneIdentity.className = "scenario-dispatch-identity";
      craneIdentity.textContent = crane.craneId + " · " + crane.vehicleId + " → " + crane.storageId;
      cranePanel.append(craneIdentity);
      const craneStages = document.createElement("ol");
      craneStages.className = "scenario-dispatch-stages";
      crane.stages.forEach((stage) => {
        const item = document.createElement("li");
        const title = document.createElement("strong");
        title.textContent = "PICK / PLACE " + String(stage.step).padStart(2, "0") + " · " + stage.resource.toUpperCase();
        const detail = document.createElement("span");
        detail.textContent = "1 BLOCK · RECEIPT " + stage.receiptId
          + " · VEHICLE REMAINING " + stage.vehicleCargoRemaining
          + " · STORAGE TOTAL " + stage.storageQuantity;
        item.append(title, detail);
        craneStages.append(item);
      });
      cranePanel.append(craneStages);
      const craneBoundary = document.createElement("p");
      craneBoundary.className = "scenario-dispatch-boundary";
      craneBoundary.textContent = crane.boundary;
      cranePanel.append(craneBoundary);
      root.append(cranePanel);

      const traversal = report.storageTraversalProgression;
      if (!traversal || traversal.schema !== "constructorbots.storage-traversal-progression.v1"
          || traversal.fixture !== "owner-authored-storage-upgrade-ladder"
          || traversal.evidenceKind !== "owner-authored-progression-configuration"
          || !Array.isArray(traversal.compositions) || traversal.compositions.length !== 16) {
        throw new Error("Storage traversal progression is missing or incomplete");
      }
      const traversalPanel = document.createElement("section");
      traversalPanel.className = "scenario-detail-panel scenario-mobility-panel";
      traversalPanel.id = "scenario-storage-traversal-panel";
      const traversalHeading = document.createElement("h4");
      traversalHeading.textContent = "STORAGE UPGRADES / TRANSIT TECHNOLOGY LADDER";
      traversalPanel.append(traversalHeading);
      const traversalStatus = document.createElement("p");
      traversalStatus.className = "scenario-dispatch-status";
      traversalStatus.textContent = "OWNER-AUTHORED PROGRESSION CONFIGURATION · NOT YET AN EXECUTABLE UPGRADE SYSTEM";
      traversalPanel.append(traversalStatus);
      const traversalList = document.createElement("ol");
      traversalList.className = "scenario-dispatch-stages";
      traversal.compositions.forEach((step) => {
        const item = document.createElement("li");
        const title = document.createElement("strong");
        title.textContent = "STORAGE LEVEL " + step.upgradeLevel;
        const detail = document.createElement("span");
        detail.textContent = step.dirtLanes + " DIRT · " + step.asphaltLanes + " ASPHALT · "
          + step.magLevLanes + " MAG-LEV"
          + (step.emptyPlayerPlacedLaneSlots ? " · " + step.emptyPlayerPlacedLaneSlots + " EMPTY PLAYER-PLACED SLOTS" : "");
        item.append(title, detail);
        traversalList.append(item);
      });
      traversalPanel.append(traversalList);
      const traversalBoundary = document.createElement("p");
      traversalBoundary.className = "scenario-dispatch-boundary";
      traversalBoundary.textContent = traversal.boundary;
      traversalPanel.append(traversalBoundary);
      root.append(traversalPanel);

      const tripPlanning = report.resourceSourceTripPlanning;
      if (!tripPlanning || tripPlanning.schema !== "constructorbots.resource-source-trip-plan.v1"
          || tripPlanning.fixture !== "two-segment-quarry-outbound-feasibility"
          || tripPlanning.evidenceKind !== "deterministic-simulation-fixture"
          || !Array.isArray(tripPlanning.cases) || tripPlanning.cases.length !== 4
          || tripPlanning.worldUnchanged !== true) {
        throw new Error("Resource source trip-planning projection is missing or has an unsupported shape");
      }
      const tripPanel = document.createElement("section");
      tripPanel.className = "scenario-detail-panel scenario-mobility-panel";
      tripPanel.id = "scenario-resource-trip-planning-panel";
      const tripHeading = document.createElement("h4");
      tripHeading.textContent = "SOURCE DISPATCH / OUTBOUND ROUTE FEASIBILITY";
      tripPanel.append(tripHeading);
      const tripStatus = document.createElement("p");
      tripStatus.className = "scenario-dispatch-status";
      tripStatus.textContent = "DETERMINISTIC ROUTE-PLANNING FIXTURE · READ-ONLY · NOT LIVE DISPATCH";
      tripPanel.append(tripStatus);
      const tripRoute = document.createElement("p");
      tripRoute.className = "scenario-dispatch-identity";
      tripRoute.textContent = tripPlanning.sourceId + " @ " + tripPlanning.sourceNode
        + " · ROUTE " + tripPlanning.cases[0].segmentIds.join(" → ")
        + " · OUTBOUND ENERGY " + tripPlanning.routeEnergy;
      tripPanel.append(tripRoute);
      const tripCases = document.createElement("ol");
      tripCases.className = "scenario-dispatch-stages";
      tripPlanning.cases.forEach((item) => {
        const row = document.createElement("li");
        const title = document.createElement("strong");
        title.textContent = item.id.toUpperCase() + " · " + (item.IsFeasible ? "FEASIBLE" : "BLOCKED");
        const detail = document.createElement("span");
        detail.textContent = "ENERGY " + item.EnergyAvailable + "/" + item.EnergyRequired
          + " · TOOL " + (item.HasRequiredTools ? "READY" : "MISSING")
          + " · CARGO SPACE " + item.FreeCargoCapacity
          + " · SOURCE STOCK " + item.SourceRemainingStock;
        row.append(title, detail);
        tripCases.append(row);
      });
      tripPanel.append(tripCases);
      const junctionPlan = tripPlanning.controlledIntersection;
      if (!junctionPlan || junctionPlan.schema !== "constructorbots.controlled-intersection-trip-planning.v1"
          || junctionPlan.fixture !== "registered-three-approach-quarry-crossing"
          || junctionPlan.RequiresIntersectionPassage !== true
          || junctionPlan.IsFeasible !== true
          || junctionPlan.worldUnchanged !== true) {
        throw new Error("Controlled-intersection trip-planning evidence is missing or invalid");
      }
      const junctionPanel = document.createElement("section");
      junctionPanel.className = "scenario-junction-handoff";
      const junctionHeading = document.createElement("strong");
      junctionHeading.textContent = "CONTROLLED JUNCTION / PASSAGE HANDOFF";
      const junctionRoute = document.createElement("p");
      junctionRoute.textContent = junctionPlan.segmentIds.join(" → ")
        + " · ENERGY " + junctionPlan.EnergyRequired
        + " · " + (junctionPlan.IsFeasible ? "ROUTE FEASIBLE" : "ROUTE BLOCKED");
      const junctionProtocol = document.createElement("p");
      junctionProtocol.textContent = "EXECUTION CONTRACT · " + junctionPlan.reservationProtocol
        + " · RESERVATION REQUESTED: NO · VEHICLE MOVED: NO";
      const junctionBoundary = document.createElement("p");
      junctionBoundary.textContent = junctionPlan.boundary;
      junctionPanel.append(junctionHeading, junctionRoute, junctionProtocol, junctionBoundary);
      tripPanel.append(junctionPanel);
      const tripBoundary = document.createElement("p");
      tripBoundary.className = "scenario-dispatch-boundary";
      tripBoundary.textContent = tripPlanning.boundary + " · WORLD MUTATION " + (tripPlanning.worldUnchanged ? "NONE" : "DETECTED");
      tripPanel.append(tripBoundary);
      root.append(tripPanel);

      const deliveryCircuit = report.resourceDeliveryPlanning;
      if (!deliveryCircuit || deliveryCircuit.schema !== "constructorbots.resource-delivery-circuit.v1"
          || deliveryCircuit.fixture !== "yard-source-receiver-return-circuit"
          || deliveryCircuit.evidenceKind !== "deterministic-simulation-fixture"
          || !Array.isArray(deliveryCircuit.cases) || deliveryCircuit.cases.length !== 2
          || deliveryCircuit.worldUnchanged !== true) {
        throw new Error("Complete resource delivery circuit projection is missing or has an unsupported shape");
      }
      const circuitPanel = document.createElement("section");
      circuitPanel.className = "scenario-detail-panel scenario-mobility-panel";
      circuitPanel.id = "scenario-resource-delivery-circuit-panel";
      const circuitHeading = document.createElement("h4");
      circuitHeading.textContent = "FULL-CIRCUIT LOGISTICS / SOURCE → RECEIVER → RETURN";
      circuitPanel.append(circuitHeading);
      const circuitStatus = document.createElement("p");
      circuitStatus.className = "scenario-dispatch-status";
      circuitStatus.textContent = "DETERMINISTIC SIMULATION FIXTURE · READ-ONLY PLAN · NOT AN AUTONOMOUS ORDER";
      circuitPanel.append(circuitStatus);
      const feasibleCircuit = deliveryCircuit.cases[0];
      const circuitIdentity = document.createElement("p");
      circuitIdentity.className = "scenario-dispatch-identity";
      circuitIdentity.textContent = deliveryCircuit.startNode.toUpperCase() + " → "
        + deliveryCircuit.sourceNode.toUpperCase() + " → "
        + deliveryCircuit.destinationNode.toUpperCase() + " → "
        + deliveryCircuit.startNode.toUpperCase()
        + " · PLANNED LOAD " + feasibleCircuit.PlannedDeliveryQuantity
        + " · TOTAL ENERGY " + feasibleCircuit.TotalEnergyRequired
        + "/" + feasibleCircuit.EnergyAvailable;
      circuitPanel.append(circuitIdentity);
      const circuitLegs = document.createElement("ol");
      circuitLegs.className = "scenario-dispatch-stages";
      [
        { name: "OUTBOUND / YARD → SOURCE", segments: feasibleCircuit.outboundSegmentIds, energy: feasibleCircuit.OutboundEnergyRequired },
        { name: "DELIVERY / SOURCE → RECEIVER", segments: feasibleCircuit.deliverySegmentIds, energy: feasibleCircuit.DeliveryEnergyRequired },
        { name: "RETURN / RECEIVER → YARD", segments: feasibleCircuit.returnSegmentIds, energy: feasibleCircuit.ReturnEnergyRequired }
      ].forEach((leg) => {
        const item = document.createElement("li");
        const title = document.createElement("strong");
        title.textContent = leg.name;
        const detail = document.createElement("span");
        detail.textContent = (leg.segments.length ? leg.segments.join(" → ") : "CO-LOCATED")
          + " · ENERGY " + leg.energy;
        item.append(title, detail);
        circuitLegs.append(item);
      });
      circuitPanel.append(circuitLegs);
      const handoffExample = deliveryCircuit.junctionHandoffExample;
      if (!handoffExample || handoffExample.evidenceKind !== "deterministic-simulation-fixture"
          || handoffExample.HasCompleteIntersectionPassagePlan !== true
          || !Array.isArray(handoffExample.passages) || handoffExample.passages.length !== 3
          || handoffExample.passages.some((passage) => !passage.IntersectionId
            || !passage.IncomingSegmentId || !passage.OutgoingSegmentId
            || passage.TraversalTicks <= 0)) {
        throw new Error("Controlled-junction handoff choreography is missing or incomplete");
      }
      const handoffHeading = document.createElement("h5");
      handoffHeading.textContent = "RIGHT-OF-WAY HANDOFF / THREE-LEG JUNCTION REPLAY";
      circuitPanel.append(handoffHeading);
      const handoffList = document.createElement("ol");
      handoffList.className = "scenario-dispatch-stages";
      handoffExample.passages.forEach((passage) => {
        const item = document.createElement("li");
        const title = document.createElement("strong");
        title.textContent = passage.leg.toUpperCase() + " · " + passage.IntersectionId.toUpperCase();
        const detail = document.createElement("span");
        detail.textContent = passage.IncomingSegmentId + " → " + passage.NodeId + " → "
          + passage.OutgoingSegmentId + " · " + passage.TraversalTicks + " TRAFFIC TICKS";
        item.append(title, detail);
        handoffList.append(item);
      });
      circuitPanel.append(handoffList);
      if (!Array.isArray(handoffExample.routeActions) || handoffExample.routeActions.length !== 3
          || handoffExample.routeActions.some((action) => action.kind !== "IntersectionPassage"
            || !Array.isArray(action.SegmentIds) || action.SegmentIds.length !== 2
            || action.EnergyRequired <= 0 || action.TraversalTicks !== 2)) {
        throw new Error("Command-shaped delivery route actions are missing or invalid");
      }
      const actionHeading = document.createElement("h5");
      actionHeading.textContent = "EXECUTION SCRIPT / COMMAND BOUNDARIES";
      circuitPanel.append(actionHeading);
      const actionList = document.createElement("ol");
      actionList.className = "scenario-dispatch-stages";
      handoffExample.routeActions.forEach((action) => {
        const item = document.createElement("li");
        const actionTitle = document.createElement("strong");
        actionTitle.textContent = action.leg.toUpperCase() + " · " + action.kind.toUpperCase();
        const actionDetail = document.createElement("span");
        actionDetail.textContent = action.SegmentIds.join(" → ")
          + " · ENERGY " + action.EnergyRequired
          + " · " + action.TraversalTicks + " TRAFFIC TICKS";
        item.append(actionTitle, actionDetail);
        actionList.append(item);
      });
      circuitPanel.append(actionList);
      const handoffBoundary = document.createElement("p");
      handoffBoundary.className = "scenario-dispatch-boundary";
      handoffBoundary.textContent = "COMMAND-SHAPED PLAN ONLY · MOVE CHUNKS EXCLUDE CONFLICT ZONES; PASSAGE PAIRS USE THE EXISTING RESERVATION/TICK PROTOCOL · UNSTAGED CIRCUITS ARE INFEASIBLE · NO RESERVATIONS REQUESTED";
      circuitPanel.append(handoffBoundary);
      const circuitCases = document.createElement("p");
      circuitCases.className = "scenario-dispatch-boundary";
      circuitCases.textContent = deliveryCircuit.cases.map((item) =>
        item.id.toUpperCase() + ": " + (item.IsFeasible ? "FEASIBLE" : "BLOCKED")
        + " · ENERGY " + item.EnergyAvailable + "/" + item.TotalEnergyRequired
        + " · RECEIVER HEADROOM " + item.DestinationFreeCapacity
        + " · LOAD " + item.PlannedDeliveryQuantity).join(" | ");
      circuitPanel.append(circuitCases);
      const circuitBoundary = document.createElement("p");
      circuitBoundary.className = "scenario-dispatch-boundary";
      circuitBoundary.textContent = deliveryCircuit.boundary
        + " · THROUGH-PASSAGE PAIRS ARE EXPLICIT · ROUTES STARTING/ENDING INSIDE A JUNCTION ARE NOT EXECUTABLE · RESERVATION REQUESTED: NO";
      circuitPanel.append(circuitBoundary);
      root.append(circuitPanel);


      const roadPlan = report.roadCorridorBuildPlan;
      if (!roadPlan || roadPlan.schema !== "constructorbots.road-corridor-build-plan.v1"
          || roadPlan.fixture !== "owner-authored-road-technology-layer-and-quote-example"
          || roadPlan.evidenceKind !== "deterministic-simulation-fixture"
          || roadPlan.constructionState !== "DesignIntentOnly"
          || !Array.isArray(roadPlan.segments) || roadPlan.segments.length !== 3) {
        throw new Error("Road corridor build-plan projection is missing or has an unsupported shape");
      }
      const roadPlanPanel = document.createElement("section");
      roadPlanPanel.className = "scenario-detail-panel scenario-mobility-panel";
      const roadPlanHeading = document.createElement("h4");
      roadPlanHeading.textContent = "CORRIDOR ENGINEERING / SEGMENT-BY-SEGMENT SPECIFICATION";
      roadPlanPanel.append(roadPlanHeading);
      const roadPlanStatus = document.createElement("p");
      roadPlanStatus.className = "scenario-dispatch-status";
      roadPlanStatus.textContent = "REVISION-BOUND DESIGN INTENT · DETERMINISTIC FIXTURE · CONSTRUCTION NOT AUTHORIZED";
      roadPlanPanel.append(roadPlanStatus);
      const roadPlanList = document.createElement("ol");
      roadPlanList.className = "scenario-dispatch-stages";
      roadPlan.segments.forEach((segment) => {
        const item = document.createElement("li");
        const title = document.createElement("strong");
        title.textContent = segment.segmentId + " · " + segment.technology + " · " + segment.placement
          + (segment.verticalLevel ? " " + segment.verticalLevel : "");
        const detail = document.createElement("span");
        detail.textContent = segment.laneCount + " LANES · QUOTE " + segment.quotedCost + " " + segment.costUnitId;
        item.append(title, detail);
        roadPlanList.append(item);
      });
      roadPlanPanel.append(roadPlanList);
      const roadPlanBoundary = document.createElement("p");
      roadPlanBoundary.className = "scenario-dispatch-boundary";
      roadPlanBoundary.textContent = roadPlan.quoteBoundary + " · PHYSICAL FEASIBILITY: " + roadPlan.physicalFeasibility;
      roadPlanPanel.append(roadPlanBoundary);
      root.append(roadPlanPanel);

      const routeSummary = document.createElement("p");
      routeSummary.className = "scenario-route-summary";
      const plannedEnergy = report.tracks.filter((track) => plannedSegments.has(track.id)).reduce((total, track) => total + track.energyCost, 0);
      routeSummary.textContent = "LOWEST-ENERGY OPEN ROUTE · " + (plannedRoute.length ? plannedRoute.join(" → ") : "NO ROUTE") + " · " + plannedEnergy + " ENERGY";
      root.append(routeSummary);

      const topology = document.createElement("details");
      topology.className = "scenario-events";
      const topologySummary = document.createElement("summary");
      topologySummary.textContent = "INSPECT SPATIAL TRACK TOPOLOGY · " + report.tracks.length + " SEGMENTS";
      const topologyList = document.createElement("ul");
      report.tracks.forEach((track) => {
        const item = document.createElement("li");
        const crossing = track.requiresBridge
          ? " · BRIDGE " + track.bridgeWorkCompleted + "/" + track.bridgeWorkRequired
          : "";
        item.textContent = track.id + " · " + track.from + " → " + track.to
          + " · LAYER " + track.layer + crossing + " · " + (track.isOpen ? "OPEN" : "CLOSED");
        topologyList.append(item);
      });
      topology.append(topologySummary, topologyList);
      root.append(topology);

      const provenance = document.createElement("p");
      provenance.className = "scenario-provenance";
      provenance.textContent = report.sourceSha
        ? "Generated from the exact Pages source revision " + report.sourceSha
        : "Generated by the deterministic scenario harness; source revision is recorded by the Pages build.";
      root.append(provenance);

      const details = document.createElement("details");
      details.className = "scenario-events";
      const summary = document.createElement("summary");
      summary.textContent = "INSPECT EVENT TRACE · " + report.events.length + " EVENTS";
      const list = document.createElement("ol");
      report.events.forEach((event) => {
        const item = document.createElement("li");
        item.textContent = event;
        list.append(item);
      });
      details.append(summary, list);
      root.append(details);
    })
    .catch(() => {
      root.textContent = "The source-derived scenario report is not available in this preview. The visitor model remains conceptual until a validated Pages artifact provides the report.";
    });
}

function loadBuildProvenance() {
  const provenance = document.querySelector("#build-provenance");
  if (!provenance) return;

  fetch("./build.json")
    .then((response) => {
      if (!response.ok) throw new Error("Build record unavailable");
      return response.json();
    })
    .then((build) => {
      if (!build.sourceSha || !build.sourceRef || !build.runId || !build.runAttempt) {
        throw new Error("Build record is incomplete");
      }
      provenance.textContent = `Source ${build.sourceSha} · ${build.sourceRef} · run ${build.runId} / attempt ${build.runAttempt}`;
    })
    .catch(() => {
      provenance.textContent = "Build provenance is unavailable in this source preview; the Pages artifact stamps the exact source and workflow run.";
    });
}

buttons.forEach((button) => {
  button.addEventListener("click", () => showStation(Number(button.dataset.stage)));
});
previous.addEventListener("click", () => showStation(current - 1));
next.addEventListener("click", () => showStation(current + 1));

const screens = ["threshold", "orientation", "workcells", "field-manual", "live-proving-ground", "evidence", "invitation"]
  .map((id) => document.getElementById(id));
const screenButtons = [...document.querySelectorAll(".screen-nav [data-screen]")];
let activeScreen = 0;

function showScreen(index, moveFocus = false) {
  activeScreen = Math.max(0, Math.min(screens.length - 1, index));
  screens.forEach((screen, screenIndex) => {
    screen.hidden = screenIndex !== activeScreen;
    screen.classList.toggle("screen-active", screenIndex === activeScreen);
  });
  screenButtons.forEach((button, buttonIndex) => {
    const active = buttonIndex === activeScreen;
    button.classList.toggle("active", active);
    button.setAttribute("aria-pressed", String(active));
  });
  window.location.hash = screens[activeScreen].id;
  if (moveFocus) {
    const heading = screens[activeScreen].querySelector("h1, h2");
    if (heading) {
      heading.setAttribute("tabindex", "-1");
      heading.focus({ preventScroll: true });
    }
  }
}

screenButtons.forEach((button) => {
  button.addEventListener("click", () => showScreen(Number(button.dataset.screen), true));
});

document.addEventListener("click", (event) => {
  const link = event.target.closest('a[href^="#"]');
  if (!link) return;
  const targetId = link.getAttribute("href").slice(1);
  const index = screens.findIndex((screen) => screen.id === targetId);
  if (index >= 0) {
    event.preventDefault();
    showScreen(index, true);
  } else if (targetId === "main") {
    event.preventDefault();
    showScreen(0, true);
  }
});

document.addEventListener("keydown", (event) => {
  if (event.altKey || event.ctrlKey || event.metaKey) return;
  if (event.target.closest("button, a, input, textarea, select")) return;
  if (event.key === "ArrowRight") showScreen(activeScreen + 1, true);
  if (event.key === "ArrowLeft") showScreen(activeScreen - 1, true);
});

document.querySelector("#enter-button").addEventListener("click", () => {
  showScreen(2, true);
  showStation(0);
});

showStation(0);
showScreen(0);
loadBuildProvenance();
loadScenarioProjection();


const terrainModes = {
  surface: {
    status: "IMPLEMENTED FOUNDATION",
    description: "Surface-level track networks and mine-road service lanes are represented in the headless simulation. Current coordinates and layers are discrete design/simulation values, not terrain-following geometry."
  },
  elevated: {
    status: "PARTIAL SPATIAL FOUNDATION",
    description: "Track nodes carry discrete vertical layers, geometric crossings are checked, and an upper crossing can require bridge work before the segment opens. There is no elevation sampling, grade limit, clearance, support, or terrain-following bridge validation."
  },
  underground: {
    status: "FUTURE / NOT IMPLEMENTED",
    description: "The player-directed vision is to excavate and route through volumetric terrain, including tunnels and caves. Physics has separate sparse-voxel foundations, but ConstructorBots has no terrain-backed excavation, tunnel geometry, underground routing, or cave safety contract yet."
  }
};
const modeButtons = [...document.querySelectorAll("[data-mode]")];
function showTerrainMode(mode) {
  const item = terrainModes[mode];
  if (!item) return;
  document.querySelector("#mode-status").textContent = item.status;
  document.querySelector("#mode-description").textContent = item.description;
  modeButtons.forEach(button => {
    const active = button.dataset.mode === mode;
    button.classList.toggle("active", active);
    button.setAttribute("aria-pressed", String(active));
  });
}
modeButtons.forEach(button => button.addEventListener("click", () => showTerrainMode(button.dataset.mode)));
showTerrainMode("surface");
