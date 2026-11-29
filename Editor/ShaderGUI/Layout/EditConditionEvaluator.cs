using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace ArcToon.Rendering.Universal.Editor.ShaderGUI.Layout
{
    // Evaluates EditCondition expressions using ShaderLab-safe keyword operators.
    // Supported grammar (precedence: OR < AND < NOT < atom):
    //   _Prop                 (non-null texture or non-zero numeric)
    //   _Prop NotNull         (non-null texture)
    //   _Prop Null            (null texture)
    //   _Prop EQ|NEQ|GT|GE|LT|LE <number>
    // Any referenced property with hasMixedValue evaluates the whole condition as false.
    public static class EditConditionEvaluator
    {
        public static bool EvaluateAll(IReadOnlyList<string> expressions, ShaderGUIContext context)
        {
            if (expressions == null || expressions.Count == 0) return true;

            for (int i = 0; i < expressions.Count; i++)
            {
                if (!Evaluate(expressions[i], context)) return false;
            }

            return true;
        }

        public static bool Evaluate(string expression, ShaderGUIContext context)
        {
            if (string.IsNullOrWhiteSpace(expression)) return true;

            string[] tokens = expression.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            if (tokens.Length == 0) return true;

            if (HasAnyMixedProperty(tokens, context)) return false;

            int index = 0;
            return ParseOr(tokens, ref index, context);
        }

        private static bool HasAnyMixedProperty(string[] tokens, ShaderGUIContext context)
        {
            for (int i = 0; i < tokens.Length; i++)
            {
                if (tokens[i].StartsWith("_", StringComparison.Ordinal))
                {
                    MaterialProperty property = context.FindProperty(tokens[i]);
                    if (property != null && property.hasMixedValue) return true;
                }
            }

            return false;
        }

        private static bool ParseOr(string[] tokens, ref int index, ShaderGUIContext context)
        {
            bool left = ParseAnd(tokens, ref index, context);
            while (index < tokens.Length && tokens[index].Equals("OR", StringComparison.OrdinalIgnoreCase))
            {
                index++;
                bool right = ParseAnd(tokens, ref index, context);
                left = left || right;
            }

            return left;
        }

        private static bool ParseAnd(string[] tokens, ref int index, ShaderGUIContext context)
        {
            bool left = ParseUnary(tokens, ref index, context);
            while (index < tokens.Length && tokens[index].Equals("AND", StringComparison.OrdinalIgnoreCase))
            {
                index++;
                bool right = ParseUnary(tokens, ref index, context);
                left = left && right;
            }

            return left;
        }

        private static bool ParseUnary(string[] tokens, ref int index, ShaderGUIContext context)
        {
            if (index < tokens.Length && tokens[index].Equals("NOT", StringComparison.OrdinalIgnoreCase))
            {
                index++;
                return !ParseAtom(tokens, ref index, context);
            }

            return ParseAtom(tokens, ref index, context);
        }

        private static bool ParseAtom(string[] tokens, ref int index, ShaderGUIContext context)
        {
            if (index >= tokens.Length) return false;

            string propertyName = tokens[index++];
            MaterialProperty property = context.FindProperty(propertyName);
            if (property == null) return false;

            if (index >= tokens.Length || IsLogicalOperator(tokens[index]))
            {
                return IsTruthy(property);
            }

            string op = tokens[index++];
            if (op.Equals("NotNull", StringComparison.OrdinalIgnoreCase))
            {
                return property.propertyType == ShaderPropertyType.Texture && property.textureValue != null;
            }

            if (op.Equals("Null", StringComparison.OrdinalIgnoreCase))
            {
                return property.propertyType == ShaderPropertyType.Texture && property.textureValue == null;
            }

            if (index >= tokens.Length) return false;
            string rhsToken = tokens[index++];

            if (!float.TryParse(rhsToken, NumberStyles.Float, CultureInfo.InvariantCulture, out float rhs))
            {
                return false;
            }

            float lhs = GetNumericValue(property);
            if (op.Equals("EQ", StringComparison.OrdinalIgnoreCase)) return Mathf.Approximately(lhs, rhs);
            if (op.Equals("NEQ", StringComparison.OrdinalIgnoreCase)) return !Mathf.Approximately(lhs, rhs);
            if (op.Equals("GT", StringComparison.OrdinalIgnoreCase)) return lhs > rhs;
            if (op.Equals("GE", StringComparison.OrdinalIgnoreCase)) return lhs >= rhs || Mathf.Approximately(lhs, rhs);
            if (op.Equals("LT", StringComparison.OrdinalIgnoreCase)) return lhs < rhs;
            if (op.Equals("LE", StringComparison.OrdinalIgnoreCase)) return lhs <= rhs || Mathf.Approximately(lhs, rhs);

            return false;
        }

        private static bool IsLogicalOperator(string token)
        {
            return token.Equals("AND", StringComparison.OrdinalIgnoreCase)
                || token.Equals("OR", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsTruthy(MaterialProperty property)
        {
            switch (property.propertyType)
            {
                case ShaderPropertyType.Texture:
                    return property.textureValue != null;
                case ShaderPropertyType.Int:
                    return property.intValue != 0;
                case ShaderPropertyType.Float:
                case ShaderPropertyType.Range:
                    return !Mathf.Approximately(property.floatValue, 0f);
                default:
                    return false;
            }
        }

        private static float GetNumericValue(MaterialProperty property)
        {
            return property.propertyType == ShaderPropertyType.Int
                ? property.intValue
                : property.floatValue;
        }
    }
}
