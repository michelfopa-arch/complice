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
// NH-14: only bars (.progress-bar); the signing page's progress block also has data-progress and was squeezed to 0%.
document.querySelectorAll(".progress-bar[data-progress]").forEach(bar => { bar.style.width = `${Math.max(0, Math.min(100, Number(bar.dataset.progress) || 0))}%`; });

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

// QA-004: anchors and keyboard focus scroll in below the sticky header. The CSS scroll-padding uses --header-height,
// kept here at the header's real height (taller on a phone with the pilot banner, or with a wider font).
(() => {
    const header = document.querySelector("body > header");
    if (!header) return;
    const measure = () => {
        if (header.querySelector(".navbar-collapse.show, .navbar-collapse.collapsing")) return;   // the open phone menu is not the header
        document.documentElement.style.setProperty("--header-height", `${Math.ceil(header.getBoundingClientRect().height)}px`);
    };
    measure();
    if (window.ResizeObserver) new ResizeObserver(measure).observe(header);
})();

// QA-004: a page that comes back at an anchor (a form posted to #email-result) shows its target at once, below the
// header. The browser's own jump can come before the banner above is shown, or glide smoothly and still be under
// way when the page has loaded; the message there (data-focus-on-load) also gets the focus, for screen readers.
(() => {
    const id = decodeURIComponent(location.hash.slice(1));
    const target = id && document.getElementById(id);
    if (!target) return;
    // Again at load: the browser's own jump to the anchor also moves the focus off the message.
    const message = target.querySelector("[data-focus-on-load]");
    if (message) message.tabIndex = -1;
    const show = () => {
        target.scrollIntoView({ block: "start", behavior: "instant" });
        message?.focus({ preventScroll: true });
    };
    show();
    window.addEventListener("load", show, { once: true });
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

// QT18-04: "Same person as above" copies the complaints person's name and job title into "Adopted by" without a
// round trip (data-same-as-above: "fromId>toId" pairs). Without JavaScript the button posts a preview that copies them.
document.querySelectorAll("[data-same-as-above]").forEach(button => {
    button.addEventListener("click", event => {
        event.preventDefault();
        button.dataset.sameAsAbove.split(" ").forEach(pair => {
            const [from, to] = pair.split(">").map(id => document.getElementById(id));
            if (!from || !to) return;
            to.value = from.value;
            to.dispatchEvent(new Event("input", { bubbles: true }));
            const details = to.closest("details");
            if (details && to.value.trim()) details.open = true;
        });
    });
});

// QT18-06: "Send to the people ticked" is the page's main button only while a box is ticked.
document.querySelectorAll("[data-send-ticked]").forEach(button => {
    const form = button.closest("form");
    const boxes = [...document.querySelectorAll(`input[type=checkbox][form="${form?.id}"]`)];
    const update = () => {
        const any = boxes.some(b => b.checked);
        button.classList.toggle("bg-brand", any);
        button.classList.toggle("text-white", any);
        button.classList.toggle("btn-outline-secondary", !any);
        button.dataset.sendTicked = any ? "primary" : "secondary";
    };
    boxes.forEach(b => b.addEventListener("change", update));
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

// QA2-017: a link to one person on a policy page (#employee-12, from the employee page) opens that person's
// "Other ways to sign" (details[data-open-on-anchor]), at load and when the address's anchor changes.
(() => {
    const openTarget = () => {
        const id = decodeURIComponent(location.hash.slice(1));
        const target = id && document.getElementById(id);
        const details = target && (target.matches("details[data-open-on-anchor]") ? target : target.querySelector("details[data-open-on-anchor]"));
        if (details) details.open = true;
    };
    openTarget();
    window.addEventListener("hashchange", openTarget);
})();

// Roadmap #87: a position picked from the key people list fills both languages; the other language's box stays folded
// and its summary shows the wording. Typing another position in the shown box empties the folded one (one language is
// enough), so the two languages never say different things.
document.querySelectorAll(".from-list").forEach(group => {
    const details = group.querySelector("details[data-other-language]");
    const shown = group.querySelector(":scope > .input-group input, :scope > .input-group textarea");
    const folded = details?.querySelector("input, textarea");
    if (!shown || !folded) return;
    const original = shown.value;
    shown.addEventListener("input", () => {
        if (shown.value === original || !folded.value) return;
        folded.value = "";
        const summary = details.querySelector("summary");
        if (summary?.dataset.addText) summary.textContent = summary.dataset.addText;
    });
});

// Roadmap #87: on the key people page, "same person as the signer" hides that role's own boxes, and a position typed
// outside the list asks for the other language (with "Same in both languages").
document.querySelectorAll("[data-same-as]").forEach(box => {
    const target = document.getElementById(box.dataset.sameAs);
    if (!target) return;
    const update = () => { target.hidden = box.checked; target.querySelectorAll("input[data-required-unless-same]").forEach(i => { i.required = !box.checked; }); };
    box.addEventListener("change", update);
    update();
});
document.querySelectorAll("[data-position]").forEach(input => {
    const list = document.getElementById(input.getAttribute("list"));
    const other = document.getElementById(input.dataset.position);
    if (!list || !other) return;
    const labels = [...list.options].map(o => o.value.trim().toLowerCase());
    const update = () => {
        const text = input.value.trim().toLowerCase();
        const listed = labels.some(l => l === text || l.split(" · ").includes(text));
        other.hidden = !text || listed;
    };
    input.addEventListener("input", update);
    update();
});

// Simplify review 2026-12-16 (change 5): on a phone, the policy under its form folds under "See the whole policy".
if (window.matchMedia("(max-width: 991.98px)").matches)
    document.querySelectorAll('details[data-fold-on-phone="true"]').forEach(details => { details.open = false; });

// Simplify review 2026-12-16 (change 10): "Open the poster, then continue" opens it in a new tab (which records the
// open) and, a moment later, moves this tab to the next step.
document.querySelectorAll("a[data-rights-continue]").forEach(link => link.addEventListener("click", () => {
    setTimeout(() => location.assign(link.dataset.rightsContinue), 1000);
}));

// NH-01: a form that comes back with something to fix (a wrong quiz answer) opens at that part, below the header,
// whatever the address says, and its message gets the focus for screen readers. No anchor in the form's address: a
// successful post redirects, and the browser would carry the anchor to the next page.
(() => {
    const target = document.querySelector("[data-scroll-on-load]");
    if (!target) return;
    const message = target.matches("[data-focus-on-load]") ? target : target.querySelector("[data-focus-on-load]") ?? target;
    message.tabIndex = -1;
    const show = () => {
        target.scrollIntoView({ block: "start", behavior: "instant" });
        message.focus({ preventScroll: true });
    };
    show();
    window.addEventListener("load", show, { once: true });
})();

// Roadmap #95: "Select all" (data-check-all) ticks or unticks every box of its group, and shows "some" while only
// part of them is ticked.
document.querySelectorAll("[data-check-group]").forEach(group => {
    const all = group.querySelector("[data-check-all]");
    if (!all) return;
    const boxes = [...group.querySelectorAll("input[type=checkbox]:not([data-check-all])")];
    const update = () => {
        const ticked = boxes.filter(b => b.checked).length;
        all.checked = ticked === boxes.length;
        all.indeterminate = ticked > 0 && ticked < boxes.length;
    };
    all.addEventListener("change", () => { boxes.forEach(b => { b.checked = all.checked; }); update(); });
    boxes.forEach(b => b.addEventListener("change", update));
    update();
});

// Roadmap #95: the expiry the training form will record (data-expiry-preview), from the date done and the chosen
// course's validity (data-valid-months), as tenant.TrainingRecord_AddMany computes it (the end of a shorter month is
// its last day). Hidden when the course does not expire or an expiry date was typed under "Add details".
document.querySelectorAll("form[data-training-form]").forEach(form => {
    const preview = form.querySelector("[data-expiry-preview]");
    const done = form.querySelector("input[name=CompletedOn]");
    const typed = form.querySelector("input[name=ExpiresOn]");
    if (!preview || !done) return;
    const french = preview.dataset.culture === "fr";
    const format = date => {
        const text = date.toLocaleDateString(french ? "fr-CA" : "en-CA", { year: "numeric", month: "long", day: "numeric" });
        return french && date.getDate() === 1 ? text.replace(/^1 /, "1er ") : text;
    };
    const update = () => {
        const months = Number(form.querySelector("input[name=TrainingCode]:checked")?.dataset.validMonths);
        const match = /^(\d{4})-(\d{2})-(\d{2})$/.exec(done.value);
        if (!months || !match || typed?.value) { preview.hidden = true; return; }
        const [year, month, day] = [Number(match[1]), Number(match[2]) - 1 + months, Number(match[3])];
        const last = new Date(year, month + 1, 0).getDate();
        preview.textContent = preview.dataset.template.replace("{0}", format(new Date(year, month, Math.min(day, last))));
        preview.hidden = false;
    };
    form.querySelectorAll("input[name=TrainingCode]").forEach(r => r.addEventListener("change", update));
    done.addEventListener("input", update);
    typed?.addEventListener("input", update);
    update();
});

// Quality loop round 1: a file over its limit (data-max-bytes) is refused before it is sent, with the page's own message
// (data-too-large). Sent anyway, a file over the server's request limit (about 28 MB) ended on "Something went wrong".
document.querySelectorAll("input[type=file][data-max-bytes]").forEach(input => {
    const message = document.createElement("div");
    message.className = "text-danger small fw-semibold";
    message.id = `${input.id || input.name}-too-large`;
    message.hidden = true;
    message.setAttribute("data-file-too-large", "");
    input.insertAdjacentElement("afterend", message);
    input.setAttribute("aria-describedby", `${input.getAttribute("aria-describedby") ?? ""} ${message.id}`.trim());
    const tooLarge = () => [...input.files].some(f => f.size > Number(input.dataset.maxBytes));
    const update = () => {
        const over = tooLarge();
        message.textContent = over ? input.dataset.tooLarge : "";
        message.hidden = !over;
        input.classList.toggle("is-invalid", over);
        return over;
    };
    input.addEventListener("change", update);
    input.form?.addEventListener("submit", event => {
        if (!update()) return;
        event.preventDefault();
        input.focus();
    });
});

// Subcontractor documents (roadmap #101): the WSIB clearance's expiry follows the date obtained until the owner types
// one: the earlier of 90 days and the next 20th of February, May, August or November (SubcontractorDocuments.DefaultExpiry).
document.querySelectorAll("[data-expiry-rule=wsib_clearance]").forEach(expiry => {
    const obtained = expiry.form?.querySelector("[data-obtained]");
    if (!obtained) return;
    let typed = false;
    expiry.addEventListener("input", () => { typed = true; });
    obtained.addEventListener("change", () => {
        if (typed || !obtained.value) return;
        const [y, m, d] = obtained.value.split("-").map(Number);
        const start = Date.UTC(y, m - 1, d);
        const max = start + 90 * 86400000;
        const next = [y, y + 1].flatMap(year => [1, 4, 7, 10].map(month => Date.UTC(year, month, 20))).filter(t => t > start).sort((a, b) => a - b)[0];
        expiry.value = new Date(Math.min(next, max)).toISOString().slice(0, 10);
    });
});

// Subcontractors, "Add another document" (quality round 3): only the chosen kind's note shows under the list, and the
// name box only for "Other document" (it is needed then). Without script, every note and the box show.
document.querySelectorAll("[data-kind-select]").forEach(select => {
    const notes = document.getElementById(select.getAttribute("aria-describedby"));
    const labelBox = select.form?.querySelector("[data-kind-label]");
    const update = () => {
        notes?.querySelectorAll("[data-kind-about]").forEach(li => { li.hidden = li.dataset.kindAbout !== select.value; });
        if (labelBox) {
            labelBox.hidden = select.value !== "other";
            labelBox.querySelector("input")?.toggleAttribute("required", select.value === "other");
        }
    };
    select.addEventListener("change", update);
    update();
});

// Quality round 3: on the adopted policy, the first person's button says "Add and send to sign" when an email address
// is typed (the link is emailed at once) and "Add" while the box is empty (nothing is sent).
document.querySelectorAll("[data-add-send]").forEach(button => {
    const email = button.form?.querySelector("input[name=Email]");
    const text = button.querySelector("span");
    if (!email || !text) return;
    const update = () => { text.textContent = email.value.trim() ? button.dataset.sendLabel : button.dataset.addLabel; };
    email.addEventListener("input", update);
    update();
});

// Roadmap #87, slice E: a policy's form saves itself as the owner types (data-autosave: the address to post to), a
// moment after the last change, and when the page is left. The answers come back when the policy is opened again.
(() => {
    const form = document.querySelector("form[data-autosave]");
    if (!form || !window.fetch) return;
    const status = form.querySelector("[data-autosave-status]");
    let timer = 0, dirty = false;
    const save = keepalive => {
        if (!dirty) return;
        dirty = false;
        clearTimeout(timer);
        fetch(form.dataset.autosave, { method: "POST", body: new FormData(form), credentials: "same-origin", keepalive })
            .then(r => { if (r.ok && status) status.textContent = form.dataset.autosaveDone; })
            .catch(() => { dirty = true; });
    };
    const changed = () => { dirty = true; clearTimeout(timer); timer = setTimeout(() => save(false), 1500); };
    form.addEventListener("input", changed);
    form.addEventListener("change", changed);
    form.addEventListener("submit", () => { dirty = false; clearTimeout(timer); });
    document.addEventListener("visibilitychange", () => { if (document.visibilityState === "hidden") save(true); });
})();
