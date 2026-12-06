# ArcToon for URP

Stylized toon rendering features, shaders, and declarative ShaderGUI for the Unity Universal Render Pipeline (URP).

## Requirements

- Unity `6000.3` or later
- Universal Render Pipeline (`com.unity.render-pipelines.universal`) `17.3.0`
- RenderGraph enabled (Compatibility Mode is not supported)

## Installation

1. Open **Window > Package Manager**.
2. Click the **+** button and select **Add package from git URL...**.
3. Enter your repository URL with a version tag:

```text
https://github.com/Archer-du/ArcToonRP.git#v0.1.0-preview.2
```

Or add the entry directly to `Packages/manifest.json`:

```json
{
  "dependencies": {
    "com.arctoon.rendering.universal": "https://github.com/Archer-du/ArcToonRP.git#v0.1.0-preview.2"
  }
}
```

## Quick Setup

### 1. Add the Renderer Feature

1. Open your URP Renderer Asset (for example, `PC_Renderer`).
2. Click **Add Renderer Feature** and add **ArcToon Core Feature** (`ArcToonCoreFeature`).

### 2. Configure Rendering Layers for Per-Object Shadow

1. In your URP Pipeline Asset under **Lighting**, enable **Use Rendering Layers**.
2. Open **Project Settings > Tags and Layers > Rendering Layers** and define a dedicated character layer named `Character` (default bit 8).
3. On your scene's main Directional Light:
   - Include both environment layers and `Character` in **Rendering Layers**.
   - Enable **Custom Shadow Layers** and exclude `Character` from **Shadow Layers** so URP's main light shadow map renders environment shadows while `PerObjectShadow` handles high-resolution character self-shadows.
4. Attach **Per Object Shadow Caster** (`Add Component > ArcToon > Per Object Shadow Caster`) to each character root object.

See [Documentation~/PerObjectShadow.md](Documentation~/PerObjectShadow.md) for full details.

### 3. Configure Character Render Context

Attach **Character Render Context** (`Add Component > ArcToon > Character Render Context`) to each character root object and assign the character's **Head Bone** under **Head Reference** (adjusting local center offset, rotation offset, and ellipsoid semi-axes with the SceneView wireframe gizmo).

This component synchronizes the per-character head coordinate basis (`_HeadCenterWS`, `_HeadRightWS`, `_HeadUpWS`, `_HeadForwardWS`) via `MaterialPropertyBlock` before rendering and drives:

- Procedural ellipsoid face proxy normals on `ArcToon/ToonFace`
- Head-local SDF face shadow and nose specular evaluation (`SDFFaceInterface`)
- Head-local hair specular parallax mask offset (`_SPEC_PARALLAX`)

### 4. Assign Shaders

The package provides the following shaders under the `ArcToon/` menu:

- `ArcToon/ToonBase` — general opaque/cutout toon surfaces (body, clothing, props)
- `ArcToon/ToonFace` — stylized face shading with SDF light map and procedural ellipsoid face proxy normal support (DCC tangent-space proxy normal maps reuse `_NormalMap`)
- `ArcToon/ToonPupil` — stylized eye/pupil shading with refraction and MatCap
- `ArcToon/ToonFringe` — hair fringe with stencil eye-through and face shadow projection
- `ArcToon/ToonTransparent` — order-independent transparency (Weighted Average and Depth Peeling)
- `ArcToon/ToonUnlit` — unlit stylized surfaces with stencil support

## Features

- **Forward Core Rendering**: Custom `ForwardCore` LightMode pass driven by the URP main directional light with real-time shadows and URP `_LIGHT_LAYERS` filtering.
- **Character Render Context & Face Proxy Normal**: Unified per-character head bone basis driving procedural ellipsoid face proxy normals (with mask texture UV/channel selection and multi-region gating), head-space SDF face lighting, and head-space hair parallax specular.
- **Per-Object Shadow**: Tightly fitted per-character shadow atlas (`_PerObjectShadowAtlas`) separated from environment shadows, with per-material 4-mode shadow reception (`Off`, `All`, `Scene Only`, `Self Only`) and automatic fallback to main light CSM.
- **Stencil Mask & Fringe Shadow**: Depth/stencil prepass and stencil mask output for eyelash/pupil eye-through and hair fringe shadow projection onto the face.
- **Geometry Outline**: Dedicated `GeometryOutline` pass rendered after the forward pass.
- **Order-Independent Transparency (OIT)**: Weighted Average and Depth Peeling modes with transparent depth pre-write and transparent outline support.
- **Rendering Debugger Integration**: `DebugView` RenderGraph pass running after post-processing (exposed under **Window > Analysis > Rendering Debugger > ArcToon** in Editor and Development builds) supporting `GeometryNormalWS`, `ShadingNormalWS`, `FaceProxyWeight`, `RegionID` (with on-screen and panel color legends), `VertexColor` channels, and Forward+ additional light diagnostics (`AdditionalLightCount`, `AdditionalLightDiffuse`).
- **Declarative ShaderGUI**: Composable ShaderLab attribute-driven material inspector supporting groups, sections, toggle groups, edit conditions, keyword sync, and multi-region editing. See [Documentation~/ShaderGUI.md](Documentation~/ShaderGUI.md).

## Global Illumination

- Dynamic meshes (`SkinnedMeshRenderer` and moving objects) use Light Probes or Adaptive Probe Volumes (APV).
- Static `MeshRenderer` objects support baked lightmaps when valid lightmap UVs are present (`ToonBase` includes a `Meta` pass and lit passes support `LIGHTMAP_ON`).

## Samples

Import the **Clukay Studio** sample from the **Samples** tab in Package Manager. It includes:

- Recommended `PC_Renderer` (configured with `ArcToonCoreFeature`) and `ArcToonPostProcessProfile` assets
- The `ToonCharacterStudio` demo scene with lighting, camera presets, and orbit/animation controls
- A complete character prefab (`Clukay`) with configured ArcToon materials

After importing the sample:

1. Assign the imported `PC_Renderer` to your URP Pipeline Asset's Renderer List (or copy its `ArcToonCoreFeature` settings into your own renderer).
2. Configure the `Character` Rendering Layer as described in [Quick Setup](#2-configure-rendering-layers-for-per-object-shadow).
3. Open `ToonCharacterStudio.unity` and enter Play Mode.

> [!NOTE]
> Third-party character models and textures inside `Samples~/Clukay/` are not covered by the package's Apache-2.0 license. See `Samples~/Clukay/THIRD_PARTY_ASSETS.md`.

## Preview Limitations

This `0.1.0-preview.2` release has the following known limitations:

- Point and spot lights are not yet integrated into toon shading.
- Only the URP main directional light currently drives stylized toon shading and shadows.
- Custom post-processing (custom Bloom, Color Grading, TAA) is not included; use URP built-in Volume overrides.
- XR stereo rendering is not yet supported.

## Documentation

- [Per-Object Shadow Guide](Documentation~/PerObjectShadow.md)
- [ShaderGUI Guide](Documentation~/ShaderGUI.md)
- [Changelog](CHANGELOG.md)
- [License](LICENSE.md)
