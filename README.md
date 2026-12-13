# MSFS Mouse Yoke

A Windows app for flying Microsoft Flight Simulator 2020 and 2024 with the mouse. Neither simulator has a mouse yoke of its own that works well. With this app you pick a key or mouse button, press it inside the simulator, and the mouse flies the airplane until you press it again.

It is a port of two X-Plane 11 plugins by Torben Könke, BetterMouseYoke and MouseButtons, from [smiley22/XPPlugins](https://github.com/smiley22/XPPlugins). Those plugins run inside X-Plane. MSFS has no plugin interface for this kind of thing, so this app runs on its own next to the simulator and sends control input over SimConnect.

## What it does

While mouse yoke is on, moving the mouse moves the yoke. Move it left and right to roll, push it away from you for nose down and pull it toward you for nose up. The cursor stays where it is and the simulator doesn't see it move, so nothing in the cockpit gets clicked or highlighted by accident. Moving the mouse 600 pixels from the middle gives full deflection, and that distance can be changed under Settings. When you switch mouse yoke off, the cursor comes back where it was.

This is the default mouse mode, called relative. It reads how far the mouse moved, not where the cursor is, so it works the same in a window and in full screen.

The other mode, absolute, works the way BetterMouseYoke does: the cursor position is the yoke position. The middle of the simulator window is neutral. The left and right edges are full roll, the bottom edge is the yoke pulled all the way back (nose up) and the top edge is full forward. When you switch mouse yoke on, the cursor is put back where you left the yoke, so the controls don't jump.

While mouse yoke is on, hold the left mouse button and move the mouse sideways to steer with the rudder. The yoke stays where it was while you do this, and when you let go the rudder eases back to center. The rudder button can be changed to the right, middle or a thumb button, and the click never reaches the simulator, so it won't flip a switch in the cockpit.

The scroll wheel can work the throttle. This is off until you turn it on, on the Home page or under Settings. Each notch moves the throttle 5 percent by default. It starts from the lever position the simulator reports, so changes made with the keyboard or a throttle quadrant are picked up. By default the wheel only does this while mouse yoke is on and scrolls as usual the rest of the time.

Mouse buttons, alone or with Ctrl, Shift or Alt held, can send simulator events. You could put the gear on the forward thumb button and flaps on the back one. A short list of common events is built in, and any other SimConnect event name can be typed in, including dotted names used by some add-on aircraft.

While mouse yoke is on, a small panel at the top of the simulator window shows the yoke, the rudder and the throttle. Clicks go through it and it never takes focus. Two short beeps play when mouse yoke turns on (rising) and off (falling).

## The app window

The window has four pages:

- Home shows whether mouse yoke is on, the yoke, rudder and throttle as they are sent, a test mode switch and the settings you are most likely to change.
- Mouse buttons is where you bind buttons to simulator events.
- Settings has everything else. Changes are saved as soon as you make them.
- Help has the steps below, fixes for common problems and the log.

Closing the window exits the app. Minimizing it puts it in the notification area next to the clock, where a click on the icon opens it again. Starting the app a second time also brings the window back.

## Controls

| Input | Mouse yoke off | Mouse yoke on |
| --- | --- | --- |
| Activation button | Switches mouse yoke on | Switches it off |
| Moving the mouse | Normal cursor | Yoke |
| Rudder button (left by default), held | Normal click | Rudder |
| Scroll wheel, if throttle is turned on | Normal scrolling | Throttle |
| Esc | Normal key | Switches mouse yoke off, and still reaches the simulator |
| Bound mouse buttons | Send their event | Send their event |

The activation button can also be set to hold mode, where mouse yoke is only on while the button is held down. Esc switches mouse yoke off so that the simulator menu opens with a free cursor. If Esc is your activation button, it works like any other activation button.

## Requirements

Windows 10 or 11 (64-bit) and MSFS 2020 or MSFS 2024. The release exe includes the .NET runtime and SimConnect.dll, so nothing else has to be installed.

## Getting started

1. Download `MsfsMouseYoke.exe` from the [releases page](../../releases) and run it. Windows may warn about an unknown publisher because the exe isn't signed. Click More info, then Run anyway.
2. On the first start the Home page asks for the activation button. Click the box, then press the key or mouse button you want. The middle button or a thumb button works well.
3. Start a flight. The bottom left corner of the window shows "Connected to MSFS 2020" or "Connected to MSFS 2024" once SimConnect is connected.
4. Click into the simulator and press the activation button. Move the mouse to fly. Press the button again, or Esc, to get the cursor back.

Mouse yoke only reacts while the simulator is the active window, and switches itself off when you alt-tab away. Turn off "Only react while MSFS is in front" under Settings to change that.

## Trying it without the simulator

Turn on Test mode on the Home page. Nothing is sent anywhere, the focus check is skipped, and mouse yoke works on the desktop, so the Home page and the indicator show what would be sent to the simulator. Keep in mind that while mouse yoke is on, left clicks go to the rudder.

## Full screen

In relative mode the app doesn't need to know where the cursor is, so the simulator can run in full screen, borderless or in a window. The indicator is set to Auto by default, which hides it while the simulator fills the whole screen so that no window sits on top of the game. The beeps still tell you when mouse yoke turns on and off. Set the indicator to Always if you want it in full screen anyway.

Absolute mode reads the cursor position, so it only works where the cursor moves freely over the simulator window.

## SimConnect.dll

The app talks to the simulator through SimConnect.dll, which Microsoft ships with the MSFS SDK. A copy from SDK 0.24.6.0 is built into the exe, so there is no SDK to install and no file to copy. When the app starts it unpacks the DLL to `%LOCALAPPDATA%\MsfsMouseYoke\SimConnect` and checks its SHA-256 before loading it. Where the file came from is written down in [third_party/SimConnect](third_party/SimConnect/README.md).

To use a different copy, put it next to `MsfsMouseYoke.exe` or pick it under Settings, Simulator connection. The app uses the first one it finds, in this order:

1. The file or folder set under Settings.
2. The folder that holds `MsfsMouseYoke.exe`.
3. The built-in copy.
4. `SimConnect SDK\lib` under the folder in the `MSFS2024_SDK` or `MSFS_SDK` environment variable, which the SDK installers set.
5. `C:\MSFS 2024 SDK\SimConnect SDK\lib` and `C:\MSFS SDK\SimConnect SDK\lib`.

The Settings page shows which copy is in use. The 64-bit SimConnect.dll from the MSFS 2020 SDK can also connect to MSFS 2024.

SimConnect.dll belongs to Microsoft and is not covered by this project's license. Microsoft has not published clear terms for passing it on outside the SDK, although other free tools ship it the same way. If that changes, the built-in copy may have to go, and a copy from the SDK placed next to the exe would still work.

## Axis direction

This app has not been tested in MSFS 2020 or MSFS 2024 yet. It sends `AXIS_AILERONS_SET`, `AXIS_ELEVATOR_SET` and `AXIS_RUDDER_SET` with values from -16383 to 16383 and treats the mouse like a joystick: right is positive, and pulling back (moving the mouse toward you, or the cursor low on the screen in absolute mode) is positive. The throttle uses `THROTTLE_SET` from 0 to 16383. If the nose, a wing or the rudder goes the wrong way, turn on Invert pitch, Invert roll or Invert rudder under Settings and please open an issue saying which simulator and aircraft it was.

## Settings file

Settings are saved to `%APPDATA%\MsfsMouseYoke\settings.json`. The log for the last run is `log.txt` in the same folder. The "Settings and log folder" link on the Help page opens that folder. Bindings are stored as text, so the file can be edited by hand while the app is closed. Here is part of one with two mouse button actions:

```json
{
  "activation": "MouseMiddle",
  "activationMode": "Toggle",
  "mouseMode": "Relative",
  "indicator": "Auto",
  "soundCues": true,
  "yoke": {
    "mouseTravel": 600,
    "curve": 1.5
  },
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

`mouseMode` is `Relative` or `Absolute`. `indicator` is `Auto`, `Always` or `Off`. `yoke.mouseTravel` is how many pixels the mouse moves from the middle for full deflection in relative mode, from 100 to 3000. In relative mode `rudder.deflectionDistance` is the same for the rudder. Files from version 0.1 still load, and `"showIndicator": false` in them becomes `"indicator": "Off"`.

Key bindings look like `F9` or `Ctrl+Shift+Y`. Mouse buttons are `MouseLeft`, `MouseRight`, `MouseMiddle`, `MouseBack` and `MouseForward`. Two actions are handled by the app instead of the simulator: `app:toggle-yoke` and `app:center-controls`.

If the file can't be read, it is copied to `settings.json.bad` and the defaults are used.

## Known limits

Relative mode keeps the cursor still by holding back mouse movement in a low-level Windows hook. This has not been tried in the simulators yet. If MSFS still sees the mouse move while mouse yoke is on, for example the view turns or the cockpit cursor wanders, switch to absolute mode and please open an issue.

With the indicator set to Always, it is drawn on top of the simulator, but a game in exclusive full screen may still cover it.

Windows does not pass input from an app running as administrator to a normal app's hooks. If you run MSFS as administrator, run this app as administrator too.

The scroll wheel throttle moves all engines together, reads its starting point from engine 1, and doesn't go into reverse.

BetterMouseYoke changes the X-Plane cursor while it is active. This app can't change the cursor inside another program, so it relies on the indicator and the beeps instead.

## Coming from the X-Plane plugins

The BetterMouseYoke `settings.ini` options map to these settings:

| settings.ini | This app |
| --- | --- |
| `set_pos` | `alignCursorOnActivate` (absolute mode) |
| `set_rudder_pos` | `rudder.alignCursor` |
| `rudder_return` | `rudder.returnToCenter` |
| `rudder_deflection_distance` | `rudder.deflectionDistance` |
| `rudder_return_speed` | `rudder.returnSpeed` |
| `change_cursor` | not available, see above |

To fly the way the plugin does, set the mouse mode to absolute.

The MouseButtons `.prf` lines become entries in `buttonActions`. `Mouse-Forward CTRL sim/flight_controls/landing_gear_toggle` turns into `{ "trigger": "Ctrl+MouseForward", "action": "GEAR_TOGGLE" }`. The plugin's LMB, RMB and similar mouse button modifiers are not supported. Wheel bindings are replaced by the throttle option.

## Building from source

You need the .NET 10 SDK.

```
dotnet build
dotnet test
dotnet publish src/MsfsMouseYoke/MsfsMouseYoke.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:EnableCompressionInSingleFile=true -o publish
```

`src/MsfsMouseYoke.Core` has the yoke mapping, rudder and throttle logic, input routing and settings. It has no Windows dependencies and is what the tests cover. `src/MsfsMouseYoke` is the WPF app. It holds the SimConnect calls, the low-level mouse and keyboard hooks, which run on a thread of their own, and the windows. SimConnect is loaded at runtime with P/Invoke, so the project builds without the SDK installed.

## License

MIT, see [LICENSE](LICENSE). BetterMouseYoke and MouseButtons are also MIT licensed, copyright 2019 Torben Könke. This app reimplements how they behave in C# and does not include their code. SimConnect.dll is Microsoft's, see above.
