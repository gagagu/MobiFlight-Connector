# Star Citizen for MobiFlight

> **Unofficial fork.** This is not an official MobiFlight release and is not supported
> by the MobiFlight team or by Cloud Imperium Games. It is free and for non-commercial use only.

This fork connects MobiFlight to the telemetry service that Star Citizen 5.0 brings.
You can:

- **show game values on your hardware**: LEDs, 7-segment displays, LCDs, gauges
  (engines on, landing gear, speed, altitude, shields, fuel …), and
- **control the game with your hardware**: switches and buttons trigger game actions
  (power, engines, landing gear, lights, doors, flight modes …).

It works like the other simulators in MobiFlight: the game sends its data to
MobiFlight on your own computer, and MobiFlight sends actions back.

## Quick start

1. [Install](#installation): unzip the release and start `MFConnector.exe`.
2. [In Star Citizen](#1-turn-on-telemetry-in-star-citizen): turn on **Game Telemetry** and **Game Telemetry Actions**, note the passphrase.
3. [In MobiFlight](#2-connect-mobiflight): enter the passphrase and set your project's simulator to **Star Citizen**.
4. Sit in a ship. Create [outputs](#3-show-game-values-outputs) with the source **Star Citizen** and [inputs](#4-control-the-game-inputs) with the action **Star Citizen - Game action**.

## Contents

- [Reference lists](#reference-lists)
- [Requirements](#requirements)
- [Installation](#installation)
- [1. Turn on telemetry in Star Citizen](#1-turn-on-telemetry-in-star-citizen)
- [2. Connect MobiFlight](#2-connect-mobiflight)
- [3. Show game values (outputs)](#3-show-game-values-outputs)
- [4. Control the game (inputs)](#4-control-the-game-inputs)
- [Troubleshooting](#troubleshooting)
- [Building from source](#building-from-source)
- [Limitations](#limitations)

## Reference lists

| File | What is in it |
|---|---|
| [telemetry.csv](telemetry.csv) | All 244 telemetry values with type, possible values, a short description and the matching game action |
| [game-actions.csv](game-actions.csv) | The 191 game actions Star Citizen offered in a test, with a description and the telemetry value that shows the result |
| [star-citizen-reference.xlsx](star-citizen-reference.xlsx) | Both lists in one Excel file |

GitHub shows the CSV files as searchable tables. Click a file to open it.

## Requirements

- Windows PC with Star Citizen 5.0 or newer
- This MobiFlight build (see [Installation](#installation) or [Building from source](#building-from-source))
- Your MobiFlight hardware, set up as usual

## Installation

This build is not installed with a setup program. It is a folder you unzip and run.

1. Open the [Releases](https://github.com/gagagu/MobiFlight-Connector/releases) page and
   download the ZIP file of the newest release.
2. Unzip it into a folder you can write to, e.g. `C:\MobiFlight-StarCitizen`.
   Do not use `C:\Program Files`, because MobiFlight writes its log and other files there.
3. Start **`MFConnector.exe`** in that folder.
4. Windows may show **"Windows protected your PC"**, because this build is not signed.
   Click **More info**, then **Run anyway**.
5. Your MobiFlight boards and your projects (`.mfproj` files) work as usual. Open your
   project or create a new one.

Tip: Create a desktop shortcut to `MFConnector.exe`, so you do not start the official
MobiFlight by mistake.

### Next to the official MobiFlight

You can keep the official MobiFlight installed. Run only one of them at a time, because
both talk to the same boards. Both may use the same settings. Back up your projects
before you try this build.

### Updating

Download the new ZIP, delete the contents of your folder and unzip the new version
into it. Your projects are not affected, as long as you saved them somewhere else.

Do **not** install the updates the official MobiFlight offers inside this build. They
replace it with the official version, without Star Citizen support.

### Uninstalling

Delete the folder. Your projects stay where you saved them.

## 1. Turn on telemetry in Star Citizen

1. Start Star Citizen.
2. Open **Options > Comms, FOIP, VR & Head Tracking**.
3. Set **Game Telemetry** to **Yes**. This sends the game values.
4. Set **Game Telemetry Actions** to **Yes**. This allows switches to trigger actions.
   It is a separate setting and it is off by default.
5. Write down the **passphrase** shown there. MobiFlight needs it.

## 2. Connect MobiFlight

1. In MobiFlight open **Settings > Simulator > Star Citizen**.
2. Enter the **passphrase** and click **Save passphrase**. It is stored on this computer only.
3. Leave **Host** at `127.0.0.1` and **Port** at `2942`, unless you changed them in the game.
4. Turn on **Automatic Star Citizen connection**.
5. In your project set the **simulator** to **Star Citizen**.
   Without this, Star Citizen does not show up as a source or as an action.

Get into the game and sit in a ship. The status bar of MobiFlight then shows the
connection and the name of your ship.

## 3. Show game values (outputs)

1. Create an **output config** as usual.
2. Choose **Star Citizen** as the source.
3. Pick a value from the list. The filter helps, e.g. type `gear`, `power` or `shield`.
4. Set up the display or LED as usual, with modifiers, comparisons and so on.

Values come in these types:

| Type | Reads | Example |
|---|---|---|
| On/off | `1` or `0` | `vehicle.state.power.engines` – engines on |
| State | a number per state | `vehicle.state.flight.state.gear` – `1` retracted, `2` deploying, `3` deployed, `4` retracting |
| Number | the value | `vehicle.state.flight.instruments.speed` – speed in m/s |
| Text | text | `vehicle.state.name` – ship name, for LCDs |
| Presence | `1` while the game sends that part | `vehicle` – you are in a vehicle |
| Count | number of entries in a list | `vehicle.state.shields.faces` – number of shield faces |

Values marked `[0]` exist several times. In step 3 of the wizard you can change the
index, e.g. `vehicle.state.shields.faces[1]` for the second shield face.

Values between 0 and 1 (fuel, shields, health) become percent with a **Transformation** modifier `$*100`.

### Examples

| Goal | Value | Setting |
|---|---|---|
| Engines LED | `vehicle.state.power.engines` | LED on at `1` |
| Gear down, green LED | `vehicle.state.flight.state.gear` | Comparison: `= 3` → on |
| Gear retracted | `vehicle.state.flight.state.gear` | Comparison: `= 1` → on |
| Speed on a 7-segment display | `vehicle.state.flight.instruments.speed` | No decimals |
| Quantum fuel in percent | `vehicle.state.flight.instruments.quantum_fuel` | Transformation `$*100` |
| Missile warning | `vehicle.state.annunciators.misl` | Comparison: `>= 3` → on (3–6 are warning states) |

## 4. Control the game (inputs)

1. Create an **input config** for a button or switch.
2. For **On Press** (and, if needed, **On Release**) choose the action type
   **Star Citizen - Game action**.
3. Pick an action from the list. The list comes **from the running game**, so the
   game must be running and MobiFlight must be connected while you set it up.
   Once chosen, the action is saved in your project. You can also type an action name.
4. For actions marked **can be held**, you can enter a hold time (up to 10 seconds).

The **Copy list** button copies all actions the game offers. Paste them into Excel
to get a table.

### Toggle switches: use the On/Off actions

Most functions have three actions: one to turn on, one to turn off and one to toggle.
For a real toggle switch, use **On** for *On Press* and **Off** for *On Release*.
Then the switch position and the game can never get out of step.

| Switch | On Press | On Release |
|---|---|---|
| Engines | `v_power_set_thrusters_on` | `v_power_set_thrusters_off` |
| All power | `v_power_set_on` | `v_power_set_off` |
| Gear lever | `v_deploy_landing_system` | `v_retract_landing_system` |
| Exterior lights | `v_lights_on` | `v_lights_off` |
| Decoupled mode | `v_ifcs_vector_decoupling_on` | `v_ifcs_vector_decoupling_off` |

Use the **Toggle** actions for push buttons, e.g. `v_power_toggle_thrusters`.
The game calls the engines **thrusters**, so search for `thruster`, not `engine`.

The column **Kind** in [game-actions.csv](game-actions.csv) shows which actions set
a fixed state (`On`/`Off`).

Put dangerous actions such as `v_self_destruct` or `v_eject` behind a switch guard.

### Why actions are sometimes not sent

The licence of the Star Citizen telemetry service allows actions only when the
player triggers them, e.g. with a physical switch. MobiFlight follows that rule:

- Actions are sent only from input configs, never from game values alone.
- **MobiFlight - Retrigger switches** sends all switch positions at once without you
  touching a switch. Star Citizen actions are therefore **not sent during the 3 seconds
  after a retrigger**. Your switches still work as usual afterwards.
- The game ignores the same action if it comes again within 200 ms.

## Troubleshooting

| Problem | Solution |
|---|---|
| Star Citizen is missing as source or action | Set the project's simulator to **Star Citizen**. |
| No connection | Is **Game Telemetry** on? Is the passphrase right? Host `127.0.0.1`, port `2942`? |
| Values stay 0 | Many values exist only in a ship. `vehicle…` needs you to control a vehicle, `weapons…` needs weapon controls. Check the **Presence** values. |
| The action list is empty | Turn on **Game Telemetry Actions** in the game, get into a ship, then click **Load actions again**. |
| An action does nothing | The game blocks actions while a menu or a cutscene is open. Check the MobiFlight log for the reason. |
| "The game does not offer this action right now" | The action is not available in the current situation or ship. |

The MobiFlight log (with log level *Info* or *Debug*) shows connection problems and
what the game answered to each action.

## Building from source

The telemetry client is generated from the proto files of the official Star Citizen
SDK. **These files belong to Cloud Imperium Games and are not part of this
repository.** See [src/MobiFlightConnector/StarCitizen/proto/README.md](../../src/MobiFlightConnector/StarCitizen/proto/README.md)
for where to get them and where to put them.

Then build as usual. From the repository root:

```bat
cd src\MobiFlightConnector\frontend
call npm ci
call npm run build
cd ..\..\..
dotnet publish src\MobiFlightConnector\MobiFlightConnector.csproj -c Release --self-contained -o <output folder>
```

In a `.cmd` file, `npm` needs `call` in front, otherwise the script stops after the
first `npm` command.

GitHub Actions cannot build this fork because the proto files are missing there.

## Limitations

- **Updates:** MobiFlight checks for updates of the official version. Installing such
  an update replaces this build and removes the Star Citizen support (see [Updating](#updating)).
- **Game releases:** CIG can change the telemetry with any game release. New values
  appear automatically after a rebuild with the new proto files. Removed values read 0
  and are reported in the log.
- **Actions:** The game decides which actions it offers. Combat actions such as
  firing weapons are not part of it.
- **Licence:** Star Citizen telemetry may only be used in free, non-commercial tools.
  See the "Star Citizen Developer Terms and Licence" in the SDK.

Star Citizen® is a registered trademark of Cloud Imperium Rights LLC. This project is
not affiliated with or endorsed by Cloud Imperium Games.
