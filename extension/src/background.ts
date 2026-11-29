import { BlackoutState, parseFs } from "./state";

const HOST = "dev.lobasso.lights_out";
const TITLE = "Lights Out";
const MISSING_TITLE = "Lights Out helper not installed — run install.ps1 from github.com/lucaslobasso/lights-out";

const state = new BlackoutState();
let port: chrome.runtime.Port | null = null;
let applied = false;
let notified = false;

function setBadge(text: string, color?: string): void {
  chrome.action.setBadgeText({ text });
  if (color) chrome.action.setBadgeBackgroundColor({ color });
}

function post(cmd: "on" | "off"): void {
  try {
    port?.postMessage({ cmd });
  } catch {
    // port died; onDisconnect handles it
  }
}

function looksMissing(msg: string): boolean {
  return /not found|forbidden|not installed|no such native|specified native messaging host|access to the specified/i.test(msg);
}

function markMissing(): void {
  setBadge("!", "#dc2626");
  chrome.action.setTitle({ title: MISSING_TITLE });
  void notifyOnce();
}

async function notifyOnce(): Promise<void> {
  try {
    const s = (chrome.storage as any)?.session;
    if (s) {
      const got = await s.get("notified");
      if (got?.notified) return;
      await s.set({ notified: true });
    } else {
      if (notified) return;
      notified = true;
    }
  } catch {
    if (notified) return;
    notified = true;
  }
  chrome.notifications.create({
    type: "basic",
    iconUrl: chrome.runtime.getURL("icons/icon-128.png"),
    title: TITLE,
    message: MISSING_TITLE,
  });
}

function onDisconnect(p: chrome.runtime.Port): void {
  if (p !== port) return;
  port = null;
  const err = (p as any).error?.message ?? chrome.runtime.lastError?.message ?? "";
  const unexpected = applied;
  applied = false;
  if (!unexpected) return;
  state.reset();
  if (looksMissing(String(err))) markMissing();
  else setBadge("");
}

function apply(): void {
  const want = state.desired;
  if (want === applied) return;
  if (want) {
    if (!port) {
      try {
        const p = chrome.runtime.connectNative(HOST);
        port = p;
        p.onDisconnect.addListener(() => onDisconnect(p));
        p.onMessage.addListener(() => {});
      } catch {
        port = null;
        state.reset();
        markMissing();
        return;
      }
    }
    applied = true;
    chrome.action.setTitle({ title: TITLE });
    setBadge("ON", "#111827");
    post("on");
  } else {
    applied = false;
    setBadge("");
    post("off");
    const p = port;
    port = null;
    try {
      p?.disconnect();
    } catch {
      // ignore
    }
  }
}

function update(fn: () => void): void {
  fn();
  apply();
}

chrome.runtime.onMessage.addListener((msg, sender) => {
  const on = parseFs(msg);
  if (on === null || sender.tab?.id === undefined || sender.frameId === undefined) return;
  const key = BlackoutState.key(sender.tab.id, sender.frameId);
  update(() => state.fs(key, on));
});

chrome.commands.onCommand.addListener((c) => {
  if (c === "toggle-blackout") update(() => state.toggle());
});
chrome.action.onClicked.addListener(() => update(() => state.toggle()));

chrome.tabs.onRemoved.addListener((tabId) => update(() => state.dropTab(tabId)));
chrome.tabs.onUpdated.addListener((tabId, info) => {
  if (info.status === "loading" && state.hasTab(tabId)) update(() => state.dropTab(tabId));
});
