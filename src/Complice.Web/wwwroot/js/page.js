// Small helpers for every page (roadmap #20), with no inline script.

// Printing shows the answers of collapsed questions too (help page, guides), then closes them again.
window.addEventListener("beforeprint", () => document.querySelectorAll("main details:not([open])").forEach(d => { d.open = true; d.dataset.printOpened = "1"; }));
window.addEventListener("afterprint", () => document.querySelectorAll("main details[data-print-opened]").forEach(d => { d.open = false; delete d.dataset.printOpened; }));

// "Print" buttons (data-print), without inline script.
document.querySelectorAll("[data-print]").forEach(b => b.addEventListener("click", () => window.print()));

// Form errors written by the server next to a field: tie each message to its field, so a screen reader reads it
// with the field and announces the field as invalid (WCAG 3.3.1 and 4.1.2).
document.querySelectorAll("[data-valmsg-for]").forEach((message, i) => {
    if (!message.textContent.trim()) return;
    const fields = document.getElementsByName(message.dataset.valmsgFor);
    if (!fields.length) return;
    message.id ||= `field-error-${i}`;
    fields.forEach(field => {
        field.setAttribute("aria-invalid", "true");
        field.setAttribute("aria-describedby", `${field.getAttribute("aria-describedby") ?? ""} ${message.id}`.trim());
    });
});

// Progress bars: the width comes from data-progress, so pages need no inline style (roadmap #21, content security policy).
document.querySelectorAll("[data-progress]").forEach(bar => { bar.style.width = `${Math.max(0, Math.min(100, Number(bar.dataset.progress) || 0))}%`; });

// Read-only addresses to copy (data-select-all): one click selects the whole address.
document.querySelectorAll("[data-select-all]").forEach(input => input.addEventListener("click", () => input.select()));

// Pilot programme banner (roadmap #58): shown unless the visitor closed it; the choice stays in this browser only
// (local storage, never sent to the server). Without script the banner stays hidden.
(() => {
    const banner = document.getElementById("pilot-banner");
    if (!banner) return;
    const key = "complice-pilot-banner";
    let closed = false;
    try { closed = localStorage.getItem(key) === "closed"; } catch { /* storage blocked: show it */ }
    if (!closed) banner.hidden = false;
    banner.querySelector("[data-dismiss-banner]")?.addEventListener("click", () => {
        banner.hidden = true;
        try { localStorage.setItem(key, "closed"); } catch { /* storage blocked: closed for this page only */ }
    });
})();

// QA-006: a required policy field with one box per language (.one-of) needs one of them. While all are empty the
// first box is required, so the browser asks before sending; once one box has text, none is.
document.querySelectorAll(".one-of").forEach(group => {
    const boxes = [...group.querySelectorAll("input, textarea")];
    const update = () => {
        const empty = boxes.every(b => !b.value.trim());
        boxes.forEach((b, i) => { b.required = empty && i === 0; });
    };
    boxes.forEach(b => b.addEventListener("input", update));
    update();
});

// QA-012: Escape closes the open phone menu and puts the focus back on its "Menu" button.
document.addEventListener("keydown", event => {
    if (event.key !== "Escape") return;
    const menu = document.querySelector(".navbar-collapse.show");
    if (!menu || !window.bootstrap) return;
    bootstrap.Collapse.getOrCreateInstance(menu, { toggle: false }).hide();
    document.querySelector(`[data-bs-target="#${menu.id}"]`)?.focus();
});

// Copy buttons (data-copy="#field"): copy the field's text and say so in the matching data-copy-status line
// (QA-002, a signing link to send by text message). Without the clipboard API the text stays selected to copy by hand.
document.querySelectorAll("[data-copy]").forEach(button => button.addEventListener("click", async () => {
    const field = document.querySelector(button.dataset.copy);
    if (!field) return;
    field.select();
    const status = document.querySelector(`[data-copy-status="${button.dataset.copy}"]`);
    try {
        await navigator.clipboard.writeText(field.value);
        if (status) status.textContent = status.dataset.copiedText ?? "";
    } catch { /* clipboard blocked: the text is selected */ }
}));

// Guide videos (roadmap #64): the page only has a link to the video on YouTube. On click, the youtube-nocookie.com
// player takes its place, so nothing is requested from YouTube before the visitor asks for it. The frame sends only
// this site's address as referrer (the YouTube player refuses to play without one); the guide pages hold no secret.
document.querySelectorAll("a[data-video]").forEach(link => link.addEventListener("click", event => {
    event.preventDefault();
    const frame = document.createElement("iframe");
    frame.src = link.dataset.video;
    frame.title = link.dataset.videoTitle ?? "";
    frame.allow = "autoplay; encrypted-media; picture-in-picture; fullscreen";
    frame.allowFullscreen = true;
    frame.referrerPolicy = "strict-origin-when-cross-origin";
    link.replaceWith(frame);
    frame.focus();
}));
