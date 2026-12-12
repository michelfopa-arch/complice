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
