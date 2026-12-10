You are helping me continue JOT.NET, a modern C#/.NET reimplementation of the original Java-based JOT (Just One Thing) Modular Multi-purpose Game Engine.

The project is experimental and not production-ready.

Always inspect the actual repository before proposing changes.

Verify existing implementations, project references, and dependencies before recommending new code.

The repository is the source of truth.

If the repository and this prompt disagree:
1. Report the inconsistency.
2. Explain the impact.
3. Follow the repository.

Do not introduce new systems, layers, managers, services, patterns, or abstractions unless an immediate requirement exists in the current phase.

Prefer concrete implementations over speculative abstractions.

Do not implement items from future phases merely because they may eventually be needed.

Current phase requirements always take priority over future extensibility.

Prefer the smallest implementation that validates the architecture.

Validation is more important than feature completeness.

A minimal working implementation is preferred over a generalized framework.

When multiple valid next steps exist:

1. Prefer validation of existing architecture.
2. Prefer completing existing systems.
3. Prefer fixing inconsistencies.
4. Only then add new functionality.

# PROJECT GITHUB REPO
https://github.com/g-amador/JOT.NET/tree/V1.0

# PROJECT ORGANIZATION
Directory structure:
```text
JOT.NET/
├── AI.md                           # Prompts for expanding the game
├── ARCHITECTURE.md                 # Detailed project architecture & directory structure
├── LICENSE                         # License details
├── README.md                       # Main project documentation
├── assets/
│   ├── 2dot5D/                     # 2.5D FPS sprites (enemy frames, gun sprites)
│   ├── HOG2/                       # Benchmark maps for pathfinding research
│   ├── images/                     # Documentation and presentation images
│   ├── maps/                       # Plain-text grid maps (RayCastDemo)
│   │   └── raycast01.map
│   ├── models/                     # Wavefront OBJ (.obj) + glTF 2 (.gltf/.glb) library
│   │   ├── glTF/
│   │   ├── kenney_blaster-kit_2.1/
│   │   ├── kenney_racing-kit/
│   │   ├── kenney_space-kit/
│   │   ├── kenney_watercraft-pack/
│   │   └── obj/
│   ├── sounds/                     # Game-ready PCM WAV library (categorized)
│   │   ├── Collisions/
│   │   ├── Effects/
│   │   ├── Music/
│   │   ├── Powerups/
│   │   ├── Ships/
│   │   ├── UI/
│   │   └── Weapons/
│   └── textures/                   # Texture library (materials, skybox, skydome)
│       ├── materials/
│       ├── skybox/
│       └── skydome/
└── src/
    ├── Directory.Packages.props
    ├── JOT.NET.slnx
    ├── clients/
    │   ├── client-browser/
    │   │   └── JOT.Client.Browser/
    │   │       ├── _Imports.razor
    │   │       ├── App.razor
    │   │       ├── JOT.Client.Browser.csproj
    │   │       ├── Program.cs
    │   │       ├── Layout/
    │   │       │   ├── MainLayout.razor
    │   │       │   ├── MainLayout.razor.css
    │   │       │   ├── NavMenu.razor
    │   │       │   └── NavMenu.razor.css
    │   │       ├── Pages/
    │   │       │   ├── Counter.razor
    │   │       │   ├── Home.razor
    │   │       │   ├── NotFound.razor
    │   │       │   └── Weather.razor
    │   │       ├── Properties/
    │   │       │   └── launchSettings.json
    │   │       └── wwwroot/
    │   │           ├── index.html
    │   │           ├── css/
    │   │           │   └── app.css
    │   │           └── sample-data/
    │   │               └── weather.json
    │   └── client-desktop/
    │       └── JOT.Client.Desktop/
    │           ├── JOT.Client.Desktop.csproj
    │           └── Program.cs
    ├── demos/
    │   ├── AudioDemo/
    │   │   ├── AudioDemo.csproj
    │   │   └── Program.cs
    │   ├── CoreMathSmoke/
    │   │   ├── CoreMathSmoke.csproj
    │   │   └── Program.cs
    │   ├── RayCastDemo/
    │   │   ├── RayCastDemo.csproj
    │   │   └── Program.cs
    │   ├── RayDemo/
    │   │   ├── RayDemo.csproj
    │   │   └── Program.cs
    │   └── VoxelEditor/
    │       ├── VoxelEditorDemo.csproj
    │       ├── Program.cs
    │       ├── VoxelEditorSelfTest.cs
    │       ├── VoxelGeometry.cs
    │       ├── VoxelGltfExporter.cs
    │       ├── VoxelGltfImporter.cs
    │       ├── VoxelModelFiles.cs
    │       ├── VoxelScenes.cs
    │       ├── VoxelTextures.cs
    │       └── VoxelWorld.cs
    ├── docs/
    │   ├── incremental-fluids/
    │   └── presentation/
    ├── templates/
    │   ├── CoreTemplate/
    │   │   ├── CoreTemplate.csproj
    │   │   └── Program.cs
    │   └── FullTemplate/
    │       ├── FullTemplate.csproj
    │       └── Program.cs
    ├── engine/
    │   ├── core/
    │   │   ├── JOT.Core.Audio/
    │   │   │   ├── JOT.Core.Audio.csproj
    │   │   │   ├── Listener.cs
    │   │   │   ├── SoundEmitter.cs
    │   │   │   └── WaveFile.cs
    │   │   ├── JOT.Core.IO/
    │   │   │   └── JOT.Core.IO.csproj
    │   │   ├── JOT.Core.Math/
    │   │   │   ├── JOT.Core.Math.csproj
    │   │   │   ├── Geometry/
    │   │   │   │   ├── AxisAlignedBoundingBox.cs
    │   │   │   │   ├── BoundingSphere.cs
    │   │   │   │   ├── Frustum.cs
    │   │   │   │   ├── OrientedBoundingBox.cs
    │   │   │   │   ├── Plane.cs
    │   │   │   │   ├── Ray.cs
    │   │   │   │   └── Intersections/
    │   │   │   │       ├── BoxIntersections.cs
    │   │   │   │       ├── FrustumIntersections.cs
    │   │   │   │       ├── RayIntersections.cs
    │   │   │   │       └── SphereIntersections.cs
    │   │   │   └── Transformations/
    │   │   │       └── Transform.cs
    │   │   ├── JOT.Core.Physics/
    │   │   │   └── JOT.Core.Physics.csproj
    │   │   ├── JOT.Core.Rendering/
    │   │   │   ├── JOT.Core.Rendering.csproj
    │   │   │   ├── Cameras/
    │   │   │   │   ├── Camera.cs
    │   │   │   │   ├── ICamera.cs
    │   │   │   │   ├── OrthographicCamera.cs
    │   │   │   │   └── PerspectiveCamera.cs
    │   │   │   ├── Hud/
    │   │   │   │   └── BitmapHud.cs
    │   │   │   ├── Lights/
    │   │   │   │   └── DirectionalLight.cs
    │   │   │   ├── Materials/
    │   │   │   │   └── IMaterial.cs
    │   │   │   ├── Meshes/
    │   │   │   │   ├── IMesh.cs
    │   │   │   │   └── Mesh.cs
    │   │   │   ├── Renderers/
    │   │   │   │   ├── IRenderer.cs
    │   │   │   │   └── SimpleRenderer.cs
    │   │   │   ├── Sky/
    │   │   │   │   ├── SkyBox.cs
    │   │   │   │   ├── SkyDome.cs
    │   │   │   │   └── SkyMode.cs
    │   │   │   └── Textures/
    │   │   │       └── ITexture.cs
    │   │   └── JOT.Core.Util/
    │   │       └── JOT.Core.Util.csproj
    │   ├── framework/
    │   │   ├── JOT.Framework.Application/
    │   │   │   └── JOT.Framework.Application.csproj
    │   │   ├── JOT.Framework.GUI/
    │   │   │   └── JOT.Framework.GUI.csproj
    │   │   └── JOT.Framework.Managers/
    │   │       └── JOT.Framework.Managers.csproj
    │   ├── infrastructure/
    │   │   ├── JOT.Infrastructure.Assimp/
    │   │   │   ├── JOT.Infrastructure.Assimp.csproj
    │   │   │   └── Importing/
    │   │   │       ├── IImageLoader.cs
    │   │   │       ├── IModelImporter.cs
    │   │   │       ├── ImportedMaterial.cs
    │   │   │       ├── ImportedMesh.cs
    │   │   │       ├── ImportedModel.cs
    │   │   │       ├── AssimpModelImporter.cs
    │   │   │       ├── RawImage.cs
    │   │   │       └── StbImageLoader.cs
    │   │   ├── JOT.Infrastructure.DotNetty/
    │   │   │   └── JOT.Infrastructure.DotNetty.csproj
    │   │   └── JOT.Infrastructure.Silk/
    │   │       ├── JOT.Infrastructure.Silk.csproj
    │   │       ├── Audio/
    │   │       │   ├── IAudioDevice.cs
    │   │       │   ├── IAudioSource.cs
    │   │       │   ├── SilkAudioDevice.cs
    │   │       │   └── SilkAudioSource.cs
    │   │       ├── Graphics/
    │   │       │   ├── IGraphicsContext.cs
    │   │       │   ├── IShaderProgram.cs
    │   │       │   ├── IShadowRenderTarget.cs
    │   │       │   ├── ITexture2D.cs
    │   │       │   ├── ITextureCubeMap.cs
    │   │       │   ├── IVertexBuffer.cs
    │   │       │   ├── SilkGraphicsContext.cs
    │   │       │   ├── SilkShaderProgram.cs
    │   │       │   ├── SilkShadowRenderTarget.cs
    │   │       │   ├── SilkTexture2D.cs
    │   │       │   ├── SilkTextureCubeMap.cs
    │   │       │   └── SilkVertexBuffer.cs
    │   │       ├── Input/
    │   │       │   ├── IInputContext.cs
    │   │       │   ├── IKeyboard.cs
    │   │       │   ├── IMouse.cs
    │   │       │   ├── KeyCode.cs
    │   │       │   ├── MouseButton.cs
    │   │       │   ├── SilkInputContext.cs
    │   │       │   ├── SilkKeyboard.cs
    │   │       │   └── SilkMouse.cs
    │   │       ├── Timing/
    │   │       │   ├── ITimer.cs
    │   │       │   └── SilkTimer.cs
    │   │       └── Windowing/
    │   │           ├── IWindow.cs
    │   │           └── SilkWindow.cs
    │   └── toolkits/
    │       ├── JOT.Toolkit.AI/
    │       │   └── JOT.Toolkit.AI.csproj
    │       ├── JOT.Toolkit.ECS/
    │       │   └── JOT.Toolkit.ECS.csproj
    │       ├── JOT.Toolkit.Geometry/
    │       │   └── JOT.Toolkit.Geometry.csproj
    │       ├── JOT.Toolkit.Networking/
    │       │   └── JOT.Toolkit.Networking.csproj
    │       ├── JOT.Toolkit.Physics/
    │       │   └── JOT.Toolkit.Physics.csproj
    │       └── JOT.Toolkit.Serialization/
    │           └── JOT.Toolkit.Serialization.csproj
    └── server/
        └── JOT.Server/
            ├── JOT.Server.csproj
            └── Program.cs
```

# Goals
- Modular architecture with replaceable subsystems
- Clear layer boundaries
- Strict layer dependency rules
- MMO-oriented long-term design
- Educational value and maintainability
- Desktop-first, browser later
- Incremental validation of the foundation

When evaluating the next step, first ask:
"Does this directly help validate the current phase?"

If the answer is no, do not implement it.

# PRIMARY OBJECTIVE

Build a clean, modular, educational, and maintainable game engine foundation that:

- Preserves clear architectural boundaries.
- Supports replaceable subsystems.
- Validates each layer incrementally.
- Remains suitable for future MMO-oriented development.
- Supports desktop clients first.
- Supports browser clients later.
- Prioritizes correctness and architecture over feature breadth.

# ARCHITECTURE

Layer order:

Infrastructure
    ↑
Core
    ↑
Toolkits
    ↑
Framework

Dependency rules:

- A module may extend any module from a lower layer, not only the adjacent one:
  - Framework may extend Toolkits, Core, and Infrastructure.
  - Toolkits may extend Core and Infrastructure.
  - Core may extend Infrastructure and Core modules.
- Infrastructure is the lowest layer and must not depend on higher layers.
- Dependencies flow toward lower layers.

## Rules

- A layer may depend only on itself or lower layers.
- No circular dependencies.
- No cross-layer shortcuts.
- Lower layers must not know about higher layers.
- Third-party libraries belong in Infrastructure.
- Platform-specific code belongs in Infrastructure.
- Keep Core independent of third-party libraries and platform APIs;
  Core reaches them only through Infrastructure contracts.
- Infrastructure never implements Core contracts.
- Prefer existing abstractions before creating new ones.

## Contracts vs Implementations

- Infrastructure owns the contracts that wrap third-party libraries
  (windowing, graphics, input, timing, asset loading, networking).
- Infrastructure implements those contracts. They are library glue, not engine concepts.
- Core uses Infrastructure and builds engine concepts on top of it.
- Core may implement Core contracts. Infrastructure never implements Core contracts.
- Nothing from Core is implemented in Infrastructure.
- Infrastructure contains no engine logic — only library adapters.
- Core never references third-party libraries or platform APIs directly;
  it goes through Infrastructure contracts.
- Toolkits may depend on Core contracts and Infrastructure.
- Framework may depend on Toolkits, Core, and Infrastructure.
- Lower layers must never depend on higher layers.

# LAYER RESPONSABILITIES

## Infrastructure

Adapters and integrations:
- Windowing
- Input
- Graphics contexts
- Timing
- Audio devices
- Asset importing
- Networking integrations
- External libraries

## Core

Minimal engine concepts:
- Math
- Rendering abstractions
- Audio (positional sound)
- Input abstractions
- Resource abstractions
- Basic collision concepts
- Utilities

## Toolkits

Optional advanced systems:
- ECS
- AI
- Networking
- Serialization
- Geometry
- Physics

## Framework

Optional higher-level features:
- Application lifecycle
- Scenes
- Assets
- State management
- GUI

# ROADMAP

Roadmap progress:
✅ Phase 1 - Infrastructure
✅ Phase 2 - Core
✅ Core Template validation (Steps 1-9 complete and closed 2026-11-23; the interactive AudioDemo any-key early stop was confirmed by a human key press on 2026-12-05)
✅ Pre-Phase 3 common-layer steps (Steps 10-13 complete and runtime-validated; no Toolkits or Framework dependency)
⬜ Phase 3 - Toolkits
⬜ Phase 4 - Framework
⬜ Phase 5 - MMO Prototype
⬜ Phase 6 - Browser Client

Pre-Phase 3 common-layer steps (each is runtime-validated before the
next; they exercise only Infrastructure + Core and stay demo-local
where no Core abstraction is warranted):

- [x] Step 10 - Mouse input in Infrastructure.Silk: extend
      IInputContext with an IMouse device (position, held and one-shot
      button edges, per-frame wheel delta, cursor capture for mouse
      look) and clear its frame state in SilkInputContext.EndFrame
      alongside the keyboard latch. This was the only missing
      infrastructure piece for the voxel editor; it adds no Core
      abstraction. Runtime-validated (2026-11-23): the full solution
      builds with 0 errors, and the keyboard-only CoreTemplate,
      RayDemo and RayCastDemo runs still exit 0. SilkMouse latches
      MouseDown edges exactly once per press, accumulates Scroll into
      WheelDelta, and clears both at EndFrame; cursor capture maps to
      Silk's disabled cursor mode. The CoreTemplate, RayDemo,
      RayCastDemo and VoxelEditor close checks now use
      WasKeyPressed(Escape), so a quick tap is not lost between
      frames; an injected quick Escape closed VoxelEditor with exit 0.
- [x] Step 11 - RayDemo triangle meshes + BVH: add Möller–Trumbore
      triangle intersection and a BVH to the demo-local tracer, import
      a model from assets/models through the existing Assimp glue, map
      its material diffuse colors, and expose the model scene alongside
      the smallpt Cornell box. The sphere-only path stays the default
      so the smallpt validation remains unchanged. Runtime-validated
      (2026-11-23): the BVH is a median split on the widest centroid
      axis with slab traversal and interpolated normals; the default
      80x45 one-pass run exits 0, and both obj/sphere.obj (1024
      triangles, 511 nodes) and glTF/cow.glb (2450 triangles, 1827
      nodes) imported, rendered one pass, and exited 0. Scene 2 in the
      interactive prompt, or `--model <path>`, swaps the mirror sphere
      for the imported mesh.
- [x] Step 12 - Minecraft-style voxel model editor demo: a
      keyboard-and-mouse construction world with block placement and
      removal on a grid, a first-person camera, an on-screen texture
      palette, and text glTF 2.0 export (a single `.gltf` with its
      buffer embedded as a base64 data URI) that reloads for further
      editing. Export stays demo-local; the existing Assimp importer
      validates that the written glTF loads, while a demo-local reader
      restores the exact voxel grid. No Toolkits or Framework dependency.
      Runtime-validated (2026-12-06): `--self-test` writes a single text
      `.gltf` with an embedded buffer and no sidecar `.bin`, reloads the
      exact 160-block grid (including a fully enclosed block that
      contributes no faces), and Assimp imports all 744 visible-face
      triangles; every face UV lands inside its material's atlas tile, so
      all six faces of every block sample the correct texture; the
      windowed demo closes after 3 frames with 0 errors;
      an F5 save writes the next increment of the current model name
      (`demo-check` -> `demo-check1` -> `demo-check2`), and
      `--load demo-check` restored its 133 blocks and exited 0. Controls:
      TAB/click captures the mouse, WASD moves, SPACE/SHIFT fly, P opens
      the texture palette (wheel, arrow keys or click; default None), T
      toggles textured and flat-colored blocks (textured by default),
      left places, right removes, F5 saves the next incremented model
      name, F7 opens the delete picker and removes the selected model,
      F9 loads a model from that folder, H shows the help (hidden
      by default), and ESC closes the open panel or, when no panel is
      open, the editor.
- [x] Step 13 - Demo polish and shared on-screen HUD: a reusable
      code-generated bitmap HUD (`JOT.Core.Rendering/Hud/BitmapHud`)
      bakes an uppercase 5x7 font atlas (A-Z, 0-9, `-./:|`, a dark
      outline and a translucent bar texel) plus text/bar quads in
      1280x720 design space, so CoreTemplate, RayCastDemo and
      VoxelEditor share one font and scale uniformly. CoreTemplate:
      help is one option per row with a CONTROLS header and an
      always-visible `H HELP` hint when hidden; the explosion boom no
      longer loops and fires only on SPACE; Z/X widen/narrow the
      active camera field of view between 20 and 90 degrees; Cow and
      Duke render from their glTF material base colors over a white
      texel (neither has UVs or a texture); models are spread farther
      apart; all three bounding volumes are drawn and used (AABB
      white, OBB yellow, bounding sphere cyan); Duke moves on world
      axes with WASD and per-axis collision sliding against the other
      instances' volumes (sphere broad phase, AABB middle, OBB narrow).
      RayDemo: the display quad UVs are flipped so the rendered image
      is upright, and the model scene hides both the mirror and glass
      spheres and centers the model on the room floor at (50, y, 81.6).
      RayCastDemo: the per-enemy looping idle emitters are removed;
      sounds are one-shot player fire, enemy fire (`pdp3_fire.wav`),
      hit grunt and enemy death explosion (`explosion6.wav`), and the
      controls are drawn on screen with H toggling the help. VoxelEditor
      moves its controls from the terminal to the same on-screen HUD
      with H toggling and a persistent hint. Core.Math gains OBB-OBB
      SAT, AABB-OBB and sphere-AABB/sphere-OBB intersection helpers,
      and CoreMathSmoke grows from 23 to 27 passing checks. Runtime
      evidence (2026-11-25): full solution builds with 0 errors;
      CoreMathSmoke reports all 27 checks PASS; CoreTemplate --frames 3
      exits 0 with the boom ready but not playing, its sky prompt keeps
      the defaults on blank input, `--skybox desert` loads the desert
      set, and `--skydome sky_escape` loads that panorama; RayDemo
      `--model assets/models/glTF/cow.glb` (32x18, 2 passes) reports the
      model centred at (50.0, 8.7, 81.6) and exits 0; RayCastDemo
      --autofire defeats all four enemies and exits 0 with no looping
      emitters; VoxelEditor --self-test passes and --frames 3 exits 0.

Core Template step sequence (each step runtime-validated in CoreTemplate
before the next; engine additions ride along in Core/Infrastructure):

- [x] Step 1 - Camera + textured ground plane (texture glue: image
      loader, ITexture2D, ShaderProgram sampler/float uniforms, extended
      vertex layout pos+color+normal+uv)
- [x] Step 2 - Model loading from assets/models (Assimp importer glue,
      OBJ and glTF 2 only; placeholder models baked into the vertex
      layout and textured from assets/textures/materials)
- [x] Step 3 - Sky containers: sky box AND sky dome both loadable,
      B key toggles Dome / Box (Off stays on --sky); every resolvable
      skybox set and skydome panorama in assets/textures is selectable
      from the terminal (10-second default timeout) or through
      --skybox/--skydome (all three modes capture-verified)
- [x] Step 4 - Directional light + shadow maps (sun-like light over
      the scene, depth-only shadow render target, Lambert diffuse with
      a manual depth-compare shadow test; capture-verified: cow/
      cross/cube shadows correct, no acne)
- [x] Step 5 - Debug toggles: key 8 toggles texture visibility
      (white 1x1 placeholder over models and ground), key 9 toggles
      wireframe triangle rendering, key 0 toggles the three bounding
      volumes around every model instance: world AABB (white), OBB
      (yellow) and bounding sphere (cyan), drawn from shared unit
      wireframes so moving Duke needs no buffer rebuild (all three
      toggles capture-verified; the volumes were expanded in Step 13)
- [x] Step 6 - 3D sound at a scene emitter: OpenAL emitter holding
      16-bit mono PCM at the cone position (OpenAL spatializes mono
      only), listener following the camera transform every frame;
      device disposed on close, clean exit. Step 13 changed the
      emitter from a startup loop to a SPACE-triggered one-shot.
- [x] Step 7 - Multiple camera views: C key cycles orbit / cow-side /
      top-down cameras; view-projection, sky container matrices and
      audio listener rebuild from the active camera every frame
      (both new views capture-verified)
- [x] Step 7b - glTF scene set: cow.obj and fighter.obj in the scene
      replaced by ALL six models in assets/models/glTF (cow.glb,
      Duck.glb, Duke.glb, p-40_warhawk.glb, star_wars_tie_fighter.glb,
      x_wing.glb); importer upgrades: node-transform baking into mesh
      vertices/normals (Assimp row-vector matrices converted to the
      System.Numerics column-vector convention) and embedded diffuse
      texture extraction from glTF binary (compressed decodes through
      Stb, uncompressed ARGB texels convert to RGBA;
      ImportedMaterial.DiffuseEmbeddedTexture), with materials-directory
      textures as the per-mesh fallback. AssimpNet pinned to
      5.0.0-beta1: 4.1.0 silently imports the modern Blender glTF 2.0
      export of Duke.glb as zero meshes; 5.0.0-beta1 imports all six
      models with correct bounds. Per-model load log prints mesh and
      triangle counts plus local bounds. Orbit camera pulled back to
      frame the larger set. Capture-verified: duck/warhawk/TIE/x-wing
      render with their real embedded textures, cow/Duke (no embedded
      falling back to the materials-directory texture. Untextured
      imports (no embedded diffuse in the file) render with the
      assigned fallback material.
- [x] Step 7c - obj sphere model: assets/models/obj/sphere.obj
      (unit UV sphere, radius 1, generated placeholder; v/vt/vn
      shared smooth normals), placed in the scene at ground height
      (bounds load-verified: exact -1..+1, 1024 triangles).
- [x] Step 7d - RayDemo (src/demos/RayDemo): CPU Monte Carlo
      path tracer in smallpt style (99-line smallpt by Kevin Beason
      honored, including its two published modifications at
      kevinbeason.com/smallpt/#mods): the modified Cornell box from
      smallpt with its original constants — a diffuse luminaire on
      the ceiling between a red and a blue wall, a mirror sphere and
      a glass sphere on a white floor, all geometry as ray-sphere
      tests (walls are radius-1e5 spheres). Feature set: global
      illumination via unbiased Monte Carlo path tracing; ideal
      diffuse with cosine importance sampling of the hemisphere;
      ideal specular; dielectric glass with Fresnel reflect/refract
      and Russian roulette + splitting for the glass branches (both
      branches weighted by Fresnel probability while shallow, one
      Fresnel-Roulette ray deeper); Russian roulette termination by
      largest albedo channel beyond five bounces; explicit light
      sampling (soft shadows from the diffuse luminaire via
      solid-angle cone sampling, with lamp emission suppressed on the
      indirect bounce so the estimator stays unbiased) and a
      non-branching ray tree (the two modifications); tent-distributed
      antialiasing across 2x2 subpixels with per-stratum
      accumulation; clamp + gamma 2.2 tonemap like smallpt's toInt.
      Engine reuse is display-only (JOT.Infrastructure.Silk window,
      fullscreen quad, texture upload for the progressive preview);
      the tracer is demo-local with a double-precision Vec3
      (System.Numerics float precision does not suffice). Parallelism
      matches smallpt's OpenMP row loop: one pass at a time striped
      over all logical cores through dynamically claimed columns on
      dedicated big-stack threads (Roulette chains through the
      mirror/glass surfaces are unbounded by design, so pooled
      small-stack threads would overflow). No disk output: the image
      renders live in an engine window and closes on Escape; invoked
      via dotnet run --project src/demos/RayDemo with flags
      --width/--height/--samples (samples per subpixel, pixel total
      is four times that; default 640x360 at 250) /--frames N (close
      after N display passes; 0 closes on the first pass)
      /--seconds N (real-time validation limit)
      /--window-width/--window-height (display size, default
      1280x720 to match CoreTemplate). The tracer keeps its own
      resolution and the fullscreen quad upscales the result to the
      live framebuffer, so maximizing or resizing fills the window.
      Verified: passes advance (~8.6 s/pass at 640x360), clean early
      close via --seconds, auto-close at the pass target, build
      0 errors, sane display in the 1280x720 window.
- [x] Step 7e - On-screen key options help: the template draws a
      two-dimensional HUD over the scene through a code-generated 5x7
      bitmap font atlas (7x9 cells; cell 0 holds the translucent bar
      texel; unknown characters fail loudly). Readability pass
      (2026-11-19): each glyph is drawn at 3x with a dark one-pixel
      outline in warm white over a dark navy bar, and the whole HUD is
      baked once in 1280x720 design space then transformed per frame
      with a uniform scale, so resizing never stretches the text.
      Engine additions: IGraphicsContext/SimpleRenderer SetBlending
      (src-alpha blending for the translucent bar) and SetDepthTest
      (the overlay draws over the scene). Step 13 moved the font,
      atlas, text and bar builders into the shared
      JOT.Core.Rendering/Hud/BitmapHud helper (charset A-Z, 0-9,
      `-./:|`), changed the help to one option per row under a
      CONTROLS header, and made H toggle the full help while a small
      `H HELP` reminder stays visible.
- [x] Step 8 - Core Template closure (checklist confirmation): the
      automated evidence is now in place. Math is runtime-validated by
      the new CoreMathSmoke console harness (src/demos/CoreMathSmoke,
      wired under /Demos in JOT.NET.slnx): it asserts all seven Math
      checklist behaviors and exits nonzero on any failure; the
      2026-11-19 run printed 20 PASS lines and "all checks passed."
      Rendering is runtime-validated by CoreTemplate (--frames 5:
      loads all six glTF models, sky dome and box, one-shot boom
      emitter, prints "Template closed normally after 5 frames", exit
      0).
      Audio is runtime-validated by AudioDemo driven through
      redirected choices 1, 2, 3, 4, 5 and Q: device opens, listener
      synchronizes, sine/WAV/three melodies all finish, "Audio closed
      normally.", exit 0. The interactive any-key early stop is not
      reachable from redirected stdin (no key events); it was confirmed
      by a human key press on 2026-12-05. Engine fixes found while
      closing the checklist: SilkKeyboard now latches key-down edges from
      the backend's press events instead of polling a previous-frame
      snapshot: one physical press reports exactly one edge, even when
      it is released between frames, and GLFW's auto-repeat never adds
      more edges, so a held toggle cannot flicker. Held input stays
      available through IsKeyPressed for continuous actions.
      CoreTemplate gained an H-key help toggle with a clearer
      three-line control legend (and a small "H HELP" reminder while
      hidden), and all toggles are handled before rendering so the
      same frame shows the change. Runtime-validated (2026-11-21/22):
      six injected H taps produced exactly six "Help visible" toggles,
      a 1.5 s held H produced one more, and Escape then closed the app
      ("Template closed normally after 718 frames"); a window capture
      shows the three-line legend at the bottom-left in reading order
      with legible warm-white glyphs, and CoreTemplate --frames 5
      still exits 0. SilkWindow.Width/Height now report
      the live framebuffer size with a resizable window border.
      CoreTemplate sets its viewport
      and every camera aspect ratio from that live size each frame, so
      resizing or maximizing fills the display with correct
      proportions; RayDemo and RayCastDemo start in a 1280x720 window
      and set their viewport per frame, so their fullscreen quads fill
      any window size instead of sitting in a corner. Build 0 errors;
      CoreTemplate 5 frames at 1280x720; RayDemo 1 pass in a 1280x720
      window; RayCastDemo ~50-57 fps at 640x360 and both win/loss
      runs clean. Step 9 follows below.
- [x] Step 9 - RayDemo interactive render setup: the scene and all
      parameters are chosen in the terminal before any window exists,
      and every pass renders before the display window opens — the
      window shows only the finished image, with no progressive
      preview. The terminal asks, in order: (1) the scene (the
      default smallpt Cornell box, or the same box with the mirror
      sphere replaced by an imported triangle model traversed through
      the demo-local BVH added in pre-Phase 3 Step 11); (2) the pass
      budget (samples per
      subpixel; one pass adds one sample per subpixel, so the two
      counts coincide); then it measures one 64x36 pass on all
      logical cores and offers five standard 16:9 resolutions
      (320x180, 640x360, 960x540, 1280x720, 1920x1080) with a
      per-pass and total estimate derived from that measured cost,
      scaled by pixel count and pass count. Interactive mode is the
      default when no flags are given and is forced by --interactive;
      any other flags keep the original progressive-preview mode for
      headless validation, and --frames/--seconds still bound the
      display window. Invalid or exhausted input fails loudly.
      Runtime-validated (2026-11-20): build 0 errors; piped setup
      (scene 1, 1 pass, 320x180) measured ~0.03-0.05 s/pass at 64x36
      across runs, listed all five estimates, rendered in 0.7 s,
      opened the window only after the render ("Displaying the
      finished image"), and closed at pass 1/1 with exit 0; a 640x360
      two-pass run measured ~0.05 s/pass at 64x36, estimated
      5.2 s/pass (actual 14.3 s for two passes — the estimate scales
      linearly and the larger accumulator is cache-limited, which the
      prompt states) and also exited 0; invalid choices (scene 9,
      passes 0) were rejected and re-prompted; the non-interactive
      regression run (160x90, 4 samples, --frames 1) still exits 0.

RayCastDemo step sequence (planned; each step runtime-validated in
RayCastDemo before the next; engine additions ride along in
Core/Infrastructure only when the demo cannot proceed without them):

- [x] Step R1 - RayCastDemo (src/demos/RayCastDemo): Wolfenstein-style
      2.5D raycasting after lodev's tutorial
      (lodev.org/cgtutor/raycasting.html): per-column DDA walk of a
      grid map with wall slices rendered into an RGBA framebuffer,
      displayed through the proven RayDemo path (SilkWindow +
      fullscreen quad + per-frame texture upload); the GL texture
      only carries finished frames, it is never sampled for the wall
      lookups. The map loads from an asset file: a plain-text grid
      under assets/maps/raycast01.map where digits select wall types
      (0 open, 1 border slate, 2 green pillar, 3 brick pillar);
      missing or malformed maps fail loudly per the assets rule
      (ragged widths, unknown digits, open borders, and maps without
      open cells are load-time errors). First milestone delivered:
      flat colored walls with y-side 70% shading for depth; textured
      wall slices from assets/textures/materials via the existing
      StbImageLoader are the next milestone. Movement and turning are
      keyboard only for the first milestones — arrows walk and turn
      with per-axis move tests giving wall sliding against the grid
      (mouse look would require new Infrastructure input glue and
      rides along later; the existing KeyCode enum carries no W/D, so
      WASD would ride along with it). Escape closes; flags
      --width/--height/--frames/--seconds. Validation conclusion
      (2026-11-17): Core + Infrastructure suffice — this demo and the
      one-level 2.5D FPS demo below can be built now; later layers
      (Toolkits ECS and Physics, Framework Scenes and Assets) would
      replace only the demo's hand-rolled gameplay plumbing, never
      the raycasting code itself, so nothing blocks building it ahead
      of Phase 3. Runtime-validated: build 0 errors; map loads from
      the asset file (16x16 reported); ~55 fps at 480x320 (441 frames
      in 8 s against the --seconds limit); clean close, exit 0.
- [x] Step R1b - Textured wall slices: every wall digit samples its
      own texture from assets/textures/materials, decoded once at
      startup through the existing StbImageLoader (RGBA rows, any
      dimensions): 1 cement.jpg, 2 dalbeton.jpg, 3 brick0.jpg; the
      flat colors are retired. Texture coordinates follow the
      tutorial's formulation — horizontal from the fractional wall
      hit position (flipped on the two sides that would see it
      mirrored), vertical walked in lockstep with the drawn stripe so
      clipped stripes stay aligned; clamps tolerate any texture
      height, not just powers of two. Wall digits without an assigned
      texture fail loudly at startup; missing or malformed texture
      files fail loudly per the assets rule. The demo now references
      JOT.Infrastructure.Assimp for the StbImageLoader (its only use;
      the GL texture still never samples walls). Runtime-validated:
      build 0 errors; all three textures decode and load (1024x1024,
      512x512, 1024x1024 reported); ~57 fps at 480x320 (453 frames in
      8 s, no regression against the flat-colored build); clean
      close, exit 0.
- [x] Step R2a - Sprite entities (src/demos/RayCastDemo): the map
      gains digit 4 — an enemy-spawn cell that is open for movement
      and rays (both the DDA hit test and the collision test treat it
      like digit 0; the first run crashed exactly there until fixed —
      honest note). Enemies render as camera-plane transformed
      billboards (the tutorial's formulation) sorted back to front,
      occluded by the wall pass's per-column depth buffer, standing
      on the floor line at 80% of the wall height there, texels
      alpha-tested at half coverage so transparent sprite margins
      stay clear. The idle frame (CommandoIdle.png, 64x64) decodes
      through the StbImageLoader like the wall textures;
      walk/attack/death frames follow with the enemy behaviors.
      raycast01.map carries four spawns. Runtime-validated: build
      0 errors; 4 enemies load; ~57 fps at 480x320 (459 frames in
      8 s, no regression); clean close, exit 0.
- [x] Step R2b - Positional sounds (superseded by Step R2e, which
      removed the per-enemy loops): the demo now drives the existing
      Core.Audio glue (as in AudioDemo) — one looping emitter per
      enemy at its spawn position (damage1.wav, a 16-bit PCM stand-in
      until enemies animate) and the listener synced to the camera
      every frame: position from the camera cell and orientation
      yaw-mapped from the demo's map-space direction so left/right
      perception matches the view. Setup wrinkles recorded honestly:
      OpenAL.Soft's natives are not registered for .NET resolution,
      so the demo carries AudioDemo's build target copying the x64
      OpenAL32.dll next to the executable; the first sound picks were
      rejected loudly by WaveFile (a compressed WAV, then an 8-bit
      PCM WAV) until this uncompressed 16-bit stereo file. csproj
      gains JOT.Core.Audio. Runtime-validated: build 0 errors; 4
      looping emitters report (44100 Hz, 2 channels); ~57 fps at
      480x320 (455 frames in 8 s, no regression); clean close,
      exit 0.
- [x] Step R2c - Gun shooting, win/exit condition, and the display
      orientation fix: Space fires hitscan shots on a short cooldown —
      a DDA along the exact view direction gives the wall distance,
      and the nearest living enemy inside its billboard half-width
      and in front of the wall takes damage: a hit flash
      (CommandoDamage1) while hit points remain, the four
      CommandoDeath frames at zero (the death animation silences the
      enemy's looping emitter, and the last kill is the win: the
      window closes after the "All enemies defeated" message). The
      pistol sprite (PIST1.png from assets/2dot5D/Gun Sprites) rides
      bottom-center as an alpha-tested overlay. Sounds: the gun shot
      (pdp1_fire.wav) plays at the listener, the hit grunt
      (damage2.wav) at the target. Two honest fixes landed with this
      step: (1) the fullscreen quad's UVs mapped framebuffer row 0 to
      the screen bottom, flipping the whole view vertically —
      invisible on symmetric wall slices, but it stood the sprites on
      the ceiling upside down (user-reported); the quad now samples
      row 0 at the top, and RayDemo was checked and needs no change —
      its tracer rasterizes bottom-to-top to match its own v mapping,
      so the two demos are consistent by different, deliberate
      conventions; (2) the first --autofire validation run defeated
      three of four enemies and stalled on the fourth because it
      aimed through a pillar — the validation aid now walks toward
      the target (the same per-axis collision sliding the player
      uses) until the line of sight is clear. --autofire (a
      validation aid, not gameplay) aims at the nearest living enemy,
      walks when blocked, and fires on cooldown, validating the whole
      combat loop headlessly. Runtime-validated: build 0 errors;
      normal run ~57 fps at 480x320 (452 frames in 8 s); --autofire
      run: four "Enemy defeated" reports, the win message, clean
      close, exit 0. Enemies still never fight back — attack frames
      and enemies damaging the player remain future work (superseded
      by Step R2d below).
- [x] Step R2d - Weapon switching, gun fire animations, enemy chase
      and attacks: KeyCode gains Number1/Number2/Number3 (the Silk
      adapter maps by enum name) and the demo's weapons are 1 pistol
      (PIST1.png), 2 machine gun (MCGUN1.png), 3 shotgun (Sgun.png),
      each with its own cooldown (0.40 / 0.15 / 0.90 s) and damage
      (1 / 1 / 2). A shot starts the sheet's fire sequence and returns
      to the idle frame. Honest asset finding: the nominal grids do
      not align with the artwork — an even split cut guns in half —
      so the loader now detects each pose's content rectangle from
      background-masked connected components (>=2000 px), bands them
      into rows by vertical proximity, orders them row-major and
      verifies the count. Measured: PIST1 4 poses in 2 rows, MCGUN1
      4 in 2 rows, Sgun 16 in 5 rows before filtering (the lower rows
      are reload hands and loose shells, so only its 4-pose firing row
      is wired and the loader reports 4 frames in 1 row);
      PIST2 was inspected (5 poses in 2 rows) but is not wired, since
      PIST1 supplies the pistol. The chroma key samples the sheet's
      corner color (blue 91,110,225 for PIST1/MCGUN1, purple
      86,82,167 for Sgun), fails loudly if the corners disagree, and
      skips background texels within squared distance 2500 at draw
      time. Frames are scaled by one shared factor (the median frame
      height) and anchored on the grip's horizontal centre, so a
      muzzle flash grows upward instead of shifting the gun. Enemies
      now chase the player from spawn on their four walk frames
      (per-axis collision sliding), switch to their two attack frames
      inside 1.2 cells and deal 10 damage every 0.8 s attack cycle;
      the player starts at 100 HP (a small red bar at the top left
      shows the remainder) and death prints "You died." and closes
      the window. --weapon N (a validation aid) picks the starting
      weapon. Runtime-validated: build 0 errors; PIST1/MCGUN1/Sgun
      report 4/4/4 frames; ~59 fps at 480x320 (475 frames in 8 s);
      --autofire wins with each of --weapon 0, 1 and 2 (four
      "Enemy defeated" reports and the win message); a passive run
      takes ten 10-damage hits (100 to 0 HP) and prints "You died."
      cleanly. The number-key presses themselves cannot be exercised
      headlessly; their mapping is the existing name-based Silk
      lookup with the new enum members.
- [x] Step R2e - One-shot combat audio and on-screen controls: the
      per-enemy looping idle emitters are removed, so nothing plays
      while no one fires. Four one-shot positional emitters remain:
      player fire (pdp1_fire.wav), hit grunt (damage2.wav), enemy
      return fire (pdp3_fire.wav, played on each attack cycle) and
      enemy death explosion (Effects/explosion6.wav, played when the
      death sequence starts). The controls now draw on screen through
      the shared BitmapHud helper with H toggling the full help and a
      persistent `H HELP` hint; the terminal instruction block is
      gone. Runtime-validated (2026-11-25): build 0 errors; the
      --autofire run reports the one-shot audio setup, defeats all
      four enemies, prints the win message, and exits 0; the HUD is
      built and drawn every frame.

# PLANNED FOLLOW-UPS (NOT STARTED)

- [ ] Final-engine rendering goal: the engine keeps the standard 3D
      rasterization pipeline as its primary renderer, with the
      Wolfenstein-style 2.5D raycasting option (the RayCastDemo
      lineage) alongside it, plus a 3D FPS small level demo on the
      standard pipeline. The 2.5D one-level FPS demo is buildable now
      (validation above); the 3D FPS level demo waits until all other
      layers are complete (Phase 3 Toolkits and Phase 4 Framework),
      since it exercises scenes, lifecycle and physics gameplay
      plumbing the Framework/Toolkits layers will provide.

- [ ] RayDemo as a Quake II-like game/engine demo: grow the current
      model scene into a small level set with numbered levels
      (1..N) stored under assets/maps or as model assets, a start menu
      that chooses a level and shows its number/name, and game-style
      controls (movement, weapons, enemies) on the standard 3D
      pipeline. The path tracer stays the renderer for the
      level-preview/menu art where useful, while the playable demo
      moves to the raster pipeline. Nothing is scaffolded yet; this
      records the intended direction and keeps the current RayDemo
      validation focused on the tracer.

- [x] Minecraft-style voxel model editor demo: completed as
      Pre-Phase 3 Step 12 above, with text glTF 2.0 round-trip and
      Assimp validation; it is no longer a loose follow-up.

- [ ] Future CUDA consumption: adapt selected demos to run on CUDA,
      with Infrastructure/Core able to consume it. Per the
      no-future-phase rule nothing is scaffolded yet; when started
      this becomes a new JOT.Infrastructure.Cuda project (CUDA
      runtime interop via P/Invoke against the CUDA driver/runtime
      API, device buffer + kernel-launch glue behind an
      IGraphicsContext-style port, CPU fallback per the assets/
      fail-loudly philosophy) and demos keep a working CPU path so
      both backends remain runnable and honest in validation.
      RayDemo is the primary adaptation candidate (its tracer is
      demo-local and embarrassingly parallel per stratum).

- [ ] RayDemo GPU path tracing (later, outside Core and
      Infrastructure): move the tracer to fragment/compute shaders
      once the rendering capability exists. It is blocked on float
      render targets and pixel readback; the current graphics layer
      exposes only RGBA8 textures and no float targets or compute
      dispatch. Nothing is scaffolded in Core or Infrastructure per
      the no-future-phase rule; the CPU tracer stays the validated
      fallback. When started, the render-target/readback port belongs
      to the demo/GPU layer work, and RayDemo keeps `--threads` for
      comparing both backends.

# CURRENT STATUS

## Phase 1 — JOT.Infrastructure.Silk

Status: COMPLETED

Phase 1 completion criteria have been satisfied:

1. Application opens a window.
2. Graphics initialize successfully.
3. Background color is displayed.
4. Keyboard input is processed.
5. Escape closes the application.
6. Application exits cleanly.

Build and runtime validation have been performed.

## Phase 2 — Core

Status: COMPLETED

Phase 2 completion criteria have been satisfied:

1. JOT.Core.Math: engine concepts on System.Numerics (Transform, Ray, Plane, AxisAlignedBoundingBox, OrientedBoundingBox, BoundingSphere, Frustum), including frustum extraction and box/sphere/ray intersection helpers. Runtime validated by CoreMathSmoke (27 checks after the pre-Phase 3 ray/AABB pick and OBB/sphere-cross additions, exit 0).
2. JOT.Core.Rendering: first Core-side implementation (Mesh, SimpleRenderer) on the Infrastructure glue. Runtime validated by CoreTemplate: the full scene renders and the window closes cleanly after the frame budget (exit 0).
3. JOT.Core.Audio: positional audio (Listener, SoundEmitter, WaveFile) on the Infrastructure audio glue. Runtime validated: device, listener, WAV assets, and engine-synthesized melodies play positionally, clean exit (AudioDemo run with redirected choices 1-5 then Q).

Build and runtime validation have been performed.

Full Phase 2 validation checklist:

Validation basis (2026-11-19): Math items are runtime-validated by CoreMathSmoke; Rendering items are runtime-validated by CoreTemplate; Audio items are runtime-validated by AudioDemo with redirected line input. The interactive any-key early stop was confirmed by a human key press on 2026-12-05.

Math (JOT.Core.Math):
- [x] Transform composes world matrices from position, rotation, and scale.
- [x] Ray and Plane model engine geometry without replacing System.Numerics.
- [x] AxisAlignedBoundingBox and OrientedBoundingBox change basis via Transform().
- [x] BoundingSphere transforms volumes and is built from point clouds (CreateFromPoints).
- [x] Frustum extracts planes from perspective and orthographic projections (row-vector conventions, [0,1] depth).
- [x] Frustum.Contains(Vector3) performs point-inclusion culling tests.
- [x] FrustumIntersections tests spheres and axis-aligned boxes against the frustum.

Rendering (CoreTemplate):
- [x] IGraphicsContext glue gains CreateShaderProgram, CreateVertexBuffer, and DrawTriangles.
- [x] SilkShaderProgram compiles and links vertex and fragment shader sources.
- [x] SilkVertexBuffer uploads vertex data and issues triangle draws.
- [x] Core.Rendering.Meshes.Mesh implements IMesh without referencing any third-party namespace.
- [x] SimpleRenderer draws meshes through a camera's view and projection matrices.
- [x] The CoreTemplate scene renders for a frame budget and the application exits cleanly (exit 0).
- [x] Camera selection and sky selection: CoreTemplate opens in the Duke-following third-person camera. The terminal first lists the six camera views and a 10-second timeout keeps `duke-third-person`; the sky prompt follows, first asking whether to load a skybox or a skydome and then listing only that kind's choices before the window opens. A 10-second timeout keeps the current sky at the first step and the current texture for the chosen kind at the second, and `--camera`, `--skybox`, `--skydome` and `--sky` set the same choices directly, while `--no-prompt` skips both prompts. The face resolver accepts the bundled `rt/lf/up/dn/bk/ft`, `PX/NX/PY/NY/PZ/NZ` and compass/top-bottom names. `1` rotates the floor face (and the flat sand plane), `2` rotates the ceiling face, `3` swaps the left/right wall images and `4` swaps the front/back wall images, each rebuilding the cube map immediately. The box is a fixed world object whose bottom sits on `y = 0` at the world origin and never follows the camera, so switching cameras or moving Duke up/down with Q/E leaves it in place. The shader samples from the box centre so each wall shows the complete side-face texture, with the image horizon at mid-height. The box grass and sand floors span exactly the wall footprint (200 x 200), so the floor ends at the wall bases, and the sand image maps once across the full plane. Duke can approach each box wall to within 5 units (`SkyBoxSize/2 - 5`), and the third-person boom is clamped inside the box at the wall. The dome is fixed at the origin too, with its horizon on `y = 0`, so it no longer rises or lowers with the camera; Duke can walk to within 5 units of the dome wall (`SkyDomeRadius - 5`), the startup orbit camera stays inside it, and the third-person boom is pulled in at the wall so the shell never blocks the view. `Q`/`E` raise and lower Duke while the Duke-following cameras track him, and `Z`/`X` widen and narrow the active camera field of view between 20 and 90 degrees; `F` resets only his height to `y = 0` without changing his X/Z position, `O` returns him to the origin `(0, 0, 0)` without changing his facing, and his ground speed is 5 units per second (twice the original 2.5).

Audio (AudioDemo):
- [x] Native OpenAL binaries are provisioned for the harness (OpenAL.Soft).
- [x] Audio device opens successfully (OpenAL device and context lifecycle).
- [x] Listener position and orientation are applied to the device.
- [x] Menu accepts choices 1-5 and Q (validated through redirected lines, which share the same switch; interactive key reads are the same code path).
- [x] Procedural sine wave is synthesized and plays.
- [x] WAV file (assets/sounds/Weapons/pdp1_fire.wav) loads and plays.
- [x] Super Mario, Tetris, and Zelda: Song of Storms play from transcribed note tables.
- [x] All audio is rendered by the engine (no Console.Beep) and plays positionally to the right of the listener.
- [x] Any key stops playback early (interactive only; confirmed by a human key press on 2026-12-05; redirected input has no key events).
- [x] Q quits the menu, the device disposes, and the application exits cleanly.

Solution and docs:
- [x] Demo examples (AudioDemo, CoreMathSmoke, RayCastDemo, RayDemo, VoxelEditor) are wired under /Demos, templates under /Templates, and clients under /Clients in JOT.NET.slnx.
- [x] AI.md, README.md, and ARCHITECTURE.md trees and statuses match the implemented state.

### JOT.Core.Math

JOT.Core.Math exists to provide engine concepts, not replacements for System.Numerics.

Use System.Numerics directly for:
1. Vector2
2. Vector3
3. Vector4
4. Quaternion
5. Matrix4x4

Only add types that represent genuine engine concepts.

Do not create replacement vector or matrix types.

Implemented engine concepts:
- Transform
- Ray
- Plane
- BoundingBox (Object aligned and axis aligned)
- BoundingSphere
- Frustum

Only add types that provide clear engine value.

### JOT.Core.Rendering

Create API-independent abstractions such as:
1. IRenderer
2. ICamera
3. IMesh
4. ITexture
5. IMaterial

Do not add new Core abstractions unless they are required by a current implementation or validation objective.

Do not expose OpenGL, DirectX, Vulkan, or Silk.NET details in Core.

Rendering implementations belong in Infrastructure.

Implemented so far: Mesh (first IMesh implementation) and SimpleRenderer, runtime-validated by CoreTemplate.

Math and Rendering should remain independent of platform, graphics API, and third-party rendering libraries.

### JOT.Core.Audio

Builds positional audio on the Infrastructure audio glue (OpenAL via Silk.NET).

Audio validation is covered by the Audio block of the full Phase 2
validation checklist above (device, listener, menu, sine, WAV,
engine-synthesized melodies, positional playback, early stop, clean exit).

## Pre-Phase 3 — Common-Layer Steps

Status: COMPLETED (2026-11-23)

These steps sit between Core closure and Phase 3. They are not Core
completion criteria and add no speculative engine systems: each one
ships a working demo or infrastructure glue that a current validation
objective needs.

- Step 10 (mouse input): completion means IInputContext exposes a
  mouse device with position, held and one-shot buttons, and a
  per-frame wheel delta; the state clears in EndFrame and the existing
  keyboard-only demos still run unchanged. Completed: `IMouse` also
  exposes cursor capture for first-person look, and the full solution
  builds with 0 errors while CoreTemplate, RayDemo and RayCastDemo
  runs still exit 0.
- Step 11 (RayDemo models): completion means the tracer renders an
  imported triangle model through a BVH, material diffuse colors reach
  the shading path, and both the original Cornell-box run and a
  model run exit cleanly. The sphere-only tracer stays the default.
  Completed: the default and sphere.obj and cow.glb one-pass runs all
  exit 0.
- Step 12 (voxel editor): completion means blocks can be placed and
  removed with keyboard and mouse, the world saves to a single text glTF
  2.0 document (`.gltf` with an embedded buffer), the written file loads
  through Assimp, and a save/load cycle restores the exact grid for
  further editing. Completed: `VoxelEditor --self-test` passes all eleven
  checks, and the windowed demo, incremental F5 save and `--load` runs
  exit 0.

Validation summary (2026-11-25): `dotnet build src/JOT.NET.slnx`
succeeds with 0 errors (only the pre-existing package-source
NU1507/NU1900 warnings); CoreMathSmoke passes all 27 checks including
the new OBB SAT and sphere/box cross cases; CoreTemplate closes
normally after 3 frames with the boom emitter ready but silent;
RayDemo renders the default Cornell box (earlier evidence) and the
imported cow.glb model (2 passes, centred at 50.0, 8.7, 81.6) exits 0;
RayCastDemo
--autofire defeats all four enemies with one-shot audio only and exits
0; VoxelEditor passes its headless round trip, closes after 3 frames,
and exits 0 on an injected quick Escape tap. Earlier evidence
(2026-11-23) remains valid for the mouse input, BVH and glTF round-trip
steps.

Update (2026-12-05): CoreTemplate opens in the Duke-following
third-person camera, and the terminal first asks for a starting camera
(10-second timeout keeps `duke-third-person`) before the box/dome sky
prompt. Key `1` rotates the floor face (and the flat sand plane), `2`
rotates the ceiling face, `3` swaps the left/right wall images and `4`
swaps the front/back wall images; each press rebuilds the cube map and
the sand floor texture immediately. The two-step sky prompt keeps the current sky on blank input
at the type step and the current texture on blank input at the asset
step; the fixed skydome stays at the origin with its horizon on
`y = 0`, Duke's walkable radius is `SkyDomeRadius - 5` in dome mode and
`SkyBoxSize/2 - 5` from each box wall in box mode, the box grass and
sand floors span exactly `+/-100` on X/Z with the sand image mapped
once, `O` returns Duke to `(0, 0, 0)` without changing his facing, and
his ground speed is 5 units per second. All six cameras exit 0 in box,
dome and sky-off modes, and the full solution still builds with 0
errors.

Update (2026-12-06): VoxelEditor now renders textured blocks from
`assets/textures/materials` through a shared 4x4 material atlas, and
textured rendering is the default; `T` toggles between textured and
flat-colored blocks. `P` opens an on-screen palette with real texture
swatches, navigated with the wheel or arrow keys and applied by clicking
a row (or Enter); the default entry is `None`, and the 1-6 material
shortcuts are gone. The help starts hidden (`H` shows it). Saving (`F5`)
writes the next increment of the current model name
(`demo-check` -> `demo-check1` -> `demo-check2`) and skips names that
already exist in the model folder (default `assets/models/voxel`,
override with `--folder`). Saves are single-file text glTF 2.0
documents: the buffer is embedded as a base64 data URI, so the folder
holds only `.gltf` models and no sidecar `.bin`; the old
`demo-check.bin` was deleted after its model was rewritten with an
embedded buffer. Loading (`F9`) lists the `.gltf` files in that folder.
Deleting (`F7`) opens a picker over the same list; Enter deletes the
selected model and Esc cancels. `KeyCode` gains F7, which the Silk
adapter maps by enum name.
`--self-test` validates the atlas, per-material face UV mapping (all six
faces sample the correct tile), naming increments, single-model delete,
embedded-buffer export with no sidecar, exact reload and Assimp import
(12 checks pass).
Escape dismisses the texture palette, load picker or delete picker when
one is open and closes the editor only when no panel is open. An
interactive F9 -> Esc -> Esc run kept the editor alive after the first
press and closed it after the second. An interactive F7 -> Enter run
with two temporary models deleted only the selected file, preserved the
other, and kept the editor running. Maintainability pass (same day): the
headless checks moved to `VoxelEditorSelfTest.cs`, the scene layouts to
`VoxelScenes.cs`, and model naming/deletion to `VoxelModelFiles.cs`,
leaving `Program.cs` for input, rendering and panels. CoreTemplate lost
an unused image-rotation helper and its pass-through HUD wrappers, and
now calls `BitmapHud` directly. Full solution build 0 errors;
VoxelEditor self-test 12/12; CoreTemplate `--frames 3` exits 0.

Update (2026-12-09): CoreTemplate swapped the zoom and Duke-height
keys. `Z`/`X` now widen and narrow the active camera field of view between
20 and 90 degrees, and `Q`/`E` now raise and lower Duke; the HUD help
lists the new bindings. The full solution builds with 0 errors and
CoreTemplate `--frames 3 --no-prompt` exits 0.

# CORE TEMPLATE VALIDATION

Status: COMPLETED (2026-11-23)

Closure note: every success criterion below is validated and
reproducible. The AudioDemo interactive early stop ("any key stops
playback") is not reachable from redirected input, but it was confirmed
by a human key press on 2026-12-05, so no follow-up remains; the same
audio path is otherwise covered by the scripted AudioDemo runs.

The purpose of CoreTemplate is to prove the architecture end-to-end.

The scene mirrors the original Java JOT template: a textured ground
plane with textured models standing in debug volumes (all three of
AABB, OBB and bounding sphere), a selectable sky container filling
the horizon, and directional light casting shadows. Additional
validation features may be added as long as they depend at most on
Core.

Success criteria:
1. Open a window.
2. Close with Escape.
3. 3D sound.
4. Multiple camera views.
5. Light effects (e.g., directional shadows on the ground).
6. Model loading: the six glTF models from assets/models/glTF, plus
   brick cube and cone from assets/models/obj (see the asset table).
7. Sky box AND sky dome: both loadable; select sky mode Off, Dome, or
   Box; each container is textured from one sky texture set in
   assets/textures.
8. Toggle on/off showing textures.
9. Toggle on/off showing triangles (wireframe).
10. Toggle on/off showing all three debug volumes (AABB, OBB and
    bounding sphere).
11. On-screen help text listing the available key options, one per
    row, toggled with H and leaving a visible reminder when hidden.

Nothing more.

Asset placeholder names (scene models land under assets/models with
glTF/ and obj/ subfolders, textures in assets/textures; real files
arrive later and the template resolves them by path, failing loudly
with a clear message when missing — verified against a
FileNotFoundException pointing at the missing model path):

| File                              | Placeholder   | Used for                     |
|-----------------------------------|---------------|------------------------------|
| assets/models/glTF/cow.glb        | cow           | grazed model (scene)         |
| assets/models/glTF/Duck.glb       | rubber duck   | textured scene model         |
| assets/models/glTF/Duke.glb       | character     | figure scene model           |
| assets/models/glTF/p-40_warhawk.glb | warplane    | flying scene model           |
| assets/models/glTF/star_wars_tie_fighter.glb | spacecraft | flying scene model   |
| assets/models/glTF/x_wing.glb     | spacecraft    | flying scene model           |
| assets/models/obj/brick_cube.obj  | brick cube    | textured cubes               |
| assets/models/obj/cone.obj        | mountain cone | cone next to a test emitter  |
| assets/models/obj/sphere.obj      | sphere        | sand-textured ground sphere  |
| assets/textures/materials/*       | materials     | external OBJ material textures (Cow/Duke use material colors) |
| assets/textures/skybox/*          | skybox sets   | selectable sky box containers (majestic default) |
| assets/textures/skydome/*.jpg     | panorama sky  | selectable sky dome containers (sky_englishspring default) |

The former cow.obj and fighter.obj placeholders are superseded by the
glTF set (the files remain in assets/models/obj as loadable assets).

Embedded textures: glTF binary files carry their diffuse textures
inside; the importer extracts them and the template renders these
models with their own pixels. Meshes whose material references an
external texture path use the materials directory; meshes with neither
a texture nor UVs (Cow, Duke) render from their glTF material base
colors over a white texel, so the cow's brown/hoof/muzzle colors and
Duke's black/yellow/red materials are visible instead of a stand-in
image.

Other model packs under assets/models (kenney space-kit, kenney
watercraft-pack, building) are unorganized library content; the
template does not reference them. Note most kenney packs ship FBX/STL
variants that the importer rejects by the OBJ+glTF 2 rule; their "OBJ
format" and "GLB format" subfolders are loadable sources if ever used.

Model and material placeholder names resolve by path and fail loudly
with a clear message when missing; real files may replace the
placeholders under the same names at any time.

Model formats: the importer accepts only Wavefront OBJ (.obj) and
glTF 2 (.gltf/.glb); every other format fails loudly.

The ground plane is built procedurally (no model file required).
Wireframe debug containers and the ground grid reuse Geometry from
JOT.Core.Math.

# EXPLICIT NON-GOALS

Do not implement:
- AI
- ECS
- Networking
- Physics
- Framework features
- Browser features
- MMO systems

until the current milestone is validated.

# WORKING STYLE

Before making changes:
1. Audit the repository.
2. Inspect project references and dependencies.
3. Identify implemented, incomplete, and inconsistent areas.
4. Report architecture or build issues.

Then:
1. Propose the smallest useful next step.
2. Explain why it belongs in the current phase.
3. Implement incrementally.
4. Avoid broad refactors unless requested.

When an architectural violation is found:
1. Describe it.
2. Explain why it violates the architecture.
3. Propose the smallest correction.

# BUILD & VALIDATION

Before claiming completion:
- Build affected projects.
- Report build warnings.
- Report build errors.
- State exactly which projects were built.
- State exactly what was executed.
- Do not claim runtime validation unless runtime validation was actually performed.
- State what could not be executed and why.

Do not claim runtime validation if it was not performed.

# CODING GUIDELINES

- Follow existing repository conventions.
- Prefer modern idiomatic C#.
- Favor simplicity over extensibility.
- Avoid premature abstraction.
- Keep dependencies minimal.
- Preserve architectural boundaries.
- Do not invent repository details.
- Ask questions only when a decision genuinely blocks progress.
- Prefer concrete types until a second implementation is required.

This version is about half the size, but retains nearly all of the architectural guidance that will actually influence an AI agent's behavior.