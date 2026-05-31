# Multimon

A Windows tool for saving and instantly switching between multi-monitor layouts.
A clean, from-scratch successor to the SourceForge *MonitorSwitcher* project.

**Features**

- Save and apply multi-monitor profiles (display layout restored via the Windows CCD API).
- Visual profile editor — Windows-style canvas: drag to rearrange, enable/disable displays,
  set the primary, and choose resolution, refresh rate, and HDR per display.
- Per-profile audio output device switching.
- Global hotkeys per profile, system-tray app, run-at-startup, "turn off all monitors".
- Headless CLI (`multimon --apply "Gaming"`) for scripts and automation.

## Projects

| Project | What it is |
|---|---|
| `src/Multimon.Core` | Pure domain: profile model, service interfaces, `ProfileManager`. No Windows/UI deps. |
| `src/Multimon.Platform.Windows` | Windows implementations: CCD display interop (ported, MPL), mode/HDR queries, audio (Core Audio + IPolicyConfig), JSON store, hotkeys, startup, monitor power. |
| `src/Multimon.Tray` | WPF resident tray app: menu, dialogs, global hotkeys. The interactive front end. |
| `src/Multimon.Cli` | Headless `multimon` executable for scripts/automation. No WPF loaded. |
| `tests/Multimon.Core.Tests` | xUnit tests for the domain, JSON store, and interop mapping. |

The hot path (hotkey or CLI → switch displays) only ever touches the engine, never WPF.

## Build & test

```pwsh
dotnet build Multimon.sln -c Debug
dotnet test  Multimon.sln -c Debug
```

Requires the .NET 8 SDK.

## Run

- **Tray app:** run `Multimon.exe` (from `src/Multimon.Tray/bin/...`). It lives in the
  notification area; left- or right-click the icon for the menu.
- **CLI:**

  ```pwsh
  multimon --save  "Gaming"   # save the current layout
  multimon --apply "Gaming"   # restore it
  multimon --list             # list saved profiles
  multimon --print            # dump the current configuration as JSON
  multimon --delete "Gaming"
  ```

Profiles are stored as JSON under `%AppData%\Multimon\profiles`.

## Publish (self-contained single file)

```pwsh
dotnet publish src/Multimon.Tray -c Release -r win-x64 `
  -p:PublishSingleFile=true -p:SelfContained=true -p:PublishReadyToRun=true
dotnet publish src/Multimon.Cli  -c Release -r win-x64 `
  -p:PublishSingleFile=true -p:SelfContained=true -p:PublishReadyToRun=true
```

## Licensing

Most of the code is original to Multimon. The CCD display-interop and adapter-id matching
files (`src/Multimon.Platform.Windows/Interop/CcdInterop.cs` and the matching logic in
`WindowsDisplayProfileService.cs`) are ported from MonitorSwitcher and remain under the
**Mozilla Public License 2.0** (see the headers in those files). Original CCD wrapper by
Erti-Chris Eelmaa; MonitorSwitcher by Martin Krämer.
