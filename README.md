# Pad8Lab — custom firmware for 8BitDo controllers

[![Latest release](https://img.shields.io/github/v/release/JehuAlv/Pad8Lab?label=Latest%20release)](https://github.com/JehuAlv/Pad8Lab/releases/latest)
![Downloads](https://img.shields.io/github/downloads/JehuAlv/Pad8Lab/total?label=Downloads)
![Platform: Windows 11 x64](https://img.shields.io/badge/platform-Windows%2011%20%7C%20x64-0078D4?logo=windows&logoColor=white)
[![License: GPL-3.0-or-later](https://img.shields.io/badge/license-GPL--3.0--or--later-blue.svg)](LICENSE)
[![Build](https://github.com/JehuAlv/Pad8Lab/actions/workflows/build.yml/badge.svg?branch=main)](https://github.com/JehuAlv/Pad8Lab/actions/workflows/build.yml)
[![Support on Ko-fi](https://img.shields.io/badge/Ko--fi-support-FF5E5B?style=flat-square&logo=kofi&logoColor=white)](https://ko-fi.com/jehualv)

**Pad8Lab flashes custom firmware profiles onto 8BitDo controllers.** The first supported model is the **8BitDo Ultimate 2C Wireless**, which becomes a **native Xbox controller with real rumble over Bluetooth on Windows 11**: no drivers, no dongle and no virtual pad.

Out of the box, over Bluetooth, the Ultimate 2C Wireless is a plain HID gamepad on Windows: it does not rumble, and many games do not recognise it. This app flashes 8BitDo's **own** firmware so the controller presents itself as an **Xbox Series X|S** pad and **vibrates over Bluetooth**. You can also independently enable finer stick movement and choose a button combination to change the Home ring brightness. The changes live inside the controller, so after one flash they work on any Windows PC.

Support is profile-based: **only the Ultimate 2C Wireless is registered today**, and a new controller means a new profile, not a rewrite of the flashing core.

> **Use at your own risk.** Flashing modified firmware probably voids the controller's warranty. It is reversible (your backup restores the original firmware), but it is not risk-free. Read the [disclaimer](#safety-and-disclaimer) before you start. This project is **not affiliated with or endorsed by 8BitDo**.

**[Download the latest release](https://github.com/JehuAlv/Pad8Lab/releases/latest)** — a self-contained Windows x64 `.exe`, no .NET runtime or Python needed.

## Screenshots

<img src="docs/screenshots/setup.png" alt="The guided setup showing the Home ring brightness tweak and its button-combination selector" width="860">

<img src="docs/screenshots/about.png" alt="What the app does, the controller state and what to do with the SmartScreen warning" width="860">

## What it does for the Ultimate 2C Wireless

| Feature | What it changes |
| --- | --- |
| **Native Xbox over Bluetooth** | The controller reports as an **Xbox Series X\|S** pad (`045e:0b13`), so Windows and games see it as a real Xbox controller through **XInput**. |
| **Rumble over Bluetooth** | Games can make it vibrate over Bluetooth, which the stock firmware does not allow. Both motors work. |
| **Fewer Bluetooth interruptions** | The Bluetooth connection interval is tuned so the pad stays responsive. |
| **Finer stick movement (optional)** | Lowers the stick's small-movement threshold for more granular slow movement. This can make the sticks more responsive, with a possible increase in tiny movements while held still. It installs the Home ring code it needs with the brightness button combination disabled. |
| **Home ring brightness (optional)** | Adds a button combination that cycles the Home ring through normal, 25 %, 5 %, 1 %, 0.1 % and off. Pick the combination in the app. |

Everything else stays as it was. The tweaks only touch the firmware's application area; the bootloader, the calibration and the Bluetooth pairings are never modified.

### Why the flashing is needed

The tweaks are small edits to the firmware that runs **inside the controller**. That is why, once flashed, the controller works on **any** Windows PC — you only need this tool once. The stock firmware simply has no code path that accepts rumble commands over Bluetooth.

## Requirements

- **8BitDo Ultimate 2C Wireless** controller (the PC SKU with the 2.4 GHz dongle) on **firmware 1.09**.
- **Windows 11** (x64).
- A **USB-C data cable** for the one-time flash. Bluetooth cannot flash the controller.
- To run the released app, nothing else: it is a single self-contained `.exe`.
- To build it, the **.NET 10 SDK**. The app and the flashing core are written in **100% C#/.NET**.

## How to use

1. **Back up.** Connect the controller **by cable** and press *Back up controller*. The backup is the safety net: it contains your unit's bootloader check, calibration and Bluetooth keys, and the app refuses to write anything without one.
2. **Choose and check.** Select **XInput + rumble**, **Finer stick movement**, **Home ring brightness**, or any combination. If you select brightness, choose its button combination from the drop-down. Press *Check (no write)* to see what would change.
3. **Install the tweaks.** Tick the disclaimer box and press *Install*. The app puts the controller into update mode, writes only the selected changes, verifies them and restarts it.
4. **Reconnect.** Unplug the cable. Remove the controller in **Settings → Bluetooth & devices** and pair it again, so Windows re-reads the new description.
5. **Play.** Turn the controller on over Bluetooth. Windows shows it as an Xbox controller and games can make it vibrate.

### Home ring brightness and button combinations

The brightness control is its own tweak: ticking **Finer stick movement** alone does not enable any brightness shortcut. When you tick **Home ring brightness**, choose the combination in the drop-down:

- **Select + D-pad Up** (default)
- **Select + D-pad Down**
- **Select + D-pad Left**
- **Select + D-pad Right**
- **L4 + R4 (legacy)** for the previous shortcut

Press the selected combination to cycle the Home ring: **normal → 25 % → 5 % → 1 % → 0.1 % → off → normal**. The controller saves the chosen level about three seconds after the last change. To change the combination later, install the brightness tweak again with the new option selected.

To go back, **restore your backup** the same way. The app puts back the newest backup that still holds the original firmware, so restoring also undoes the tweaks.

### Recovery

The bootloader is never written, so a failed or interrupted write is always recoverable:

> Turn the controller fully off, hold **L1 + R1**, and plug in the USB cable. It starts in update mode (the LED blinks white). From there you can restore your backup. This works **only over USB**.

### Windows says "Windows protected your PC"

The app is free and open source, and the `.exe` is not signed with a paid code-signing certificate. SmartScreen treats every unsigned app from a new publisher as unknown, so the first time you run it Windows may show **Windows protected your PC** with an *Unknown publisher* note. That warning is about the missing signature and the download count, not about what the app does.

To run it, press **More info**, then **Run anyway**.

To check that the file is the one published here, compare its SHA-256 with the value in `SHA256SUMS.txt` from the same release:

```powershell
Get-FileHash .\Pad8Lab-1.4.0-win-x64.exe -Algorithm SHA256
```

Only a code-signing certificate (OV or EV) removes that warning for everyone; a self-signed certificate does not help. The app is open source, so the code that runs is the code in this repository.

### Making the warning go away

**For your own copy:** remove the internet tag that Windows puts on downloaded files. Right-click the `.exe`, open **Properties**, tick **Unblock**, then **OK**. In PowerShell the same thing is:

```powershell
Unblock-File .\Pad8Lab-1.4.0-win-x64.exe
```

SmartScreen only checks files that carry that tag, so this copy opens without the prompt. It does not change the file's contents and it does not help anyone else.

**For everyone who downloads it:** sign the executable. Only a certificate from a certificate authority removes the prompt at the source:

- **EV certificate**: trusted from the first download.
- **OV certificate**: the prompt fades as the file builds reputation.
- **Azure Trusted Signing**: Microsoft's subscription signing service.

All of them verify your identity, so none is free. A self-signed or test certificate keeps the publisher unknown.

The repository ships no signing tool: releases are published unsigned. If you sign your own build with `signtool.exe` or another tool, the signature changes the file, so recalculate its SHA-256 and update the release.

## Project layout

```
src/Pad8Lab.Core/           the flashing core, 100% C# (HID, protocols, tweaks, backup, patch, restore)
src/Pad8Lab.Core/Firmware/  flash layout, firmware catalogs, tweak blobs
src/Pad8Lab.Core/Hid/       Win32 HID discovery and transport
src/Pad8Lab.Core/Ops/       backup, probe, plan, patch and restore
src/Pad8Lab.Core/Profiles/  per-model profiles; only registered profiles appear in the app
src/Pad8Lab.Core/Protocol/  app and bootloader protocols
src/Pad8Lab/                the WPF desktop app (Setup and About tabs)
tools/Pad8Lab.FirmwareTool/ offline experimental firmware tools
tests/Pad8Lab.Core.Tests/   unit tests for the parts that need no controller
tests/ParityCheck/          proves the C# builder matches the validated reference image
tests/HardwareCheck/        runs devices, backup and check from the console
docs/                       screenshots and architecture notes
.github/                    CI workflow, issue forms and the pull request template
```

`Pad8Lab.Core` uses Win32 HID calls directly, with no external packages. Read [the architecture notes](docs/ARCHITECTURE.md) for how the layers fit together.

### Experimental: Ultimate 3C+ (offline only)

The `beta/ultimate-3c-plus` branch contains an **experimental offline patcher** for the Ultimate 3C+ gamepad firmware 1.02 (known r79/r80 header revisions with matching stock signatures). It adapts the public 0B13 Xbox BLE profile as a research step toward **XInput and rumble over Bluetooth on Windows**. The output is an unverified firmware package, not a supported Pad8Lab profile.

This patch has **not** been tested on a physical 3C+. Pad8Lab does not detect, connect to, or flash the 3C+; the bootloader write/recovery path is not validated. **Do not flash the generated file.** Use this only for offline analysis until a safe recovery path and hardware testing are established. The existing app continues to support only the Ultimate 2C Wireless.

Owners can generate a patched file locally from the controller's original 1.02 gamepad `.dat` package (not a receiver package). The command refuses to overwrite either input and writes only a new output file:

```powershell
dotnet run --project tools/Pad8Lab.FirmwareTool/Pad8Lab.FirmwareTool.csproj -c Release -- `
  patch-u3cplus-xbox-ble "path\to\stock-gamepad.dat" "path\to\experimental-output.dat"
```

For useful feedback, include the controller's firmware version, connection mode, Windows version, the command's SHA-256, and any reproducible offline analysis. **Never post the `.dat`, a controller backup, Bluetooth keys, calibration data, or a firmware dump publicly.** Hardware owners interested in recovery and validation can coordinate through [GitHub issues](https://github.com/JehuAlv/Pad8Lab/issues).

### Adding another controller model

The core is built around `ControllerProfile`: model identity, flash layout, firmware targets, update protocol and tweak catalog. `ProfileRegistry.Default` is the only place that decides which models the app supports, and today it registers only the Ultimate 2C Wireless.

`src/Pad8Lab.Core/Profiles/TemplateProfile.cs` is a non-registered worked example with placeholder values. It is compiled but never shown in the GUI, so it cannot be selected by users. Read [the profiles guide](src/Pad8Lab.Core/Profiles/README.md) before adding a model.

## Build and run

```sh
git clone https://github.com/JehuAlv/Pad8Lab
cd Pad8Lab

dotnet build src/Pad8Lab/Pad8Lab.csproj -c Release
dotnet run --project src/Pad8Lab/Pad8Lab.csproj
```

### Run the tests

The unit tests cover the parts that need no hardware: the layout checks, the profile registry, the HID
mode matching, the tweak table and the plan ranges. They run on every push in CI.

```sh
dotnet test tests/Pad8Lab.Core.Tests/Pad8Lab.Core.Tests.csproj -c Release
```

### Run it headless

The same core is available from the command line, which is handy for checking a controller without the window:

```sh
dotnet run --project tests/HardwareCheck/HardwareCheck.csproj -- devices
dotnet run --project tests/HardwareCheck/HardwareCheck.csproj -- backup
dotnet run --project tests/HardwareCheck/HardwareCheck.csproj -- check
dotnet run --project tests/HardwareCheck/HardwareCheck.csproj -- restore-check
```

`devices`, `check` and `restore-check` never write; `backup` only reads the controller and saves the file.

### Verify the port

The existing C# port's reference image was validated **byte for byte** against the original Python core. The configurable Home ring chord variants have catalog tests but have not been verified on controller hardware in this change. Point the parity test at a full backup of a stock 1.09 controller:

```sh
dotnet run --project tests/ParityCheck/ParityCheck.csproj -c Release -- controller-*.bin
```

It rebuilds the firmware from the backup and checks the size, the SHA-256, the recognised tweaks and the stock hash. If you also pass an image produced by the original core, it compares every byte.

## Contributing

Read [CONTRIBUTING.md](CONTRIBUTING.md) for the build, test and release commands, and [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) for how the layers fit together. Security problems go through [SECURITY.md](SECURITY.md), never a public issue. The project follows the [Contributor Covenant](CODE_OF_CONDUCT.md).

## Safety and disclaimer

- **Warranty:** installing modified firmware probably voids the controller's warranty.
- **Reversible:** the bootloader is never touched, so recovery is always possible over USB.
- **Tested on one unit:** the existing firmware features were validated on one Ultimate 2C Wireless. The new selectable Home ring button combinations have automated catalog tests but have not been hardware-verified in this change.
- **Reported risk:** making the motors run during an active Bluetooth link has been reported to hang the controller in one instance; the toolkit author ran both motors at full strength for 30 seconds without reproducing it. This is a behaviour risk, not a brick risk.
- See [DISCLAIMER.md](DISCLAIMER.md) for the full text and [SAFEGUARDS.md](SAFEGUARDS.md) for every check the app makes before writing.

## Credits

This project stands on other people's work. See [CREDITS.md](CREDITS.md) for the full list.

- **Carlos Browne F.** — [carlosbrownef-source/8bitdo-ultimate-2c-toolkit](https://github.com/carlosbrownef-source/8bitdo-ultimate-2c-toolkit) (GPL-3.0-or-later): the U2C Firmware Toolkit, its flashing core, the `bt_xbox` and `bt_rumble` tweaks and all the reverse engineering behind them. The C# core in this repository is a port of that work. The Home ring code and its configurable brightness-chord variants are derived from the toolkit's ring implementation under the same license.
- **jgus-org/8bitdo-2c-re-flake** (MIT): reverse engineering of the update and bootloader protocols and the flash layout.
- **xpadneo**, **supercypok/ultimate2c-ring**, **Crazyawk/8bitdo-ultimate2c-macos-rumble**, **vomba/8bitdo-ultimate-2c-apple**, **MoridaDE/8bitdo-2c-battery-tray**: descriptor and technique references.

## License

**GPL-3.0-or-later**. See [LICENSE](LICENSE).

Not affiliated with or endorsed by 8BitDo.

---

**Keywords:** 8BitDo Ultimate 2C Wireless, Bluetooth rumble, convert to XInput, Xbox controller on Windows 11, native XInput, gamepad rumble fix, HID, firmware tweak.
