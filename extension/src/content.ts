import { isVideoFullscreen } from "./detect";

let reported = false;

function send(on: boolean): void {
  try {
    const p = chrome.runtime.sendMessage({ type: "fs", on }) as Promise<unknown> | undefined;
    p?.catch?.(() => {});
  } catch {
    // extension context gone
  }
}

function onChange(): void {
  const el = document.fullscreenElement ?? (document as any).webkitFullscreenElement ?? null;
  if (el && isVideoFullscreen(el)) {
    reported = true;
    send(true);
  } else if (reported) {
    reported = false;
    send(false);
  }
}

document.addEventListener("fullscreenchange", onChange);
document.addEventListener("webkitfullscreenchange", onChange);
addEventListener("pagehide", () => {
  if (reported) {
    reported = false;
    send(false);
  }
});
