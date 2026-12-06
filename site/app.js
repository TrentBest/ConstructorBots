const stations = [
  {title:"Request intake",copy:"A construction request needs a clear subject, an intended outcome, and enough information to determine whether the request is well-formed.",question:"What is being asked to exist when construction is complete?"},
  {title:"Constraint review",copy:"Requirements, limits, prerequisites, and disallowed outcomes must be made explicit before a constructor can claim responsibility for a result.",question:"Which conditions must hold, and which inputs should be rejected?"},
  {title:"Constructor assignment",copy:"A specialized constructor should own a bounded transformation with declared inputs, outputs, and failure boundaries—not an unlimited mandate.",question:"What single responsibility can be assigned and independently verified?"},
  {title:"Artifact formation",copy:"Construction should leave an inspectable trail: the meaningful transformations, intermediate artifacts, and final output should be understandable to a consumer.",question:"What evidence shows how the output came to exist?"},
  {title:"Validation & handoff",copy:"Validation must state exactly what it proves. The consumer or host retains every responsibility that the constructor contract does not explicitly own.",question:"What has been validated, what remains uncertain, and who owns the next action?"}
];
let current = 0;
const number = document.querySelector("#detail-number");
const title = document.querySelector("#detail-title");
const copy = document.querySelector("#detail-copy");
const question = document.querySelector("#detail-question");
const previous = document.querySelector("#previous-stage");
const next = document.querySelector("#next-stage");
const buttons = [...document.querySelectorAll(".station")];

function showStation(index) {
  current = Math.max(0, Math.min(stations.length - 1, index));
  const item = stations[current];
  number.textContent = `STATION ${String(current + 1).padStart(2, "0")} / 05`;
  title.textContent = item.title;
  copy.textContent = item.copy;
  question.textContent = item.question;
  previous.disabled = current === 0;
  next.disabled = current === stations.length - 1;
  next.textContent = current === stations.length - 1 ? "END OF MODEL" : "NEXT STATION →";
  buttons.forEach((button, i) => {
    const active = i === current;
    button.classList.toggle("active", active);
    button.setAttribute("aria-pressed", String(active));
  });
}
buttons.forEach((button) => button.addEventListener("click", () => showStation(Number(button.dataset.stage))));
previous.addEventListener("click", () => showStation(current - 1));
next.addEventListener("click", () => showStation(current + 1));
document.querySelector("#enter-button").addEventListener("click", () => {
  document.querySelector("#workcells").scrollIntoView({behavior: matchMedia("(prefers-reduced-motion: reduce)").matches ? "auto" : "smooth"});
  const provenance = document.querySelector("#build-provenance");
if (provenance) {
  fetch("./build.json")
    .then((response) => response.ok ? response.json() : Promise.reject(new Error("Build record unavailable")))
    .then((build) => {
      provenance.textContent = `Source ${build.sourceSha} · ${build.sourceRef} · run ${build.runId} / attempt ${build.runAttempt}`;
    })
    .catch(() => {
      provenance.textContent = "Build provenance is unavailable in this source preview; the Pages artifact stamps the exact source and workflow run.";
    });
}
showStation(0);
});
showStation(0);
