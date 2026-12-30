/*
 * Uploads ticket attachments from the ticket SmartDrawer, then reloads the drawer.
 * Loaded in the layout and delegated on document, because drawer content is injected with innerHTML.
 */
(function () {
    "use strict";

    function notify(type, message) {
        if (window.toastr?.[type]) window.toastr[type](message);
    }

    async function upload(form, file) {
        if (file.size > Number(form.dataset.maxBytes)) {
            return { success: false, message: "حجم الملف أكبر من المسموح." };
        }

        const data = new FormData();
        data.append("ticketId", form.elements.ticketId.value);
        data.append("file", file);

        // antiforgery.js adds the request verification token.
        const response = await fetch(form.action, {
            method: "POST",
            body: data,
            credentials: "same-origin",
            headers: { "X-Requested-With": "XMLHttpRequest", "Accept": "application/json" }
        });

        if (response.status === 401) return { expired: true };
        if (!response.ok || !response.headers.get("content-type")?.includes("application/json")) {
            return { success: false, message: "تعذر رفع الملف." };
        }
        return response.json();
    }

    document.addEventListener("change", async event => {
        const input = event.target;
        const form = input instanceof HTMLInputElement && input.type === "file"
            ? input.closest("[data-ticket-attachment-form]")
            : null;
        if (!form || !input.files.length) return;

        const files = Array.from(input.files);
        const label = form.querySelector("[data-upload-label]");
        const labelText = label.textContent;
        let uploaded = 0;

        input.disabled = true;
        form.classList.add("is-busy");

        for (const [index, file] of files.entries()) {
            label.textContent = files.length > 1
                ? `جاري الرفع ${index + 1} من ${files.length}...`
                : "جاري الرفع...";

            let result;
            try {
                result = await upload(form, file);
            } catch (error) {
                console.error("Ticket attachment upload failed:", error);
                result = { success: false, message: "تعذر رفع الملف." };
            }

            if (result.expired) {
                window.location.reload();
                return;
            }

            if (result.success) uploaded++;
            else notify("error", `${file.name}: ${result.message}`);
        }

        if (uploaded) notify("success", uploaded === 1 ? "تم رفع المرفق بنجاح" : `تم رفع المرفقات (${uploaded})`);

        input.value = "";
        input.disabled = false;
        form.classList.remove("is-busy");
        label.textContent = labelText;

        // Skip the reload when the user closed the drawer or opened another ticket meanwhile.
        const drawer = form.closest("[data-sf-drawer]");
        if (!uploaded || !form.isConnected || !drawer || !window.SmartDrawer.isOpen(drawer)) return;

        await window.SmartDrawer.openRemote(
            drawer, "/Ticket/TicketDrawer/" + form.elements.ticketId.value, form.dataset.ticketNo);
        drawer.querySelector("[data-td-attachments]")?.scrollIntoView({ block: "center" });
    });
})();
