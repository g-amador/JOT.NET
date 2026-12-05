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
- Core Template validation is complete (Steps 1-9 closed 2026-11-23; only the human-keypress AudioDemo early-stop check remains as a documented manual follow-up); the four pre-Toolkits common-layer steps are implemented and runtime-validated
- RayDemo now has a terminal-first interactive render setup: the terminal asks for the pass budget and one of five standard resolutions with measured time estimates, then renders every pass before opening the window, which shows only the finished image. The optional second scene imports an assets/models triangle mesh and renders it through a demo-local BVH with Möller–Trumbore intersection; the model is centred on the floor with the mirror and glass spheres hidden, and the image displays upright.
- VoxelEditor provides a Minecraft-style construction world with mouse look, WASD flying, wheel material selection, left-place/right-remove editing, and lossless text glTF 2.0 save/load (`.gltf` plus `.bin`). Its controls are drawn on screen with H toggling the help.
- RayCastDemo provides a playable Wolfenstein-style 2.5D raycasting level with textured walls, animated enemy sprites, three weapons, hitscan combat, one-shot positional audio, and on-screen controls.
- Completed pre-Phase 3 steps (no Toolkits/Framework dependency): (1) mouse input in the Silk input context, (2) RayDemo triangle-mesh + BVH rendering, (3) the VoxelEditor that saves text glTF 2.0 (`.gltf`, non-binary) and reloads it for further editing, and (4) demo polish with a shared on-screen HUD, live material colors, all three bounding volumes and Duke collision movement. The written glTF file is also imported through Assimp in the demo's headless self-test.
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
9. [🧪 Templates](#templates)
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
│   ├── HOG2/                       # Benchmark maps for pathfinding research
│   ├── models/                     # Wavefront OBJ (.obj) + glTF 2 (.gltf/.glb) library
│   ├── sounds/                     # Game-ready PCM WAV library (categorized)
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

Phase 2 — Core validation checklists:

```bash
dotnet run --project src/demos/CoreMathSmoke
dotnet run --project src/demos/AudioDemo
```

Math (JOT.Core.Math) - runtime-validated (CoreMathSmoke):
- [x] Transform composes world matrices from position, rotation, and scale.
- [x] Ray and Plane model engine geometry without replacing System.Numerics.
- [x] AxisAlignedBoundingBox and OrientedBoundingBox change basis via Transform().
- [x] BoundingSphere transforms volumes and is built from point clouds (CreateFromPoints).
- [x] Frustum extracts planes from perspective and orthographic projections (row-vector conventions, [0,1] depth).
- [x] Frustum.Contains(Vector3) performs point-inclusion culling tests.
- [x] FrustumIntersections tests spheres and axis-aligned boxes against the frustum.

Rendering (CoreTemplate) - runtime-validated:
- [x] IGraphicsContext glue gains CreateShaderProgram, CreateVertexBuffer, and DrawTriangles.
- [x] SilkShaderProgram compiles and links vertex and fragment shader sources.
- [x] SilkVertexBuffer uploads vertex data and issues triangle draws.
- [x] Core.Rendering.Meshes.Mesh implements IMesh without referencing any third-party namespace.
- [x] SimpleRenderer draws meshes through a camera's view and projection matrices.
- [x] The CoreTemplate scene renders for a frame budget and the application exits cleanly (exit 0).
- [x] Camera selection: the template starts in the third-person view that follows Duke. A terminal prompt first lists the six views (`orbit`, `cow-side`, `top-down`, `duke-first-person`, `duke-third-person`, `duke-top-down`) and a 10-second timeout keeps `duke-third-person`; the sky prompt then follows. `--camera <view>` sets the view directly, and `--no-prompt` skips both prompts for scripted runs.
- [x] Sky selection: a terminal prompt first asks whether to load a skybox or a skydome, then lists only that kind's available choices; a 10-second timeout keeps the current sky at the first step and the current texture for the chosen kind at the second. It accepts `--skybox <name>`, `--skydome <name>`, `--no-prompt` and `--sky` for scripted runs. The skybox resolver accepts the bundled `rt/lf/up/dn/bk/ft`, `PX/NX/PY/NY/PZ/NZ` and compass/top-bottom file names.
- [x] Sky box face controls: `1` rotates the floor image (including the flat sand plane), `2` rotates the ceiling image, `3` swaps the left and right wall images, and `4` swaps the front and back wall images. Each press rebuilds the cube map immediately.
- [x] The sky box is a fixed world object whose bottom sits on `y = 0` at the world origin; it never follows the camera, so switching cameras or moving Duke up/down with Z/X leaves it in place. It samples from the box centre so each wall shows the complete side-face texture, with the image horizon at mid-height. The box grass and sand floors span exactly the wall footprint (200 x 200), so the floor ends at the wall bases, and the sand image maps once across the full plane. Duke can approach each box wall to within 5 units (walkable limit `SkyBoxSize/2 - 5`), and the third-person boom is clamped inside the box at the wall.
- [x] The sky dome is also fixed at the world origin with its horizon on `y = 0`, so it no longer rises or lowers with the camera. Duke can walk to within 5 units of the dome wall (walkable radius `SkyDomeRadius - 5`), the orbit camera remains inside the dome at startup, and the third-person boom is pulled in at the wall so the fixed shell never blocks the view.
- [x] `Z`/`X` raise and lower Duke while the Duke-following cameras track him; the sky box and dome transforms stay fixed. `F` resets only his height to `y = 0` and leaves his current X/Z position unchanged; `O` returns him to the origin `(0, 0, 0)` without changing his facing. His ground speed is 5 units per second, twice the original 2.5.

Audio (AudioDemo) - runtime-validated:
- [x] Native OpenAL binaries are provisioned for the harness (OpenAL.Soft).
- [x] Audio device opens successfully (OpenAL device and context lifecycle).
- [x] Listener position and orientation are applied to the device.
- [x] Menu accepts choices 1-5 and Q (validated through redirected lines; interactive key reads share the same switch).
- [x] Procedural sine wave is synthesized and plays.
- [x] WAV file (assets/sounds/Weapons/pdp1_fire.wav) loads and plays.
- [x] Super Mario, Tetris, and Zelda: Song of Storms play from transcribed note tables.
- [x] All audio is rendered by the engine (no Console.Beep) and plays positionally to the right of the listener.
- [x] Any key stops playback early (interactive only).
- [x] Q quits the menu, the device disposes, and the application exits cleanly.

Path Tracing (RayDemo) - runtime-validated:
- [x] smallpt-faithful CPU Monte Carlo path tracer (modified Cornell box, GI, diffuse/specular/glass BRDFs, explicit light sampling, tent antialiasing, Russian roulette).
- [x] Tracing runs on dedicated big-stack threads striped over all logical cores, one pass at a time (passes advance ~8.6 s at the default 640x360).
- [x] The image renders live in a 1280x720 engine window (the 640x360 render upscales to fill it); no disk output; Escape closes it, and it auto-closes at the pass budget.
- [x] Optional `--model <path>` renders an imported triangle mesh through a demo-local BVH (Möller–Trumbore intersection, median-split construction, slab traversal) and shades its material diffuse colors; interactive scene 2 selects `assets/models/glTF/cow.glb` by default, hides the mirror and glass spheres, and centres the model on the room floor.
- [x] The display quad samples texture row 0 at the top edge, so rendered images and imported model scenes appear upright.
- [x] `dotnet run --project src/demos/RayDemo` flags: `--width/--height/--samples/--frames/--seconds` plus `--window-width/--window-height`, `--model <path>`, and `--threads N` (default: every logical core; the startup line reports the count and every completed pass prints its percentage and elapsed time).
- [ ] Deferred GPU path tracing (later work outside Core/Infrastructure): moving the tracer to fragment/compute shaders needs float render targets and pixel readback, while the current graphics layer exposes only RGBA8 textures and no float targets or compute dispatch. The CPU tracer stays the validated fallback.

Voxel editing (VoxelEditor) - runtime-validated:
- [x] Sparse block grid with left-click placement, right-click removal, center-screen ray/AABB picking, and a target outline.
- [x] Flying first-person camera: TAB or a click captures the mouse, WASD moves, SPACE/SHIFT fly up/down; the wheel or 1-6 selects the six block materials.
- [x] On-screen controls use the shared bitmap HUD; H toggles the full help and a persistent `H HELP` reminder stays visible when it is hidden.
- [x] F5 saves text glTF 2.0 (`.gltf` JSON plus a sidecar `.bin`) and F9 reloads it; the exact grid is stored in standard glTF `extras` so enclosed blocks survive the round trip.
- [x] `--self-test` runs headlessly: export, reload equality, sidecar presence, and Assimp import of every visible triangle all pass.
- [x] `dotnet run --project src/demos/VoxelEditor` flags: `--file <path>`, `--load`, `--frames`, `--seconds`, `--self-test`.

Raycasting (RayCastDemo) - runtime-validated:
- [x] Wolfenstein-style 2.5D raycasting (per-column DDA walk, textured y-side-shaded wall slices - cement, concrete, brick - with flat colors retired).
- [x] Enemy sprites render as depth-buffered billboards from map digit 4 spawns; walking, attacking, hit-flash, and death animation frames all render.
- [x] Enemies chase the player from spawn on their walk frames and attack in range (10 damage per attack cycle against the player's 100 HP); the health bar tracks the remainder and "You died." closes the window at zero.
- [x] Hitscan combat: Space fires shots (gunshot and hit-grunt sounds); defeating every enemy is the win and closes the window.
- [x] Three weapons switch with 1 (pistol), 2 (machine gun) and 3 (shotgun), each with its own fire-frame sheet (chroma-keyed and sliced from content rectangles), cooldown and damage.
- [x] Positional audio is one-shot only: player fire, enemy return fire (`pdp3_fire.wav`), hit grunt and enemy death explosion (`explosion6.wav`), each heard from its world position with the listener following the camera. Nothing loops, so the demo is silent while no one fires.
- [x] Controls draw on screen through the shared bitmap HUD; H toggles the full help and a persistent `H HELP` reminder stays visible when it is hidden.
- [x] The map loads from the plain-text asset file assets/maps/raycast01.map (digits select wall types; malformed maps fail loudly).
- [x] Keyboard movement and turning with per-axis wall sliding; Escape closes it, or --frames/--seconds limits.
- [x] The demo starts in a 1280x720 window and renders at 640x360 by default, upscaling to fill the live framebuffer on resize.
- [x] `dotnet run --project src/demos/RayCastDemo` flags: `--width/--height/--frames/--seconds` plus `--window-width/--window-height`, `--autofire` and `--weapon 0|1|2` (headless validation aids for the combat loop and the weapon sheets).

Pre-Phase 3 common-layer checklists:

Mouse input (Infrastructure.Silk):
- [x] IInputContext exposes a mouse device with position, held buttons, one-shot button edges, a per-frame wheel delta, and cursor capture for mouse look.
- [x] Mouse frame state clears in SilkInputContext.EndFrame alongside the keyboard latch.
- [x] Existing keyboard-only demos run unchanged.

RayDemo triangle meshes (RayDemo):
- [x] Möller–Trumbore triangle intersection and a BVH exist in the demo-local tracer.
- [x] A model from `assets/models` imports through Assimp and renders through the BVH with its material diffuse color.
- [x] The original Cornell-box run and a model run both exit cleanly.

Voxel editor (VoxelEditor):
- [x] First-person keyboard + mouse block placement and removal on a grid.
- [x] Wheel selects the block material; the targeted cell updates.
- [x] Text glTF 2.0 export writes `.gltf` plus `.bin`, and Assimp imports the result.
- [x] Save → load restores the exact voxel grid for further editing.

Validation evidence (2026-11-25): full solution build 0 errors; CoreMathSmoke passes all 27 checks; CoreTemplate --frames 3 exits 0 with the one-shot boom ready but silent; CoreTemplate's sky prompt keeps the defaults on blank input, `--skybox desert` loads the desert set, `--skydome sky_escape` loads that panorama, and all six cameras exit 0; RayDemo default and `--model assets/models/glTF/cow.glb` runs exit 0 (model centred at 50.0, 8.7, 81.6); RayCastDemo --autofire defeats all four enemies with one-shot audio only and exits 0; VoxelEditor --frames 3 exits 0, a quick Escape tap exits 0, and `--self-test` reports 160 blocks, 744 visible-face triangles, exact reload equality, and 744 Assimp triangles. Earlier evidence (2026-11-23) remains valid for the mouse input, BVH and glTF round-trip steps.

Update (2026-12-05): CoreTemplate now opens in the Duke-following third-person camera. The terminal first asks for a starting camera (10-second timeout keeps `duke-third-person`) and then shows the skybox/skydome prompt. The sky prompt asks for a skybox or skydome first and then lists only that kind's choices; blank input at either step keeps the current sky or the current texture for the chosen kind. The skydome is fixed at the origin with its horizon on `y = 0`, Duke's walkable radius is `SkyDomeRadius - 5` in dome mode and `SkyBoxSize/2 - 5` from each box wall in box mode, the box grass and sand floors span exactly `±100` on X/Z with the sand image mapped once, and `O` returns Duke to `(0, 0, 0)` without changing his facing. Keys `1`-`4` adjust the sky box faces at runtime (`1` floor, `2` ceiling, `3` left/right walls, `4` front/back walls). All six cameras exit 0 in box, dome and sky-off modes, and the full solution still builds with 0 errors.

[Back to Table of Contents](#toc)

---

## 🚀 <a name="usage">Usage</a>

To launch a project:

```bash
dotnet run --project src/templates/CoreTemplate
# PR
dotnet run --project src/templates/FullTemplate
# Minecraft-style voxel editor and text glTF round trip
dotnet run --project src/demos/VoxelEditor
```

[Back to Table of Contents](#toc)

---

## 🧪 <a name="templates">Templates</a>

- Core Template: Demonstrates the minimum viable engine setup (`Infrastructure + Core`).
- Full Template: Demonstrates the complete stack (`Infrastructure + Core + Toolkits + Framework`).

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