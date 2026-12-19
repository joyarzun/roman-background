# Roman Background

Explore the Orion Nebula on your Windows desktop. Hover over a star for five seconds to zoom from the whole mosaic to individual image pixels. The wallpaper runs behind your icons on the primary display.

**[Download the portable Windows x64 ZIP](https://github.com/joyarzun/roman-background/releases/latest/download/Roman-Background-win-x64.zip)** · [All releases](https://github.com/joyarzun/roman-background/releases)

<picture>
  <source media="(prefers-reduced-motion: reduce)" srcset="docs/overview.png">
  <img src="docs/roman-zoom.gif" width="100%" alt="Hovering over the Orion Nebula zooms in to reveal individual stars and a light-year ruler. Moving the pointer away restores the full view.">
</picture>

## Run on Windows

1. Download the portable ZIP and choose **Extract All**. Keep `Roman.exe` and `Orion.tiles` together. The ZIP includes the ready-to-use image cache.
2. Open **Roman.exe** in the extracted folder. The app runs offline and requires no installer. It was tested on Windows 11 x64 with .NET Framework 4.8.
3. Press **Win+D** and move your pointer onto the nebula.

If you download just `Roman.exe`, save the [original Orion JPEG](https://assets.science.nasa.gov/content/dam/science/missions/rst/releases/2026/12/STScI-01M912197P56F57W76FA1F75HH.jpg/jcr:content/renditions/100-Cropped.jpeg) as `Roman.jpg` beside it. The first launch builds the cache. The GitHub source archives require [building from source](#build-and-verify).

## Controls

- Hold still over a star. The view eases in over five seconds and stops at one image pixel per physical display pixel. It stays there while you hold still.
- Move to another spot to pull back and select a new target. Small movements are ignored.
- Move over a window, the taskbar or a side margin to see the whole photo again. The wallpaper leaves desktop clicks and dragging to Windows.
- Look for a gold and white star on a purple disc in the notification area, possibly under the hidden-icons arrow. Click once to pause or resume. Right-click for **Fill screen (crop)** or **Exit Roman**. Exit reveals your existing Windows wallpaper.

The entire near-square photograph fits on screen by default. The dark margins keep the full field visible on a widescreen monitor. Fill mode crops from the center. The app does not register itself at sign-in or change the Windows wallpaper setting.

## Photo name and distance ruler

The lower-right caption identifies **Orion Nebula** and credits NASA’s Nancy Grace Roman Space Telescope. It stays visible as you zoom. Right-click the tray star and uncheck **Show photo name** to hide the caption independently of the ruler.

As you zoom in, a small scale bar appears in the lower right. Its label spans the entire line. Each of the four divisions covers a quarter of that distance. The ruler stays visible at full detail and fades out as the overview returns. Right-click the tray star and uncheck **Show distance ruler** to hide it for this session.

The ruler estimates projected lengths at the distance of the Orion Nebula. Foreground stars and background galaxies can be much closer or farther away. Two stars that look close together may also be separated along the line of sight.

[NASA's image page](https://science.nasa.gov/asset/roman/orion-nebula/) describes a field about 42 light-years across and lists a distance of 1,400 light-years. The [Roman team's release](https://science.nasa.gov/missions/roman-space-telescope/nasas-roman-image-of-orion-nebula-showcases-widespread-star-birth/) and this JPEG's embedded AVM metadata use 1,500 light-years. Roman uses the latter value with the JPEG's angular scale of 0.11 arcseconds per pixel. That gives about 0.0008 light-years per native pixel, or roughly 41 by 38 light-years for this crop. This calibration is specific to this image.

## Files

Keep **Roman.exe** and **Orion.tiles** together. The 539 MiB cache has six levels of detail and 12,624 JPEG tiles. The finest level uses the original pixel dimensions, re-encoded at quality 97. The original **Roman.jpg** is untouched. To rebuild the cache, exit the app, move Orion.tiles out of this directory and reopen Roman.exe with Roman.jpg present. The tray icon shows preparation progress.

## Add another image

Roman displays **one image at a time**. Keep a separate folder for each wallpaper so you can switch back without rebuilding. The example below uses Carina and leaves the original Orion files untouched.

For the full build below, start with a [source checkout](https://github.com/joyarzun/roman-background) containing `build.ps1`, `src` and `checks`. The portable ZIP supports the quick preview described in step 4.

### 1. Choose a JPEG

Open [NASA’s Roman First Images gallery](https://science.nasa.gov/mission/roman-space-telescope/first-images/), select a photo, and scroll to **Downloads**. Choose **100% Cropped** in JPEG format when available to avoid the irregular black edges of some mosaics. Otherwise choose **100%** JPEG. A 50% JPEG also works but has less detail at full zoom.

- Use a color RGB JPEG (`.jpg` or `.jpeg`) with neither dimension over 65,535 pixels. Choose an image larger than your display so there’s room to zoom.
- Skip the page thumbnail, video and print TIFF. Renaming a TIFF or PNG to `.jpg` won’t convert it.
- For this example, open [Carina Nebula Complex](https://science.nasa.gov/asset/roman/carina-nebula-complex/) and download the [100% Cropped JPEG, 39,242 × 27,743 pixels](https://assets.science.nasa.gov/content/dam/science/missions/rst/releases/2026/12/STScI-01M9127D0NP9VQR3GVYXKY7AYM.jpg/jcr:content/renditions/100-Cropped.jpeg). Allow about 600 MiB for this JPEG and its finished cache, plus extra space if rebuilding an existing cache.

### 2. Prepare a folder

Open PowerShell in the original `Roman background` folder containing this README. Run this block once per new image, changing `Carina` to a unique folder name each time.

```powershell
$folder = '.\Images\Carina'
if (Test-Path -LiteralPath $folder) { throw 'Choose an unused folder name.' }
New-Item -ItemType Directory -Path "$folder\checks" -Force | Out-Null
Copy-Item -LiteralPath .\build.ps1 -Destination $folder
Copy-Item -LiteralPath .\src -Destination $folder -Recurse
Copy-Item -Path .\checks\*.cs -Destination "$folder\checks"
Set-Location -LiteralPath $folder
```

Save the downloaded JPEG in that new folder as **`Roman.jpg`**. Turn on file name extensions in Explorer to avoid `Roman.jpg.jpeg`. Keep this PowerShell window open. It is now in the new folder.

```text
Roman background\
  Roman.exe                 Original Orion wallpaper
  Images\
    Carina\
      Roman.jpg             Downloaded JPEG
      build.ps1
      src\
      checks\
      Orion.tiles           Generated by -Pack, even for Carina
      Roman.exe             Generated by the build
```

### 3. Set the caption and scale

Edit only the files in the new image folder. The app uses values compiled into the executable and does not read the caption or ruler calibration from the JPEG automatically.

1. In `src\ScaleBar.cs`, change `PhotoName` to `"Carina Nebula Complex"`. Keep `Credit` for another Roman image or change it to match the source.
2. In `src\Roman.cs`, replace the displayed text `Orion Nebula` with `Carina Nebula Complex` and `Preparing Orion` with `Preparing Carina`. Leave the filename `Orion.tiles` and the single-instance mutex unchanged.
3. In `src\ScaleBar.cs`, replace the `LightYearsPerPixel` declaration. For the **exact Carina JPEG linked above**, its embedded metadata gives 7,500 light-years and 0.11 arcseconds per pixel.

```csharp
public const double LightYearsPerPixel = 7500 * 0.11 * Math.PI / (180 * 3600);
```

For a different photo, use its distance in light-years and angular scale in arcseconds per pixel in place of `7500` and `0.11`. If you know the physical width of the **exact crop**, you can instead divide that width in light-years by the downloaded width in pixels using decimal values. A half-size copy of the same field covers twice the distance per pixel.

**If the scale is unknown**, uncheck **Show distance ruler** in the tray menu each time you launch that wallpaper. Leave it off until you have a reliable calibration.

### 4. Build and switch

From the new image folder, run these commands one at a time. Wait for the packer to reach 100 and report the tile count before continuing. The Carina JPEG above produced 5,703 tiles in the test build.

```powershell
.\build.ps1 -Pack
.\build.ps1
```

Right-click the running wallpaper’s tray star and choose **Exit Roman**. Launch `.\Roman.exe` from the new folder. Check the title, hover for five seconds and move the pointer to zoom out. To switch back, exit again and open the original `Roman background\Roman.exe`.

| When something changes | What to run in that image’s folder |
| --- | --- |
| New or replaced JPEG | Exit that copy and run `.\build.ps1 -Pack`. An existing `Orion.tiles` takes priority over the JPEG. |
| Caption, credit or ruler edits | Exit that copy and run `.\build.ps1`. The tiles stay valid. |
| Both image and source edits | Run both commands, then reopen `Roman.exe`. |
| Quick preview without compiling | Copy only the original `Roman.exe` and the new `Roman.jpg` to an empty folder. Exit the running app and launch the copy. It builds the missing cache. Hide **Show photo name** and **Show distance ruler** because this executable still uses Orion’s settings. |

The automated `-Tests` checks expect Orion’s original dimensions, tile count and calibration. For another image, use the live `--verify` check below or update those expectations in the copied `checks\Tests.cs`.

## Build and verify

The x64 build uses the .NET Framework compiler and WPF on Windows. Exit Roman before rebuilding. From PowerShell in the project root, build the original Orion wallpaper with the following commands. The image and tile cache are excluded from Git.

```powershell
curl.exe -fL "https://assets.science.nasa.gov/content/dam/science/missions/rst/releases/2026/12/STScI-01M912197P56F57W76FA1F75HH.jpg/jcr:content/renditions/100-Cropped.jpeg" -o Roman.jpg
.\build.ps1 -Pack
.\build.ps1 -Tests
.\Roman.exe
```

Skip the download if you already have `Roman.jpg`. If you already have the matching `Orion.tiles` from the release, you can skip both the download and packing step.

- `.\build.ps1` compiles the executable.
- `.\build.ps1 -Pack` regenerates the tile cache from the JPEG.
- `.\build.ps1 -Tests` rebuilds, checks the camera, interaction and cache, and renders the three preview PNGs in checks.
- `.\Roman.exe --verify` briefly runs a simulated hover on the live desktop, tests tray commands, records timing and layer order in checks/desktop.log, then exits. Close any running copy first.
- `.\checks\Monitor.exe` shows a live thumbnail of the Windows desktop for two minutes, with a closer view of the lower-right corner below it. Use it during verification to check that the nebula appears behind the icons and that the ruler tracks the zoom.

The desktop host uses Explorer's window hierarchy. Windows shell updates can change this behavior. If the background disappears after Explorer restarts, exit and reopen Roman.

## Photograph

Explore the Orion Nebula and other images in [NASA’s Roman First Images gallery](https://science.nasa.gov/mission/roman-space-telescope/first-images/).

[Orion Nebula, Roman Wide Field Instrument, STScI 2026-208b](https://assets.science.nasa.gov/content/dam/science/missions/rst/releases/2026/12/STScI-01M912197P56F57W76FA1F75HH.jpg/jcr:content/renditions/100-Cropped.jpeg) · 51,651 × 47,274 pixels. Credit from the file metadata goes to NASA, STScI and Caltech/IPAC. Image processing by Joseph DePasquale (STScI), Robert Hurt (Caltech/IPAC), Alyssa Pagan (STScI), Dario Fadda (STScI) and Maxime Rizzo (NASA Goddard).
