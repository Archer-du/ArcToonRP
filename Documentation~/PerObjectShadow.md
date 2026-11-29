# Per-Object Shadow Guide

`PerObjectShadow` renders a tightly fitted high-resolution self-shadow map for characters and other hero objects while allowing them to receive environment shadows (including on SDF-shaded faces). Ground and standard scene geometry continue to receive character shadows through URP's main light cascaded shadow map without modifying any built-in URP scene shaders.

## Rendering Pipeline

```mermaid
flowchart LR
    U["URP MainLightShadowCasterPass<br/>(Custom Shadow Layers excludes Character)"]
    -->|"Scene only (1 pass)"| M1["Main Light Shadowmap<br/>(Scene-only CSM)"]
    M1 -->|"MainLightShadowSplitPass (Copy)"| SOnly["_SceneOnlyMainLightShadowmap<br/>(Scene-only CSM)"]
    M1 -->|"MainLightShadowSplitPass (Append)<br/>Preserves depth, appends characters"| M2["Main Light Shadowmap<br/>(Unified CSM)"]
    PO["PerObjectShadowPass<br/>(Tight orthographic character bounds)"] --> Atlas["_PerObjectShadowAtlas"]

    M2 --> Env["Scene / Ground / Built-in URP Shaders<br/>Receives character shadows unmodified"]
    SOnly --> Char["Character Toon Materials<br/>Self-shadow + scene shadow"]
    Atlas --> Char
```

- **Body surfaces**: Combines scene-only CSM with the per-character `_PerObjectShadowAtlas` (`min(sceneShadow, selfShadow)`). While a character is within the caster budget, its self-shadow resolution is independent of the main light CSM resolution.
- **SDF face surfaces (`_SDF_LIGHT_MAP`)**: Combines the face SDF shadow mask with the scene-only shadow (`min(face.shadowMask, sceneShadow)`), preserving clean SDF face shading while darkening properly when entering environment shadows.
- **Per-material shadow reception (`Receive Shadows`)**: Each lit toon material can independently select its main light shadow reception mode under **Shadow > Shadows**:
  - `Off`: Receives no real-time or baked shadows (e.g., eye highlights or emissive accents).
  - `All`: Receives both scene shadows and character `PerObjectShadow` (default, suitable for body, clothing, and hair).
  - `Scene Only`: Receives only scene shadows and skips geometric `PerObjectShadow` (suitable for pupils, eyelashes, or pure SDF faces). Falls back to unified CSM when out of caster budget or when disabled.
  - `Self Only`: Receives only character `PerObjectShadow` and ignores scene shadows; returns unshadowed when not covered by `PerObjectShadow`.
- **Budget and distance fallback**: Visible characters beyond `Max Casters` (default 16) or beyond `Max Distance` seamlessly fall back to the unified main light CSM.
- **Edit Mode visibility**: `PerObjectShadowCaster` works in both Edit Mode (Scene View) and Play Mode without instantiating material clones or dirtying material assets.

---

## Setup

### 1. Enable Rendering Layers and Define the `Character` Layer

1. In your active URP Pipeline Asset, open the **Lighting** section and enable **Use Rendering Layers**.
2. Open **Project Settings > Tags and Layers > Rendering Layers** and define a dedicated character layer named `Character` (bit 8 by default).

### 2. Configure the Main Directional Light

Select the scene's main Directional Light and in its `Light` component under **Rendering**:

1. Include both environment layers and `Character` in **Rendering Layers** so the light illuminates both the scene and characters.
2. Enable **Custom Shadow Layers**.
3. Under **Shadow Layers**, **uncheck `Character`** while keeping environment layers checked so URP's main light CSM initially renders only scene geometry.

### 3. Configure `ArcToonCoreFeature`

In your URP Renderer Asset, expand **Per Object Shadow Settings** on `ArcToonCoreFeature`:

| Parameter | Default | Description |
|---|---|---|
| `Enabled` | `true` | Global toggle. When disabled, all characters fall back to URP main light shadows and restore their original rendering layers. |
| `Atlas Resolution` | `_2048` | Resolution of `_PerObjectShadowAtlas` (512 / 1024 / 2048 / 4096). |
| `Max Casters` | `16` | Maximum visible characters per camera using per-object shadows (1–16, sorted nearest to camera). |
| `Max Distance` | `50` | Maximum camera distance for per-object shadows; farther characters fall back to main light CSM. |
| `Depth Bias Scale` | `1.0` | Depth bias multiplier for per-object shadow tiles. |
| `Normal Bias Scale` | `1.0` | Normal bias multiplier for per-object shadow tiles. |
| `Character Rendering Layer` | `Character` (bit 8) | Rendering layer used with main light `Custom Shadow Layers`. When set to 0, automatically looks up the layer named `Character`. |
| `Auto Assign Character Layer` | `true` | Automatically switches child renderers from `Default` to `Character` while active and restores original masks when disabled. Turn off to manage layer masks manually. |

### 4. Attach `PerObjectShadowCaster` to Character Roots

1. Select the character root GameObject (containing child `SkinnedMeshRenderer` / `MeshRenderer` parts).
2. Add the component via **Add Component > ArcToon > Per Object Shadow Caster**.
3. The component collects all enabled child renderers whose materials have an active `ShadowCaster` pass and writes `_PerObjectShadowCasterID` via `MaterialPropertyBlock`.

---

## Runtime Behavior and Notes

- **Material `ShadowCaster` toggle**: Respects each material's `ShadowCaster` pass enabled state (materials with Shadow set to `Off` are excluded from the shadow atlas).
- **Dynamic mesh changes**: Automatically updates when child transforms change (`OnTransformChildrenChanged`). If you swap materials on child renderers at runtime, call `PerObjectShadowCaster.MarkRenderersDirty()` to refresh the cache immediately.
- **Multi-camera isolation**: Each camera (Game View, Scene View, Preview) culls and sorts casters independently per frame.
- **Shadow casting scope**: `_PerObjectShadowAtlas` provides high-resolution self-shadows; character shadows cast onto the ground and scene are handled by the unified main light CSM.
- **Multiple directional lights**: Per-object shadows apply to the URP main directional light (index 0); additional directional lights do not allocate atlas tiles.

---

## Troubleshooting

| Symptom | Check |
|---|---|
| Character appears completely dark | Verify that the main directional light's **Rendering Layers** includes the `Character` layer. |
| Character self-shadows still show low-resolution CSM aliasing | Verify that the main directional light has **Custom Shadow Layers** enabled with `Character` unchecked in **Shadow Layers**, and that **Use Rendering Layers** is enabled on the URP Pipeline Asset. |
| No character shadow on the ground | Verify that the main directional light casts shadows, `ArcToonCoreFeature` is active, and `Per Object Shadow Settings.Enabled` is checked. |
| A specific body part casts no self-shadow | Verify that `Renderer.shadowCastingMode` is not `Off` and its material has an enabled `LightMode = "ShadowCaster"` pass. |
| Shadow acne or slight detachment | Adjust `Depth Bias Scale` and `Normal Bias Scale` under `Per Object Shadow Settings` in `ArcToonCoreFeature`. |
