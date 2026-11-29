import { isVideoFullscreen } from "../src/detect";

describe("isVideoFullscreen", () => {
  it("video element", () => expect(isVideoFullscreen(document.createElement("video"))).toBe(true));
  it("div with video", () => {
    const d = document.createElement("div");
    d.innerHTML = "<section><video></video></section>";
    expect(isVideoFullscreen(d)).toBe(true);
  });
  it("div with video in shadow root", () => {
    const d = document.createElement("div");
    d.attachShadow({ mode: "open" }).innerHTML = "<video></video>";
    expect(isVideoFullscreen(d)).toBe(true);
  });
  it("div without video", () => expect(isVideoFullscreen(document.createElement("div"))).toBe(false));
  it("iframe", () => expect(isVideoFullscreen(document.createElement("iframe"))).toBe(false));
  it("null", () => expect(isVideoFullscreen(null)).toBe(false));
});
