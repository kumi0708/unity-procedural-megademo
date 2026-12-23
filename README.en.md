# Beyond the Editor

[日本語](README.md)

A three-minute real-time megademo made with Unity 6 and HDRP. It contains no model, texture, animation or music files: every shape, surface, movement and sound is computed from C# and HLSL.

![Humpback whale](Docs/Images/life.jpg)

It runs as a Windows application. You can watch the film, or fly freely through each scene.

## Play

Double-click `Builds/Release/BeyondTheEditor.exe`, or the same file in the release ZIP.

| Menu | What it does |
|---|---|
| Watch the film | Seven chapters, 180 seconds |
| Explore freely | Fly through 11 places; freeze or rewind time |
| Choose a chapter | Start from any chapter |
| Settings | Quality, resolution, volume, language, look sensitivity, reduced flashing, FPS display |
| App info | Build environment, this PC, content counts, app structure |

The frame rate is shown at the top left. Press `I` to open App info at any time.

While exploring, use `W A S D` to move, `Q` `E` to go down and up, drag to look, the wheel to change speed, and `Space` to freeze time. Press `R` during the film to leave the director's camera on the spot. The [player guide](Docs/PLAYER_README.txt) lists every control.

## Chapters

| Time | Chapter | Contents |
|---|---|---|
| 0:00 | Origin | A spiral galaxy of a million stars; a black hole drawn by bending light rays |
| 0:20 | Genesis | From a planet to valleys, forest and coast; eroded terrain, six tree species |
| 0:50 | Life | A humpback whale and 7,000 fish |
| 1:20 | Civilization | A city at night in the rain: 1,200 buildings, 600 moving cars, 1,500 pedestrians |
| 1:50 | Collapse | A tower breaks into 300 fragments, then runs backwards |
| 2:20 | Beyond | A fleet of 64 ships, then a fractal corridor made only of equations |
| 2:50 | Return | Everything turns back into points of light |

| | |
|---|---|
| ![Origin](Docs/Images/origin.jpg) | ![Genesis](Docs/Images/genesis.jpg) |
| ![Civilization](Docs/Images/civilization.jpg) | ![Collapse](Docs/Images/collapse.jpg) |
| ![Beyond](Docs/Images/beyond.jpg) | ![Return](Docs/Images/return.jpg) |

All pictures are frames of the built application.

## See how it is made

Press `G` during the film to step through the construction of a scene, or `T` for technical information.

## Build

You need Unity 6000.6.9f1 with Windows Build Support, and PowerShell 5.1 or later. No Editor window is needed.

```powershell
powershell -File Scripts/setup.ps1
```
```powershell
powershell -File Scripts/build.ps1
```
```powershell
powershell -File Scripts/test.ps1
```

The documents below are in Japanese: [architecture](Docs/ARCHITECTURE.md), [techniques](Docs/TECHNIQUES.md), [build guide](Docs/BUILD.md), [UE5 comparison](Docs/COMPARISON_UE5.md), [status and measurements](Docs/IMPLEMENTATION_STATUS.md).
