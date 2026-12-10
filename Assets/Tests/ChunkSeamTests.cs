using NUnit.Framework;
using UnityEngine;

using SlipUp;

namespace SlipUp.Tests
{
    public class ChunkSeamTests
    {
        [Test]
        public void StraightAThenB_SeamMatches()
        {
            GameObject host = new GameObject("SeamTestHost");
            ChunkFactory factory = new ChunkFactory(host.transform);
            Chunk chunkA = factory.CreateStart();
            Chunk chunkB = factory.CreateStraightB();

            chunkA.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            chunkA.transform.localScale = Vector3.one;
            ChunkPlacement.AlignToExit(chunkB.transform, chunkB.Entry, chunkA.Exit);

            Assert.AreEqual(Vector3.one, chunkA.transform.localScale);
            Assert.AreEqual(Vector3.one, chunkB.transform.localScale);
            Assert.AreEqual(Vector3.zero, chunkA.Entry.localPosition);
            Assert.AreEqual(Quaternion.identity, chunkA.Entry.localRotation);
            Assert.IsTrue(ChunkPlacement.AreCompatible(chunkA.ExitType, chunkB.EntryType));
            Assert.IsTrue(ChunkPlacement.IsSeamAligned(chunkA.Exit, chunkB.Entry));
            Assert.LessOrEqual(Mathf.Abs(chunkA.Entry.localPosition.z), ChunkPlacement.MaxRearOverhang);

            Object.DestroyImmediate(host);
        }

        [Test]
        public void SameSeed_BuildsMatchingSeams()
        {
            GameObject host = new GameObject("SeedTestHost");
            TrackGenerator generator = host.AddComponent<TrackGenerator>();
            Chunk[] first = generator.Build(12345);
            Vector3[] exits = new Vector3[first.Length];

            for (int i = 0; i < first.Length; i++)
            {
                exits[i] = first[i].Exit.position;
            }

            Chunk[] second = generator.Build(12345);
            Assert.AreEqual(exits.Length, second.Length);

            for (int i = 0; i < second.Length; i++)
            {
                Assert.IsTrue(Vector3.Distance(exits[i], second[i].Exit.position) <= ChunkPlacement.PositionTolerance);
            }

            for (int i = 1; i < second.Length; i++)
            {
                Assert.IsTrue(ChunkPlacement.IsSeamAligned(second[i - 1].Exit, second[i].Entry));
            }

            Assert.GreaterOrEqual(second.Length, 18);
            Assert.LessOrEqual(second.Length, 27);
            Object.DestroyImmediate(host);
        }

        [Test]
        public void AlignedStraights_DoNotOverlap()
        {
            GameObject host = new GameObject("OverlapHost");
            ChunkFactory factory = new ChunkFactory(host.transform);
            Chunk chunkA = factory.CreateStart();
            Chunk chunkB = factory.CreateStraightB();
            chunkA.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            chunkA.transform.localScale = Vector3.one;
            ChunkPlacement.AlignToExit(chunkB.transform, chunkB.Entry, chunkA.Exit);

            Assert.AreEqual(Vector3.one, chunkA.transform.localScale);
            Assert.AreEqual(Vector3.one, chunkB.transform.localScale);
            Assert.IsTrue(ChunkPlacement.IsSeamAligned(chunkA.Exit, chunkB.Entry));
            Assert.IsFalse(ChunkPlacement.OverlapsOthers(chunkB, new[] { chunkA }, chunkA));

            Object.DestroyImmediate(host);
        }

        [Test]
        public void StackedChunks_Overlap()
        {
            GameObject host = new GameObject("StackedHost");
            ChunkFactory factory = new ChunkFactory(host.transform);
            Chunk chunkA = factory.CreateStart();
            Chunk chunkB = factory.CreateStraightB();
            chunkA.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            chunkB.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            chunkA.transform.localScale = Vector3.one;
            chunkB.transform.localScale = Vector3.one;

            Assert.IsTrue(ChunkPlacement.OverlapsOthers(chunkB, new[] { chunkA }, null));

            Object.DestroyImmediate(host);
        }

        [Test]
        public void SeededTrack_HasAlignedSeamsWithoutOverlap()
        {
            GameObject host = new GameObject("NoOverlapHost");
            TrackGenerator generator = host.AddComponent<TrackGenerator>();
            Chunk[] chunks = generator.Build(4242);

            for (int i = 0; i < chunks.Length; i++)
            {
                Assert.AreEqual(Vector3.one, chunks[i].transform.localScale);
            }

            for (int i = 1; i < chunks.Length; i++)
            {
                Assert.IsTrue(ChunkPlacement.IsSeamAligned(chunks[i - 1].Exit, chunks[i].Entry));
                Assert.IsFalse(ChunkPlacement.OverlapsOthers(chunks[i], Prefix(chunks, i), chunks[i - 1]));
            }

            Object.DestroyImmediate(host);
        }

        [Test]
        public void SeededTrack_HasMixedLengthsWithoutOverlap()
        {
            GameObject host = new GameObject("MixedLengthHost");
            TrackGenerator generator = host.AddComponent<TrackGenerator>();
            Chunk[] chunks = generator.Build(909090);

            Assert.Greater(chunks.Length, 4);
            float firstLength = chunks[2].Length;
            bool hasDifferentLength = false;

            for (int i = 1; i < chunks.Length; i++)
            {
                Assert.AreEqual(Vector3.one, chunks[i].transform.localScale);
                Assert.IsTrue(ChunkPlacement.IsSeamAligned(chunks[i - 1].Exit, chunks[i].Entry));
                Assert.IsFalse(ChunkPlacement.OverlapsOthers(chunks[i], Prefix(chunks, i), chunks[i - 1]));
                Assert.LessOrEqual(Mathf.Abs(chunks[i].Entry.localPosition.z), ChunkPlacement.MaxRearOverhang);

                if (Mathf.Abs(chunks[i].Length - firstLength) > 0.5f)
                {
                    hasDifferentLength = true;
                }
            }

            Assert.IsTrue(hasDifferentLength);
            Object.DestroyImmediate(host);
        }

        [Test]
        public void FactoryRecipes_UseMoreThanOneLength()
        {
            GameObject host = new GameObject("RecipeLengthHost");
            ChunkFactory factory = new ChunkFactory(host.transform);
            float first = factory.CreateGameplay(0).Length;
            bool hasDifferent = false;

            for (int recipe = 1; recipe < ChunkFactory.GameplayRecipeCount; recipe++)
            {
                Chunk chunk = factory.CreateGameplay(recipe);
                Assert.AreEqual(Vector3.one, chunk.transform.localScale);
                Assert.AreEqual(Vector3.zero, chunk.Entry.localPosition);
                Assert.LessOrEqual(Mathf.Abs(chunk.Entry.localPosition.z), ChunkPlacement.MaxRearOverhang);

                if (Mathf.Abs(chunk.Length - first) > 0.5f)
                {
                    hasDifferent = true;
                }
            }

            Assert.IsTrue(hasDifferent);
            Object.DestroyImmediate(host);
        }

        [Test]
        public void Build_KeepsEmptyCorridorBeforeRequiredHazards()
        {
            GameObject host = new GameObject("EmptyCorridorHost");
            TrackGenerator generator = host.AddComponent<TrackGenerator>();
            Chunk[] chunks = generator.Build(777001);

            Assert.Greater(chunks.Length, 3);
            Assert.AreEqual("Chunk_StartA", chunks[0].name);
            Assert.AreEqual("Chunk_Straight", chunks[1].name);
            Assert.IsFalse(HasActiveCoin(chunks[1]));
            Assert.IsFalse(IsRequiredHazardName(chunks[1].name));
            Assert.IsFalse(IsRequiredHazardName(chunks[2].name));

            bool hasRequired = false;

            for (int i = 3; i < chunks.Length; i++)
            {
                if (IsRequiredHazardName(chunks[i].name))
                {
                    hasRequired = true;
                    break;
                }
            }

            Assert.IsTrue(hasRequired);
            Object.DestroyImmediate(host);
        }

        private static bool HasActiveCoin(Chunk chunk)
        {
            Coin[] coins = chunk.GetComponentsInChildren<Coin>(true);

            for (int i = 0; i < coins.Length; i++)
            {
                if (coins[i].gameObject.activeInHierarchy)
                {
                    return true;
                }
            }

            CoinField[] fields = chunk.GetComponentsInChildren<CoinField>(true);

            for (int i = 0; i < fields.Length; i++)
            {
                if (fields[i].gameObject.activeInHierarchy)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsRequiredHazardName(string name)
        {
            return name == "Chunk_DashWall"
                || name == "Chunk_YellowPusher"
                || name == "Chunk_MovingPusher"
                || name == "DashWall"
                || name == "YellowPusher"
                || name == "MovingPusher";
        }

        private static Chunk[] Prefix(Chunk[] chunks, int count)
        {
            Chunk[] prefix = new Chunk[count];

            for (int i = 0; i < count; i++)
            {
                prefix[i] = chunks[i];
            }

            return prefix;
        }
    }
}
