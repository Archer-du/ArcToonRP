using System.Collections.Generic;
using UnityEditor;
using ArcToon.Rendering.Universal.Editor.ShaderGUI.Controls;

namespace ArcToon.Rendering.Universal.Editor.ShaderGUI.Layout
{
    public enum ToggleGroupKind
    {
        Keyword,
        Pass,
    }

    public sealed class ToggleGroupData
    {
        public ToggleGroupKind Kind { get; }
        public string Title { get; }
        public string Keyword { get; }
        public string EnablePassName { get; }
        public List<PropertyEntry> Entries { get; } = new List<PropertyEntry>();

        public static ToggleGroupData CreateKeyword(string title, string keyword)
        {
            return new ToggleGroupData(ToggleGroupKind.Keyword, title, keyword, null);
        }

        public static ToggleGroupData CreatePass(string title, string passName, string optionalKeyword)
        {
            return new ToggleGroupData(ToggleGroupKind.Pass, title, optionalKeyword, passName);
        }

        private ToggleGroupData(
            ToggleGroupKind kind,
            string title,
            string keyword,
            string enablePassName)
        {
            Kind = kind;
            Title = title;
            Keyword = keyword;
            EnablePassName = enablePassName;
        }
    }

    public sealed class PropertyEntry
    {
        public MaterialProperty Property { get; }
        public int Indent { get; }
        public string LabelOverride { get; }
        public string HeaderLabel { get; }
        public string TextureKeyword { get; }
        public string[] EnumKeywords { get; }
        public IReadOnlyList<string> EditConditions { get; }
        public bool EditConditionHides { get; }
        public IPropertyControl Control { get; }
        public ToggleGroupData StartsToggleGroup { get; }
        public ToggleGroupData MemberOfToggleGroup { get; }

        public PropertyEntry(
            MaterialProperty property,
            int indent,
            string labelOverride,
            string headerLabel,
            string textureKeyword,
            string[] enumKeywords,
            IReadOnlyList<string> editConditions,
            bool editConditionHides,
            IPropertyControl control,
            ToggleGroupData startsToggleGroup,
            ToggleGroupData memberOfToggleGroup)
        {
            Property = property;
            Indent = indent;
            LabelOverride = labelOverride;
            HeaderLabel = headerLabel;
            TextureKeyword = textureKeyword;
            EnumKeywords = enumKeywords;
            EditConditions = editConditions;
            EditConditionHides = editConditionHides;
            Control = control;
            StartsToggleGroup = startsToggleGroup;
            MemberOfToggleGroup = memberOfToggleGroup;
        }
    }

    public sealed class SectionData
    {
        public string Name { get; }
        public List<PropertyEntry> Entries { get; } = new List<PropertyEntry>();

        public SectionData(string name)
        {
            Name = name;
        }
    }

    public sealed class GroupData
    {
        public string Name { get; }
        public List<SectionData> Sections { get; } = new List<SectionData>();

        public GroupData(string name)
        {
            Name = name;
        }
    }
}
