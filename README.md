# Gunk

He lives on your taskbar. He thinks he's a criminal genius. He isn't.

https://gunk.wtf

![Gunk celebrates too early and falls off the taskbar](flawless.gif)

## Get him

Download `Gunk-1.0.0.exe` from [Releases](../../releases) and run it. Windows 10 and 11, 64-bit. No installer.

Windows will warn you because the app isn't signed. Click "More info", then "Run anyway". Or read the source first.

## Make him leave

Hold Esc for two seconds. He puts back whatever he was holding.

## What he won't do

Close, type, click or delete anything. There is no network code. The only keys he ever sends are Ctrl+Tab and Ctrl+Shift+Tab, to flip a browser tab and flip it back.

He hides during games, fullscreen apps, screen sharing, Do Not Disturb and when the camera is on. When the microphone is on he stays, but behaves. Click his tray icon to see why he's being good, change his mood, or switch crimes off.

## Build

Needs the .NET 10 SDK.

    dotnet publish src/Gunk.csproj -c Release -r win-x64 --self-contained -p:PublishSingleFile=true

The art is assembled by `python tools/check.py` (needs Pillow and NumPy).

## Known limits

- If you use the browser while he has a tab flipped, he leaves the tab where it is. It's yours now.
- He can't see Esc while an administrator window is in front. Use the tray.
- Not tested: more than one monitor, scaling other than 100%, Explorer restarting, auto-hide taskbars, sleep and wake.

MIT license.
