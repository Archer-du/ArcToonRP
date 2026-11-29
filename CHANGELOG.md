# Changelog

All notable changes to this package will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [0.1.0-preview.1] - 2026-11-29

### Added

- Core URP RenderGraph feature (`ArcToonCoreFeature`) with `ForwardCore` rendering, up to 4 directional lights, stencil mask, hair fringe shadow, geometry outline, and Order-Independent Transparency (Weighted Average and Depth Peeling).
- Per-Object Shadow system (`PerObjectShadowCaster`, `MainLightShadowSplitPass`, `PerObjectShadowPass`) with scene/self shadow separation and 4-mode per-material shadow reception (`Off`, `All`, `Scene Only`, `Self Only`).
- Stylized toon shaders: `ToonBase`, `ToonFace`, `ToonPupil`, `ToonFringe`, `ToonTransparent`, and `ToonUnlit`.
- Declarative ShaderLab attribute-driven ShaderGUI framework (`ArcToonBaseShaderGUI`).
- `Clukay Studio` sample with recommended URP renderer/post-processing assets and interactive studio scene.
