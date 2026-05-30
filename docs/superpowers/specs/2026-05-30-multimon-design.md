# Multimon — Design (v1)

**Date:** 2026-05-30
**Status:** Approved (design phase)

## Summary

Multimon is a Windows tool for saving and instantly switching between multi-monitor
layouts. It is a clean, from-scratch successor to the SourceForge "MonitorSwitcher"
project: same core capability, modern architecture, and room to grow.

The v1 goal is **parity** with the original's functionality under a clean, SOLID,
performance-first architecture. New features come later:

- **v2:** visual screen picker (drag/arrange monitors in the editor).
- **v3:** per-profile audio output device switching.

This document covers v1 only; v2/v3 are noted where they plug in.

## Goals & constraints

- **Light and fast.** The resident/background path (hotkey or CLI → switch displays)
  must be minimal and must never load the WPF UI.
- **Clean architecture.** No god files. SOLID/DRY. The domain is pure and testable;
  Windows interop is isolated behind interfaces.
- **Own product.** New name (Multimon), own license/branding, own clean profile format.
- **Reuse the hard, hardware-tested parts.** Port the Windows CCD interop and the
  adapter-ID matching heuristics from the already-modernized .NET 8 fork rather than
  rewriting them. (A full custom rewrite of the interop is an explicit future option —
  the architecture keeps it a drop-in swap.)

## Key decisions

| Decision | Choice |
|---|---|
| v1 scope | Parity (display profiles, tray, hotkeys) under clean architecture |
| UI framework | WPF (MVVM) for the editor; engine is UI-free |
| Target framework | `net8.0` (Core) / `net8.0-windows` (the rest) — installed LTS SDK |
| Profile format | JSON, Multimon's own storage location (clean break, no legacy import) |
| Distribution | Self-contained, single-file, ReadyToRun exes + run-at-startup toggle |
| Background model | Headless CLI + resident tray listener; editor UI opened on demand |
| CCD interop | Ported from the fork, kept behind `IDisplayProfileService` (MPL per-file) |

## Architecture

Three thin entry points share one UI-free engine. The hot path
(hotkey/CLI → switch) flows entry point → Core interface → Platform → Windows API and
never touches WPF.

```
Multimon.sln
├─ src/
│  ├─ Multimon.Core/              # net8.0  — pure domain + interfaces (no Windows, no UI)
│  ├─ Multimon.Platform.Windows/  # net8.0-windows — interop impls (CCD port = MPL)
│  ├─ Multimon.Tray/              # net8.0-windows WPF — resident tray + hotkeys + editor windows
│  └─ Multimon.Cli/               # net8.0-windows — headless `multimon --apply "<name>"`
└─ tests/
   └─ Multimon.Core.Tests/        # xUnit — domain logic with fake services
```

- **Entry points are thin** (no business logic):
  - `Multimon.Cli` — headless, engine-only, zero WPF. For scripts / Task Scheduler / Stream Deck.
  - `Multimon.Tray` — lean tray icon + global hotkey listener; on trigger calls the engine.
    Hosts the editor windows, created lazily and disposed on close.
  - Editor UI — WPF windows inside `Multimon.Tray`, loaded only when opened. v2 picker /
    v3 audio config live here.
- **`Multimon.Core`** (pure C#): profile model, the service interfaces, and `ProfileManager`
  orchestration. Fully unit-testable without hardware. Stays plain `net8.0` so nothing
  Windows/UI can leak into the domain.
- **`Multimon.Platform.Windows`**: implementations, including the ported CCD interop
  (the P/Invoke layer + adapter-ID matching heuristics) quarantined behind
  `IDisplayProfileService`. These ported files retain their MPL 2.0 headers.

### Why the CCD interop is reused, not rewritten

"CCD" (Connecting and Configuring Displays) is the Windows API
(`QueryDisplayConfig` / `SetDisplayConfig` / `DisplayConfigGetDeviceInfo`) for reading and
applying the full monitor layout. Two ported pieces:

1. **P/Invoke layer** (~580 lines of structs/enums/`DllImport`) — tedious, exact, and
   already hardware-tested in the fork.
2. **Adapter-ID matching heuristics** — the genuinely hard part. A GPU output's adapter
   LUID changes across reboots/driver updates, so a saved profile's IDs go stale. The
   ported multi-pass logic re-matches saved monitors to current ones using stable IDs and
   EDID friendly-name/device-path, falling back through strategies until apply succeeds.

Both sit behind `IDisplayProfileService`, so the domain/UI/CLI/tests never see a struct or
a `DllImport`. A future full-custom rewrite replaces one class with no ripple elsewhere.

## Components

### Profile model & storage

- Profiles: `%AppData%\Multimon\profiles\<name>.json`
- App settings: `%AppData%\Multimon\settings.json`
- Logs: `%AppData%\Multimon\logs\` (verbose/`--debug` only)

```jsonc
// profiles/Gaming.json
{
  "name": "Gaming",
  "hotkey": "Ctrl+Alt+1",   // null = no hotkey
  "display": { /* DisplaySetup DTO — clean JSON mapping of the CCD config */ },
  "audio": null             // reserved for v3 (per-profile output device)
}
```

`DisplaySetup` is a clean, JSON-friendly DTO. The Platform layer **maps** the raw CCD
interop structs (including `LayoutKind.Explicit` unions) to/from it; the domain only ever
sees the DTO.

### Service contracts (defined in `Multimon.Core`)

```csharp
public interface IDisplayProfileService {            // CCD port implements this
    DisplaySetup CaptureCurrent();
    ApplyResult Apply(DisplaySetup setup);           // success + which fallback strategy won
}

public interface IProfileStore {                     // JSON implementation
    IReadOnlyList<Profile> LoadAll();
    void Save(Profile profile);
    void Delete(string name);
}

public interface IHotkeyService {                    // Win32 RegisterHotKey implementation
    void Register(string profileName, Hotkey hotkey, Action onPressed);
    void UnregisterAll();
}

public interface IStartupService {                   // HKCU\...\Run implementation
    bool IsEnabled { get; }
    void SetEnabled(bool enabled);
}
```

`ProfileManager` (Core) coordinates these against interfaces only — the testable heart of
the app.

### Tray, hotkeys, startup

- **Tray:** `H.NotifyIcon` (maintained WPF tray library). Context menu mirrors the original:
  load a profile, save current (new / overwrite), delete, set hotkeys, "turn off all
  monitors", run-at-startup toggle, about, exit.
- **Global hotkeys:** Win32 `RegisterHotKey` on a message-only `HwndSource` in the tray app —
  no polling, negligible idle cost.
- **Startup:** `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` entry via
  `IStartupService`.

### Packaging

`dotnet publish` → self-contained, single-file, ReadyToRun for both `Multimon.Tray` and
`Multimon.Cli`. No .NET install required to run.

## Data flows

- **Hot path (hotkey or CLI):** key combo / `multimon --apply "Gaming"` →
  `ProfileManager.Apply("Gaming")` → `IProfileStore.LoadAll` →
  `IDisplayProfileService.Apply(setup)` → Windows CCD. WPF never loaded on this path.
- **Editor:** open window → list profiles → "Save current as…" calls `CaptureCurrent()` +
  `IProfileStore.Save`; assigning/clearing a hotkey re-registers via `IHotkeyService`.
  Window disposed on close.

## Error handling

- `Apply` returns an `ApplyResult` (success + reason + which fallback strategy succeeded).
  The tray shows a balloon on failure; the CLI prints the reason and returns a non-zero
  exit code.
- The ported adapter-ID fallback heuristics already handle the common "IDs drifted after
  reboot" case.
- Lightweight file logging replaces the original's `Console.WriteLine` debug output, gated
  behind a verbose/`--debug` flag.

## Testing

- Unit-test `ProfileManager`, the JSON `IProfileStore`, and the DTO mapping with fake
  services in `Multimon.Core.Tests` (xUnit). No display hardware required.
- The interop implementation is thin and verified manually on hardware (as the fork's
  `-print` / `-save` already were).

## v1 scope — in / out

**In (parity):** save current layout as a profile; apply a profile (with fallback
matching); delete a profile; per-profile global hotkey; tray menu; run-at-startup; CLI
apply; "turn off all monitors" carry-over.

**Out (later):**
- **v2** — visual screen picker in the editor (arrange monitors visually).
- **v3** — per-profile audio output device switching (Core Audio).

Both slot into the Editor UI plus one new service each, with no change to the v1
architecture.

## Licensing

Ported CCD interop / matching files keep their MPL 2.0 headers and a note of origin
(per-file copyleft). All new Multimon code is under the project's own chosen license.
