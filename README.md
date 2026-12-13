# MSFS Mouse Yoke

A Windows app for flying Microsoft Flight Simulator 2020 and 2024 with the mouse. Neither simulator has a mouse yoke of its own that works well. With this app you pick a key or mouse button, press it inside the simulator, and the cursor becomes the yoke until you press it again.

It is a port of two X-Plane 11 plugins by Torben Könke, BetterMouseYoke and MouseButtons, from [smiley22/XPPlugins](https://github.com/smiley22/XPPlugins). Those plugins run inside X-Plane. MSFS has no plugin interface for this kind of thing, so this app runs on its own next to the simulator and sends control input over SimConnect.

## What it does

The cursor position is the yoke position, the same way BetterMouseYoke works. The middle of the simulator window is neutral. The left and right edges are full roll, the bottom edge is the yoke pulled all the way back (nose up) and the top edge is full forward. When you switch mouse yoke on, the cursor is put back where you left the yoke, so the controls don't jump.

While mouse yoke is on, hold the left mouse button and move the mouse sideways to steer with the rudder. The yoke stays where it was while you do this. When you let go, the cursor goes back to where it was and the rudder eases back to center. The rudder button can be changed to the right, middle or a thumb button, and the click never reaches the simulator, so it won't flip a switch in the cockpit.

The scroll wheel can work the throttle. Each notch moves it 5 percent by default. It starts from the lever position the simulator reports, so changes made with the keyboard or a throttle quadrant are picked up. By default the wheel only does this while mouse yoke is on and scrolls as usual the rest of the time.

Mouse buttons, alone or with Ctrl, Shift or Alt held, can send simulator events. You could put the gear on the forward thumb button and flaps on the back one. A short list of common events is built in, and any other SimConnect event name can be typed in, including dotted names used by some add-on aircraft.

While mouse yoke is on, "MOUSE YOKE CONTROL" is shown in magenta in the top left corner. Holding the rudder button changes it to "MOUSE RUDDER CONTROL" and shows two green bars either side of the cursor that mark full rudder.

## Controls

| Input | Mouse yoke off | Mouse yoke on |
| --- | --- | --- |
| Activation button | Switches mouse yoke on | Switches it off |
| Moving the mouse | Normal cursor | Yoke |
| Rudder button (left by default), held | Normal click | Rudder |
| Scroll wheel, if throttle is turned on | Normal scrolling | Throttle |
| Bound mouse buttons | Send their event | Send their event |

The activation button can also be set to hold mode, where mouse yoke is only on while the button is held down.

## Requirements

You need Windows 10 or 11 (64-bit), MSFS 2020 or MSFS 2024, and SimConnect.dll from the MSFS SDK. The release exe includes the .NET runtime, so nothing else has to be installed.

## Getting SimConnect.dll

The app talks to the simulator through SimConnect.dll, which Microsoft ships with the MSFS SDK. It is not part of this repository or of the release download.

To get it, turn on Developer Mode in the simulator's general options. The developer menu bar that appears at the top of the screen has a link to download the SDK installer. Install the SDK, then copy `SimConnect.dll` from the `SimConnect SDK\lib` folder inside the SDK into the folder that holds `MsfsMouseYoke.exe`.

If you would rather not copy it, the app also looks in these places, in this order:

1. The file or folder set under Settings, Simulator.
2. The folder that holds `MsfsMouseYoke.exe`.
3. `SimConnect SDK\lib` under the folder in the `MSFS2024_SDK` or `MSFS_SDK` environment variable, which the SDK installers set.
4. `C:\MSFS 2024 SDK\SimConnect SDK\lib` and `C:\MSFS SDK\SimConnect SDK\lib`.

The 64-bit SimConnect.dll from the MSFS 2020 SDK can also connect to MSFS 2024.

## Getting started

1. Download `MsfsMouseYoke.exe` from the [releases page](../../releases) and put SimConnect.dll next to it.
2. Run it. On the first launch it asks for the activation button. Click the box, then press the key or mouse button you want. The middle button or a thumb button works well.
3. Start a flight. The main window shows "Connected to MSFS 2020" or "Connected to MSFS 2024" once SimConnect is connected.
4. Click into the simulator window and press the activation button.

Mouse yoke only reacts while the simulator is the active window, and switches itself off when you alt-tab away. Both can be changed in the settings.

## Trying it without the simulator

Tick "Test mode (no simulator)" in the main window. Nothing is sent anywhere, the focus check is skipped, and mouse yoke works on the desktop, so the bars in the main window show what would be sent to the simulator. Keep in mind that while mouse yoke is on, left clicks go to the rudder.

## Axis direction

This app has not been tested in MSFS 2020 or MSFS 2024 yet. It sends `AXIS_AILERONS_SET`, `AXIS_ELEVATOR_SET` and `AXIS_RUDDER_SET` with values from -16383 to 16383 and treats the cursor like a joystick: right is positive, and the yoke pulled back (cursor low on the screen) is positive. The throttle uses `THROTTLE_SET` from 0 to 16383. If the nose, a wing or the rudder goes the wrong way, tick the invert box for that axis under Settings and please open an issue saying which simulator and aircraft it was.

## Settings file

Everything in the settings window is saved to `%APPDATA%\MsfsMouseYoke\settings.json`. The log for the last run is `log.txt` in the same folder. Bindings are stored as text, so the file can be edited by hand. Here is part of one with two mouse button actions:

```json
{
  "activation": "MouseMiddle",
  "activationMode": "Toggle",
  "rudder": {
    "enabled": true,
    "button": "Left",
    "deflectionDistance": 200,
    "returnToCenter": true,
    "returnSpeed": 2
  },
  "throttle": {
    "enabled": true,
    "stepPercent": 5
  },
  "buttonActions": [
    { "trigger": "MouseForward", "action": "GEAR_TOGGLE" },
    { "trigger": "Ctrl+MouseBack", "action": "BRAKES", "repeatWhileHeld": true }
  ]
}
```

Key bindings look like `F9` or `Ctrl+Shift+Y`. Mouse buttons are `MouseLeft`, `MouseRight`, `MouseMiddle`, `MouseBack` and `MouseForward`. Two actions are handled by the app instead of the simulator: `app:toggle-yoke` and `app:center-controls`.

If the file can't be read, it is copied to `settings.json.bad` and the defaults are used.

## Known limits

The indicator is a see-through window drawn on top of the simulator. It shows in windowed and borderless mode, but may not show over exclusive full screen.

Windows does not pass input from an app running as administrator to a normal app's hooks. If you run MSFS as administrator, run this app as administrator too.

The scroll wheel throttle moves all engines together, reads its starting point from engine 1, and doesn't go into reverse.

BetterMouseYoke changes the X-Plane cursor while it is active. This app can't change the cursor inside another program, so it relies on the on-screen indicator instead.

## Coming from the X-Plane plugins

The BetterMouseYoke `settings.ini` options map to these settings:

| settings.ini | This app |
| --- | --- |
| `set_pos` | `alignCursorOnActivate` |
| `set_rudder_pos` | `rudder.alignCursor` |
| `rudder_return` | `rudder.returnToCenter` |
| `rudder_deflection_distance` | `rudder.deflectionDistance` |
| `rudder_return_speed` | `rudder.returnSpeed` |
| `change_cursor` | not available, see above |

The MouseButtons `.prf` lines become entries in `buttonActions`. `Mouse-Forward CTRL sim/flight_controls/landing_gear_toggle` turns into `{ "trigger": "Ctrl+MouseForward", "action": "GEAR_TOGGLE" }`. The plugin's LMB, RMB and similar mouse button modifiers are not supported. Wheel bindings are replaced by the throttle option.

## Building from source

You need the .NET 10 SDK.

```
dotnet build
dotnet test
dotnet publish src/MsfsMouseYoke/MsfsMouseYoke.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:EnableCompressionInSingleFile=true -o publish
```

`src/MsfsMouseYoke.Core` has the yoke mapping, rudder and throttle logic, input routing and settings. It has no Windows dependencies and is what the tests cover. `src/MsfsMouseYoke` is the Windows Forms app with the SimConnect calls, the low-level mouse and keyboard hooks and the windows. SimConnect is loaded at runtime with P/Invoke, so the project builds without the SDK installed.

## License

MIT, see [LICENSE](LICENSE). BetterMouseYoke and MouseButtons are also MIT licensed, copyright 2019 Torben Könke. This app reimplements how they behave in C# and does not include their code.
