using System;

namespace ArcToon.Rendering.Universal.Editor.ShaderGUI.Controls
{
    public static class PropertyControlRegistry
    {
        public static bool TryCreate(string attributeName, string body, out IPropertyControl control)
        {
            switch (attributeName)
            {
                case "TextureWithColor":
                    control = new TextureWithColorControl(false);
                    return true;
                case "TextureWithHDRColor":
                    control = new TextureWithColorControl(true);
                    return true;
                case "TextureWithUV":
                    int uvCount = int.TryParse(body, out int parsedUV) ? parsedUV : 2;
                    control = new TextureWithUVControl(uvCount);
                    return true;
                case "TextureWithScale":
                    control = new TextureWithScaleControl();
                    return true;
                case "TextureSingleLine":
                    control = new TextureSingleLineControl();
                    return true;
                case "TextureChannel":
                    bool isVector = body.Equals("true", StringComparison.OrdinalIgnoreCase);
                    control = new TextureChannelControl(isVector);
                    return true;
                case "Vector2":
                    control = new Vector2Control();
                    return true;
                case "Vector2Sign":
                    control = new Vector2SignControl();
                    return true;
                case "Vector3":
                    control = new Vector3Control();
                    return true;
                case "BitMask8":
                    control = new BitMask8Control();
                    return true;
                case "RegionProperty":
                    bool appendSuffix = body.Equals("true", StringComparison.OrdinalIgnoreCase);
                    control = new RegionPropertyControl(appendSuffix);
                    return true;
                case "RoughnessValue":
                    control = !string.IsNullOrEmpty(body) ? new RoughnessValueControl(body) : null;
                    return control != null;
                case "ShadowControl":
                    control = new ShadowControl();
                    return true;
                case "TransparencyControl":
                    string[] args = SplitArgs(body);
                    if (args.Length >= 3)
                    {
                        control = new TransparencyControl(args[0], args[1], args[2]);
                        return true;
                    }
                    control = null;
                    return false;
                default:
                    control = null;
                    return false;
            }
        }

        private static string[] SplitArgs(string body)
        {
            if (string.IsNullOrWhiteSpace(body)) return Array.Empty<string>();
            return Array.ConvertAll(body.Split(','), s => s.Trim());
        }
    }
}
