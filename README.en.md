# Beyond the Editor

[日本語](README.md) | **English**

A three-minute real-time megademo made with Unity 6 and HDRP. It uses no model, texture, animation or music files. Every shape, surface, movement and sound is computed in C# and HLSL.

![A city at night in the rain](Docs/Images/civilization.jpg)

**[Download (Windows 64-bit, 57 MB)](https://github.com/kumi0708/unity-procedural-megademo/releases/latest/download/BeyondTheEditor-win64.zip)** | [Release notes](https://github.com/kumi0708/unity-procedural-megademo/releases/latest)

Extract the whole ZIP and open `BeyondTheEditor.exe`. The app is not signed, so Windows may show a warning.

It runs as a Windows application. You can watch the film, or fly freely through each scene.

- **No asset files**: random seeds are fixed, so the same world is built every time.
- **Everything is a function of time**: jump to any moment instantly, or play it backwards.
- **No Editor window needed**: generation, builds, tests, captures and measurements all run from the command line.

## Seven chapters

| Time | Chapter | Contents |
|---|---|---|
| 0:00 | Origin | A spiral galaxy of a million stars; a black hole drawn by bending light rays |
| 0:20 | Genesis | From a planet to valleys, forest and coast; eroded terrain and 80,000 trees |
| 0:50 | Life | A humpback whale and 7,000 fish |
| 1:20 | Civilization | A rainy city at night: 1,200 buildings, 600 moving cars, 1,500 pedestrians |
| 1:50 | Collapse | A tower breaks into about 300 fragments, then runs backwards |
| 2:20 | Beyond | A fleet of 64 ships, then a fractal corridor made only of equations |
| 2:50 | Return | Everything turns back into points of light |

| | |
|---|---|
| ![Origin](Docs/Images/origin.jpg) | ![Genesis](Docs/Images/genesis.jpg) |
| ![Life](Docs/Images/life.jpg) | ![Collapse](Docs/Images/collapse.jpg) |
| ![Beyond](Docs/Images/beyond.jpg) | ![Return](Docs/Images/return.jpg) |

All pictures are frames of the built application. Counts are for the High quality setting.

## How it works

### A world decided by time alone

Each chapter is a function `Evaluate(t)` of time only. It never relies on the previous frame, so seeking, pausing and reverse playback all use the same path. The previous state needed for motion vectors is computed again from the previous time.

The rigid-body collapse is the one part that cannot start in the middle. It is solved for 12 seconds while loading, recorded, and read back during playback.

```mermaid
flowchart LR
  T[Time t] --> S[Chapter Evaluate]
  S --> V[Vertex shader: position and shape]
  S --> F[Full-screen passes: sky, sea, fog, SDF]
  C[Meshes and buffers built in C#] --> V
  V --> H[HDRP lighting]
  H --> F
  F --> P[STP, bloom, ACES]
```

### Origin: bent light

The black hole is not a picture. Each pixel marches a light ray in small steps, with the bending that matches the Schwarzschild light path `d²u/dφ² = -u + 3Mu²`. That is why the far side of the disc appears to rise over the top. The orbits of the galaxy's stars are functions of time too, so the CPU updates nothing per frame.

### Genesis: eroded terrain and a forest

Ridged noise goes through hydraulic erosion with 320,000 droplets, and thermal erosion that lets steep soil slide. Height and slope then decide where rock, grass, snow and forest appear.

| Base noise | Ridges and erosion | Height and slope | Vegetation |
|---|---|---|---|
| ![](Docs/Images/terrain-1.jpg) | ![](Docs/Images/terrain-2.jpg) | ![](Docs/Images/terrain-3.jpg) | ![](Docs/Images/terrain-4.jpg) |

![Inside the forest](Docs/Images/forest-floor.jpg)

- Six tree species are built from recursive branches and cards of leaf clusters. The leaf shapes are baked as distance fields at start-up.
- Distant trees dissolve into pictures of the real model taken from 24 directions, also at start-up.
- Grass, ferns, flowers and rocks grow in the vertex shader from a grid that follows the camera.

### Life: a whale from cross-sections

Cross-section curves along the body become rings, and the rings are joined into a surface. Swimming is a travelling wave along the spine that grows towards the tail. The same formula exists on the CPU, and a test checks that it matches the GPU result.

| Sections | Triangles and fins | Normals | Swimming | Particles |
|---|---|---|---|---|
| ![](Docs/Images/life-section.jpg) | ![](Docs/Images/life-wireframe.jpg) | ![](Docs/Images/life-normals.jpg) | ![](Docs/Images/life-swim.jpg) | ![](Docs/Images/life-particles.jpg) |

### Civilization: rooms behind flat walls

A shape grammar builds the city in order: roads, blocks, lots, buildings.

| Roads | Blocks | Building masses |
|---|---|---|
| ![](Docs/Images/city-1-roads.jpg) | ![](Docs/Images/city-2-blocks.jpg) | ![](Docs/Images/city-3-massing.jpg) |

- The rooms behind the windows have no mesh. The shader intersects the view ray with a box, then draws shelves, desks, curtains and people from formulas.
- Wet roads reflect shops and signs that are outside the screen, because the shader works out where each reflected ray meets the street front.
- For cars and pedestrians, the GPU holds only routes and start times. Positions come from the current time.

### Collapse: cut, solve, rewind

The tower is cut into about 300 Voronoi cells and the rigid-body result is recorded. Slow motion and rewinding only change which moment of the recording is read. A test checks that the volumes of the pieces add up to the original tower.

| Voronoi cells | Fragments |
|---|---|
| ![](Docs/Images/collapse-cells.jpg) | ![](Docs/Images/collapse-fragments.jpg) |

### Beyond: a corridor of equations

The final corridor contains no triangles. It is the distance field of a Menger lattice, drawn by ray marching with up to 128 steps. The picture on the right shows evaluations per pixel; yellow means more work.

| Final image | Evaluations |
|---|---|
| ![](Docs/Images/beyond.jpg) | ![](Docs/Images/beyond-steps.jpg) |

### Sound

The 72-bar score at 96 BPM is computed with additive synthesis, FM, noise, delay and reverb. Chapters change on bar lines, and any drift between sound and picture is corrected a little every frame.

More detail, in Japanese: [techniques](Docs/TECHNIQUES.md) and [architecture](Docs/ARCHITECTURE.md).

## The application

| Title | Choose a place |
|---|---|
| ![](Docs/Images/title.jpg) | ![](Docs/Images/places.jpg) |
| **Explore freely** | **App info** |
| ![](Docs/Images/explore.jpg) | ![](Docs/Images/info.jpg) |

| Mode | Controls |
|---|---|
| Exploring | `W A S D` move, `Q` `E` down and up, drag to look, wheel for speed, `Space` freezes time |
| Film | `←` `→` skip 5 seconds, `1`–`7` jump to a chapter, `R` free camera on the spot |
| Behind the scenes | `G` construction steps, `T` technical information, `I` app info |

The frame rate is shown at the top left. Settings cover quality, resolution, volume, language (Japanese or English) and reduced flashing. The [player guide](Docs/PLAYER_README.txt) lists every control.

## Performance

Measured on a laptop with a GeForce RTX 2060 at 1920×1080, High quality (75% internal resolution with STP), over three runs of 180 seconds.

| | Run 1 | Run 2 | Run 3 |
|---|---:|---:|---:|
| Average fps | 96.9 | 103.4 | 90.9 |
| 1% low | 26.7 | 33.5 | 23.5 |

It does not hold 60 fps at every moment. The [status page](Docs/IMPLEMENTATION_STATUS.md) (Japanese) has results per chapter and what is known about the dips.

## Build

You need Unity 6000.6.9f1 with Windows Build Support, and PowerShell 5.1 or later.

```powershell
powershell -File Scripts/setup.ps1
```
```powershell
powershell -File Scripts/build.ps1
```

This creates `Builds/Release/BeyondTheEditor.exe`. Run the tests with:

```powershell
powershell -File Scripts/test.ps1
```

The [build guide](Docs/BUILD.md) (Japanese) also covers captures and measurements.

## Folders

| Path | Contents |
|---|---|
| `Assets/Megademo/Runtime` | C# for chapters, generation, rendering, sound and UI |
| `Assets/Megademo/Shaders` | HLSL |
| `Assets/Megademo/Editor` | Generation and builds called from the command line |
| `Assets/Megademo/Tests` | EditMode and PlayMode tests |
| `Scripts` | PowerShell for builds, tests, captures and measurements |
| `Docs` | Design and technique documents |

## License

[MIT License](LICENSE) © 2026 shiraiAtu

Unity itself and the Unity packages are covered by their own licenses.
