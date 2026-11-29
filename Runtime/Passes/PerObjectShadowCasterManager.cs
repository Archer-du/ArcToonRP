using System.Collections.Generic;
using ArcToon.Behavior;
using UnityEngine;

namespace ArcToon.Rendering.Universal
{
    // Global registry for PerObjectShadowCaster components. Culling and distance sorting are
    // performed per camera into caller-owned lists to keep multi-camera rendering isolated.
    public static class PerObjectShadowCasterManager
    {
        private readonly struct CasterCandidate
        {
            public readonly PerObjectShadowCaster Caster;
            public readonly float DistanceSqr;

            public CasterCandidate(PerObjectShadowCaster caster, float distanceSqr)
            {
                Caster = caster;
                DistanceSqr = distanceSqr;
            }
        }

        private static readonly HashSet<PerObjectShadowCaster> s_Casters = new HashSet<PerObjectShadowCaster>();
        private static readonly List<PerObjectShadowCaster> s_CasterSnapshot = new List<PerObjectShadowCaster>(32);
        private static readonly List<CasterCandidate> s_CandidateScratch = new List<CasterCandidate>(32);
        private static readonly Plane[] s_FrustumPlanes = new Plane[6];

        private static int s_NextCasterId = 1;

        public static int RegisteredCount => s_Casters.Count;

        public static void Register(PerObjectShadowCaster caster)
        {
            if (caster == null)
            {
                return;
            }

            if (s_Casters.Add(caster) && caster.CasterID <= 0)
            {
                caster.CasterID = s_NextCasterId++;
            }
        }

        public static void Unregister(PerObjectShadowCaster caster)
        {
            if (caster != null)
            {
                s_Casters.Remove(caster);
            }
        }

        // Synchronizes Character rendering layer state across all registered casters before culling.
        public static void SyncCharacterLayers(bool enabled, bool autoAssignCharacterLayer, uint characterLayerMask)
        {
            bool applyLayer = enabled && autoAssignCharacterLayer && characterLayerMask != 0u;
            SnapshotCasters();

            for (int i = 0; i < s_CasterSnapshot.Count; i++)
            {
                PerObjectShadowCaster caster = s_CasterSnapshot[i];
                if (caster == null || !caster.isActiveAndEnabled)
                {
                    continue;
                }

                caster.SyncCharacterLayerOverride(applyLayer, characterLayerMask);
            }
        }

        // Collects all enabled casters with valid ShadowCaster draw calls for appending into Unified CSM.
        public static void CollectAllValidCasters(
            bool applyCharacterLayer,
            uint characterLayerMask,
            List<PerObjectShadowCaster> results)
        {
            results.Clear();
            SnapshotCasters();

            for (int i = 0; i < s_CasterSnapshot.Count; i++)
            {
                PerObjectShadowCaster caster = s_CasterSnapshot[i];
                if (caster == null || !caster.isActiveAndEnabled)
                {
                    continue;
                }

                if (caster.PrepareForRendering(applyCharacterLayer, characterLayerMask))
                {
                    results.Add(caster);
                }
            }
        }

        // Collects visible casters for the given camera, filtered by maxDistance and sorted nearest-first.
        public static void CollectVisibleCastersForCamera(
            Camera camera,
            float maxDistance,
            int maxCasters,
            bool applyCharacterLayer,
            uint characterLayerMask,
            List<PerObjectShadowCaster> results)
        {
            results.Clear();
            if (camera == null || maxCasters <= 0 || s_Casters.Count == 0)
            {
                return;
            }

            GeometryUtility.CalculateFrustumPlanes(camera, s_FrustumPlanes);
            Vector3 cameraPos = camera.transform.position;
            float maxDistanceSqr = maxDistance * maxDistance;

            s_CandidateScratch.Clear();
            SnapshotCasters();

            for (int i = 0; i < s_CasterSnapshot.Count; i++)
            {
                PerObjectShadowCaster caster = s_CasterSnapshot[i];
                if (caster == null || !caster.isActiveAndEnabled)
                {
                    continue;
                }

                if (!caster.PrepareForRendering(applyCharacterLayer, characterLayerMask))
                {
                    continue;
                }

                Bounds bounds = caster.WorldBounds;
                float distSqr = bounds.SqrDistance(cameraPos);
                if (distSqr > maxDistanceSqr)
                {
                    continue;
                }

                if (!GeometryUtility.TestPlanesAABB(s_FrustumPlanes, bounds))
                {
                    continue;
                }

                s_CandidateScratch.Add(new CasterCandidate(caster, distSqr));
            }

            if (s_CandidateScratch.Count > 1)
            {
                s_CandidateScratch.Sort(static (a, b) => a.DistanceSqr.CompareTo(b.DistanceSqr));
            }

            int limit = Mathf.Min(s_CandidateScratch.Count, maxCasters);
            for (int i = 0; i < limit; i++)
            {
                results.Add(s_CandidateScratch[i].Caster);
            }
        }

        private static void SnapshotCasters()
        {
            s_CasterSnapshot.Clear();
            foreach (PerObjectShadowCaster caster in s_Casters)
            {
                if (caster != null)
                {
                    s_CasterSnapshot.Add(caster);
                }
            }
        }
    }
}
