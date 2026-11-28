using System.Collections.Generic;
using UnityEngine;

namespace SlipUp
{
    public class TrackGenerator : MonoBehaviour
    {
        private const int MinGameplayChunks = 16;
        private const int MaxGameplayChunks = 24;

        private static readonly int[] RequiredRecipes =
        {
            ChunkFactory.DashWallRecipe,
            ChunkFactory.YellowPusherRecipe,
            ChunkFactory.MovingPusherRecipe,
        };

        [SerializeField] private Chunk[] _startPrefabs;
        [SerializeField] private Chunk[] _finishPrefabs;
        [SerializeField] private Chunk[] _gameplayPrefabs;
        [SerializeField] private Chunk[] _requiredPrefabs;
        [SerializeField] private GameObject _yellowPusherPrefab;
        [SerializeField] private GameObject _dashWallPrefab;
        [SerializeField] private GameObject _movingPusherPrefab;

        private readonly List<Chunk> _spawned = new List<Chunk>();
        private readonly List<int> _compatible = new List<int>();
        private ChunkFactory _factory;
        private bool _legacyHidden;

        internal int Seed { get; private set; }

        internal Vector3 SpawnPosition { get; private set; }

        internal Quaternion SpawnRotation { get; private set; }

        internal float KillHeight { get; private set; }

        private bool HasPrefabCatalog
        {
            get
            {
                return HasAny(_startPrefabs)
                    && HasAny(_finishPrefabs)
                    && HasAny(_gameplayPrefabs);
            }
        }

        internal Chunk[] BuildPair(Transform parent)
        {
            ChunkFactory factory = CreateFactory(parent);
            Chunk start = factory.CreateStart();
            Chunk next = factory.CreateStraightB();
            start.transform.SetPositionAndRotation(parent.position, parent.rotation);
            start.transform.localScale = Vector3.one;
            ChunkPlacement.AlignToExit(next.transform, next.Entry, start.Exit);
            return new[] { start, next };
        }

        internal Chunk[] Build(int seed)
        {
            HideLegacy();
            ClearSpawned();
            Seed = seed;
            _factory = HasPrefabCatalog ? null : CreateFactory(transform);
            System.Random random = new System.Random(seed);
            int gameplayCount = random.Next(MinGameplayChunks, MaxGameplayChunks + 1);
            Chunk start = PlaceStart(random);
            _spawned.Add(start);
            Chunk previous = start;
            int requiredCount = HasPrefabCatalog ? CountRequiredPrefabs() : RequiredRecipes.Length;
            int[] required = ShuffleIndices(requiredCount, random);
            int requiredIndex = 0;

            for (int i = 0; i < gameplayCount; i++)
            {
                Chunk next;

                if (requiredIndex < required.Length)
                {
                    next = PlaceRequired(previous, required[requiredIndex]);
                    requiredIndex++;
                }
                else
                {
                    next = PlaceCompatible(previous, random, false);
                }

                _spawned.Add(next);
                previous = next;
            }

            Chunk finish = PlaceCompatible(previous, random, true);
            _spawned.Add(finish);
            RememberSpawn(start);
            RememberKillHeight();
            RestartMovers();
            Chunk[] chunks = _spawned.ToArray();
            return chunks;
        }

        private ChunkFactory CreateFactory(Transform parent)
        {
            return new ChunkFactory(parent, _yellowPusherPrefab, _dashWallPrefab, _movingPusherPrefab);
        }

        private static int[] ShuffleIndices(int count, System.Random random)
        {
            int[] indices = new int[count];

            for (int i = 0; i < count; i++)
            {
                indices[i] = i;
            }

            for (int i = indices.Length - 1; i > 0; i--)
            {
                int swap = random.Next(i + 1);
                int stored = indices[i];
                indices[i] = indices[swap];
                indices[swap] = stored;
            }

            return indices;
        }

        private void RestartMovers()
        {
            for (int i = 0; i < _spawned.Count; i++)
            {
                PusherMove[] movers = _spawned[i].GetComponentsInChildren<PusherMove>();

                for (int m = 0; m < movers.Length; m++)
                {
                    movers[m].RestartTravel();
                }
            }
        }

        private void OnDestroy()
        {
            ClearSpawned();
            _factory = null;
        }

        private Chunk PlaceStart(System.Random random)
        {
            if (HasPrefabCatalog)
            {
                Chunk prefab = PickPrefab(_startPrefabs, random);
                Chunk start = SpawnPrefab(prefab);
                return Place(start, transform.position, transform.rotation);
            }

            return Place(_factory.CreateStart(), transform.position, transform.rotation);
        }

        private Chunk PlaceCompatible(Chunk previous, System.Random random, bool isFinish)
        {
            if (isFinish)
            {
                return PlaceFinish(previous, random);
            }

            previous = EnsureCompatiblePool(previous);
            return HasPrefabCatalog
                ? PlaceFirstNonOverlappingPrefab(previous, random)
                : PlaceFirstNonOverlappingRecipe(previous, random);
        }

        private Chunk PlaceFinish(Chunk previous, System.Random random)
        {
            if (previous.ExitType != ConnectorType.Straight8)
            {
                Chunk adapter = PlaceAdapterToStraight8(previous);

                if (adapter != null)
                {
                    previous = adapter;
                    _spawned.Add(adapter);
                }
            }

            if (HasPrefabCatalog)
            {
                Chunk finishPrefab = PickPrefab(_finishPrefabs, random);
                return PlacePrefab(previous, finishPrefab);
            }

            Chunk finish = _factory.CreateFinish();
            ChunkPlacement.AlignToExit(finish.transform, finish.Entry, previous.Exit);
            return finish;
        }

        private int FindRecipe(ConnectorType entryType, ConnectorType exitType)
        {
            for (int recipe = 0; recipe < ChunkFactory.GameplayRecipeCount; recipe++)
            {
                ChunkFactory.GetRecipeConnectors(recipe, out ConnectorType recipeEntry, out ConnectorType recipeExit);

                if (recipeEntry == entryType && recipeExit == exitType)
                {
                    return recipe;
                }
            }

            return -1;
        }

        private Chunk PlaceAdapterToStraight8(Chunk previous)
        {
            if (HasPrefabCatalog)
            {
                Chunk adapterPrefab = FindPrefab(previous.ExitType, ConnectorType.Straight8);

                if (adapterPrefab == null)
                {
                    return null;
                }

                return PlacePrefab(previous, adapterPrefab);
            }

            return PlaceRecipe(previous, 4);
        }

        private Chunk PlaceRequired(Chunk previous, int requiredIndex)
        {
            if (HasPrefabCatalog)
            {
                Chunk prefab = _requiredPrefabs[requiredIndex];
                previous = EnsureEntryMatches(previous, prefab.EntryType);
                return PlaceAligned(previous, prefab);
            }

            ChunkFactory.GetRecipeConnectors(RequiredRecipes[requiredIndex], out ConnectorType entryType, out ConnectorType _);
            previous = EnsureEntryMatches(previous, entryType);
            return PlaceAlignedRecipe(previous, RequiredRecipes[requiredIndex]);
        }

        private Chunk EnsureCompatiblePool(Chunk previous)
        {
            if (HasPrefabCatalog)
            {
                CollectCompatiblePrefabs(previous.ExitType);

                if (_compatible.Count > 0)
                {
                    return previous;
                }

                Chunk adapter = PlaceAdapterToStraight8(previous);

                if (adapter == null)
                {
                    return previous;
                }

                _spawned.Add(adapter);
                CollectCompatiblePrefabs(adapter.ExitType);
                return adapter;
            }

            CollectCompatibleRecipes(previous.ExitType);

            if (_compatible.Count > 0)
            {
                return previous;
            }

            Chunk recipeAdapter = PlaceAdapterToStraight8(previous);

            if (recipeAdapter == null)
            {
                return previous;
            }

            _spawned.Add(recipeAdapter);
            CollectCompatibleRecipes(recipeAdapter.ExitType);
            return recipeAdapter;
        }

        private Chunk EnsureEntryMatches(Chunk previous, ConnectorType entryType)
        {
            if (ChunkPlacement.AreCompatible(previous.ExitType, entryType))
            {
                return previous;
            }

            Chunk adapter = PlaceAdapterToType(previous, entryType);

            if (adapter == null)
            {
                return previous;
            }

            _spawned.Add(adapter);
            return adapter;
        }

        private Chunk PlaceAdapterToType(Chunk previous, ConnectorType entryType)
        {
            if (entryType == ConnectorType.Straight8)
            {
                return PlaceAdapterToStraight8(previous);
            }

            if (HasPrefabCatalog)
            {
                Chunk adapterPrefab = FindPrefab(previous.ExitType, entryType);

                if (adapterPrefab == null)
                {
                    return null;
                }

                return PlaceAligned(previous, adapterPrefab);
            }

            int recipe = FindRecipe(previous.ExitType, entryType);

            if (recipe < 0)
            {
                return null;
            }

            return PlaceAlignedRecipe(previous, recipe);
        }

        private Chunk PlaceFirstNonOverlappingPrefab(Chunk previous, System.Random random)
        {
            if (_compatible.Count == 0)
            {
                return PlaceAligned(previous, _gameplayPrefabs[0]);
            }

            int[] order = ShuffleCopy(_compatible, random);
            Chunk overlapping = null;

            for (int i = 0; i < order.Length; i++)
            {
                Chunk prefab = _gameplayPrefabs[order[i]];

                if (prefab == null)
                {
                    continue;
                }

                Chunk candidate = PlaceAligned(previous, prefab);

                if (ChunkPlacement.OverlapsOthers(candidate, _spawned, previous) == false)
                {
                    if (overlapping != null)
                    {
                        DestroyChunk(overlapping.gameObject);
                    }

                    return candidate;
                }

                if (overlapping == null)
                {
                    overlapping = candidate;
                    continue;
                }

                DestroyChunk(candidate.gameObject);
            }

            return overlapping;
        }

        private Chunk PlaceFirstNonOverlappingRecipe(Chunk previous, System.Random random)
        {
            if (_compatible.Count == 0)
            {
                return PlaceAlignedRecipe(previous, 0);
            }

            int[] order = ShuffleCopy(_compatible, random);
            Chunk overlapping = null;

            for (int i = 0; i < order.Length; i++)
            {
                Chunk candidate = PlaceAlignedRecipe(previous, order[i]);

                if (ChunkPlacement.OverlapsOthers(candidate, _spawned, previous) == false)
                {
                    if (overlapping != null)
                    {
                        DestroyChunk(overlapping.gameObject);
                    }

                    return candidate;
                }

                if (overlapping == null)
                {
                    overlapping = candidate;
                    continue;
                }

                DestroyChunk(candidate.gameObject);
            }

            return overlapping;
        }

        private static int[] ShuffleCopy(List<int> values, System.Random random)
        {
            int[] indices = new int[values.Count];

            for (int i = 0; i < values.Count; i++)
            {
                indices[i] = values[i];
            }

            for (int i = indices.Length - 1; i > 0; i--)
            {
                int swap = random.Next(i + 1);
                int stored = indices[i];
                indices[i] = indices[swap];
                indices[swap] = stored;
            }

            return indices;
        }

        private Chunk PlaceRecipe(Chunk previous, int recipe)
        {
            return PlaceAlignedRecipe(previous, recipe);
        }

        private Chunk PlacePrefab(Chunk previous, Chunk prefab)
        {
            return PlaceAligned(previous, prefab);
        }

        private Chunk PlaceAligned(Chunk previous, Chunk prefab)
        {
            Chunk chunk = SpawnPrefab(prefab);
            ChunkPlacement.AlignToExit(chunk.transform, chunk.Entry, previous.Exit);
            return chunk;
        }

        private Chunk PlaceAlignedRecipe(Chunk previous, int recipe)
        {
            Chunk chunk = _factory.CreateGameplay(recipe);
            ChunkPlacement.AlignToExit(chunk.transform, chunk.Entry, previous.Exit);
            return chunk;
        }

        private Chunk SpawnPrefab(Chunk prefab)
        {
            Chunk chunk = Object.Instantiate(prefab, transform);
            chunk.name = prefab.name;
            chunk.transform.localScale = Vector3.one;
            return chunk;
        }

        private void CollectCompatiblePrefabs(ConnectorType exitType)
        {
            _compatible.Clear();

            for (int i = 0; i < _gameplayPrefabs.Length; i++)
            {
                Chunk prefab = _gameplayPrefabs[i];

                if (prefab == null)
                {
                    continue;
                }

                if (ChunkPlacement.AreCompatible(exitType, prefab.EntryType) == false)
                {
                    continue;
                }

                _compatible.Add(i);
            }
        }

        private void CollectCompatibleRecipes(ConnectorType exitType)
        {
            _compatible.Clear();

            for (int recipe = 0; recipe < ChunkFactory.GameplayRecipeCount; recipe++)
            {
                ChunkFactory.GetRecipeConnectors(recipe, out ConnectorType entryType, out ConnectorType _);

                if (ChunkPlacement.AreCompatible(exitType, entryType) == false)
                {
                    continue;
                }

                _compatible.Add(recipe);
            }
        }

        private Chunk FindPrefab(ConnectorType entryType, ConnectorType exitType)
        {
            for (int i = 0; i < _gameplayPrefabs.Length; i++)
            {
                Chunk prefab = _gameplayPrefabs[i];

                if (prefab == null)
                {
                    continue;
                }

                if (prefab.EntryType != entryType)
                {
                    continue;
                }

                if (prefab.ExitType != exitType)
                {
                    continue;
                }

                return prefab;
            }

            return null;
        }

        private static Chunk PickPrefab(Chunk[] prefabs, System.Random random)
        {
            int count = 0;

            for (int i = 0; i < prefabs.Length; i++)
            {
                if (prefabs[i] != null)
                {
                    count++;
                }
            }

            int pick = random.Next(count);

            for (int i = 0; i < prefabs.Length; i++)
            {
                if (prefabs[i] == null)
                {
                    continue;
                }

                if (pick == 0)
                {
                    return prefabs[i];
                }

                pick--;
            }

            return prefabs[0];
        }

        private int CountRequiredPrefabs()
        {
            if (_requiredPrefabs == null)
            {
                return 0;
            }

            int count = 0;

            for (int i = 0; i < _requiredPrefabs.Length; i++)
            {
                if (_requiredPrefabs[i] != null)
                {
                    count++;
                }
            }

            return count;
        }

        private static bool HasAny(Chunk[] prefabs)
        {
            if (prefabs == null)
            {
                return false;
            }

            for (int i = 0; i < prefabs.Length; i++)
            {
                if (prefabs[i] != null)
                {
                    return true;
                }
            }

            return false;
        }

        private Chunk Place(Chunk chunk, Vector3 position, Quaternion rotation)
        {
            chunk.transform.SetPositionAndRotation(position, rotation);
            chunk.transform.localScale = Vector3.one;
            return chunk;
        }

        private void RememberSpawn(Chunk start)
        {
            Transform spawn = start.SpawnPoint;

            if (spawn == null)
            {
                SpawnPosition = start.Entry.position + Vector3.up * 1.8f + start.Entry.forward * 2f;
                SpawnRotation = start.Entry.rotation;
                return;
            }

            SpawnPosition = spawn.position;
            SpawnRotation = spawn.rotation;
        }

        private void RememberKillHeight()
        {
            float minY = transform.position.y;

            for (int i = 0; i < _spawned.Count; i++)
            {
                Transform exit = _spawned[i].Exit;

                if (exit.position.y < minY)
                {
                    minY = exit.position.y;
                }
            }

            KillHeight = minY - 8f;
        }

        private void HideLegacy()
        {
            if (_legacyHidden)
            {
                return;
            }

            _legacyHidden = true;

            for (int i = 0; i < transform.childCount; i++)
            {
                transform.GetChild(i).gameObject.SetActive(false);
            }
        }

        private void ClearSpawned()
        {
            for (int i = 0; i < _spawned.Count; i++)
            {
                if (_spawned[i] == null)
                {
                    continue;
                }

                DestroyChunk(_spawned[i].gameObject);
            }

            _spawned.Clear();

            if (_factory == null)
            {
                return;
            }

            _factory.ReleaseOwnedMaterials();
            _factory = null;
        }

        private static void DestroyChunk(GameObject chunk)
        {
            if (Application.isPlaying)
            {
                Object.Destroy(chunk);
                return;
            }

            Object.DestroyImmediate(chunk);
        }
    }
}
