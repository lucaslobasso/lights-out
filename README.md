# Lights Out

[![CI](https://github.com/lucaslobasso/lights-out/actions/workflows/ci.yml/badge.svg)](https://github.com/lucaslobasso/lights-out/actions/workflows/ci.yml)
[![Release](https://img.shields.io/github/v/release/lucaslobasso/lights-out)](https://github.com/lucaslobasso/lights-out/releases)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE)
[![Platform](https://img.shields.io/badge/platform-Windows%2010%20%7C%2011-lightgrey.svg)](#requirements)

A browser extension plus a tiny Windows helper that blacks out your other monitors while a video is fullscreen, and brings them back when it ends.

- **No flicker.** It covers the other monitors with a black window instead of disabling them (Win+P), so the display layout never changes and your windows stay where they are.
- **Never steals focus.** The black window sits on top, ignores clicks and hides the cursor.
- **Manual toggle.** `Alt+Shift+B` or the toolbar button turns the blackout on or off, for example to light the other monitor again during a fullscreen video.
- **Cleans up after itself.** No service, no autostart. If the browser closes or crashes, the helper exits and the blackout goes away.

Works in Firefox/Zen and Chrome/Edge/Brave.

**[Requirements](#requirements) · [Install](#install) · [Usage](#usage) · [How it works](#how-it-works) · [Troubleshooting](#troubleshooting) · [Limitations](#limitations) · [Uninstall](#uninstall) · [Build from source](#build-from-source) · [Privacy](#privacy)**

## Requirements

- Windows 10 or 11 (the helper is Windows-only).
- Firefox, Zen, LibreWolf, Floorp, Chrome, Edge or Brave.
- No admin rights needed.

## Install

Two steps: the helper, then the extension.

**1. The helper.** Download `LightsOut.Host.exe` and `install.ps1` from the [latest release](https://github.com/lucaslobasso/lights-out/releases/latest) into the same folder, then run:

```powershell
powershell -ExecutionPolicy Bypass -File install.ps1 -Exe .\LightsOut.Host.exe
```

Or from a clone, with the .NET SDK installed (it builds the helper for you):

```powershell
git clone https://github.com/lucaslobasso/lights-out
cd lights-out
.\install.ps1
```

This copies the helper to `%LOCALAPPDATA%\LightsOut\` and registers it for Firefox, Zen, LibreWolf, Floorp, Chrome, Edge and Brave (current user only).

**2. The extension.** Unzip the release zip for your browser, or build it ([Build from source](#build-from-source)).

- **Firefox / Zen:** `about:debugging#/runtime/this-firefox` -> Load Temporary Add-on -> select `extension/dist/firefox/manifest.json`. Temporary add-ons vanish on restart; release Firefox cannot install unsigned add-ons, so an AMO listing is coming.
- **Chrome / Edge / Brave:** `chrome://extensions` -> enable Developer mode -> Load unpacked -> select `extension/dist/chrome` (or the unzipped release zip). The extension id is fixed, so it matches the registered helper.

## Usage

Play a video and go fullscreen. Every other monitor goes black; the monitor with the fullscreen window stays lit. Leave fullscreen and they come back.

- `Alt+Shift+B` or a click on the toolbar button toggles the blackout by hand: turn the other monitor back on during a fullscreen video, or black it out without fullscreen.
- Change the shortcut in Firefox at `about:addons` -> gear -> Manage Extension Shortcuts, or in Chrome at `chrome://extensions/shortcuts`.

## How it works

- A content script watches the Fullscreen API on the page, including videos inside iframes (embeds), and tells the background script when it starts or ends.
- The background script sends on/off commands to the helper over native messaging (`dev.lobasso.lights_out`). The browser starts the helper only when needed.
- The helper opens one black, topmost window per monitor except the one holding the foreground window. Clicking it does nothing.
- When the browser's connection closes, the helper exits and the windows disappear.

## Troubleshooting

- **Red "!" badge on the toolbar button.** The browser cannot find the helper. Run `install.ps1` (step 1) and restart the browser.
- **Nothing happens in fullscreen.** Check that the extension is loaded and the badge is not red. Temporary Firefox add-ons must be loaded again after a restart.
- **"Running scripts is disabled on this system".** Use the `powershell -ExecutionPolicy Bypass -File ...` form shown above.

## Limitations

- Only HTML5 video fullscreen (the Fullscreen API) triggers it. F11 browser fullscreen without a video does not; use `Alt+Shift+B`.
- Windows only.

## Uninstall

```powershell
powershell -ExecutionPolicy Bypass -File uninstall.ps1
```

This removes the helper and every registry entry it added. Then remove the extension from your browser.

## Build from source

```powershell
cd extension
npm ci
npm run build        # extension/dist/chrome and extension/dist/firefox
npm test             # vitest
npm run typecheck
npm run lint:firefox
npm run zip          # extension/web-ext-artifacts/lights-out-<browser>-<version>.zip
```

The helper needs the .NET 11 SDK:

```powershell
dotnet publish host/LightsOut.Host.csproj -c Release -r win-x64 -o publish
```

## Privacy

Nothing is collected or sent anywhere. See [PRIVACY.md](PRIVACY.md).

## License

[MIT](LICENSE) © Lucas Lobasso
