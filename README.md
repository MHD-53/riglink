<h1 align="center">
  <img src="docs/logo.png" alt="RigLink logo" width="48" align="top">
  RigLink
</h1>

<p align="center">
  A live PC hardware dashboard for your phone or tablet.<br>
  RigLink runs on your Windows PC, reads sensor data from <b>MSI Afterburner</b>,
  and serves a clean dark dashboard over your local Wi-Fi.
</p>

<p align="center">
  <img src="https://img.shields.io/badge/.NET-10-512BD4" alt=".NET 10">
  <img src="https://img.shields.io/badge/ASP.NET_Core-Web_API-512BD4" alt="ASP.NET Core Web API">
  <img src="https://img.shields.io/badge/Platform-Windows_10%2F11-0078D4" alt="Windows 10/11">
  <img src="https://img.shields.io/github/v/release/MHD-53/riglink" alt="Latest release">
</p>

<p align="center">
  <a href="https://github.com/MHD-53/riglink/releases/latest">
    <img src="https://img.shields.io/badge/Download-Latest_Release-2ea44f?style=for-the-badge" alt="Download RigLink">
  </a>
</p>

![RigLink dashboard](docs/screenshot.png)

## Features

- **GPU:** temperature, usage, core clock, memory clock, power, VRAM, fan speed
- **CPU:** temperature, usage, clock, power
- **RAM:** used and available
- **FPS:** current FPS (while a game is running), plus 1% low during a benchmark
- Updates automatically (default: every 1 second) with a connection status indicator
- Shows only the sensors that are actually available on your PC
- Tray icon to open the dashboard, copy the link, pick the GPU and change the refresh interval
- Works on older browsers too, so an old phone or tablet can serve as a dedicated monitor (tested on Chrome 58, Android 7)

## Requirements

- Windows 10 or 11
- [MSI Afterburner](https://www.msi.com/Landing/afterburner/graphics-cards) running, with the sensors you want enabled
- RivaTuner Statistics Server (installed with Afterburner) for FPS data
- A phone or tablet on the same Wi-Fi network

## Getting started

1. Open MSI Afterburner, go to **Settings → Monitoring**, and tick the sensors you want to see
   (for example GPU temperature, GPU usage, Fan speed).
2. Run `riglink.exe`. A RigLink icon appears next to the clock.
3. If Windows asks about network access, allow it on **private networks**.
4. When RigLink starts, a notification shows the dashboard link. Open it on your phone. To get the link again, right-click the tray icon and choose **Copy link**.
   The address looks like `http://192.168.x.x:5050`. RigLink uses **port 5050** by default (you can change it in `appsettings.json`, see Settings below).

## Settings

Use the tray menu, or edit `appsettings.json`:

| Setting | Default | Meaning |
|---|---|---|
| `Dashboard:GpuNumber` | `1` | Which GPU to show. If it is not found, the first available GPU is used. |
| `Dashboard:RefreshIntervalMs` | `1000` | How often the dashboard updates, in milliseconds. |
| `Urls` | `http://0.0.0.0:5050` | Address and port RigLink listens on. |

## Can't connect from your phone?

1. Make sure the phone and the PC are on the **same Wi-Fi network**.
2. Open the link on the PC first (`http://localhost:5050`). If it works there, the problem is the network or the firewall.
3. Windows Firewall may be blocking RigLink. Open **PowerShell as administrator** and run:

   ```
   New-NetFirewallRule -DisplayName "RigLink" -Direction Inbound -Protocol TCP -LocalPort 5050 -Action Allow -Profile Private
   ```

4. Check that your Wi-Fi is set to a **Private** network in Windows settings. The rule above does not apply to Public networks.
5. If the link stopped working after a restart, the PC may have a new IP address. Use **Copy link** again, or set a fixed IP (see Notes).

## FPS not showing?

- Check that RivaTuner Statistics Server is running and that **Framerate** is ticked in Afterburner's Monitoring settings.
- Games with strict anti-cheat (such as CS2) may block RivaTuner, so no FPS is shown.
- **1% Low** appears only during an Afterburner benchmark. Tick **Framerate 1% Low** in Monitoring, then press your "Begin recording" hotkey in the game.

## Notes

- RigLink reads Afterburner's shared memory on the same PC, so it needs no account or password.
- The dashboard has **no login**. Use it only on a network you trust, and never expose the port to the internet.
- Give your PC a fixed local IP address (a DHCP reservation in your router) so the link on your phone does not change.
- GPU fan speed is shown when Afterburner reports it. It has not been tested on every GPU.
- If a sensor is missing from the dashboard, check that it is enabled in Afterburner's Monitoring settings.
- Bars use the min/max limits set in Afterburner's Monitoring settings. If a bar looks wrong, adjust the limits for that sensor there.

## Build from source

Windows only. Requires the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) and an internet connection for the first build.

```
git clone https://github.com/MHD-53/riglink.git
cd riglink
dotnet publish -c Release -r win-x64 --self-contained true -o publish
```

The output is in the `publish` folder. It includes .NET, so nothing else needs to be installed to run it.

## How it works

```
MSI Afterburner (shared memory)
        |
RigLink backend (ASP.NET Core, C#)
        |
        |  /api/snapshot  (JSON)
        v
Dashboard (HTML, CSS, JavaScript) on your phone
```

- The backend reads Afterburner's shared memory, so no Remote Server or password is needed.
- The dashboard polls `/api/snapshot` and updates the page without reloading.
- Plain HTML, CSS and JavaScript, with no frontend frameworks.

© 2026 MHD-53. All rights reserved.
