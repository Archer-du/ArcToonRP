using System;
using ArcToon.Utils;
using UnityEngine;

namespace ArcToon.Behavior
{
    public readonly struct HeadFrameData
    {
        public readonly bool IsValid;
        public readonly Vector3 CenterWS;
        public readonly Vector3 RightWS;
        public readonly Vector3 UpWS;
        public readonly Vector3 ForwardWS;
        public readonly Vector3 EllipsoidRadiiWS;

        public HeadFrameData(
            Vector3 centerWS,
            Vector3 rightWS,
            Vector3 upWS,
            Vector3 forwardWS,
            Vector3 ellipsoidRadiiWS)
        {
            IsValid = true;
            CenterWS = centerWS;
            RightWS = rightWS;
            UpWS = upWS;
            ForwardWS = forwardWS;
            EllipsoidRadiiWS = ellipsoidRadiiWS;
        }

        public void WriteToPropertyBlock(MaterialPropertyBlock block)
        {
            if (block == null)
            {
                return;
            }

            if (!IsValid)
            {
                ClearPropertyBlock(block);
                return;
            }

            float invRx2 = 1f / (EllipsoidRadiiWS.x * EllipsoidRadiiWS.x);
            float invRy2 = 1f / (EllipsoidRadiiWS.y * EllipsoidRadiiWS.y);
            float invRz2 = 1f / (EllipsoidRadiiWS.z * EllipsoidRadiiWS.z);

            block.SetVector(InternalShader.PropertyID.HeadCenterWS, new Vector4(CenterWS.x, CenterWS.y, CenterWS.z, 1f));
            block.SetVector(InternalShader.PropertyID.HeadRightWS, new Vector4(RightWS.x, RightWS.y, RightWS.z, invRx2));
            block.SetVector(InternalShader.PropertyID.HeadUpWS, new Vector4(UpWS.x, UpWS.y, UpWS.z, invRy2));
            block.SetVector(InternalShader.PropertyID.HeadForwardWS, new Vector4(ForwardWS.x, ForwardWS.y, ForwardWS.z, invRz2));
        }

        public static void ClearPropertyBlock(MaterialPropertyBlock block)
        {
            if (block == null)
            {
                return;
            }

            block.SetVector(InternalShader.PropertyID.HeadCenterWS, Vector4.zero);
            block.SetVector(InternalShader.PropertyID.HeadRightWS, Vector4.zero);
            block.SetVector(InternalShader.PropertyID.HeadUpWS, Vector4.zero);
            block.SetVector(InternalShader.PropertyID.HeadForwardWS, Vector4.zero);
        }
    }

    [Serializable]
    public sealed class HeadReferenceSettings
    {
        public const float MinEllipsoidRadius = 1e-4f;

        [Tooltip("Head bone transform driving the character head coordinate basis.")]
        public Transform headBone;

        [Tooltip("Offset in headBone local space from the bone pivot to the ellipsoid center.")]
        public Vector3 centerOffset = Vector3.zero;

        [Tooltip("Euler angle offset (degrees) in headBone local space aligning +X Right, +Y Up, +Z Forward.")]
        public Vector3 rotationOffset = Vector3.zero;

        [Tooltip("Ellipsoid semi-axes (Right, Up, Forward) in head local space.")]
        public Vector3 ellipsoidRadii = new Vector3(0.11f, 0.14f, 0.12f);

        public bool TryResolveWorldFrame(out HeadFrameData frame)
        {
            if (headBone == null)
            {
                frame = default;
                return false;
            }

            Vector3 centerWS = headBone.TransformPoint(centerOffset);
            Quaternion worldRotation = headBone.rotation * Quaternion.Euler(rotationOffset);
            Vector3 rightWS = (worldRotation * Vector3.right).normalized;
            Vector3 upWS = (worldRotation * Vector3.up).normalized;
            Vector3 forwardWS = (worldRotation * Vector3.forward).normalized;

            Vector3 lossyScale = headBone.lossyScale;
            float uniformScale = Mathf.Max(
                (Mathf.Abs(lossyScale.x) + Mathf.Abs(lossyScale.y) + Mathf.Abs(lossyScale.z)) / 3f,
                MinEllipsoidRadius);

            Vector3 radiiWS = new Vector3(
                Mathf.Max(ellipsoidRadii.x, MinEllipsoidRadius) * uniformScale,
                Mathf.Max(ellipsoidRadii.y, MinEllipsoidRadius) * uniformScale,
                Mathf.Max(ellipsoidRadii.z, MinEllipsoidRadius) * uniformScale);

            frame = new HeadFrameData(centerWS, rightWS, upWS, forwardWS, radiiWS);
            return true;
        }
    }
}
