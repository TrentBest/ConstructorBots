const DATABASE_NAME = "constructorbots-route-plans";
const DATABASE_VERSION = 1;
const STORE_NAME = "plans";

function openDatabase() {
    return new Promise((resolve, reject) => {
        const request = indexedDB.open(DATABASE_NAME, DATABASE_VERSION);
        request.onupgradeneeded = () => {
            const database = request.result;
            if (!database.objectStoreNames.contains(STORE_NAME)) {
                database.createObjectStore(STORE_NAME, { keyPath: "planId" });
            }
        };
        request.onsuccess = () => resolve(request.result);
        request.onerror = () => reject(request.error ?? new Error("Could not open route-plan storage."));
        request.onblocked = () => reject(new Error("Route-plan storage upgrade is blocked by another open tab."));
    });
}

function transactionFailure(transaction, fallback) {
    return transaction.error ?? fallback;
}

export async function list() {
    const database = await openDatabase();
    try {
        const transaction = database.transaction(STORE_NAME, "readonly");
        const request = transaction.objectStore(STORE_NAME).getAll();
        const entries = await new Promise((resolve, reject) => {
            request.onsuccess = () => resolve(request.result.map(item => ({
                planId: item.planId,
                displayName: item.displayName,
                identitySchemaVersion: item.identitySchemaVersion,
                ledgerSchemaVersion: item.ledgerSchemaVersion
            })));
            request.onerror = () => reject(request.error ?? new Error("Could not list route plans."));
        });
        await new Promise((resolve, reject) => {
            transaction.oncomplete = resolve;
            transaction.onerror = () => reject(transactionFailure(transaction, new Error("Route-plan listing failed.")));
            transaction.onabort = () => reject(transactionFailure(transaction, new Error("Route-plan listing was aborted.")));
        });
        return entries;
    } finally {
        database.close();
    }
}

export async function load(planId) {
    const database = await openDatabase();
    try {
        const transaction = database.transaction(STORE_NAME, "readonly");
        const request = transaction.objectStore(STORE_NAME).get(planId);
        const stored = await new Promise((resolve, reject) => {
            request.onsuccess = () => resolve(request.result ?? null);
            request.onerror = () => reject(request.error ?? new Error("Could not load the route plan."));
        });
        await new Promise((resolve, reject) => {
            transaction.oncomplete = resolve;
            transaction.onerror = () => reject(transactionFailure(transaction, new Error("Route-plan load failed.")));
            transaction.onabort = () => reject(transactionFailure(transaction, new Error("Route-plan load was aborted.")));
        });
        return stored;
    } finally {
        database.close();
    }
}

export async function create(candidate) {
    const database = await openDatabase();
    try {
        const transaction = database.transaction(STORE_NAME, "readwrite");
        transaction.objectStore(STORE_NAME).add(candidate);
        await new Promise((resolve, reject) => {
            transaction.oncomplete = resolve;
            transaction.onerror = () => reject(transactionFailure(transaction, new Error("Route-plan create failed.")));
            transaction.onabort = () => reject(transactionFailure(transaction, new Error("Route-plan create was aborted or the plan already exists.")));
        });
    } finally {
        database.close();
    }
}

export async function compareAndSave(planId, expectedDigest, candidate) {
    const database = await openDatabase();
    try {
        const transaction = database.transaction(STORE_NAME, "readwrite");
        const store = transaction.objectStore(STORE_NAME);
        let stale = false;
        const request = store.get(planId);
        request.onsuccess = () => {
            const current = request.result;
            if (!current || current.digest !== expectedDigest) {
                stale = true;
                transaction.abort();
                return;
            }
            store.put(candidate);
        };
        request.onerror = () => transaction.abort();
        await new Promise((resolve, reject) => {
            transaction.oncomplete = resolve;
            transaction.onerror = () => reject(transactionFailure(transaction, new Error("Route-plan save failed.")));
            transaction.onabort = () => reject(stale
                ? new Error("Stale route-plan writer: reload the latest plan before saving.")
                : transactionFailure(transaction, new Error("Route-plan save was aborted.")));
        });
    } finally {
        database.close();
    }
}
