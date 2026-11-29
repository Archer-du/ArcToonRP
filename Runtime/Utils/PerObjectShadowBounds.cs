using UnityEngine;

namespace ArcToon.Utils
{
    // Computes tight orthographic light-space shadow matrices for a single world-space AABB,
    // clipped against the camera frustum in light view space via Sutherland-Hodgman clipping.
    public static class PerObjectShadowBounds
    {
        private const int k_FrustumCornerCount = 8;
        private const int k_FrustumTriangleCount = 12;
        private const int k_MaxClippedPolygonVertices = 8;
        private const float k_MinDepthRange = 0.05f;
        private const float k_MinHalfExtent = 0.01f;

        private static readonly int[] s_FrustumTriangleIndices =
        {
            0, 3, 1,
            1, 3, 2,
            2, 3, 7,
            2, 7, 6,
            0, 5, 4,
            0, 1, 5,
            1, 2, 5,
            2, 6, 5,
            0, 7, 3,
            0, 4, 7,
            4, 7, 5,
            5, 7, 6,
        };

        private static readonly Matrix4x4 s_FlipZMatrix = new Matrix4x4(
            new Vector4(1f, 0f, 0f, 0f),
            new Vector4(0f, 1f, 0f, 0f),
            new Vector4(0f, 0f, -1f, 0f),
            new Vector4(0f, 0f, 0f, 1f)
        );

        private static readonly Vector3[] s_FrustumCornerScratch = new Vector3[4];
        private static readonly Vector3[] s_WorldFrustumCorners = new Vector3[k_FrustumCornerCount];
        private static readonly Vector3[] s_LightSpaceFrustumCorners = new Vector3[k_FrustumCornerCount];
        private static readonly Vector3[] s_ClipBufferA = new Vector3[k_MaxClippedPolygonVertices];
        private static readonly Vector3[] s_ClipBufferB = new Vector3[k_MaxClippedPolygonVertices];

        public static void CacheCameraFrustumCorners(Camera camera)
        {
            Transform camTransform = camera.transform;
            float near = camera.nearClipPlane;
            float far = camera.farClipPlane;

            if (camera.orthographic)
            {
                float top = camera.orthographicSize;
                float right = top * camera.aspect;

                s_WorldFrustumCorners[0] = camTransform.TransformPoint(new Vector3(-right, -top, near));
                s_WorldFrustumCorners[1] = camTransform.TransformPoint(new Vector3(-right, +top, near));
                s_WorldFrustumCorners[2] = camTransform.TransformPoint(new Vector3(+right, +top, near));
                s_WorldFrustumCorners[3] = camTransform.TransformPoint(new Vector3(+right, -top, near));
                s_WorldFrustumCorners[4] = camTransform.TransformPoint(new Vector3(-right, -top, far));
                s_WorldFrustumCorners[5] = camTransform.TransformPoint(new Vector3(-right, +top, far));
                s_WorldFrustumCorners[6] = camTransform.TransformPoint(new Vector3(+right, +top, far));
                s_WorldFrustumCorners[7] = camTransform.TransformPoint(new Vector3(+right, -top, far));
            }
            else
            {
                Rect viewport = new Rect(0f, 0f, 1f, 1f);
                const Camera.MonoOrStereoscopicEye eye = Camera.MonoOrStereoscopicEye.Mono;

                camera.CalculateFrustumCorners(viewport, near, eye, s_FrustumCornerScratch);
                for (int i = 0; i < 4; i++)
                {
                    s_WorldFrustumCorners[i] = camTransform.TransformPoint(s_FrustumCornerScratch[i]);
                }

                camera.CalculateFrustumCorners(viewport, far, eye, s_FrustumCornerScratch);
                for (int i = 0; i < 4; i++)
                {
                    s_WorldFrustumCorners[i + 4] = camTransform.TransformPoint(s_FrustumCornerScratch[i]);
                }
            }
        }

        // Requires CacheCameraFrustumCorners(camera) to be called once per camera prior to Compute.
        public static bool Compute(
            in Bounds worldBounds,
            in Matrix4x4 lightLocalToWorld,
            out Matrix4x4 viewMatrix,
            out Matrix4x4 projectionMatrix,
            out float orthoSize)
        {
            Vector3 lightForward = ((Vector3)lightLocalToWorld.GetColumn(2)).normalized;
            Vector3 lightUp = ((Vector3)lightLocalToWorld.GetColumn(1)).normalized;
            if (lightUp.sqrMagnitude < 1e-5f || Mathf.Abs(Vector3.Dot(lightForward, lightUp)) > 0.999f)
            {
                lightUp = Mathf.Abs(lightForward.y) < 0.99f ? Vector3.up : Vector3.forward;
            }

            Quaternion lightRotation = Quaternion.LookRotation(lightForward, lightUp);
            Matrix4x4 trs = Matrix4x4.TRS(worldBounds.center, lightRotation, Vector3.one);
            viewMatrix = s_FlipZMatrix * trs.inverse;

            ComputeLightSpaceAABB(in worldBounds, in viewMatrix, out Vector3 shadowMin, out Vector3 shadowMax);

            if (!TightenWithCameraFrustum(in viewMatrix, ref shadowMin, ref shadowMax))
            {
                projectionMatrix = Matrix4x4.identity;
                orthoSize = 0f;
                return false;
            }

            float halfExtent = Mathf.Max(
                Mathf.Max(Mathf.Abs(shadowMin.x), Mathf.Abs(shadowMax.x)),
                Mathf.Max(Mathf.Abs(shadowMin.y), Mathf.Abs(shadowMax.y)));
            halfExtent = Mathf.Max(halfExtent, k_MinHalfExtent);

            orthoSize = halfExtent * 2f;
            float zNear = -shadowMax.z;
            float zFar = -shadowMin.z;
            projectionMatrix = Matrix4x4.Ortho(-halfExtent, halfExtent, -halfExtent, halfExtent, zNear, zFar);
            return true;
        }

        public static Matrix4x4 ConvertToAtlasMatrix(Matrix4x4 proj, Matrix4x4 view, Vector2 tileOffset, float tileScale)
        {
            if (SystemInfo.usesReversedZBuffer)
            {
                proj.m20 = -proj.m20;
                proj.m21 = -proj.m21;
                proj.m22 = -proj.m22;
                proj.m23 = -proj.m23;
            }

            Matrix4x4 m = proj * view;

            m.m00 = (0.5f * (m.m00 + m.m30) + tileOffset.x * m.m30) * tileScale;
            m.m01 = (0.5f * (m.m01 + m.m31) + tileOffset.x * m.m31) * tileScale;
            m.m02 = (0.5f * (m.m02 + m.m32) + tileOffset.x * m.m32) * tileScale;
            m.m03 = (0.5f * (m.m03 + m.m33) + tileOffset.x * m.m33) * tileScale;
            m.m10 = (0.5f * (m.m10 + m.m30) + tileOffset.y * m.m30) * tileScale;
            m.m11 = (0.5f * (m.m11 + m.m31) + tileOffset.y * m.m31) * tileScale;
            m.m12 = (0.5f * (m.m12 + m.m32) + tileOffset.y * m.m32) * tileScale;
            m.m13 = (0.5f * (m.m13 + m.m33) + tileOffset.y * m.m33) * tileScale;
            m.m20 = 0.5f * (m.m20 + m.m30);
            m.m21 = 0.5f * (m.m21 + m.m31);
            m.m22 = 0.5f * (m.m22 + m.m32);
            m.m23 = 0.5f * (m.m23 + m.m33);
            return m;
        }

        private static void ComputeLightSpaceAABB(
            in Bounds worldBounds,
            in Matrix4x4 viewMatrix,
            out Vector3 shadowMin,
            out Vector3 shadowMax)
        {
            Vector3 bMin = worldBounds.min;
            Vector3 bMax = worldBounds.max;

            shadowMin = new Vector3(float.PositiveInfinity, float.PositiveInfinity, float.PositiveInfinity);
            shadowMax = new Vector3(float.NegativeInfinity, float.NegativeInfinity, float.NegativeInfinity);

            AccumulateCorner(in viewMatrix, new Vector3(bMin.x, bMin.y, bMin.z), ref shadowMin, ref shadowMax);
            AccumulateCorner(in viewMatrix, new Vector3(bMax.x, bMin.y, bMin.z), ref shadowMin, ref shadowMax);
            AccumulateCorner(in viewMatrix, new Vector3(bMin.x, bMax.y, bMin.z), ref shadowMin, ref shadowMax);
            AccumulateCorner(in viewMatrix, new Vector3(bMin.x, bMin.y, bMax.z), ref shadowMin, ref shadowMax);
            AccumulateCorner(in viewMatrix, new Vector3(bMax.x, bMax.y, bMin.z), ref shadowMin, ref shadowMax);
            AccumulateCorner(in viewMatrix, new Vector3(bMax.x, bMin.y, bMax.z), ref shadowMin, ref shadowMax);
            AccumulateCorner(in viewMatrix, new Vector3(bMin.x, bMax.y, bMax.z), ref shadowMin, ref shadowMax);
            AccumulateCorner(in viewMatrix, new Vector3(bMax.x, bMax.y, bMax.z), ref shadowMin, ref shadowMax);
        }

        private static void AccumulateCorner(
            in Matrix4x4 viewMatrix,
            Vector3 worldPoint,
            ref Vector3 minPoint,
            ref Vector3 maxPoint)
        {
            Vector3 p = viewMatrix.MultiplyPoint3x4(worldPoint);
            minPoint = Vector3.Min(minPoint, p);
            maxPoint = Vector3.Max(maxPoint, p);
        }

        private static bool TightenWithCameraFrustum(
            in Matrix4x4 viewMatrix,
            ref Vector3 shadowMin,
            ref Vector3 shadowMax)
        {
            for (int i = 0; i < k_FrustumCornerCount; i++)
            {
                s_LightSpaceFrustumCorners[i] = viewMatrix.MultiplyPoint3x4(s_WorldFrustumCorners[i]);
            }

            bool isVisibleXY = false;
            float minZ = float.PositiveInfinity;
            float maxZ = float.NegativeInfinity;

            for (int i = 0; i < k_FrustumTriangleCount; i++)
            {
                s_ClipBufferA[0] = s_LightSpaceFrustumCorners[s_FrustumTriangleIndices[i * 3 + 0]];
                s_ClipBufferA[1] = s_LightSpaceFrustumCorners[s_FrustumTriangleIndices[i * 3 + 1]];
                s_ClipBufferA[2] = s_LightSpaceFrustumCorners[s_FrustumTriangleIndices[i * 3 + 2]];

                int count = 3;
                count = ClipPolygonAgainstAxis(s_ClipBufferA, count, s_ClipBufferB, 0, shadowMin.x, true);
                if (count == 0) continue;
                count = ClipPolygonAgainstAxis(s_ClipBufferB, count, s_ClipBufferA, 0, shadowMax.x, false);
                if (count == 0) continue;
                count = ClipPolygonAgainstAxis(s_ClipBufferA, count, s_ClipBufferB, 1, shadowMin.y, true);
                if (count == 0) continue;
                count = ClipPolygonAgainstAxis(s_ClipBufferB, count, s_ClipBufferA, 1, shadowMax.y, false);
                if (count == 0) continue;

                isVisibleXY = true;
                for (int v = 0; v < count; v++)
                {
                    float z = s_ClipBufferA[v].z;
                    if (z < minZ) minZ = z;
                    if (z > maxZ) maxZ = z;
                }
            }

            if (!isVisibleXY || minZ >= shadowMax.z || maxZ <= shadowMin.z)
            {
                return false;
            }

            // Never tighten shadowMax.z (light-side near plane) so light-facing casters remain intact.
            float tightenedMinZ = Mathf.Max(shadowMin.z, minZ);
            shadowMin.z = Mathf.Min(tightenedMinZ, shadowMax.z - k_MinDepthRange);
            return true;
        }

        private static int ClipPolygonAgainstAxis(
            Vector3[] input,
            int inputCount,
            Vector3[] output,
            int axis,
            float boundary,
            bool keepGreater)
        {
            int outputCount = 0;
            Vector3 prev = input[inputCount - 1];
            float prevDist = keepGreater ? (prev[axis] - boundary) : (boundary - prev[axis]);
            bool prevInside = prevDist >= 0f;

            for (int i = 0; i < inputCount; i++)
            {
                Vector3 curr = input[i];
                float currDist = keepGreater ? (curr[axis] - boundary) : (boundary - curr[axis]);
                bool currInside = currDist >= 0f;

                if (currInside != prevInside)
                {
                    float denom = prevDist - currDist;
                    float t = Mathf.Abs(denom) > 1e-6f ? Mathf.Clamp01(prevDist / denom) : 0f;
                    output[outputCount++] = Vector3.LerpUnclamped(prev, curr, t);
                }

                if (currInside)
                {
                    output[outputCount++] = curr;
                }

                prev = curr;
                prevDist = currDist;
                prevInside = currInside;
            }

            return outputCount;
        }
    }
}
