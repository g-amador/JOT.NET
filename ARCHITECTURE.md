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
    │   └── RayDemo/
    │       ├── RayDemo.csproj
    │       └── Program.cs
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
    │   │   │   ├── Materials/
    │   │   │   │   └── IMaterial.cs
    │   │   │   ├── Meshes/
    │   │   │   │   ├── IMesh.cs
    │   │   │   │   └── Mesh.cs
    │   │   │   ├── Renderers/
    │   │   │   │   ├── IRenderer.cs
    │   │   │   │   └── SimpleRenderer.cs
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
    │   │       │   ├── KeyCode.cs
    │   │       │   ├── SilkInputContext.cs
    │   │       │   └── SilkKeyboard.cs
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
  toggles and weapon selection). SilkWindow snapshots the mapped keys
  after every update so a held key cannot flip a toggle once per frame.
- `IWindow.Width`/`Height` report the live framebuffer size and the
  window border is resizable. Templates and demos set their viewport
  (and camera aspect, where one exists) from that size every frame, so
  maximizing or resizing fills the whole display.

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