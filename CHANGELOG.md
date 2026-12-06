# Changelog

All notable changes to this package will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [0.1.0-preview.2] - 2026-12-06

### Added

- **Character Render Context (`CharacterRenderContext`)**: Per-character root component binding the head bone to synchronize the head coordinate basis every frame, with a SceneView 3D wireframe ellipsoid and three-axis gizmo for visual alignment.
- **Face Proxy Normal**: Procedural ellipsoid face proxy normal (`Ellipsoid Proxy Normal`) on `ArcToon/ToonFace` with weight mask texture (UV and channel selection), weight strength, and multi-region gating. DCC-baked tangent-space proxy normal maps reuse the standard `_NormalMap` slot.
- **Rendering Debugger Integration**: `ArcToon` panel in Unity Rendering Debugger (stripped in release builds) rendering post-process-free `GeometryNormalWS`, `ShadingNormalWS`, `FaceProxyWeight`, `RegionID` (with on-screen bottom-left 0–7 swatch legend and panel color legend), and `VertexColor` channel views.

### Changed

- **Unified Head-Space Driving**: Face GI, face SDF shadows, nose specular highlights, and hair specular parallax masks are now driven by `CharacterRenderContext`'s head bone coordinate basis, keeping shading aligned when the head turns or tilts.
- **`Clukay Studio` Sample**: Updated the character prefab with a calibrated `CharacterRenderContext` and enabled procedural ellipsoid face proxy normals on the face material.
- **ShaderGUI Layout**: Aligned the Metallic slider indentation across lit toon shaders in the PBR section.

### Removed

- **Breaking**: Removed the `_FaceVector` material property from `ArcToon/ToonFace`. Characters using face SDF lighting, procedural ellipsoid face proxy normals, or hair specular parallax masks must attach `CharacterRenderContext` to the character root with a valid **Head Bone** assigned.

## [0.1.0-preview.1] - 2026-11-29

### Added

- Core URP RenderGraph feature (`ArcToonCoreFeature`) with `ForwardCore` rendering, up to 4 directional lights, stencil mask, hair fringe shadow, geometry outline, and Order-Independent Transparency (Weighted Average and Depth Peeling).
- Per-Object Shadow system (`PerObjectShadowCaster`, `MainLightShadowSplitPass`, `PerObjectShadowPass`) with scene/self shadow separation and 4-mode per-material shadow reception (`Off`, `All`, `Scene Only`, `Self Only`).
- Stylized toon shaders: `ToonBase`, `ToonFace`, `ToonPupil`, `ToonFringe`, `ToonTransparent`, and `ToonUnlit`.
- Declarative ShaderLab attribute-driven ShaderGUI framework (`ArcToonBaseShaderGUI`).
- `Clukay Studio` sample with recommended URP renderer/post-processing assets and interactive studio scene.
