# Live Tuning HUD (My Summer Car)

A lightweight, standalone live telemetry and vehicle tuning monitor for **My Summer Car** using **MSCLoader**.

---

## About & Origin

This mod is a standalone fork of the live vehicle tuning HUD from my main mod (**Cheat Box V2**), which is currently only hosted here on GitHub and not published on Nexus Mods yet. 

I decided to pull the tuning HUD out into its own separate mod so anyone who wants a clean, read-only diagnostic monitor for the Satsuma doesn't have to install a full cheat menu with teleports and godmode.

> **Disclaimer:** About **80% to 90%** of the code refactoring, architecture, and boilerplate for this standalone project was generated with AI assistance. 

---

## Open Source & Forking

Feel free to fork this repo, rewrite it, strip it down, add your own custom features, or use the code in your own mods. All I ask is that you **give credit** back to this repository and my original mod.

---

## What It Does

Press **F9** in-game to bring up a red-and-black live diagnostic monitor for the Satsuma:

- **Engine Health & Electrics:** Real-time water temp, oil pressure, and true battery voltage (including a clear `DEAD` warning if the battery is junk).
- **Rocker Shaft Valves:** Individual live readouts for all 8 valves (Intake 1–4 and Exhaust 1–4) that light up green once each valve is dialed into spec (8.00 intake / 7.00 exhaust).
- **Ignition & Timing:** Live camshaft gear alignment mark check and distributor spark angle advance with target degrees for both naturally aspirated (14.8°–15.0°) and nitrous setups (11.0°–13.0°).
- **Carburetor AFR:** Air-fuel ratio tracking with quick target specs for both Lindell inspection (14.7–15.0) and peak race power (13.1:1).
- **Alternator Belt:** Rotation/tension tracker showing the 2-click sweet spot (~7.0) to prevent belt squeal or snapping.
- **Drivetrain & Top Speed:** Live gear, RPM, speed, differential ratio, and estimated 4th-gear top speed.
- **Rally Strut Guide (F10):** A dedicated 36-click suspension guide with proven click presets for gravel speedruns, keyboard driving, and tarmac grip.
- **HUD Buttons:** Direct on-screen buttons to switch between **Inspection** and **Race** mode, pop open the **Strut Guide**, or **Unlock the Cursor** to drag the window anywhere on screen.

---

## Default Controls

All keybinds are registered through MSCLoader and can be rebound in the in-game Mod Settings menu:

| Keybind | Default Key | What It Does |
| :--- | :---: | :--- |
| **Toggle HUD** | `F9` | Opens or closes the Live Tuning Monitor. |
| **Toggle Strut Guide** | `F10` | Opens or closes the suspension click guide. |
| **Move Menu / Unlock Cursor** | `LeftAlt` | Locks character movement and frees the mouse so you can drag the menu without accidentally punching or clicking parts. |
| **Switch Mode** | `F8` | Quick toggle between Lindell Inspection and Race/Power & NOS targets. |

*(You can also use the buttons directly on the top of the HUD to switch modes or unlock the menu).*

---

## Building from Source (VS Code)

1. Make sure you have the **.NET SDK** installed.
2. Open the `LiveTuningHUD` folder in **Visual Studio Code**.
3. Open `LiveTuningHUD.csproj` and check line 14 to ensure the `MSCManagedPath` matches where My Summer Car is installed on your PC.
4. Press `Ctrl + Shift + B` (or run `dotnet build -c Release` in the terminal).
5. The compiled `LiveTuningHUD.dll` will be generated in `bin/Release/` and automatically copied into your `My Summer Car/Mods` folder if it exists.

---

## Credits

- Forked from **Cheat Box V2** by **ELS**.
- Assisted by AI for ~80-90% of the standalone refactoring and project setup.
- Developed for the My Summer Car modding community.
