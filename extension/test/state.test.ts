import { BlackoutState, parseFs } from "../src/state";

const k = BlackoutState.key;
const mk = () => new BlackoutState();

describe("BlackoutState", () => {
  it("auto on/off", () => {
    const s = mk();
    s.fs(k(1, 0), true);
    expect(s.desired).toBe(true);
    s.fs(k(1, 0), false);
    expect(s.desired).toBe(false);
  });
  it("two frames", () => {
    const s = mk();
    s.fs(k(1, 0), true);
    s.fs(k(1, 2), true);
    s.fs(k(1, 0), false);
    expect(s.desired).toBe(true);
    s.fs(k(1, 2), false);
    expect(s.desired).toBe(false);
  });
  it("manual off during fullscreen holds until fs ends; next fs is on", () => {
    const s = mk();
    s.fs(k(1, 0), true);
    s.toggle();
    expect(s.manual).toBe("forcedOff");
    expect(s.desired).toBe(false);
    s.fs(k(1, 0), false);
    expect(s.manual).toBe("none");
    s.fs(k(1, 0), true);
    expect(s.desired).toBe(true);
  });
  it("forcedOn without fullscreen, cleared by new fs", () => {
    const s = mk();
    s.toggle();
    expect(s.desired).toBe(true);
    s.fs(k(1, 0), true);
    expect(s.manual).toBe("none");
    expect(s.desired).toBe(true);
  });
  it("toggle twice", () => {
    const s = mk();
    s.toggle();
    s.toggle();
    expect(s.desired).toBe(false);
    expect(s.manual).toBe("forcedOff");
  });
  it("tab removed clears", () => {
    const s = mk();
    s.fs(k(1, 0), true);
    s.fs(k(1, 3), true);
    s.fs(k(2, 0), true);
    s.dropTab(1);
    expect(s.hasTab(1)).toBe(false);
    expect(s.desired).toBe(true);
    s.dropTab(2);
    expect(s.desired).toBe(false);
  });
  it("navigation clears", () => {
    const s = mk();
    s.fs(k(5, 0), true);
    if (s.hasTab(5)) s.dropTab(5);
    expect(s.desired).toBe(false);
  });
  it("parseFs", () => {
    expect(parseFs({ type: "fs", on: true })).toBe(true);
    expect(parseFs({ type: "fs", on: "x" })).toBe(null);
    expect(parseFs(null)).toBe(null);
  });
});
