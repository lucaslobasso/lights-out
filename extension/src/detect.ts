export function isVideoFullscreen(el: Element | null): boolean {
  if (!el) return false;
  const tag = el.tagName;
  if (tag === "VIDEO") return true;
  if (tag === "IFRAME") return false;
  if (el.querySelector("video")) return true;
  return !!el.shadowRoot?.querySelector("video");
}
