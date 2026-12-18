// Update banner (roadmap #115). The server shows the banner on the pages it sends; this file tells the pages already
// open, and keeps what was typed when a form is sent while the site restarts. Without script, the banner of the server
// still shows and every form works as before. Nothing typed or signed is ever stored in the browser.
(() => {
    const banner = document.getElementById("deploy-banner");
    const box = document.getElementById("deploy-wait");
    if (!banner || !box || !window.fetch) return;
    const bannerText = banner.querySelector("[data-deploy-text]");
    const card = box.querySelector("[data-deploy-card]");
    const notSent = box.querySelector("[data-deploy-not-sent]");
    const back = box.querySelector("[data-deploy-back]");
    const always = banner.dataset.check === "always";   // signing pages: ask before every send

    let active = !bannerText.hidden;   // an update is in progress
    let down = false;                  // the site did not answer the last time it was asked
    let waiting = null;                // the form kept on the page: { form, submitter }
    let lastCheck = Date.now();
    let timer = 0;

    // Asks the site for its state. Resolves to true when the site answers: during a restart the request fails, or
    // Azure answers 502, 503 or 504 in its place. The answer comes from the server's memory, without the visitor's cookies.
    async function ask() {
        lastCheck = Date.now();
        const stop = new AbortController();
        const timeout = setTimeout(() => stop.abort(), 5000);
        try {
            const response = await fetch(banner.dataset.deployStatus, { cache: "no-store", credentials: "omit", signal: stop.signal });
            down = response.status >= 500 || response.status === 429;
            if (response.ok) active = (await response.json()).active === true;
            else if (response.status === 404) active = false;   // an earlier version of the site, after a rollback
        } catch {
            down = true;   // the banner stays as it was: the site may be restarting, or this device is offline
        } finally {
            clearTimeout(timeout);
        }
        show();
        return !down;
    }

    function show() {
        bannerText.hidden = !active;
        notSent.hidden = !waiting || !down;
        back.hidden = !waiting || down;
        card.hidden = !waiting;
    }

    // A light poll: about every 40 seconds (spread out, so open pages do not all ask at once), every 10 seconds during
    // an update, every 5 seconds while a form waits. Paused while the tab is hidden.
    function schedule() {
        clearTimeout(timer);
        if (document.hidden) return;
        const seconds = waiting ? 5 : active || down ? 10 : 32 + Math.random() * 16;
        timer = setTimeout(async () => { await ask(); schedule(); }, seconds * 1000);
    }
    document.addEventListener("visibilitychange", async () => {
        if (!document.hidden && Date.now() - lastCheck > 10000) await ask();
        schedule();
    });
    // Back or Forward can bring a page back as it was, with a banner that is over.
    window.addEventListener("pageshow", async event => {
        sent.clear();
        const restored = event.persisted || performance.getEntriesByType?.("navigation")[0]?.type === "back_forward";
        if (restored) await ask();
        schedule();
    });

    // ---- Forms ----------------------------------------------------------------------------------------------------
    const checking = new Set();   // forms waiting for the answer
    const cleared = new Set();    // forms whose next submit event goes through
    const sent = new Set();       // forms just sent: a second click is ignored for a few seconds

    // On the document, so a form's own checks (a missing signature, a file too large) have run first.
    document.addEventListener("submit", async event => {
        const form = event.target;
        if (cleared.delete(form)) {
            if (event.defaultPrevented) sent.delete(form);   // the form's own check stopped it
            return;
        }
        if (event.defaultPrevented || !form.requestSubmit) return;
        if (checking.has(form) || sent.has(form)) { event.preventDefault(); return; }
        if (!active && !down && !waiting && !always) return;

        event.preventDefault();
        const submitter = event.submitter;
        checking.add(form);
        const answers = await ask();
        checking.delete(form);
        if (!answers) {
            waiting = { form, submitter };
            show();
            schedule();
            return;
        }
        waiting = null;
        show();
        sent.add(form);
        setTimeout(() => sent.delete(form), 5000);
        cleared.add(form);
        try { form.requestSubmit(submitter); }
        finally { if (cleared.delete(form)) sent.delete(form); }   // still there: the browser refused a field, nothing was sent
    });

    box.querySelector("[data-deploy-retry]").addEventListener("click", () => {
        if (waiting?.form.isConnected) waiting.form.requestSubmit(waiting.submitter);
    });
    box.querySelector("[data-deploy-close]").addEventListener("click", () => {
        waiting = null;
        show();
        schedule();
    });

    schedule();
})();
