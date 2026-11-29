export type Manual = "none" | "forcedOn" | "forcedOff";

export class BlackoutState {
  fsSources = new Set<string>();
  manual: Manual = "none";

  static key(tabId: number, frameId: number): string {
    return `${tabId}:${frameId}`;
  }

  get desired(): boolean {
    if (this.manual === "forcedOn") return true;
    if (this.manual === "forcedOff") return false;
    return this.fsSources.size > 0;
  }

  fs(key: string, on: boolean): void {
    if (on) {
      this.fsSources.add(key);
      this.manual = "none";
    } else {
      this.fsSources.delete(key);
      if (this.fsSources.size === 0) this.manual = "none";
    }
  }

  toggle(): void {
    this.manual = this.desired ? "forcedOff" : "forcedOn";
  }

  dropTab(tabId: number): void {
    const prefix = `${tabId}:`;
    for (const k of [...this.fsSources]) if (k.startsWith(prefix)) this.fsSources.delete(k);
    if (this.fsSources.size === 0 && this.manual === "forcedOff") this.manual = "none";
  }

  hasTab(tabId: number): boolean {
    const prefix = `${tabId}:`;
    for (const k of this.fsSources) if (k.startsWith(prefix)) return true;
    return false;
  }

  reset(): void {
    this.fsSources.clear();
    this.manual = "none";
  }
}

export function parseFs(msg: unknown): boolean | null {
  if (!msg || typeof msg !== "object") return null;
  const m = msg as { type?: unknown; on?: unknown };
  return m.type === "fs" && typeof m.on === "boolean" ? m.on : null;
}
