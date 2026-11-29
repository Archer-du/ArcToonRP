# ArcToon ShaderGUI Guide

ArcToon ShaderGUI is a declarative material inspector framework for `com.arctoon.rendering.universal`. Shader authors declare groups, sections, toggle groups, indentation, edit conditions, keyword synchronization, and composite controls directly in the ShaderLab `Properties` block without writing a custom C# inspector class per shader.

## Workflow

```mermaid
flowchart LR
    Props["ShaderLab Properties<br/>Layout and control attributes"] --> Parser["ShaderLayoutParser<br/>Parses groups and controls"]
    Parser --> Shell["ArcToonShaderGUI<br/>Foldouts / ToggleGroup / Indent"]
    Shell --> Cond["EditConditionEvaluator<br/>Disable / hide evaluation"]
    Cond --> Control["IPropertyControl<br/>Composite or specialized controls"]
    Cond --> Builtin["Unity Default Drawing<br/>Range / Color / Enum / Toggle"]
    Shell --> Sync["Keyword / Pass Sync"]
```

---

## Getting Started

1. Specify the custom editor at the end of your shader:

```hlsl
CustomEditor "ArcToon.Rendering.Universal.Editor.ShaderGUI.ArcToonBaseShaderGUI"
```

2. Declare properties in display order and attach attributes. `[Group]` and `[Section]` only need to be placed on the first property of each group or section; subsequent properties inherit them until the next `[Group]` or `[Section]`:

```hlsl
Properties
{
    [Group(General)]
    [Section(Base)]
    [TextureWithColor]
    _BaseMap ("Base Map", 2D) = "white" {}
    _BaseColor ("Color", Color) = (0.5, 0.5, 0.5, 1.0)

    [Section(SpecularMask)]
    [TextureWithUV(2)]
    [TextureKeyword(_SPEC_MASK)]
    [NoScaleOffset] _SpecularMask ("Specular Mask", 2D) = "white" {}
    _SpecularMaskUV ("Parallax Specular Map UV", Integer) = 1
    [Indent]
    [Label(Channel)]
    [TextureChannel(true)]
    [EditCondition(_SpecularMask)]
    [EditConditionHides]
    _SpecularMaskChannel ("Specular Mask Channel", Integer) = 0
    [ToggleGroup(Parallax, _SPEC_PARALLAX)]
    [Label(Sensitivity)]
    [EditCondition(_SpecularMask)]
    [EditConditionHides]
    _ParallaxSensitivity ("Parallax Sensitivity", Range(0, 1)) = 0.1
    [Label(Offset)]
    [EditCondition(_SpecularMask)]
    [EditConditionHides]
    _ParallaxOffset ("Parallax Offset", Range(0, 1)) = 0
}
```

---

## Layout and Modifier Attributes

These attributes are parsed by `ShaderLayoutParser` (`Layout/ShaderLayoutParser.cs`) and do not inherit from Unity's `MaterialPropertyDrawer`, so they can be freely combined with `[Enum]`, `[Toggle]`, `[NoScaleOffset]`, and `[HDR]` without triggering multiple-drawer warnings.

| Attribute | Scope | Description |
|---|---|---|
| `[Group(Name)]` | Inherited until next `[Group]` | Creates a top-level collapsible group box. |
| `[Section(Name)]` | Inherited until next `[Section]` or `[Group]` | Creates a subsection box inside the current group. All visible properties must belong to a section. |
| `[ToggleGroup(Title, _KEYWORD)]` | Inherited until next `ToggleGroup*`, `[ToggleGroupEnd]`, `[Section]`, or `[Group]` | Creates a keyword-driven toggle group with automatic +1 indentation; disables inner controls when off. |
| `[ToggleGroupPass(Title, PassName)]`<br>`[ToggleGroupPass(Title, PassName, _KEYWORD)]` | Same as above | Creates a shader pass-driven toggle group, optionally synchronizing a shader keyword. |
| `[ToggleGroupEnd]` | Placed on the first property after the group | Explicitly closes the active toggle group before drawing this property. |
| `[Indent]` / `[Indent(n)]` | Current property only | Adds 1 (or `n`) extra indentation levels. |
| `[HeaderLabel(Text)]` | Before current property | Draws a small subheader line above the property. |
| `[Label(Text)]` | Current property only | Overrides the property's display label in the inspector. |

> [!NOTE]
> Unity ShaderLab attribute arguments do not support quotes, nested parentheses `(...)`, or braces `{}`. For labels that need a `(Region N)` suffix, use `[RegionProperty(true)]` instead of placing parentheses inside `[Label(...)]`.

---

## Conditional Visibility (`EditCondition`)

Evaluated per property by `EditConditionEvaluator` (`Layout/EditConditionEvaluator.cs`) using only `MaterialProperty` values on the current shader:

- `[EditCondition(<expr>)]`: **Disables** (grays out) the property when the condition is false while keeping its layout space.
- `[EditCondition(<expr>)]` + `[EditConditionHides]`: **Hides** the property completely when the condition is false.
- Multiple `[EditCondition(...)]` attributes on the same property are combined with logical `AND`.
- During multi-material editing, if any referenced property has `hasMixedValue`, the condition evaluates to `false`.
- If all members of a `ToggleGroup` are hidden by `[EditConditionHides]`, the `ToggleGroup` header is also hidden automatically.

### Expression Syntax

Space-separated keyword operators (precedence: `OR` < `AND` < `NOT` < atom):

| Syntax | Semantics | Example |
|---|---|---|
| `_Prop` | Texture is non-null, or numeric value is non-zero | `[EditCondition(_SpecularMask)]` |
| `NOT _Prop` | Negates an atom | `[EditCondition(NOT _Flag)]` |
| `_Prop NotNull` / `_Prop Null` | Explicit texture null check | `[EditCondition(_LightMapSDF NotNull)]` |
| `_Prop EQ\|NEQ\|GT\|GE\|LT\|LE <num>` | Integer or float comparison | `[EditCondition(_AttenuationModel EQ 1)]` |
| `<expr> AND <expr>` / `<expr> OR <expr>` | Logical combination | `[EditCondition(_LightMapSDF NotNull AND _RegionCount GT 1)]` |

---

## Keyword Synchronization Attributes

Synchronizes shader keywords when properties are edited in the inspector (with Undo and multi-material support):

| Attribute | Target | Behavior |
|---|---|---|
| `[TextureKeyword(_KEYWORD)]` | Any texture property | Enables or disables `_KEYWORD` per material based on `GetTexture(prop) != null`. |
| `[EnumKeyword(Kw0, Kw1, ...)]` | Integer/float property with `[Enum(...)]` | Enables the keyword for the selected enum value and disables all other distinct keywords in the list. Use `_` for entries with no keyword; multiple entries may share the same keyword (for example, `[EnumKeyword(_, _RECEIVE_SHADOWS, _RECEIVE_SHADOWS, _RECEIVE_SHADOWS)]`). |

---

## Built-In Property Controls (`IPropertyControl`)

All controls implement `IPropertyControl` (`Controls/IPropertyControl.cs`) and are resolved by `PropertyControlRegistry` (`Controls/PropertyControlRegistry.cs`). Companion properties are consumed automatically and will not be drawn twice.

### Texture and Channel Controls (`Controls/TextureControls.cs`)

All texture controls respect ShaderLab's built-in `[NoScaleOffset]`: Tiling and Offset fields are drawn indented only when a texture is assigned and `[NoScaleOffset]` is absent.

| Attribute | Companion Naming | Behavior |
|---|---|---|
| `[TextureWithColor]` | `*Map` -> `*Color` | Single-line texture slot + standard color picker (always shown inline). |
| `[TextureWithHDRColor]` | `*Map` -> `*Color` | Single-line texture slot + HDR color picker (always shown inline). |
| `[TextureWithUV(n)]` | `*` -> `*UV` | Single-line texture slot; shows `UV0`..`UV(n-1)` popup (`n` in `1`..`8`) when a texture is assigned. |
| `[TextureWithScale]` | `*Map` -> `*Scale`, otherwise `*` -> `*Scale` | Single-line texture slot; shows a scale slider when a texture is assigned. |
| `[TextureSingleLine]` | None | Compact single-line texture slot. |
| `[TextureChannel(true)]` / `[TextureChannel(false)]` | None | `true` draws vector channels (`RGB, R, G, B, A`); `false` draws scalar channels (`R, G, B, A`). |

### Vector, Bitmask, and Multi-Region Controls

| Attribute | Implementation | Behavior |
|---|---|---|
| `[Vector2]` | `Controls/VectorControls.cs` | Draws a `Vector` property as a `Vector2Field` (writes `x, y, 0, 0`). |
| `[Vector2Sign]` | `Controls/VectorControls.cs` | Draws a `Vector` property as a `Vector2IntField` clamped to `-1` or `1`. |
| `[Vector3]` | `Controls/VectorControls.cs` | Draws a `Vector` property as a `Vector3Field` (writes `x, y, z, 0`). |
| `[BitMask8]` | `Controls/BitMask8Control.cs` | Draws a 0–255 numeric property as an 8-bit toggle button row (bit 7 to bit 0) with decimal readout. |
| `[RegionProperty]` / `[RegionProperty(true)]` | `Controls/RegionPropertyControl.cs` | Placed on `*0`, automatically manages `*0`–`*7` and draws only the active region's property; `true` appends `(Region N)` to the label. |

### Specialized Controls

| Attribute | Implementation | Behavior |
|---|---|---|
| `[RoughnessValue(_SourceProp)]` | `Controls/RoughnessValueControl.cs` | Switches label between `"Roughness"` (`0`) and `"Smoothness"` (`1`) based on the source property. |
| `[ShadowControl]` | `Controls/ShadowControl.cs` | Draws `On / Dither / Off` options and synchronizes the `ShadowCaster` pass and `_SHADOWS_DITHER`. |
| `[TransparencyControl(_SrcBlend, _DstBlend, _Cull)]` | `Controls/TransparencyControl.cs` | Draws `Weighted Average / Depth Peeling` options and synchronizes transparency passes and blend/cull states. |

---

## Built-In Fixed Sections

- **Region ID panel**: Drawn by `RegionIDSection` (`Sections/RegionIDSection.cs`) before all groups whenever the shader declares `_RegionCount`. Controls Region Count (1–8), ID Source (`None` / `Texture` / `VertexColor`), ID Channel, ID Map, and Active Region, driving all `[RegionProperty]` controls via `ShaderGUIContext.SelectedRegion`.
- **Engine group footer**: When `[Group(Engine)]` is present, `ArcToonShaderGUI` appends standard rendering controls (Render Queue, Enable Instancing, Double Sided GI) at the end of the group.
- **Lightmap property mirror**: On any inspector change, `ArcToonShaderGUI` mirrors `_BaseMap` (including scale/offset) and `_BaseColor` to hidden `_MainTex` and `_Color` properties for Unity's Lightmapper.

---

## Extending with Custom Controls

To add a custom property control:

1. Create a class in `Editor/ShaderGUI/Controls/` implementing `IPropertyControl`:

```csharp
public interface IPropertyControl
{
    IEnumerable<string> GetConsumedPropertyNames(MaterialProperty property);
    void Draw(MaterialEditor editor, MaterialProperty property, string label, ShaderGUIContext context);
}
```

2. Register the attribute name and factory in `PropertyControlRegistry.TryCreate` (`Controls/PropertyControlRegistry.cs`).
3. Use `[YourControl(...)]` in your ShaderLab `Properties` block. Controls can read sibling properties via `context.FindProperty`.
