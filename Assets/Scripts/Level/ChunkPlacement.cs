using System.Collections.Generic;
using UnityEngine;

namespace SlipUp
{
    public static class ChunkPlacement
    {
        public const float PositionTolerance = 0.02f;
        public const float AngleTolerance = 0.5f;
        public const float MaxRearOverhang = 0.25f;
        public const float SeamShrink = 0.28f;
        public const float OverlapShrink = 0.08f;

        public static bool AreCompatible(ConnectorType exitType, ConnectorType entryType)
        {
            return exitType == entryType;
        }

        public static void AlignToExit(Transform chunk, Transform entry, Transform previousExit)
        {
            chunk.localScale = Vector3.one;
            Vector3 entryLocalPosition = chunk.InverseTransformPoint(entry.position);
            Quaternion entryLocalRotation = Quaternion.Inverse(chunk.rotation) * entry.rotation;
            Quaternion worldRotation = previousExit.rotation * Quaternion.Inverse(entryLocalRotation);
            Vector3 worldPosition = previousExit.position - worldRotation * entryLocalPosition;
            chunk.SetPositionAndRotation(worldPosition, worldRotation);
            chunk.localScale = Vector3.one;
        }

        public static bool IsSeamAligned(Transform previousExit, Transform nextEntry)
        {
            if (Vector3.Distance(previousExit.position, nextEntry.position) > PositionTolerance)
            {
                return false;
            }

            float angle = Quaternion.Angle(previousExit.rotation, nextEntry.rotation);
            return angle <= AngleTolerance;
        }

        public static bool OverlapsOthers(Chunk candidate, IList<Chunk> placed, Chunk seamNeighbor)
        {
            if (candidate == null)
            {
                return false;
            }

            Collider[] candidateColliders = candidate.GetComponentsInChildren<Collider>();

            for (int i = 0; i < placed.Count; i++)
            {
                Chunk other = placed[i];

                if (other == null || other == candidate)
                {
                    continue;
                }

                Collider[] otherColliders = other.GetComponentsInChildren<Collider>();
                bool isSeam = other == seamNeighbor;

                if (CollidersOverlap(candidateColliders, otherColliders, isSeam))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool CollidersOverlap(Collider[] first, Collider[] second, bool isSeam)
        {
            float shrink = isSeam ? SeamShrink : OverlapShrink;

            for (int i = 0; i < first.Length; i++)
            {
                Bounds firstBounds;

                if (TryGetSolidBounds(first[i], shrink, out firstBounds) == false)
                {
                    continue;
                }

                for (int j = 0; j < second.Length; j++)
                {
                    Bounds secondBounds;

                    if (TryGetSolidBounds(second[j], shrink, out secondBounds) == false)
                    {
                        continue;
                    }

                    if (firstBounds.Intersects(secondBounds))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private static bool TryGetSolidBounds(Collider collider, float shrink, out Bounds bounds)
        {
            bounds = default;

            if (collider == null || collider.enabled == false || collider.isTrigger)
            {
                return false;
            }

            bounds = collider.bounds;
            bounds.Expand(-shrink * 2f);

            if (bounds.size.x <= 0.02f || bounds.size.y <= 0.02f || bounds.size.z <= 0.02f)
            {
                return false;
            }

            return true;
        }
    }
}
