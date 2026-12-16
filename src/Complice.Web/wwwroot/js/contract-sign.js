// Contract signing page (roadmap #102): shows the PDF page by page (PDF.js, served from this site), takes the
// initials once (drawn with signature_pad, or typed), records "I initial this page" for each page, then the drawn or
// typed signature. No inline script or style (content security policy): sizes are set through the CSS object model.
import * as pdfjs from "/lib/pdfjs/pdf.min.mjs";

const root = document.querySelector("[data-contract-sign]");
if (root) start(root);

function start(root) {
    const pageCount = Number(root.dataset.pageCount);
    const done = new Set((root.dataset.initialled || "").split(",").filter(Boolean).map(Number));
    const token = root.querySelector("input[name=__RequestVerificationToken]")?.value
        ?? document.querySelector("input[name=__RequestVerificationToken]")?.value ?? "";
    const text = (key, ...values) => (root.dataset[key] || "").replace(/\{(\d)\}/g, (_, i) => values[Number(i)] ?? "");
    root.querySelectorAll("[data-needs-script]").forEach(e => { e.hidden = false; });
    root.querySelectorAll("[data-without-script]").forEach(e => { e.hidden = true; });

    // ---- Drawing pads (signature_pad) -------------------------------------------------------------------------------
    function pad(canvas) {
        const sp = new window.SignaturePad(canvas, { minWidth: 0.8, maxWidth: 2.6, penColor: "#10243e" });
        const fit = () => {
            const data = sp.toData();
            const ratio = Math.min(Math.max(window.devicePixelRatio || 1, 1), 2);
            const width = canvas.offsetWidth, height = canvas.offsetHeight;
            if (!width || !height) return;
            canvas.width = width * ratio;
            canvas.height = height * ratio;
            canvas.getContext("2d").scale(ratio, ratio);
            sp.clear();
            if (data.length) sp.fromData(data);
        };
        fit();
        let last = canvas.offsetWidth;
        window.addEventListener("resize", () => { if (canvas.offsetWidth !== last) { last = canvas.offsetWidth; fit(); } });
        return { sp, fit };
    }

    // A "Draw" / "Type" choice: shows the pad or the text box.
    function methodSwitch(scope, name, onChange) {
        const radios = scope.querySelectorAll(`input[name=${name}]`);
        const update = () => {
            const typed = scope.querySelector(`input[name=${name}]:checked`)?.value === "typed";
            scope.querySelectorAll("[data-when=drawn]").forEach(e => { e.hidden = typed; });
            scope.querySelectorAll("[data-when=typed]").forEach(e => { e.hidden = !typed; });
            onChange?.(typed);
        };
        radios.forEach(r => r.addEventListener("change", update));
        update();
        return () => scope.querySelector(`input[name=${name}]:checked`)?.value === "typed";
    }

    // ---- Initials -----------------------------------------------------------------------------------------------------
    const initialsStep = root.querySelector("[data-initials-step]");
    let initials = null;   // { method, dataUrl, strokes, text } once ready
    let initialsPad = null;
    if (initialsStep) {
        const canvas = initialsStep.querySelector("canvas[data-pad]");
        let typedChosen = () => false;
        typedChosen = methodSwitch(initialsStep, "InitialsMethod", typed => { if (!typed && initialsPad) initialsPad.fit(); });
        initialsPad = pad(canvas);
        const error = initialsStep.querySelector("[data-initials-error]");
        const ready = initialsStep.querySelector("[data-initials-ready]");
        const preview = initialsStep.querySelector("[data-initials-preview]");
        const editor = initialsStep.querySelector("[data-initials-editor]");
        initialsStep.querySelector("[data-clear]")?.addEventListener("click", () => initialsPad.sp.clear());
        ready.addEventListener("click", () => {
            error.textContent = "";
            if (typedChosen()) {
                const value = initialsStep.querySelector("input[name=InitialsText]").value.trim();
                if (!value) { error.textContent = root.dataset.msgInitialsEmpty; return; }
                initials = { method: "typed", text: value };
                preview.querySelector("[data-preview-text]").textContent = value;
                preview.querySelector("img").hidden = true;
            } else {
                if (initialsPad.sp.isEmpty()) { error.textContent = root.dataset.msgInitialsEmpty; return; }
                initials = { method: "drawn", dataUrl: initialsPad.sp.toDataURL("image/png"), strokes: JSON.stringify(initialsPad.sp.toData()) };
                const img = preview.querySelector("img");
                img.src = initials.dataUrl;
                img.hidden = false;
                preview.querySelector("[data-preview-text]").textContent = "";
            }
            editor.hidden = true;
            preview.hidden = false;
            refreshButtons();
            root.querySelector("[data-page]")?.scrollIntoView({ behavior: "smooth", block: "start" });
        });
        preview.querySelector("[data-initials-change]")?.addEventListener("click", () => {
            initials = null;
            preview.hidden = true;
            editor.hidden = false;
            initialsPad.fit();
            refreshButtons();
        });
    }

    // ---- Pages ----------------------------------------------------------------------------------------------------------
    const seen = new Set();
    const progress = root.querySelector("[data-initial-progress]");
    function refreshButtons() {
        root.querySelectorAll("[data-initial-page]").forEach(button => {
            const page = Number(button.dataset.initialPage);
            button.hidden = done.has(page);
            button.disabled = !initials || !seen.has(page) || button.dataset.busy === "1";
            button.title = !initials ? root.dataset.msgInitialsFirst : !seen.has(page) ? root.dataset.msgScroll : "";
        });
        root.querySelectorAll("[data-page]").forEach(section => {
            const page = Number(section.dataset.page);
            section.querySelector("[data-initialled-note]").hidden = !done.has(page);
            section.classList.toggle("is-initialled", done.has(page));
        });
        if (progress) {
            progress.querySelector("[data-progress-text]").textContent = text("msgProgress", done.size, pageCount);
            progress.querySelector("progress").value = done.size;
        }
        const all = done.size >= pageCount;
        root.querySelectorAll("[data-when-all-initialled]").forEach(e => { e.hidden = !all; });
        root.querySelectorAll("[data-until-all-initialled]").forEach(e => { e.hidden = all; });
        const submit = root.querySelector("[data-sign-submit]");
        if (submit) submit.disabled = !all;
        if (initialsStep && all) initialsStep.hidden = true;
    }

    // A page's "I initial this page" button is offered once the bottom of the page was on screen.
    const observer = "IntersectionObserver" in window
        ? new IntersectionObserver(entries => entries.forEach(entry => {
            if (!entry.isIntersecting) return;
            seen.add(Number(entry.target.closest("[data-page]").dataset.page));
            observer.unobserve(entry.target);
            refreshButtons();
        }), { threshold: 0.5 })
        : null;
    root.querySelectorAll("[data-page-foot]").forEach(foot => {
        if (observer) observer.observe(foot); else seen.add(Number(foot.closest("[data-page]").dataset.page));
    });

    root.querySelectorAll("[data-initial-page]").forEach(button => button.addEventListener("click", async () => {
        if (!initials) return;
        const page = Number(button.dataset.initialPage);
        const section = button.closest("[data-page]");
        const error = section.querySelector("[data-page-error]");
        error.textContent = "";
        button.dataset.busy = "1";
        refreshButtons();
        const form = new FormData();
        form.append("page", String(page));
        form.append("method", initials.method);
        if (initials.method === "drawn") { form.append("dataUrl", initials.dataUrl); form.append("strokes", initials.strokes); }
        else form.append("text", initials.text);
        try {
            const response = await fetch(root.dataset.initialUrl, { method: "POST", body: form, headers: { RequestVerificationToken: token }, credentials: "same-origin" });
            const answer = await response.json().catch(() => ({}));
            if (response.ok && answer.ok) {
                done.add(page);
                section.querySelector("[data-initialled-time]").textContent = answer.at || "";
                const next = root.querySelector(`[data-page="${page + 1}"]`);
                if (next && !done.has(page + 1)) next.scrollIntoView({ behavior: "smooth", block: "start" });
                else if (done.size >= pageCount) root.querySelector("[data-sign-form]")?.scrollIntoView({ behavior: "smooth", block: "start" });
            } else {
                error.textContent = answer.error || root.dataset.msgFailed;
            }
        } catch {
            error.textContent = root.dataset.msgFailed;
        } finally {
            delete button.dataset.busy;
            refreshButtons();
        }
    }));

    // ---- Signature ------------------------------------------------------------------------------------------------------
    const signForm = root.querySelector("[data-sign-form]");
    if (signForm) {
        const canvas = signForm.querySelector("canvas[data-pad]");
        let signaturePad = null;
        const typedChosen = methodSwitch(signForm, "SignatureMethod", typed => { if (!typed && signaturePad) signaturePad.fit(); });
        signaturePad = pad(canvas);
        signForm.querySelector("[data-clear]")?.addEventListener("click", () => signaturePad.sp.clear());
        signForm.addEventListener("submit", event => {
            const error = signForm.querySelector("[data-signature-error]");
            if (typedChosen()) {
                signForm.querySelector("input[name=SignatureDataUrl]").value = "";
                signForm.querySelector("input[name=SignatureStrokes]").value = "";
                return;
            }
            if (signaturePad.sp.isEmpty()) {
                event.preventDefault();
                error.textContent = root.dataset.msgSignatureEmpty;
                canvas.focus();
                return;
            }
            signForm.querySelector("input[name=SignatureDataUrl]").value = signaturePad.sp.toDataURL("image/png");
            signForm.querySelector("input[name=SignatureStrokes]").value = JSON.stringify(signaturePad.sp.toData());
        });
    }

    refreshButtons();
    render(root).catch(() => {
        root.querySelectorAll("[data-render-failed]").forEach(e => { e.hidden = false; });
    });

    // ---- PDF.js -----------------------------------------------------------------------------------------------------------
    async function render(root) {
        pdfjs.GlobalWorkerOptions.workerSrc = "/lib/pdfjs/pdf.worker.min.mjs";
        const pdf = await pdfjs.getDocument({
            url: root.dataset.fileUrl,
            isEvalSupported: false,
            standardFontDataUrl: "/lib/pdfjs/standard_fonts/",
            withCredentials: true,
        }).promise;
        for (let number = 1; number <= Math.min(pdf.numPages, pageCount); number++) {
            const holder = root.querySelector(`[data-page="${number}"] [data-canvas-holder]`);
            if (!holder) continue;
            const page = await pdf.getPage(number);
            const draw = async () => {
                const width = holder.clientWidth || 360;
                const base = page.getViewport({ scale: 1 });
                const scale = width / base.width;
                const ratio = Math.min(window.devicePixelRatio || 1, 2);
                const viewport = page.getViewport({ scale: scale * ratio });
                const canvas = document.createElement("canvas");
                canvas.width = Math.floor(viewport.width);
                canvas.height = Math.floor(viewport.height);
                canvas.setAttribute("role", "img");
                canvas.setAttribute("aria-label", text("msgPage", number, pageCount));
                await page.render({ canvas, canvasContext: canvas.getContext("2d"), viewport }).promise;
                holder.replaceChildren(canvas);
            };
            await draw();
            holder.closest("[data-page]").dataset.rendered = "1";
        }
        root.dataset.rendered = "1";
    }
}
