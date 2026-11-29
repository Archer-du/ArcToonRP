using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using ArcToon.Rendering.Universal.Editor.ShaderGUI.Controls;

namespace ArcToon.Rendering.Universal.Editor.ShaderGUI.Layout
{
    public static class ShaderLayoutParser
    {
        public static List<GroupData> Parse(
            Shader shader,
            MaterialProperty[] properties,
            IEnumerable<string> preConsumedPropertyNames,
            out HashSet<string> consumedPropertyNames)
        {
            var groups = new List<GroupData>();
            consumedPropertyNames = preConsumedPropertyNames != null
                ? new HashSet<string>(preConsumedPropertyNames)
                : new HashSet<string>();

            GroupData currentGroup = null;
            SectionData currentSection = null;
            ToggleGroupData currentToggleGroup = null;

            for (int index = 0; index < properties.Length; index++)
            {
                MaterialProperty property = properties[index];
                string[] rawAttributes = shader.GetPropertyAttributes(index) ?? Array.Empty<string>();

                string groupName = null;
                string sectionName = null;
                ToggleGroupData newToggleGroup = null;
                bool endsToggleGroup = false;
                int indent = 0;
                string labelOverride = null;
                string headerLabel = null;
                string textureKeyword = null;
                string[] enumKeywords = null;
                var editConditions = new List<string>();
                bool editConditionHides = false;
                IPropertyControl control = null;

                foreach (string raw in rawAttributes)
                {
                    string attribute = Normalize(raw);
                    string name = GetAttributeName(attribute);
                    string body = GetAttributeBody(attribute);

                    if (name == "Group" && !string.IsNullOrEmpty(body))
                    {
                        groupName = body;
                    }
                    else if (name == "Section" && !string.IsNullOrEmpty(body))
                    {
                        sectionName = body;
                    }
                    else if (name == "ToggleGroup")
                    {
                        string[] args = SplitArgs(body);
                        if (args.Length >= 2)
                        {
                            newToggleGroup = ToggleGroupData.CreateKeyword(args[0], args[1]);
                        }
                    }
                    else if (name == "ToggleGroupPass")
                    {
                        string[] args = SplitArgs(body);
                        if (args.Length >= 2)
                        {
                            string optionalKeyword = args.Length >= 3 ? args[2] : null;
                            newToggleGroup = ToggleGroupData.CreatePass(args[0], args[1], optionalKeyword);
                        }
                    }
                    else if (name == "ToggleGroupEnd")
                    {
                        endsToggleGroup = true;
                    }
                    else if (name == "Indent")
                    {
                        indent = int.TryParse(body, out int parsedIndent) ? Mathf.Max(0, parsedIndent) : 1;
                    }
                    else if (name == "Label" && !string.IsNullOrEmpty(body))
                    {
                        labelOverride = body;
                    }
                    else if (name == "HeaderLabel" && !string.IsNullOrEmpty(body))
                    {
                        headerLabel = body;
                    }
                    else if (name == "TextureKeyword" && !string.IsNullOrEmpty(body))
                    {
                        textureKeyword = body;
                    }
                    else if (name == "EnumKeyword" && !string.IsNullOrEmpty(body))
                    {
                        enumKeywords = SplitArgs(body);
                    }
                    else if (name == "EditCondition" && !string.IsNullOrEmpty(body))
                    {
                        editConditions.Add(body);
                    }
                    else if (name == "EditConditionHides")
                    {
                        editConditionHides = true;
                    }
                    else if (PropertyControlRegistry.TryCreate(name, body, out IPropertyControl created))
                    {
                        control = created;
                    }
                }

                if (groupName != null)
                {
                    currentGroup = new GroupData(groupName);
                    groups.Add(currentGroup);
                    currentSection = null;
                    currentToggleGroup = null;
                }

                if (sectionName != null)
                {
                    currentSection = new SectionData(sectionName);
                    currentGroup?.Sections.Add(currentSection);
                    currentToggleGroup = null;
                }

                if (endsToggleGroup)
                {
                    currentToggleGroup = null;
                }

                if (newToggleGroup != null)
                {
                    currentToggleGroup = newToggleGroup;
                }

                if (currentSection == null) continue;
                if ((shader.GetPropertyFlags(index) & ShaderPropertyFlags.HideInInspector) != 0) continue;

                if (control != null)
                {
                    foreach (string consumed in control.GetConsumedPropertyNames(property))
                    {
                        consumedPropertyNames.Add(consumed);
                    }
                }

                var entry = new PropertyEntry(
                    property,
                    indent,
                    labelOverride,
                    headerLabel,
                    textureKeyword,
                    enumKeywords,
                    editConditions,
                    editConditionHides,
                    control,
                    newToggleGroup,
                    currentToggleGroup);

                currentSection.Entries.Add(entry);
                currentToggleGroup?.Entries.Add(entry);
            }

            return groups;
        }

        private static string Normalize(string rawAttribute)
        {
            return rawAttribute.Trim().Trim('[', ']').Trim();
        }

        private static string GetAttributeName(string attribute)
        {
            int open = attribute.IndexOf('(');
            return (open >= 0 ? attribute.Substring(0, open) : attribute).Trim();
        }

        private static string GetAttributeBody(string attribute)
        {
            int open = attribute.IndexOf('(');
            int close = attribute.LastIndexOf(')');
            if (open < 0 || close <= open) return string.Empty;
            return attribute.Substring(open + 1, close - open - 1).Trim();
        }

        private static string[] SplitArgs(string body)
        {
            if (string.IsNullOrWhiteSpace(body)) return Array.Empty<string>();
            return Array.ConvertAll(body.Split(','), s => s.Trim());
        }
    }
}
