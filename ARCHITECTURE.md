# 📂 Project Architecture

```text
JOT.NET/
├── AI.md                           # Prompts for expanding the game
├── ARCHITECTURE.md                 # Detailed project architecture & directory structure
├── LICENSE                         # License details
├── README.md                       # Main project documentation
├── assets/
│   ├── demos/                      # Demos captures used by README.md
│   ├── HOG2/                       # Benchmark maps for pathfinding research
│   ├── 2dot5D/                     # 2.5D FPS sprites (enemy animation frames, gun sprites)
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
│   ├── templates/                  # Templates captures used by README.md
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

Validation and display conventions:

- `CoreMathSmoke` (`src/demos/CoreMathSmoke`) is a console harness
  that asserts the JOT.Core.Math checklist behaviors (transform,
  ray/plane, AABB/OBB, bounding sphere, frustum extraction and
  containment, and the intersection helpers) and exits nonzero on
  failure; it adds no engine code.
- The keyboard contract separates held input (`IsKeyPressed`, for
  movement and firing) from one-shot input (`WasKeyPressed`, for
  toggles and weapon selection). Key-down edges are latched from the
  backend's press events and cleared at the end of each frame, so one
  physical press reports exactly one edge even when it is released
  between frames, and backend auto-repeat never produces extra edges.
- `IWindow.Width`/`Height` report the live framebuffer size and the
  window border is resizable. Templates and demos set their viewport
  (and camera aspect, where one exists) from that size every frame, so
  maximizing or resizing fills the whole display.
- Completed pre-Phase 3 common-layer steps (no Toolkits or Framework
  dependency; implemented and runtime-validated 2026-11-23, polished
  2026-11-25 as Step 13):
  - Mouse input in the Silk input context: `IInputContext.Mouse`
    exposes position, held and one-shot buttons, a per-frame wheel
    delta, and cursor capture for first-person look, with frame state
    cleared by `EndFrame` alongside the keyboard latch.
  - RayDemo triangle meshes: the demo-local tracer has
    Möller–Trumbore triangle intersection and a BVH, imports an
    `assets/models` model through the Assimp glue, and maps material
    diffuse colors while keeping the sphere-only Cornell box as the
    default scene.
  - RayDemo GPU tracing (later work outside Core/Infrastructure):
    moving the path tracer to fragment/compute shaders would need
    float render targets and pixel readback, while the current
    graphics layer exposes only RGBA8 textures and no float targets
    or compute dispatch. The CPU tracer — striped over logical cores,
    with `--threads` to compare scaling — remains the validated
    fallback.
  - Voxel editor: a keyboard-and-mouse block construction demo that
    renders textures from `assets/textures/materials` through a shared
    atlas, offers an on-screen texture palette (`P`, default `None`), and
    toggles textured/flat-colored rendering with `T` (textured by
    default). It exports single-file text glTF 2.0 (a `.gltf` with its
    buffer embedded as a data URI, no sidecar `.bin`) demo-locally and
    reloads the grid for further editing. `F5` saves the next increment
    of the current model name, `F7` opens a delete picker for the saved
    models, `F9` loads a model from the folder, and the help starts
    hidden until `H` is pressed. Assimp validates the written file, and
    the exact grid is restored by a demo-local reader. `Program.cs` owns
    the input/render loop; the headless checks live in
    `VoxelEditorSelfTest.cs`, the scene layouts in `VoxelScenes.cs`, and
    model naming/deletion in `VoxelModelFiles.cs`.
  - Demo polish: `JOT.Core.Rendering/Hud/BitmapHud` is the one
    code-generated HUD font/atlas/text/bar builder shared by
    CoreTemplate, RayCastDemo and VoxelEditor (1280x720 design space,
    uniform live scaling, `H` toggles the full help with a persistent
    hint). CoreTemplate derives model colors from glTF materials, draws
    all three bounding volumes, and moves Duke with WASD against the
    other instances' sphere/AABB/OBB volumes; Core.Math gained OBB-OBB
    SAT and the AABB-OBB and sphere-box helpers that pipeline uses.
  - Camera and sky selection (CoreTemplate): the template opens in the
    Duke-following third-person camera. Before the window opens the
    terminal first lists the six camera views (10-second timeout keeps
    `duke-third-person`), then asks whether to load a skybox or a
    skydome and lists only that kind's available choices; a second
    10-second timeout keeps the current sky at the type step and the
    current texture for the chosen kind at the asset step, and
    `--camera`, `--skybox`, `--skydome` and `--sky` set the same choices
    directly, while `--no-prompt` skips both prompts. The face resolver
    accepts the bundled
    `rt/lf/up/dn/bk/ft`, `PX/NX/PY/NY/PZ/NZ` and compass/top-bottom file
    names. Keys `1`-`4` adjust individual face
    images: `1` rotates the floor face (and the flat sand
    plane), `2` rotates the ceiling face, `3` swaps the left/right wall
    images and `4` swaps the front/back wall images; each press rebuilds
    the cube map and the flat floor texture immediately. The box is a
    fixed world object: its bottom sits on
    `y = 0` at the world origin and it never follows the camera, so
    switching cameras or moving Duke up/down with Q/E leaves it in
    place. The shader samples from the box centre so each wall shows
    the complete side-face texture, with the image horizon at
    mid-height. The box grass and sand floors span exactly the wall
    footprint (200 x 200), so the floor ends at the wall bases, and the
    sand image maps once across the full plane. Duke can approach each
    box wall to within 5 units (`SkyBoxSize/2 - 5`), and the
    third-person boom is clamped inside the box at the wall. The dome
    is fixed at the origin as well, with its horizon on `y = 0`, so it
    no longer rises or lowers with the camera; Duke's walkable radius is
    `SkyDomeRadius - 5`, which lets him approach the wall while keeping
    the startup orbit camera inside the dome, and the third-person boom
    is pulled in at the wall so the shell never blocks the view. `Q`/`E`
    raise and lower Duke while the Duke-following cameras track him, and
    `Z`/`X` widen and narrow the active camera field of view between 20
    and 90 degrees.
    `F` resets only his height, `O` returns him to the origin without
    changing his facing, and his ground speed is 5 units per second
    (twice the original 2.5).

# Layer Dependencies

A module may extend any module from a lower layer — not only the adjacent one:

| Layer | May extend |
|---------------|-----------------------------------|
| Framework | Toolkits, Core, Infrastructure |
| Toolkits | Core, Infrastructure |
| Core | Infrastructure, Core modules |
| Infrastructure | — (bottom layer; third-party glue only) |

Nothing from Core is implemented in Infrastructure: Infrastructure wraps
third-party libraries and implements only its own glue contracts.

Rules:

- Dependencies flow toward lower layers.
- No circular dependencies.
- No cross-layer shortcuts.
- Lower layers must never know about higher layers.
- Third-party libraries and platform-specific code belong in Infrastructure.
- Core uses Infrastructure contracts, never third-party libraries directly.
- Infrastructure never implements Core contracts.