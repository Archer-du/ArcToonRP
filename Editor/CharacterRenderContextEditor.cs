using ArcToon.Behavior;
using UnityEditor;
using UnityEngine;

namespace ArcToon.Rendering.Universal.Editor
{
    [CustomEditor(typeof(CharacterRenderContext))]
    public sealed class CharacterRenderContextEditor : UnityEditor.Editor
    {
        private const int EllipseSegments = 48;
        private static readonly Vector3[] s_EllipsePoints = new Vector3[EllipseSegments + 1];

        private static readonly Color s_EllipsoidColor = new Color(0.25f, 0.9f, 1.0f, 0.85f);
        private static readonly Color s_OffsetLineColor = new Color(1.0f, 0.85f, 0.25f, 0.8f);

        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();

            CharacterRenderContext context = (CharacterRenderContext)target;
            HeadReferenceSettings headRef = context.HeadReference;
            if (headRef == null || headRef.headBone == null)
            {
                EditorGUILayout.Space(4f);
                EditorGUILayout.HelpBox(
                    "Head Bone is required. Shaders using head-space features (Face Proxy Normal, Face SDF, Hair Parallax) rely on this component contract and have no fallback.",
                    MessageType.Warning);
            }
        }

        private void OnSceneGUI()
        {
            CharacterRenderContext context = (CharacterRenderContext)target;
            if (context == null || !context.TryGetHeadWorldFrame(out HeadFrameData frame))
            {
                return;
            }

            HeadReferenceSettings headRef = context.HeadReference;
            Vector3 center = frame.CenterWS;
            Vector3 right = frame.RightWS;
            Vector3 up = frame.UpWS;
            Vector3 forward = frame.ForwardWS;
            Vector3 radii = frame.EllipsoidRadiiWS;

            // Draw offset connector from bone pivot to ellipsoid center.
            if (headRef != null && headRef.headBone != null)
            {
                Vector3 bonePos = headRef.headBone.position;
                if ((center - bonePos).sqrMagnitude > 1e-8f)
                {
                    Handles.color = s_OffsetLineColor;
                    Handles.DrawDottedLine(bonePos, center, 3f);
                }
            }

            // Draw three orthogonal great ellipses for the head proxy ellipsoid.
            Handles.color = s_EllipsoidColor;
            DrawEllipse(center, right * radii.x, up * radii.y);
            DrawEllipse(center, right * radii.x, forward * radii.z);
            DrawEllipse(center, up * radii.y, forward * radii.z);

            // Draw local head coordinate axes (+X Right, +Y Up, +Z Forward).
            float axisLen = Mathf.Max(radii.x, Mathf.Max(radii.y, radii.z)) * 1.35f;
            float capSize = axisLen * 0.14f;

            DrawAxis(center, right, axisLen, capSize, Handles.xAxisColor);
            DrawAxis(center, up, axisLen, capSize, Handles.yAxisColor);
            DrawAxis(center, forward, axisLen * 1.25f, capSize, Handles.zAxisColor);
        }

        private static void DrawEllipse(Vector3 center, Vector3 axisA, Vector3 axisB)
        {
            float step = (Mathf.PI * 2f) / EllipseSegments;
            for (int i = 0; i <= EllipseSegments; i++)
            {
                float angle = i * step;
                s_EllipsePoints[i] = center + axisA * Mathf.Cos(angle) + axisB * Mathf.Sin(angle);
            }

            Handles.DrawAAPolyLine(2f, s_EllipsePoints);
        }

        private static void DrawAxis(Vector3 origin, Vector3 direction, float length, float capSize, Color color)
        {
            Handles.color = color;
            Vector3 tip = origin + direction * length;
            Handles.DrawAAPolyLine(2.5f, origin, tip);
            Handles.ConeHandleCap(0, tip, Quaternion.LookRotation(direction), capSize, EventType.Repaint);
        }
    }
}
