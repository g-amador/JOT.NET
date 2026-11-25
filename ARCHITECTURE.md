# 📂 Project Architecture

```text
JOT.NET/
├── AI.md                           # Prompts for expanding the game
├── ARCHITECTURE.md                 # Detailed project architecture & directory structure
├── LICENSE                         # License details
├── README.md                       # Main project documentation
├── assets/
│   ├── HOG2/                       # Benchmark maps for pathfinding research
│   ├── 2dot5D/                      # 2.5D FPS sprites (enemy animation frames, gun sprites)
│   ├── images/                      # Documentation and presentation images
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
    │       ├── VoxelEditor.csproj
    │       ├── Program.cs
    │       ├── VoxelGeometry.cs
    │       ├── VoxelGltfExporter.cs
    │       ├── VoxelGltfImporter.cs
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
  - Voxel editor: a keyboard-and-mouse block construction demo that
    exports text glTF 2.0 (`.gltf` plus `.bin`) demo-locally and
    reloads the grid for further editing; Assimp validates the written
    file, and the exact grid is restored by a demo-local reader.
  - Demo polish: `JOT.Core.Rendering/Hud/BitmapHud` is the one
    code-generated HUD font/atlas/text/bar builder shared by
    CoreTemplate, RayCastDemo and VoxelEditor (1280x720 design space,
    uniform live scaling, `H` toggles the full help with a persistent
    hint). CoreTemplate derives model colors from glTF materials, draws
    all three bounding volumes, and moves Duke with WASD against the
    other instances' sphere/AABB/OBB volumes; Core.Math gained OBB-OBB
    SAT and the AABB-OBB and sphere-box helpers that pipeline uses.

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