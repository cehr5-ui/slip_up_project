using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SlipUp.Editor
{
    public static class ChunkPrefabBaker
    {
        private const string ChunksFolder = "Assets/Prefabs/Chunks";
        private const string PropsFolder = "Assets/Prefabs/Props";
        private const string AltFloorPath = "Assets/Materials/ChunkAltFloor.mat";
        private const string CatalogRootName = "TrackCatalog";
        private const string MainScenePath = "Assets/Scenes/main.unity";
        private const string AuthoredStartName = "Chunk_Start";
        private const string AuthoredFinishName = "Chunk_Finish";
        private const float CatalogSpacingX = 20f;
        private const float CatalogSpacingZ = 28f;
        private const int CatalogColumns = 5;

        private static readonly int[] RefreshRecipes =
        {
            1,
            2,
            5,
            8,
            9,
            22,
            23,
            24,
            27,
            33,
            34,
        };

        [MenuItem("Slip Up/Bake Generated Chunk Prefabs")]
        public static void BakeGeneratedChunkPrefabs()
        {
            ChunkPalette palette = CreatePalette();
            GameObject yellow = AssetDatabase.LoadAssetAtPath<GameObject>(PropsFolder + "/PusherYellow.prefab");
            GameObject dashWall = AssetDatabase.LoadAssetAtPath<GameObject>(PropsFolder + "/DashWall.prefab");
            GameObject moving = AssetDatabase.LoadAssetAtPath<GameObject>(PropsFolder + "/PusherMove.prefab");
            GameObject host = new GameObject("ChunkBakeHost");
            ChunkFactory factory = new ChunkFactory(host.transform, yellow, dashWall, moving, palette);
            Chunk start = SaveChunk(factory.CreateStart(), ChunksFolder + "/" + ChunkFactory.StartPrefabName + ".prefab");
            Chunk finish = SaveChunk(factory.CreateFinish(), ChunksFolder + "/" + ChunkFactory.FinishPrefabName + ".prefab");
            Chunk[] gameplay = new Chunk[ChunkFactory.GameplayRecipeCount];

            for (int recipe = 0; recipe < ChunkFactory.GameplayRecipeCount; recipe++)
            {
                string name = ChunkFactory.GetRecipePrefabName(recipe);
                gameplay[recipe] = SaveChunk(factory.CreateGameplay(recipe), ChunksFolder + "/" + name + ".prefab");
            }

            Object.DestroyImmediate(host);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            WireGenerator(start, finish, gameplay);
            PlaceCatalog(start, finish, gameplay);
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();
            Debug.Log("Baked " + gameplay.Length + " gameplay chunk prefabs plus start and finish.");
        }

        [MenuItem("Slip Up/Bake Missing Generated Chunk Prefabs")]
        public static void BakeMissingGeneratedChunkPrefabs()
        {
            OpenMainScene();
            ChunkPalette palette = CreatePalette();
            GameObject yellow = AssetDatabase.LoadAssetAtPath<GameObject>(PropsFolder + "/PusherYellow.prefab");
            GameObject dashWall = AssetDatabase.LoadAssetAtPath<GameObject>(PropsFolder + "/DashWall.prefab");
            GameObject moving = AssetDatabase.LoadAssetAtPath<GameObject>(PropsFolder + "/PusherMove.prefab");
            GameObject host = new GameObject("ChunkBakeHost");
            ChunkFactory factory = new ChunkFactory(host.transform, yellow, dashWall, moving, palette);
            List<Chunk> created = new List<Chunk>();

            for (int recipe = 0; recipe < ChunkFactory.GameplayRecipeCount; recipe++)
            {
                string name = ChunkFactory.GetRecipePrefabName(recipe);
                string path = ChunksFolder + "/" + name + ".prefab";

                if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null)
                {
                    continue;
                }

                created.Add(SaveChunk(factory.CreateGameplay(recipe), path));
            }

            for (int i = 0; i < RefreshRecipes.Length; i++)
            {
                int recipe = RefreshRecipes[i];
                string name = ChunkFactory.GetRecipePrefabName(recipe);
                string path = ChunksFolder + "/" + name + ".prefab";
                SaveChunk(factory.CreateGameplay(recipe), path);
            }

            Object.DestroyImmediate(host);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Chunk start = LoadGeneratedOrAuthored(ChunkFactory.StartPrefabName, AuthoredStartName);
            Chunk finish = LoadGeneratedOrAuthored(ChunkFactory.FinishPrefabName, AuthoredFinishName);
            TrackGenerator generator = Object.FindFirstObjectByType<TrackGenerator>();

            if (generator == null)
            {
                Debug.LogError("TrackGenerator was not found in the open scene.");
                return;
            }

            SerializedObject serialized = new SerializedObject(generator);

            for (int i = 0; i < created.Count; i++)
            {
                AppendPrefab(serialized, "_gameplayPrefabs", created[i]);
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(generator);
            PlaceCatalog(start, finish, created.ToArray());
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();
            Debug.Log("Baked " + created.Count + " missing gameplay chunk prefabs.");
        }

        [MenuItem("Slip Up/Register Authored Chunks")]
        public static void RegisterAuthoredChunks()
        {
            Chunk authoredStart = LoadChunk("Assets/Prefabs/Chunks/Chunk_Start.prefab");
            Chunk authoredFinish = LoadChunk("Assets/Prefabs/Chunks/Chunk_Finish.prefab");
            Chunk[] authoredGameplay =
            {
                LoadChunk("Assets/Prefabs/Chunks/Chunk_Straight.prefab"),
                LoadChunk("Assets/Prefabs/Chunks/Chunk_RedBumper.prefab"),
                LoadChunk("Assets/Prefabs/Chunks/Chunk_Gap.prefab"),
                LoadChunk("Assets/Prefabs/Chunks/Chunk_DashGate.prefab"),
                LoadChunk("Assets/Prefabs/Chunks/Chunk_YellowBumper.prefab"),
                LoadChunk("Assets/Prefabs/Chunks/Chunk_Pusher.prefab"),
                LoadChunk("Assets/Prefabs/Chunks/Chunk_DashLane.prefab"),
                LoadChunk("Assets/Prefabs/Chunks/Chunk_MovingSweep.prefab"),
            };

            EnsureConnectorTypes("Assets/Prefabs/Chunks/Chunk_Start.prefab", ConnectorType.Straight8, ConnectorType.Straight8);
            EnsureConnectorTypes("Assets/Prefabs/Chunks/Chunk_Finish.prefab", ConnectorType.Straight8, ConnectorType.Straight8);

            for (int i = 0; i < authoredGameplay.Length; i++)
            {
                EnsureConnectorTypes(
                    AssetDatabase.GetAssetPath(authoredGameplay[i]),
                    ConnectorType.Straight8,
                    ConnectorType.Straight8);
            }

            TrackGenerator generator = Object.FindFirstObjectByType<TrackGenerator>();

            if (generator == null)
            {
                Debug.LogError("TrackGenerator was not found in the open scene.");
                return;
            }

            SerializedObject serialized = new SerializedObject(generator);
            AppendPrefab(serialized, "_startPrefabs", authoredStart);
            AppendPrefab(serialized, "_finishPrefabs", authoredFinish);

            for (int i = 0; i < authoredGameplay.Length; i++)
            {
                AppendPrefab(serialized, "_gameplayPrefabs", authoredGameplay[i]);
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(generator);
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();
            Debug.Log("Registered 8 authored gameplay chunks plus authored start and finish.");
        }

        [MenuItem("Slip Up/Add Coins To Some Chunks")]
        public static void AddCoinsToSomeChunks()
        {
            Coin coinPrefab = LoadCoinPrefab();

            if (coinPrefab == null)
            {
                return;
            }

            AddCoinField("Assets/Prefabs/Chunks/Chunk_StraightB.prefab", coinPrefab, StaggeredPoints(3.5f, 5.5f, 7.5f, 1.6f));
            AddCoinField("Assets/Prefabs/Chunks/Chunk_StraightLong.prefab", coinPrefab, StaggeredPoints(4f, 8f, 12f, 1.6f));
            AddCoinField("Assets/Prefabs/Chunks/Chunk_Tight.prefab", coinPrefab, StaggeredPoints(3.5f, 5.5f, 7.5f, 0.7f));
            AddCoinField("Assets/Prefabs/Chunks/Chunk_WideToTight.prefab", coinPrefab, StaggeredPoints(3f, 5f, 7.5f, 1.2f));
            AddCoinField("Assets/Prefabs/Chunks/Chunk_RampUp.prefab", coinPrefab, new[]
            {
                new Vector3(-1.4f, 0.6f, 3f),
                new Vector3(1.4f, 1.5f, 6f),
                new Vector3(-1.2f, 2.4f, 9f),
            });
            AddCoinField("Assets/Prefabs/Chunks/Chunk_TurnLeft.prefab", coinPrefab, new[]
            {
                new Vector3(-1.4f, 0f, 3.5f),
                new Vector3(0f, 0f, 7.5f),
                new Vector3(-4.5f, 0f, 8f),
            });
            AddCoinField("Assets/Prefabs/Chunks/Chunk_Beam.prefab", coinPrefab, new[]
            {
                new Vector3(0f, 0f, 1.5f),
                new Vector3(0f, 0f, 6f),
                new Vector3(0f, 0f, 10.5f),
            });
            AddCoinField("Assets/Prefabs/Chunks/Chunk_LowBar.prefab", coinPrefab, StaggeredPoints(3f, 6.5f, 8.5f, 1.6f));
            AddCoinField("Assets/Prefabs/Chunks/Chunk_StairsUp.prefab", coinPrefab, new[]
            {
                new Vector3(-1.4f, 0.6f, 2f),
                new Vector3(1.4f, 1.8f, 5f),
                new Vector3(-1.2f, 2.8f, 8f),
            });
            AddCoinField("Assets/Prefabs/Chunks/Chunk_Snake.prefab", coinPrefab, new[]
            {
                new Vector3(-2f, 0f, 2.5f),
                new Vector3(0f, 0f, 8f),
                new Vector3(-1.5f, 0f, 13.5f),
            });
            AssetDatabase.SaveAssets();
            Debug.Log("Added CoinField pickups to 10 generated chunk prefabs.");
        }

        private static void OpenMainScene()
        {
            if (SceneManager.GetActiveScene().path == MainScenePath)
            {
                return;
            }

            EditorSceneManager.OpenScene(MainScenePath);
        }

        private static ChunkPalette CreatePalette()
        {
            ChunkPalette palette = new ChunkPalette();
            palette.Floor = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/groundmat.mat");
            palette.Accent = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Pusher.mat");
            palette.Yellow = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/PusherYellow.mat");
            palette.DashWall = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/DashWall.mat");
            palette.FlagDark = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/FlagDark.mat");
            palette.FlagLight = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/FlagLight.mat");
            palette.AltFloor = LoadOrCreateAltFloor();
            return palette;
        }

        private static Material LoadOrCreateAltFloor()
        {
            Material alt = AssetDatabase.LoadAssetAtPath<Material>(AltFloorPath);

            if (alt != null)
            {
                return alt;
            }

            Material source = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/groundmat.mat");
            alt = new Material(source);
            Color color = new Color(0.28f, 0.55f, 0.72f, 1f);
            alt.color = color;

            if (alt.HasProperty("_BaseColor"))
            {
                alt.SetColor("_BaseColor", color);
            }

            AssetDatabase.CreateAsset(alt, AltFloorPath);
            return alt;
        }

        private static Chunk SaveChunk(Chunk chunk, string path)
        {
            GameObject root = chunk.gameObject;
            root.transform.SetParent(null, false);
            root.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            root.transform.localScale = Vector3.one;
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab.GetComponent<Chunk>();
        }

        private static void WireGenerator(Chunk start, Chunk finish, Chunk[] gameplay)
        {
            TrackGenerator generator = Object.FindFirstObjectByType<TrackGenerator>();

            if (generator == null)
            {
                Debug.LogError("TrackGenerator was not found in the open scene.");
                return;
            }

            SerializedObject serialized = new SerializedObject(generator);
            AssignPrefabArray(serialized, "_startPrefabs", new[] { start });
            AssignPrefabArray(serialized, "_finishPrefabs", new[] { finish });
            AssignPrefabArray(serialized, "_gameplayPrefabs", gameplay);
            AssignPrefabArray(
                serialized,
                "_requiredPrefabs",
                new[]
                {
                    gameplay[ChunkFactory.DashWallRecipe],
                    gameplay[ChunkFactory.YellowPusherRecipe],
                    gameplay[ChunkFactory.MovingPusherRecipe],
                });
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(generator);
        }

        private static void AssignPrefabArray(SerializedObject serialized, string propertyName, Chunk[] prefabs)
        {
            SerializedProperty property = serialized.FindProperty(propertyName);
            property.arraySize = prefabs.Length;

            for (int i = 0; i < prefabs.Length; i++)
            {
                property.GetArrayElementAtIndex(i).objectReferenceValue = prefabs[i];
            }
        }

        private static void AppendPrefab(SerializedObject serialized, string propertyName, Chunk prefab)
        {
            if (prefab == null)
            {
                return;
            }

            SerializedProperty property = serialized.FindProperty(propertyName);

            for (int i = 0; i < property.arraySize; i++)
            {
                if (property.GetArrayElementAtIndex(i).objectReferenceValue == prefab)
                {
                    return;
                }
            }

            int index = property.arraySize;
            property.arraySize = index + 1;
            property.GetArrayElementAtIndex(index).objectReferenceValue = prefab;
        }

        private static Chunk LoadGeneratedOrAuthored(string generatedName, string authoredName)
        {
            Chunk generated = TryLoadChunk(ChunksFolder + "/" + generatedName + ".prefab");

            if (generated != null)
            {
                return generated;
            }

            return TryLoadChunk(ChunksFolder + "/" + authoredName + ".prefab");
        }

        private static Chunk LoadChunk(string path)
        {
            Chunk chunk = TryLoadChunk(path);

            if (chunk == null)
            {
                Debug.LogError("Missing chunk prefab at " + path);
            }

            return chunk;
        }

        private static Chunk TryLoadChunk(string path)
        {
            GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);

            if (asset == null)
            {
                return null;
            }

            Chunk chunk = asset.GetComponent<Chunk>();

            if (chunk != null)
            {
                return chunk;
            }

            return asset.GetComponentInChildren<Chunk>();
        }

        private static void EnsureConnectorTypes(string path, ConnectorType entryType, ConnectorType exitType)
        {
            GameObject contents = PrefabUtility.LoadPrefabContents(path);
            Chunk chunk = contents.GetComponent<Chunk>();

            if (chunk == null)
            {
                chunk = contents.GetComponentInChildren<Chunk>();
            }

            if (chunk == null)
            {
                PrefabUtility.UnloadPrefabContents(contents);
                return;
            }

            SerializedObject serialized = new SerializedObject(chunk);
            serialized.FindProperty("_entryType").enumValueIndex = (int)entryType;
            serialized.FindProperty("_exitType").enumValueIndex = (int)exitType;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(contents, path);
            PrefabUtility.UnloadPrefabContents(contents);
        }

        private static void PlaceCatalog(Chunk start, Chunk finish, Chunk[] gameplay)
        {
            Track track = Object.FindFirstObjectByType<Track>();

            if (track == null)
            {
                Debug.LogError("Track was not found in the open scene.");
                return;
            }

            Transform catalog = EnsureCatalog(track.transform);
            int slot = NextCatalogSlot(catalog);
            slot = PlaceCatalogChunk(catalog, start, slot);
            slot = PlaceCatalogChunk(catalog, finish, slot);

            for (int i = 0; i < gameplay.Length; i++)
            {
                slot = PlaceCatalogChunk(catalog, gameplay[i], slot);
            }

            catalog.gameObject.SetActive(false);
        }

        private static Transform EnsureCatalog(Transform track)
        {
            Transform parent = track.parent;
            Transform catalog = parent.Find(CatalogRootName);

            if (catalog != null)
            {
                catalog.gameObject.SetActive(true);
                return catalog;
            }

            GameObject catalogObject = new GameObject(CatalogRootName);
            catalog = catalogObject.transform;
            catalog.SetParent(parent, false);
            catalog.SetSiblingIndex(track.GetSiblingIndex() + 1);
            catalogObject.SetActive(true);
            return catalog;
        }

        private static int PlaceCatalogChunk(Transform catalog, Chunk prefab, int slot)
        {
            if (prefab == null)
            {
                return slot;
            }

            if (CatalogContains(catalog, prefab.name))
            {
                return slot;
            }

            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab.gameObject, catalog);
            instance.name = prefab.name;
            instance.transform.localPosition = CatalogPosition(slot);
            instance.transform.localRotation = Quaternion.identity;
            instance.transform.localScale = Vector3.one;
            return slot + 1;
        }

        private static bool CatalogContains(Transform catalog, string name)
        {
            for (int i = 0; i < catalog.childCount; i++)
            {
                if (catalog.GetChild(i).name == name)
                {
                    return true;
                }
            }

            return false;
        }

        private static int NextCatalogSlot(Transform catalog)
        {
            return catalog.childCount;
        }

        private static Vector3 CatalogPosition(int slot)
        {
            int column = slot % CatalogColumns;
            int row = slot / CatalogColumns;
            return new Vector3(column * CatalogSpacingX, 0f, row * CatalogSpacingZ);
        }

        private static Coin LoadCoinPrefab()
        {
            string coinPath = PropsFolder + "/Coin.prefab";
            GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(coinPath);

            if (asset == null)
            {
                Debug.LogError("Missing coin prefab at " + coinPath);
                return null;
            }

            return asset.GetComponent<Coin>();
        }

        private static Vector3[] StaggeredPoints(float z0, float z1, float z2, float x)
        {
            return new[]
            {
                new Vector3(-x, 0f, z0),
                new Vector3(x, 0f, z1),
                new Vector3(-x, 0f, z2),
            };
        }

        private static void AddCoinField(string path, Coin coinPrefab, Vector3[] localPoints)
        {
            GameObject contents = PrefabUtility.LoadPrefabContents(path);
            Chunk chunk = contents.GetComponent<Chunk>();

            if (chunk == null)
            {
                PrefabUtility.UnloadPrefabContents(contents);
                return;
            }

            if (contents.GetComponentInChildren<CoinField>(true) != null)
            {
                PrefabUtility.UnloadPrefabContents(contents);
                return;
            }

            GameObject spawn = new GameObject("CoinSpawn");
            spawn.transform.SetParent(contents.transform, false);
            spawn.transform.localPosition = Vector3.zero;
            spawn.transform.localRotation = Quaternion.identity;
            spawn.transform.localScale = Vector3.one;
            CoinField field = spawn.AddComponent<CoinField>();
            Transform[] points = new Transform[localPoints.Length];

            for (int i = 0; i < localPoints.Length; i++)
            {
                GameObject point = new GameObject("Point0" + (i + 1));
                point.transform.SetParent(spawn.transform, false);
                point.transform.localPosition = localPoints[i];
                point.transform.localRotation = Quaternion.identity;
                point.transform.localScale = Vector3.one;
                points[i] = point.transform;
            }

            SerializedObject fieldSerialized = new SerializedObject(field);
            fieldSerialized.FindProperty("_coinPrefab").objectReferenceValue = coinPrefab;
            SerializedProperty pointsProperty = fieldSerialized.FindProperty("_points");
            pointsProperty.arraySize = points.Length;

            for (int i = 0; i < points.Length; i++)
            {
                pointsProperty.GetArrayElementAtIndex(i).objectReferenceValue = points[i];
            }

            fieldSerialized.ApplyModifiedPropertiesWithoutUndo();
            SerializedObject chunkSerialized = new SerializedObject(chunk);
            chunkSerialized.FindProperty("_coinField").objectReferenceValue = field;
            chunkSerialized.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(contents, path);
            PrefabUtility.UnloadPrefabContents(contents);
        }
    }
}

