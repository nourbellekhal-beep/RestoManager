const sidebar = document.getElementById("sidebar");
const sidebarToggle = document.getElementById("sidebarToggle");
const sidebarBackdrop = document.getElementById("sidebarBackdrop");

function setSidebarOpen(isOpen) {
    sidebar?.classList.toggle("is-open", isOpen);
    sidebarBackdrop?.classList.toggle("is-visible", isOpen);
}

sidebarToggle?.addEventListener("click", () => {
    const isOpen = sidebar?.classList.contains("is-open") ?? false;
    setSidebarOpen(!isOpen);
});

sidebarBackdrop?.addEventListener("click", () => setSidebarOpen(false));
