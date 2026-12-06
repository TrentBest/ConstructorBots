const stations = [
  { title: "Constructor loadout", copy: "Constructor bots are modifiable units. Their chassis, tooling, and upgrades determine which construction jobs they can undertake and what trade-offs they accept.", question: "Which capabilities and tools does this constructor bring into the field?" },
  { title: "World job", copy: "Construction jobs are distributed through the game world. Each job should expose its location, prerequisites, tooling requirements, expected result, and risk before a player commits a constructor.", question: "What does this worksite require, and what is at stake?" },
  { title: "Tooling & dispatch", copy: "The player equips a suitable constructor, checks eligibility, and sends it to the worksite. A clear command/result boundary must distinguish accepted orders from work that has actually begun.", question: "Is this constructor equipped and able to complete the assigned job?" },
  { title: "Worksite construction", copy: "Construction advances through explicit, inspectable progress. Resources, interruption, damage, completion, and failure must be represented by simulation rules rather than visual effects alone.", question: "What state changes as work progresses—and what can interrupt it?" },
  { title: "Defend & expand", copy: "A reverse-tower-builder capability lets players construct defenses such as turrets and launchers to protect constructors and worksites. Opponents develop under the same broad rules; factories and war-bot production are later progression.", question: "How does the player protect the workforce and secure the next expansion?" }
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
  number.textContent = `STATION ${String(current + 1).padStart(2, "0")} / 05`;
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

document.querySelector("#enter-button").addEventListener("click", () => {
  document.querySelector("#workcells").scrollIntoView({
    behavior: matchMedia("(prefers-reduced-motion: reduce)").matches ? "auto" : "smooth"
  });
  showStation(0);
});

showStation(0);
loadBuildProvenance();
