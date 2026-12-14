const padding = 10;
const gap = 8;
const anchors = '[data-tooltip]:not([data-tooltip=""]), .tooltip-anchor, [data-codex-tooltip]';
const directions = {
  up: ["up", "down", "right", "left"],
  down: ["down", "up", "right", "left"],
  left: ["left", "right", "up", "down"],
  right: ["right", "left", "up", "down"],
};
const cards = new Map();

let bubble = null;
let anchor = null;
let focused = false;
let pointerX = null;
let describedBy = null;
let watch = 0;
let card = null;
let cardKey = null;

export function start(element) {
  bubble = element;
  const options = { capture: true, passive: true };
  document.addEventListener("pointerover", onPointerOver, options);
  document.addEventListener("pointerout", onPointerOut, options);
  document.addEventListener("pointerdown", onPointerDown, options);
  document.addEventListener("focusin", onFocusIn, options);
  document.addEventListener("focusout", onFocusOut, options);
  document.addEventListener("keydown", onKeyDown, options);
  document.addEventListener("scroll", hide, options);
  window.addEventListener("resize", hide, options);
  return {
    dispose() {
      hide();
      document.removeEventListener("pointerover", onPointerOver, options);
      document.removeEventListener("pointerout", onPointerOut, options);
      document.removeEventListener("pointerdown", onPointerDown, options);
      document.removeEventListener("focusin", onFocusIn, options);
      document.removeEventListener("focusout", onFocusOut, options);
      document.removeEventListener("keydown", onKeyDown, options);
      document.removeEventListener("scroll", hide, options);
      window.removeEventListener("resize", hide, options);
      if (bubble === element) bubble = null;
    },
  };
}

const anchorOf = (target) => (target instanceof Element ? target.closest(anchors) : null);

const codexKey = (element) => (element.dataset.codexTooltip ? `${element.dataset.codexTooltip} ${element.dataset.codexRequest ?? ""}` : null);

const hasTooltip = (element) => element.classList.contains("tooltip-anchor") || Boolean(element.dataset.tooltip) || Boolean(element.dataset.codexTooltip);

function onPointerOver(event) {
  if (event.pointerType === "touch") return;
  const next = anchorOf(event.target);
  if (next !== anchor) next ? show(next, event.clientX) : hide();
}

function onPointerOut(event) {
  if (event.pointerType !== "touch" && event.relatedTarget === null && !focused) hide();
}

function onPointerDown(event) {
  const next = event.pointerType === "touch" ? anchorOf(event.target) : null;
  if (next && next !== anchor) show(next, event.clientX);
  else hide();
}

function onFocusIn(event) {
  if (!(event.target instanceof Element) || !event.target.matches(":focus-visible")) return;
  const next = anchorOf(event.target);
  if (next) show(next, null);
}

function onFocusOut() {
  if (focused) hide();
}

function onKeyDown(event) {
  if (event.key === "Escape") hide();
}

function show(next, x) {
  if (!bubble) return;
  hide();
  anchor = next;
  focused = x === null;
  pointerX = x;
  fill();
  describedBy = anchor.getAttribute("aria-describedby");
  if (describedBy === null) anchor.setAttribute("aria-describedby", bubble.id);
  reveal();
  ask();
  watch = setInterval(() => {
    if (!anchor.isConnected || !hasTooltip(anchor)) hide();
    else {
      ask();
      if (fill()) reveal();
    }
  }, 250);
}

function reveal() {
  bubble.hidden = card === null && bubble.childNodes.length === 0;
  if (!bubble.hidden) place();
}

function hide() {
  clearInterval(watch);
  if (anchor && describedBy === null) anchor.removeAttribute("aria-describedby");
  anchor = null;
  focused = false;
  card = null;
  cardKey = null;
  if (!bubble) return;
  bubble.hidden = true;
  delete bubble.dataset.html;
  bubble.classList.remove("rich", "codex");
  bubble.replaceChildren();
}

function fill() {
  if (card !== null) return false;
  const content = anchor.querySelector(":scope > .tooltip-content");
  if (content) {
    if (bubble.dataset.html === content.innerHTML) return false;
    bubble.dataset.html = content.innerHTML;
    bubble.classList.add("rich");
    bubble.replaceChildren(...[...content.childNodes].map((node) => node.cloneNode(true)));
    return true;
  }
  const text = anchor.dataset.tooltip ?? "";
  if (!bubble.classList.contains("rich") && bubble.textContent === text) return false;
  delete bubble.dataset.html;
  bubble.classList.remove("rich");
  bubble.textContent = text;
  return true;
}

function ask() {
  const key = codexKey(anchor);
  if (key === cardKey) return;
  cardKey = key;
  if (key === null) {
    card = null;
    bubble.classList.remove("codex");
    fill();
    reveal();
    return;
  }
  const target = anchor;
  cardFor(target.dataset.codexTooltip, target.dataset.codexRequest ?? "{}").then((html) => {
    if (html !== null && anchor === target && cardKey === key) paint(html);
  });
}

async function cardFor(address, request) {
  const key = `${address} ${request}`;
  if (cards.has(key)) return cards.get(key);
  try {
    const response = await fetch(address, {
      method: "QUERY",
      headers: { accept: "text/html", "content-type": "application/json" },
      body: request,
    });
    if (!response.ok) return null;
    const html = rebase(await response.text(), new URL(address).origin);
    cards.set(key, html);
    return html;
  } catch {
    return null;
  }
}

function rebase(html, origin) {
  return html
    .replace(/url\((\s*['"]?)\/(?!\/)/g, (_, quote) => `url(${quote}${origin}/`)
    .replace(/\s(src|href)=(["'])\/(?!\/)/g, (_, name, quote) => ` ${name}=${quote}${origin}/`);
}

function paint(html) {
  card = html;
  delete bubble.dataset.html;
  bubble.classList.remove("rich");
  bubble.classList.add("codex");
  const host = document.createElement("div");
  host.attachShadow({ mode: "open" }).innerHTML = html;
  bubble.replaceChildren(host);
  for (const image of host.shadowRoot.querySelectorAll("img")) {
    image.addEventListener("load", () => anchor && card === html && place(), { once: true });
  }
  reveal();
}

function rectOf(element) {
  if (!element.classList.contains("tooltip-anchor") || !element.firstChild) return element.getBoundingClientRect();
  const range = document.createRange();
  range.setStartBefore(element.firstChild);
  range.setEndBefore(element.querySelector(":scope > .tooltip-content") ?? element.lastChild);
  return range.getBoundingClientRect();
}

const clamp = (value, min, max) => Math.max(min, Math.min(value, max));

function place() {
  const rect = rectOf(anchor);
  const width = bubble.offsetWidth;
  const height = bubble.offsetHeight;
  const windowWidth = document.documentElement.clientWidth;
  const windowHeight = document.documentElement.clientHeight;
  const room = {
    up: rect.top - gap - padding >= height,
    down: windowHeight - rect.bottom - gap - padding >= height,
    left: rect.left - gap - padding >= width,
    right: windowWidth - rect.right - gap - padding >= width,
  };
  const preferred = directions[anchor.dataset.tooltipDirection] ? anchor.dataset.tooltipDirection : "down";
  const side = directions[preferred].find((s) => room[s]) ?? preferred;
  let left;
  let top;
  let arrow;
  if (side === "up" || side === "down") {
    const centre = pointerX !== null && rect.width > width ? clamp(pointerX, rect.left, rect.right) : rect.left + rect.width / 2;
    left = clamp(centre - width / 2, padding, windowWidth - padding - width);
    top = side === "up" ? rect.top - gap - height : rect.bottom + gap;
    arrow = clamp(centre - left, 12, width - 12);
  } else {
    top = clamp(rect.top + rect.height / 2 - height / 2, padding, windowHeight - padding - height);
    left = side === "left" ? rect.left - gap - width : rect.right + gap;
    arrow = clamp(rect.top + rect.height / 2 - top, 12, height - 12);
  }
  bubble.style.left = `${Math.round(left)}px`;
  bubble.style.top = `${Math.round(top)}px`;
  bubble.style.setProperty("--arrow", `${Math.round(arrow)}px`);
  bubble.dataset.side = side;
}
