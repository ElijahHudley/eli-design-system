// No dependencies. Theme picker, tabs, copy buttons, gallery filter.
const KEY = "se.theme";
const root = document.documentElement;

const setTheme = (id) => {
  root.dataset.theme = id;
  try { localStorage.setItem(KEY, id); } catch (e) { /* storage unavailable */ }
  document.querySelectorAll("[data-theme-btn]").forEach((b) =>
    b.setAttribute("aria-pressed", String(b.dataset.themeBtn === id)));
  const dark = ["midnight", "neutral-dark", "extremo-dark"].includes(id);
  document.querySelectorAll("[data-mark]").forEach((m) => { m.src = "assets/mark-" + (dark ? "dark" : "light") + ".svg"; });
  document.querySelectorAll("[data-hero]").forEach((img) => {
    img.src = img.dataset[dark ? "dark" : "light"];
  });
};

document.querySelectorAll("[data-theme-btn]").forEach((b) =>
  b.addEventListener("click", () => setTheme(b.dataset.themeBtn)));
setTheme(root.dataset.theme || "paper");

// Tabs (arrow keys, roving tabindex)
document.querySelectorAll("[data-tabs]").forEach((box) => {
  const tabs = [...box.querySelectorAll('[role="tab"]')];
  const select = (t) => {
    tabs.forEach((x) => {
      const on = x === t;
      x.setAttribute("aria-selected", String(on));
      x.tabIndex = on ? 0 : -1;
      box.querySelector("#" + x.getAttribute("aria-controls")).hidden = !on;
    });
  };
  tabs.forEach((t, i) => {
    t.addEventListener("click", () => select(t));
    t.addEventListener("keydown", (e) => {
      const n = { ArrowRight: i + 1, ArrowLeft: i - 1, Home: 0, End: tabs.length - 1 }[e.key];
      if (n === undefined) return;
      e.preventDefault();
      const next = tabs[(n + tabs.length) % tabs.length];
      next.focus();
      select(next);
    });
  });
});

// Copy buttons
document.querySelectorAll(".copy").forEach((btn) => {
  btn.addEventListener("click", async () => {
    const text = btn.parentElement.querySelector("pre").innerText;
    try {
      await navigator.clipboard.writeText(text);
      btn.textContent = "Copied";
    } catch (e) {
      btn.textContent = "Press Ctrl+C";
    }
    setTimeout(() => { btn.textContent = "Copy"; }, 1600);
  });
});

// Gallery
const gallery = document.querySelector("[data-gallery]");
if (gallery) {
  const figs = [...gallery.querySelectorAll("figure")];
  const count = document.querySelector("[data-count]");
  let group = "all";
  let query = "";
  let variant = "paper";
  const apply = () => {
    let n = 0;
    figs.forEach((f) => {
      const ok = (group === "all" || f.dataset.group === group) && f.dataset.name.toLowerCase().includes(query);
      f.hidden = !ok;
      if (ok) n += 1;
      const img = f.querySelector("img");
      const want = img.dataset[variant === "paper" ? "paper" : "extremo"];
      if (img.getAttribute("src") !== want) img.src = want;
    });
    count.textContent = n + " components";
  };
  document.querySelectorAll("[data-group-btn]").forEach((b) => b.addEventListener("click", () => {
    group = b.dataset.groupBtn;
    document.querySelectorAll("[data-group-btn]").forEach((x) => x.setAttribute("aria-pressed", String(x === b)));
    apply();
  }));
  document.querySelectorAll("[data-variant-btn]").forEach((b) => b.addEventListener("click", () => {
    variant = b.dataset.variantBtn;
    document.querySelectorAll("[data-variant-btn]").forEach((x) => x.setAttribute("aria-pressed", String(x === b)));
    apply();
  }));
  document.querySelector("[data-search]").addEventListener("input", (e) => { query = e.target.value.trim().toLowerCase(); apply(); });
  apply();
}
