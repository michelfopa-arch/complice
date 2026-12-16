// A policy that is a PDF (roadmap #109): every page drawn with PDF.js (served from this site) at the width of its box,
// on a phone too. No inline script or style (content security policy). Without script, or when drawing fails, the
// link to the file stays. The same code as the contract signing page (js/contract-sign.js).
import * as pdfjs from "/lib/pdfjs/pdf.min.mjs";

pdfjs.GlobalWorkerOptions.workerSrc = "/lib/pdfjs/pdf.worker.min.mjs";

for (const root of document.querySelectorAll("[data-pdf-view]")) {
    if (root.dataset.started) continue;
    root.dataset.started = "1";
    render(root).catch(() => {
        root.querySelectorAll("[data-render-failed]").forEach(e => { e.hidden = false; });
    });
}

async function render(root) {
    const holder = root.querySelector("[data-pdf-pages]");
    const label = (n, total) => (root.dataset.msgPage || "").replace("{0}", n).replace("{1}", total);
    const pdf = await pdfjs.getDocument({
        url: root.dataset.fileUrl,
        isEvalSupported: false,
        standardFontDataUrl: "/lib/pdfjs/standard_fonts/",
        withCredentials: true,
    }).promise;
    const total = pdf.numPages;
    for (let number = 1; number <= total; number++) {
        const page = await pdf.getPage(number);
        const box = document.createElement("div");
        box.className = "pdf-view-page";
        box.dataset.page = String(number);
        holder.appendChild(box);
        const width = box.clientWidth || holder.clientWidth || 360;
        const base = page.getViewport({ scale: 1 });
        const ratio = Math.min(window.devicePixelRatio || 1, 2);
        const viewport = page.getViewport({ scale: (width / base.width) * ratio });
        const canvas = document.createElement("canvas");
        canvas.width = Math.floor(viewport.width);
        canvas.height = Math.floor(viewport.height);
        canvas.setAttribute("role", "img");
        canvas.setAttribute("aria-label", label(number, total));
        await page.render({ canvas, canvasContext: canvas.getContext("2d"), viewport }).promise;
        box.replaceChildren(canvas);
    }
    root.dataset.rendered = "1";
}
