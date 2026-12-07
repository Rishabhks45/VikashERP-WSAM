const initialized = new WeakSet();

export function setOpen(dialog, open) {
    if (!initialized.has(dialog)) {
        dialog.addEventListener("cancel", event => event.preventDefault());
        initialized.add(dialog);
    }
    if (open && !dialog.open) dialog.showModal();
    if (!open && dialog.open) dialog.close();
}
