# SimConnect.dll

This is the SimConnect client library from the Microsoft Flight Simulator
SDK. It is built into MsfsMouseYoke.exe so that nobody has to install the
SDK or copy files around to use the app.

- Taken from the MSFS SDK Core installer 0.24.6.0
  (`MSFS_SDK_Core_Installer_0.24.6.0.zip` on sdk.flightsimulator.com), where
  it installs to `MSFS SDK\SimConnect SDK\lib\SimConnect.dll`.
- The installer is signed by Microsoft Corporation. The DLL inside it is not
  signed on its own, but its MD5 matches the hash the signed installer keeps
  for it in its `MsiFileHash` table.
- 64-bit, 67,072 bytes.
- MD5 `2c035942cccc83d01dfdd762d6509499`
- SHA-256 `cffb74b62b596a897b0ff101bac3d66ea10236c540c75864658b451ffd1e6513`

It works with MSFS 2020, and MSFS 2024 also accepts clients built with the
2020 SDK.

The file belongs to Microsoft and is not covered by this repo's MIT license.
Microsoft has not published separate terms for passing the DLL on outside
the SDK; other free tools, Little Navmap among them, ship it the same way.
If you hold the rights and want it taken out, open an issue.

## Using a different copy

The app looks for SimConnect.dll in this order and uses the first one it
finds:

1. The file or folder picked in Settings.
2. Next to MsfsMouseYoke.exe.
3. This built-in copy.
4. The MSFS 2024 and 2020 SDK folders.

At startup the built-in copy is written to
`%LOCALAPPDATA%\MsfsMouseYoke\SimConnect\<hash>\SimConnect.dll` and checked
against its SHA-256 before it is loaded.
