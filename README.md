# Multimon

Save your multi-monitor layouts and switch between them instantly - from a hotkey, the tray, or the command line. Free, fast, and out of your way.

## Why this exists

I wanted to play on my TV from the couch without it being a whole production every time. I was holding out for a Steam Deck and honestly got tired of waiting - so instead of a handheld I just built it, it being a quick, no-hassle way to flip my PC over to the TV (right resolution, right audio, HDR on, with it being the main monitor as well so things open up there immediately) and back to my desk setup, in one click or one key. When i searched i found the original repo from which i got some of the interops and then built a bit more ux friendly ui around it while also modernizing the requirements (last commit was 7 years ago and it was a cli app only)

That's the whole idea. It's not trying to be a giant window-management suite - it does the practical 90% that most people with a few monitors actually use, and it does it lightly.

## What it does

- **Visual layout editor** - drag your displays to arrange them, set resolution, refresh rate, primary, and HDR. Tiles snap so things line up.
- **Profiles** - save a layout ("Desk", "TV", "Just the ultrawide") and apply it anytime.
- **Global hotkeys** - bind a profile to a key combo and switch even mid-game. Each combo belongs to one profile.
- **Audio per profile** - optionally switch your default sound device when a profile applies (handy for HDMI/TV audio). It even lists devices that are currently off, so you can pick them ahead of time.
- **HDR per profile** - turn HDR on/off as part of a profile.
- **Safe apply** - after a switch you get a "keep these changes?" countdown that reverts on its own if a layout leaves you staring at a black screen.
- **Turn off monitors** - quick "all monitors off" from the tray.
- **Lives in the tray** - closing the window just hides it; the switch path never loads the UI, so it stays light.
- **CLI** - apply/save/list profiles from scripts, Task Scheduler, or a Stream Deck.

## Install

Grab the latest build from the [Releases page](https://github.com/thomas-ratz/Multimon/releases/latest), unzip, and run `Multimon.exe`. It's self-contained - no .NET install needed. Windows 10/11, 64-bit.

The blue monitor icon shows up in the tray. Left- or right-click it for the menu, or open the main window to manage profiles.

## Using it

- **Save a layout:** open Multimon → **New from current** → name it.
- **Switch:** click a profile in the tray, double-click it in the window, or hit its hotkey.
- **Set a hotkey:** pick a profile, click **Set**, press the combo (needs a modifier). Recording pauses the global hotkeys so it won't accidentally fire one.
- **Start with Windows:** toggle it in the tray menu. At login it starts hidden in the tray; launching it yourself opens the window.

### Command line

```
multimon --apply  "TV"      apply a saved profile
multimon --save   "Desk"    save the current layout as a profile
multimon --delete "Old"     delete a profile
multimon --list             list profiles
multimon --print            print the current display config as JSON
multimon --debug ...        add verbose output to any command
```

Profiles live as JSON under `%AppData%\Multimon\profiles`.

## Build from source

Needs the .NET 8 SDK.

```
dotnet build Multimon.sln -c Debug
dotnet test  Multimon.sln -c Debug
```

The tray app is `src/Multimon.Tray` (`Multimon.exe`); the CLI is `src/Multimon.Cli` (`multimon.exe`). The engine in `Multimon.Core` is pure and UI-free, so the hot path (switching displays) never loads WPF.

Heads up: the tray app locks its DLLs while running, so kill `Multimon.exe` before rebuilding.

## Licensing

Most of Multimon is MIT (see [LICENSE](LICENSE)) - do what you like with it.

The Windows display-config interop (`src/Multimon.Platform.Windows/Interop/CcdInterop.cs`) and the adapter-id matching logic in `WindowsDisplayProfileService.cs` are ported from the MonitorSwitcher project and stay under the **Mozilla Public License 2.0** - those files keep their MPL headers. MPL is per-file, so the rest of the project is unaffected. Original CCD wrapper by Erti-Chris Eelmaa; MonitorSwitcher by Martin Krämer.

## Support

Multimon is and will continue being free. If it saved you the cost of a heavier display tool and you feel like saying thanks, you can [buy me a coffee](https://ko-fi.com/) - totally optional, much appreciated.
