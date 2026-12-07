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
    copy: "The refinery transforms raw resources into refined materials using explicit recipes. A delivery route carries outputs to a warehouse, where inventory becomes available for construction and upgrades.",
    question: "What inputs are consumed, what outputs are created, and where are they stored?"
  },
  {
    title: "Bridge & expand",
    copy: "Track routes can cross at different vertical layers. The upper route requires a bridge, additional construction resources, and completion before traffic can use it. Logistics funds the next expansion.",
    question: "Is the crossing buildable, affordable, complete, and safe for the planned route?"
  }
];

const number = document.querySelector("#detail-number");
const title = document.querySelector("#detail-title");
const copy = document.querySelector("#detail-copy");
const question = document.querySelector("#detail-question");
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
  previous.disabled = current === 0;
  next.disabled = current === stations.length - 1;
  next.textContent = current === stations.length - 1 ? "END OF MODEL" : "NEXT STATION →";

  buttons.forEach((button, index) => {
    const active = index === current;
    button.classList.toggle("active", active);
    button.setAttribute("aria-pressed", String(active));
  });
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
      const alloy = warehouse?.inventory?.RefinedAlloy ?? 0;\n      const plannedRoute = report.plannedRoute ?? [];\n      const plannedSegments = new Set(plannedRoute);
      const metrics = [
        { label: "WAREHOUSE / REFINED ALLOY", value: String(alloy) },
        { label: "RECORDED EVENTS", value: String(report.eventCount) },
        { label: "VEHICLES IN FIXTURE", value: String(report.vehicles.length) }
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
      detailGrid.append(facilityPanel, vehiclePanel);
      root.append(detailGrid);

      const nodeById = new Map(report.nodes.map((node) => [node.id, node]));
      const minX = Math.min(...report.nodes.map((node) => node.x));
      const maxX = Math.max(...report.nodes.map((node) => node.x));
      const minY = Math.min(...report.nodes.map((node) => node.y));
      const maxY = Math.max(...report.nodes.map((node) => node.y));
      const padding = 1;
      const map = document.createElementNS("http://www.w3.org/2000/svg", "svg");
      map.classList.add("scenario-topology-map");
      map.setAttribute("viewBox", `${minX - padding} ${minY - padding} ${Math.max(1, maxX - minX + padding * 2)} ${Math.max(1, maxY - minY + padding * 2)}`);
      map.setAttribute("role", "img");
      map.setAttribute("aria-label", "Source-derived track topology. Highlighted lines form the lowest-energy open route; amber dashed lines are bridge-required upper-layer segments.");
      const mapTitle = document.createElementNS("http://www.w3.org/2000/svg", "title");
      mapTitle.textContent = "Source-derived spatial track topology";
      map.append(mapTitle);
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
        if (track.requiresBridge) line.classList.add("is-bridge", track.isOpen ? "is-open" : "is-closed");\n        if (plannedSegments.has(track.id)) line.classList.add("is-planned");
        const lineTitle = document.createElementNS("http://www.w3.org/2000/svg", "title");
        lineTitle.textContent = track.id + " · layer " + track.layer + (track.requiresBridge ? " · bridge " + track.bridgeWorkCompleted + "/" + track.bridgeWorkRequired : "");
        line.append(lineTitle);
        map.append(line);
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
      root.append(map);\n\n      const routeSummary = document.createElement("p");\n      routeSummary.className = "scenario-route-summary";\n      const plannedEnergy = report.tracks.filter((track) => plannedSegments.has(track.id)).reduce((total, track) => total + track.energyCost, 0);\n      routeSummary.textContent = "LOWEST-ENERGY OPEN ROUTE · " + (plannedRoute.length ? plannedRoute.join(" → ") : "NO ROUTE") + " · " + plannedEnergy + " ENERGY";\n      root.append(routeSummary);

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

const screens = ["threshold", "orientation", "workcells", "evidence", "invitation"]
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
