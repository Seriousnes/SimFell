// The outline of a sim's report (SimJobResult): a click on one of its links opens the linked section and scrolls to it, in
// place of the page's anchor, since the desktop app has no router. A saved report has the anchor alone.
export function attach(report) {
  report.addEventListener("click", (event) => {
    const link = event.target.closest("a[data-outline]");
    if (!link || !report.contains(link)) return;
    const section = document.getElementById(link.getAttribute("href").slice(1));
    if (!section) return;
    event.preventDefault();
    if (section.tagName === "DETAILS") section.open = true;
    section.scrollIntoView({ behavior: "smooth", block: "start" });
  });
}