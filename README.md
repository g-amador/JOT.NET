# 🎮 JOT.NET

<p align="center">
  <strong>A Modular Multi-purpose Game Engine for .NET</strong>
</p>

<p align="center">
  Infrastructure • Core • Toolkits • Framework
</p>

---

JOT.NET is a modern C#/.NET reimplementation of the original Java-based [JOT](https://github.com/g-amador/JOT) (Just One Thing) engine.

Designed for experimentation, education, prototyping, and Massively Multiplayer Online Games (MMOGs), it utilizes a modular architecture where subsystems can be extended or replaced independently.

---

## 🚧 Project Status

JOT.NET is currently **experimental and not production ready**. Current priorities include:

- Engine architecture established (Infrastructure + Core layers)
- Infrastructure layer implemented and runtime-validated
- Core engine systems (Math, Rendering, Audio) implemented and runtime-validated
- Core Template validation is complete (Steps 1-9 closed 2026-11-23; the AudioDemo early stop was confirmed interactively on 2026-12-05); the four pre-Toolkits common-layer steps are implemented and runtime-validated
- RayDemo now has a terminal-first interactive render setup: the terminal asks for the pass budget and one of five standard resolutions with measured time estimates, then renders every pass before opening the window, which shows only the finished image. The optional second scene imports an assets/models triangle mesh and renders it through a demo-local BVH with Möller–Trumbore intersection; the model is centred on the floor with the mirror and glass spheres hidden, and the image displays upright.
- VoxelEditor provides a Minecraft-style construction world with mouse look, WASD flying, textured blocks by default (`T` switches between textures and flat colors), an on-screen texture palette (`P`) backed by `assets/textures/materials` with `None` as the default, left-place/right-remove editing, and lossless single-file text glTF 2.0 save/load (`.gltf` with an embedded buffer) in `assets/models/voxel`. F5 saves the next increment of the current model name (`demo-check` → `demo-check1` → `demo-check2`), F7 deletes a selected model, F9 loads a model, and the help starts hidden until H is pressed.
- RayCastDemo provides a playable Wolfenstein-style 2.5D raycasting level with textured walls, animated enemy sprites, three weapons, hitscan combat, one-shot positional audio, and on-screen controls.
- Completed pre-Phase 3 steps (no Toolkits/Framework dependency): (1) mouse input in the Silk input context, (2) RayDemo triangle-mesh + BVH rendering, (3) the VoxelEditor that saves a single-file text glTF 2.0 document (`.gltf`, non-binary, embedded buffer) and reloads it for further editing, and (4) demo polish with a shared on-screen HUD, live material colors, all three bounding volumes and Duke collision movement. The written glTF file is also imported through Assimp in the demo's headless self-test.
- Planned: a full-stack 3D FPS level demo once all layers are complete, growing RayDemo into a Quake II-like game/engine demo with numbered levels and a level-select menu; later Toolkits/Framework features (ECS, Physics, Scenes, Assets) will migrate the demos' hand-rolled gameplay plumbing without redesigning their renderers.
- Networking architecture prepared for later MMO support

---

## 🎯 Design Goals

JOT.NET is designed around the following objectives:

✅ Modular architecture with replaceable subsystems

✅ MMO-first design and browser client support

✅ Educational value and clean dependency flow

✅ Long-term maintainability within the modern .NET ecosystem

---

## 📑 <a name="toc">Table of Contents</a>

1. [📜 Origins](#origins)
2. [🏗️ Architecture](#architecture)
3. [🌐 MMO & Browser Strategy](#mmo-and-browser-strategy)
4. [🧩 Layer Responsibilities](#layer-responsibilities)
5. [📂 Project Organization](#project-organization)
6. [🛠️ Technology Stack](#technology-stack)
7. [⚙️ Installation](#installation)
8. [🚀 Usage](#usage)
9. [🎮 Demos and Templates](#demos-and-templates)
10. [🤝 Contributing](#contributing)
11. [📄 License](#license)
12. [📬 Contact](#contact)

---

## 📜 <a name="origins">Origins</a>

JOT.NET modernizes the original JOT vision—demonstrating that engines can be collections of isolated components rather than monolithic systems. While the conceptual architecture remains faithful to the original research, the technology stack has been updated for the .NET ecosystem.

GitHub Repository:  
Presentation: https://goo.gl/i9eJFy
Research Paper: https://goo.gl/sGBVQT

| Original JOT (Java) | JOT.NET (.NET) |
|---------------------|----------------|
| JOGL / JogAmp	| Silk.NET |
| Apache Commons Math | System.Numerics |
| xmlbeans 2.6.0 | AssimpNet |
| JGroups | DotNetty |
| NetBeans | VS / VS Code / Rider |
| Maven	| .NET SDK / NuGet / CPM |
| Java Desktop Client | Desktop + Browser Clients |

[Back to Table of Contents](#toc)

---

## 🏗️ <a name="architecture">Architecture</a>

JOT.NET employs a strict layered architecture where dependencies only flow downward:

`Framework` → `Toolkits` → `Core` → `Infrastructure`

A module may extend any module from a lower layer — not only the adjacent one:

| Layer | May extend |
|---------------|-----------------------------------|
| Framework | Toolkits, Core, Infrastructure |
| Toolkits | Core, Infrastructure |
| Core | Infrastructure, Core modules |
| Infrastructure | — (bottom layer; third-party glue only) |

Nothing from Core is implemented in Infrastructure: Infrastructure wraps
third-party libraries and implements only its own glue contracts.

### Core Principles

- Replaceability: Subsystems can be swapped without affecting the rest of the engine.
- No Circularity: Lower layers must never be aware of higher layers; cross-layer shortcuts are forbidden.
- Infrastructure as Adapter: This layer isolates external libraries (Windowing, Graphics, Networking) from engine logic.
- Minimal Core: Contains only essential functionality (Math, Resource abstractions, Rendering basics). A basic app can run on `Infrastructure + Core` alone.
- Optional Toolkits: Advanced features (AI, ECS, Physics) are provided as optional extensions.
- Productivity Framework: Reduces boilerplate (Scene/Asset management) without being mandatory.

[Back to Table of Contents](#toc)

---

## 🌐 <a name="mmo-and-browser-strategy">MMO & Browser Strategy </a>

MMO-First: Networking is a first-class concern, not an add-on. The engine is built for client/server separation, state synchronization, and scalability from the ground up.

Browser Support: To maximize accessibility and reuse, browser clients are implemented via Blazor WebAssembly, WebSockets, and MudBlazor.

[Back to Table of Contents](#toc)

---

## 🧩 <a name="layer-responsibilities">Layer Responsibilities</a>

| Layer	| Responsibility | Example Projects |
|-------|----------------|------------------|
| Infrastructure | External adapters & platform specifics | `JOT.Infrastructure.Silk`, `.Assimp`, `.DotNetty` |
| Core | Universal engine requirements | `JOT.Core.Math`, `.IO`, `.Rendering`, `.Physics` |
| Toolkits | Optional advanced functionality | `JOT.Toolkit.AI`, `.ECS`, `.Networking`, `.Serialization` |
| Framework	| High-level boilerplate reduction | `JOT.Framework.Application`, `.GUI`, `.Managers` |

[Back to Table of Contents](#toc)

---

## 📂 <a name="project-organization">Project Organization</a>

```text
JOT.NET/
├── AI.md                           # Prompts for expanding the game
├── ARCHITECTURE.md                 # Detailed project architecture & directory structure
├── assets/
│   ├── demos/                      # Demos captures used by this README
│   ├── HOG2/                       # Benchmark maps for pathfinding research
│   ├── models/                     # Wavefront OBJ (.obj) + glTF 2 (.gltf/.glb) library
│   ├── sounds/                     # Game-ready PCM WAV library (categorized)
│   ├── templates/                  # Templates captures used by this README
│   └── textures/                   # Texture library (materials, skybox, skydome)
├── LICENSE                         # License details
├── README.md                       # Main project documentation
└── src/
    ├── JOT.NET.slnx
    ├── clients/
    ├── demos/
    ├── engine/
    │   ├── core/
    │   ├── infrastructure/
    │   ├── toolkits/
    │   └── framework/
    ├── server/
    └── templates/
```

For a complete, file-by-file breakdown of the repository, see [ARCHITECTURE.md](https://github.com/g-amador/JOT.NET/blob/main/ARCHITECTURE.md).

[Back to Table of Contents](#toc)

---

## 🛠️ <a name="technology-stack">Technology Stack</a>

| Purpose | Technology |
|----------|------------|
| Desktop Client | Silk.NET |
| Browser Client | Blazor WebAssembly |
| Browser UI | MudBlazor (planned) |
| Mathematics | System.Numerics |
| Model Loading | AssimpNet |
| Networking | DotNetty |
| Serialization | Protocol Buffers |
| 3D Audio | OpenAL via Silk.NET (natives via OpenAL.Soft) |
| Package Management | Central Package Management (CPM) |

[Back to Table of Contents](#toc)

---

## ⚙️ <a name="installation">Installation</a>

### Prerequisites

- .NET SDK 10.0+
- Git
- IDE: Visual Studio 2026 or VS Code

### Setup 

```bash
git clone https://github.com/g-amador/JOT.NET.git
cd JOT.NET
dotnet restore
dotnet build
```

### Verification

```bash
dotnet run --project src/templates/CoreTemplate
```

Per-demo features and their implementation status are listed under [Demos and Templates](#demos-and-templates). Detailed engine validation checklists and dated evidence are maintained in [AI.md](AI.md).

[Back to Table of Contents](#toc)

---

## 🚀 <a name="usage">Usage</a>

To launch a project:

```bash
dotnet run --project src/templates/CoreTemplate
# Full template (Phase 4 placeholder)
dotnet run --project src/templates/FullTemplate
# Minecraft-style voxel editor and text glTF round trip
dotnet run --project src/demos/VoxelEditor
```

[Back to Table of Contents](#toc)

---

## 🎮 <a name="demos-and-templates">Demos and Templates</a>

Every demo is a standalone application built only on **Infrastructure + Core**. Each one proves a subsystem end to end, runs without Toolkits or Framework, and can be launched directly from the repository. The animated captures below live in `assets/demos/` and `assets/templates/` and link to their full-size GIFs.

### Demos

#### AudioDemo

[![AudioDemo](assets/demos/AudioDemo.gif)](assets/demos/AudioDemo.gif)

**What it does:** exercises `JOT.Core.Audio` through the OpenAL infrastructure glue, from device and listener setup to synthesized tones, WAV files, transcribed melodies and positional playback. Run it with `dotnet run --project src/demos/AudioDemo`.

| Feature | Status |
|---|---|
| OpenAL device and listener lifecycle | ✅ Implemented |
| Engine-synthesized sine tones | ✅ Implemented |
| WAV file playback (`assets/sounds`) | ✅ Implemented |
| Transcribed melodies (Super Mario, Tetris, Zelda: Song of Storms) | ✅ Implemented |
| Positional playback to the right of the listener | ✅ Implemented |
| Menu selection, early stop and clean quit (`Q`) | ✅ Implemented |

#### RayDemo

[![RayDemo](assets/demos/RayDemo.gif)](assets/demos/RayDemo.gif)

**What it does:** renders a smallpt-faithful CPU Monte Carlo path tracer into an engine window, with an optional imported triangle mesh rendered through a demo-local BVH. It proves the rendering and image-upload path without the raster pipeline. Run it with `dotnet run --project src/demos/RayDemo`.

| Feature | Status |
|---|---|
| Modified Cornell box with diffuse, specular and glass BRDFs | ✅ Implemented |
| Global illumination, explicit light sampling, tent antialiasing and Russian roulette | ✅ Implemented |
| Multithreaded passes striped across all logical cores | ✅ Implemented |
| Live 1280x720 window with auto-close at the pass budget and Escape to exit | ✅ Implemented |
| Terminal-first pass budget and resolution setup with time estimates | ✅ Implemented |
| Optional triangle-mesh scene through a demo-local BVH (Möller–Trumbore, median split, slab traversal) | ✅ Implemented |
| Upright display quad for rendered images and imported models | ✅ Implemented |

#### RayCastDemo

[![RayCastDemo](assets/demos/RayCastDemo.gif)](assets/demos/RayCastDemo.gif)

**What it does:** runs a playable Wolfenstein-style 2.5D FPS on top of Infrastructure + Core, combining raycasting, sprites, combat, a HUD and positional audio in one game loop. Run it with `dotnet run --project src/demos/RayCastDemo`.

| Feature | Status |
|---|---|
| Wolfenstein-style 2.5D raycasting with textured, y-side-shaded walls | ✅ Implemented |
| Animated depth-buffered enemy billboards with chase, attack and death frames | ✅ Implemented |
| Hit points, health bar, win at zero enemies and "You died." at zero HP | ✅ Implemented |
| Three weapons (pistol, machine gun, shotgun) with distinct sheets, cooldowns and damage | ✅ Implemented |
| Hitscan combat with one-shot positional gunshot and hit sounds | ✅ Implemented |
| Map loading from the plain-text asset `assets/maps/raycast01.map` | ✅ Implemented |
| On-screen bitmap HUD with hidden help (`H`) and per-axis wall sliding | ✅ Implemented |

#### VoxelEditor

[![VoxelEditor](assets/demos/VoxelEditorDemo.gif)](assets/demos/VoxelEditorDemo.gif)

**What it does:** provides a Minecraft-style construction world with mouse look, flying movement, textured blocks, an on-screen texture palette and lossless single-file glTF save/load. It validates mouse input, the material atlas and the demo-local glTF round trip. Run it with `dotnet run --project src/demos/VoxelEditor`.

| Feature | Status |
|---|---|
| Sparse voxel grid with left-click placement and right-click removal | ✅ Implemented |
| Center-screen ray/AABB picking with a target outline | ✅ Implemented |
| Flying first-person camera (TAB or click to capture, WASD, SPACE/SHIFT) | ✅ Implemented |
| Textured blocks by default from a shared material atlas; `T` toggles flat colors | ✅ Implemented |
| Texture palette (`P`) with real swatches, wheel/arrow/click selection and `None` default | ✅ Implemented |
| Single-file text glTF 2.0 save/load with embedded buffer and the grid kept in `extras` | ✅ Implemented |
| `F5` incrementing save names, `F9` load picker and `F7` delete picker | ✅ Implemented |
| Help hidden by default (`H`), and Escape dismisses panels before closing | ✅ Implemented |

### Templates

#### Core Template

[![Core Template](assets/templates/CoreTemplate.gif)](assets/templates/CoreTemplate.gif)

**What it does:** acts as the reference application for the minimum viable engine. It uses only **Infrastructure + Core** and validates the complete scene pipeline end to end, from windowing and input to models, sky, shadows, HUD and audio. Start from it when a project should stay dependency-light. Run it with `dotnet run --project src/templates/CoreTemplate`.

| Feature | Status |
|---|---|
| Windowing and keyboard/mouse input | ✅ Implemented |
| Six camera views (orbit, cow-side, top-down, Duke first/third person, Duke top-down) | ✅ Implemented |
| Directional lighting and shadows | ✅ Implemented |
| OBJ/glTF model loading | ✅ Implemented |
| Selectable skybox and skydome with runtime face adjustments (`1`–`4`) | ✅ Implemented |
| Debug volumes (AABB, OBB, bounding sphere) with per-axis collision sliding | ✅ Implemented |
| Shared bitmap HUD | ✅ Implemented |
| Camera zoom (`Z`/`X`) and Duke height (`Q`/`E`) | ✅ Implemented |
| Positional audio emitter fired with `SPACE` | ✅ Implemented |

#### Full Template (Phase 4 placeholder)

**Full Template** (`src/templates/FullTemplate`) is the counterpart that **will** demonstrate the complete engine stack — **Infrastructure + Core + Toolkits + Framework** — using the same scenario expressed through the higher-level services. Its purpose is twofold: show the full set of engine capabilities, and show the **reduction in application code** compared with the Core Template, because scenes, asset management, application lifecycle and gameplay plumbing move into Toolkits and Framework. It is a Phase 4 target and is currently a placeholder; the Core Template remains the validated reference until those layers land.

[Back to Table of Contents](#toc)

---

## 🤝 <a name="contributing">Contributing</a>

Contributions are welcome, including:

- Bug reports
- Feature requests
- Documentation improvements
- Examples and demos
- Engine components and toolkits

When contributing, please respect the layered architecture and keep Core minimal.

[Back to Table of Contents](#toc)

---

## 📄 <a name="license">License</a>

JOT.NET is released under the **MIT License**.

See the [LICENSE](https://github.com/g-amador/JOT.NET/blob/main/LICENSE) file for details.

[Back to Table of Contents](#toc)

---

## 📬 <a name="contact">Contact</a>

If you have questions, suggestions, feedback, or would like to share a project built with JOT.NET, feel free to get in touch:

📧 **g.n.p.amador@gmail.com**

If you extend JOT.NET, create templates, demos, games, or ports based on it, I would be delighted to hear about it.

[Back to Table of Contents](#toc)

---