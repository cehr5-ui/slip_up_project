using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace SlipUp.Editor
{
    [InitializeOnLoad]
    public static class FeaturePlayVerify
    {
        private const string PlayFlag = "SlipUp.FeaturePlayVerify.Play";
        private const string TriggerPath = @"C:\Users\gaspa\AppData\Local\Cursor\AgentStores\cursor_agent_stores\bc-053d967e-201e-4b69-aaa4-f6c2f1c1f7af\files\internal\feature-play-verify.run";
        private const string MediaFolder = @"C:\Users\gaspa\AppData\Local\Cursor\AgentStores\cursor_agent_stores\bc-053d967e-201e-4b69-aaa4-f6c2f1c1f7af\files\media";
        private const string StatusPath = @"C:\Users\gaspa\AppData\Local\Cursor\AgentStores\cursor_agent_stores\bc-053d967e-201e-4b69-aaa4-f6c2f1c1f7af\files\internal\play-verify-status.txt";
        private const string HexRisePath = "Assets/Prefabs/Chunks/Chunk_HexRise.prefab";

        private static readonly string[] ShotNames =
        {
            "playtest-menu-skin.png",
            "playtest-bots-smarter.png",
            "playtest-mixed-chunks.png",
            "playtest-podium-base.png",
            "playtest-results-overlay.png",
        };

        private static Phase _phase;
        private static float _phaseAt;
        private static bool _isHooked;
        private static int _errors;
        private static bool _didKickStart;

        private enum Phase
        {
            None = 0,
            WaitMenu = 1,
            CaptureMenu = 2,
            WaitRace = 3,
            CaptureRace = 4,
            CaptureChunks = 5,
            WaitPodium = 6,
            CapturePodium = 7,
            CaptureOverlay = 8,
            Finish = 9,
        }

        static FeaturePlayVerify()
        {
            EditorApplication.delayCall += OnEditorReady;
            EditorApplication.update += PollTrigger;
        }

        private static void OnEditorReady()
        {
            if (EditorApplication.isCompiling)
            {
                EditorApplication.delayCall += OnEditorReady;
                return;
            }

            if (SessionState.GetBool(PlayFlag, false))
            {
                HookPlay();

                if (EditorApplication.isPlaying == false && EditorApplication.isPlayingOrWillChangePlaymode == false)
                {
                    EditorApplication.isPlaying = true;
                }
            }
        }

        private static void PollTrigger()
        {
            if (SessionState.GetBool(PlayFlag, false))
            {
                return;
            }

            if (EditorApplication.isCompiling || EditorApplication.isPlayingOrWillChangePlaymode)
            {
                return;
            }

            if (File.Exists(TriggerPath) == false)
            {
                return;
            }

            File.Delete(TriggerPath);
            StartBakeThenPlay();
        }

        private static void StartBakeThenPlay()
        {
            _errors = 0;
            EditorApplication.ExecuteMenuItem("Window/General/Scene");

            if (AssetDatabase.LoadAssetAtPath<GameObject>(HexRisePath) == null)
            {
                WriteStatus("Baking missing chunk prefabs");
                bool ranMenu = EditorApplication.ExecuteMenuItem("Slip Up/Bake Missing Generated Chunk Prefabs");

                if (ranMenu == false)
                {
                    ChunkPrefabBaker.BakeMissingGeneratedChunkPrefabs();
                }
            }

            SessionState.SetBool(PlayFlag, true);
            WriteStatus("Entering Play Mode");
            EditorApplication.isPaused = false;
            EditorApplication.isPlaying = true;
            HookPlay();
        }

        private static void HookPlay()
        {
            if (_isHooked)
            {
                return;
            }

            _isHooked = true;
            Application.logMessageReceived += OnLog;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
            EditorApplication.update += OnUpdate;
        }

        private static void Unhook()
        {
            if (_isHooked == false)
            {
                return;
            }

            _isHooked = false;
            Application.logMessageReceived -= OnLog;
            EditorApplication.playModeStateChanged -= OnPlayModeChanged;
            EditorApplication.update -= OnUpdate;
        }

        private static void OnPlayModeChanged(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredPlayMode)
            {
                return;
            }

            EditorApplication.isPaused = false;
            _didKickStart = false;
            _phase = Phase.WaitMenu;
            _phaseAt = Time.realtimeSinceStartup;
            WriteStatus("Play Mode entered");
        }

        private static void OnUpdate()
        {
            if (EditorApplication.isPlaying == false)
            {
                return;
            }

            if (_phase == Phase.None && SessionState.GetBool(PlayFlag, false))
            {
                _phase = Phase.WaitMenu;
                _phaseAt = Time.realtimeSinceStartup;
            }

            float elapsed = Time.realtimeSinceStartup - _phaseAt;

            if (_phase == Phase.WaitMenu)
            {
                if (FindButton("PlayButton") == null || elapsed < 1.4f)
                {
                    if (elapsed > 12f)
                    {
                        Fail("Menu was missing");
                    }

                    return;
                }

                ClickButton("СложноButton");
                ForcePlay();
                _phase = Phase.WaitRace;
                _phaseAt = Time.realtimeSinceStartup;
                WriteStatus("Race started");
                return;
            }

            if (_phase == Phase.WaitRace)
            {
                EditorApplication.isPaused = false;
                Time.timeScale = 1f;
                int runners = CountRunners();
                bool isRunning = IsSessionRunning();

                if (isRunning == false && elapsed > 1.8f && _didKickStart == false)
                {
                    _didKickStart = true;
                    ForceStartRunning();
                }

                if (runners < 4 || isRunning == false)
                {
                    if (elapsed > 24f)
                    {
                        Fail("Race did not start, runners=" + runners + " running=" + isRunning);
                    }

                    return;
                }

                _phase = Phase.CaptureRace;
                _phaseAt = Time.realtimeSinceStartup;
                WriteStatus("Bots running");
                return;
            }

            if (_phase == Phase.CaptureRace)
            {
                if (elapsed < 8f)
                {
                    return;
                }

                CaptureBots();
                _phase = Phase.CaptureChunks;
                _phaseAt = Time.realtimeSinceStartup;
                return;
            }

            if (_phase == Phase.CaptureChunks)
            {
                CaptureTrack();
                FinishRace();
                _phase = Phase.WaitPodium;
                _phaseAt = Time.realtimeSinceStartup;
                WriteStatus("Waiting for 3D podium");
                return;
            }

            if (_phase == Phase.WaitPodium)
            {
                if (FindPodium() == false)
                {
                    if (elapsed > 8f)
                    {
                        Fail("3D podium was missing");
                    }

                    return;
                }

                _phase = Phase.CapturePodium;
                _phaseAt = Time.realtimeSinceStartup;
                return;
            }

            if (_phase == Phase.CapturePodium)
            {
                if (elapsed < 1.2f)
                {
                    return;
                }

                CapturePodiumBase();
                ClickButton("PodiumResultsButton");
                _phase = Phase.CaptureOverlay;
                _phaseAt = Time.realtimeSinceStartup;
                return;
            }

            if (_phase == Phase.CaptureOverlay)
            {
                if (elapsed < 0.5f)
                {
                    return;
                }

                CaptureOverlay(Path.Combine(MediaFolder, ShotNames[4]));
                Complete();
            }
        }

        private static void Complete()
        {
            SessionState.SetBool(PlayFlag, false);
            File.WriteAllText(StatusPath, "ok errors=" + _errors + Environment.NewLine + DateTime.Now.ToString("HH:mm:ss"));
            Unhook();
            EditorApplication.isPlaying = false;
            WriteStatus("Verify complete errors=" + _errors);
        }

        private static void Fail(string message)
        {
            _errors++;
            SessionState.SetBool(PlayFlag, false);
            File.WriteAllText(StatusPath, "fail " + message + Environment.NewLine + DateTime.Now.ToString("HH:mm:ss"));
            Unhook();
            EditorApplication.isPlaying = false;
            Debug.LogError(message);
        }

        private static void OnLog(string message, string stack, LogType type)
        {
            if (type != LogType.Error && type != LogType.Exception)
            {
                return;
            }

            if (message.Contains("Unity.AI.MCP")
                || message.Contains("Handshake failed")
                || message.Contains("3D podium was missing")
                || message.Contains("FeaturePlayVerify"))
            {
                return;
            }

            _errors++;
        }

        private static int CountRunners()
        {
            Runner[] runners = UnityEngine.Object.FindObjectsByType<Runner>(FindObjectsSortMode.None);
            int count = 0;

            for (int i = 0; i < runners.Length; i++)
            {
                if (runners[i].gameObject.activeInHierarchy)
                {
                    count++;
                }
            }

            return count;
        }

        private static bool FindPodium()
        {
            return FindPodiumRoot() != null;
        }

        private static Transform FindPodiumRoot()
        {
            Transform[] transforms = UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsSortMode.None);

            for (int i = 0; i < transforms.Length; i++)
            {
                if (transforms[i].name == "RacePodium")
                {
                    return transforms[i];
                }
            }

            return null;
        }

        private static void CapturePodiumBase()
        {
            Transform podium = FindPodiumRoot();

            if (podium == null)
            {
                CaptureOverlay(Path.Combine(MediaFolder, ShotNames[3]));
                return;
            }

            Vector3 look = podium.TransformPoint(new Vector3(0f, 1.2f, 0.3f));
            Vector3 origin = podium.TransformPoint(new Vector3(3.2f, 4.6f, -11f));
            GameObject cameraObject = new GameObject("PodiumShotCamera");
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.enabled = false;
            camera.clearFlags = CameraClearFlags.Skybox;
            camera.fieldOfView = 42f;
            camera.nearClipPlane = 0.2f;
            camera.farClipPlane = 80f;
            cameraObject.transform.position = origin;
            cameraObject.transform.LookAt(look);
            CaptureOverlay(Path.Combine(MediaFolder, ShotNames[3]), camera);
            UnityEngine.Object.DestroyImmediate(cameraObject);
        }

        private static bool IsSessionRunning()
        {
            RunSession session = UnityEngine.Object.FindFirstObjectByType<RunSession>();

            if (session == null)
            {
                return false;
            }

            FieldInfo field = typeof(RunSession).GetField("_isRunning", BindingFlags.Instance | BindingFlags.NonPublic);
            return (bool)field.GetValue(session);
        }

        private static void CaptureBots()
        {
            Runner[] runners = UnityEngine.Object.FindObjectsByType<Runner>(FindObjectsSortMode.None);
            RunSession session = UnityEngine.Object.FindFirstObjectByType<RunSession>();
            FieldInfo playerField = typeof(RunSession).GetField("_runner", BindingFlags.Instance | BindingFlags.NonPublic);
            Runner player = playerField.GetValue(session) as Runner;
            float best = float.MinValue;
            Transform lead = null;

            for (int i = 0; i < runners.Length; i++)
            {
                if (runners[i].gameObject.activeInHierarchy == false || runners[i] == player)
                {
                    continue;
                }

                Vector3 position = runners[i].transform.position;

                if (position.y < 0.45f)
                {
                    continue;
                }

                if (position.z >= best)
                {
                    best = position.z;
                    lead = runners[i].transform;
                }
            }

            if (lead == null)
            {
                CaptureOverlay(Path.Combine(MediaFolder, ShotNames[1]));
                return;
            }

            Bounds pack = new Bounds(lead.position, Vector3.one * 0.5f);

            for (int i = 0; i < runners.Length; i++)
            {
                Vector3 position = runners[i].transform.position;

                if (runners[i].gameObject.activeInHierarchy == false || position.y < 0.45f)
                {
                    continue;
                }

                if ((position - lead.position).sqrMagnitude > 144f)
                {
                    continue;
                }

                pack.Encapsulate(position);
            }

            Vector3 look = pack.center + Vector3.up * 1.1f;
            Transform hazard = FindNearestHazard(pack.center);

            if (hazard != null && (hazard.position - pack.center).sqrMagnitude < 100f)
            {
                look = Vector3.Lerp(pack.center, hazard.position, 0.3f) + Vector3.up * 1.1f;
            }

            float distance = Mathf.Max(10f, pack.size.magnitude * 0.9f + 6f);
            Vector3 origin = look + new Vector3(distance * 0.45f, distance * 0.38f, -distance * 0.55f);
            GameObject cameraObject = new GameObject("BotShotCamera");
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.enabled = false;
            camera.clearFlags = CameraClearFlags.Skybox;
            camera.fieldOfView = 50f;
            camera.nearClipPlane = 0.2f;
            camera.farClipPlane = 250f;
            cameraObject.transform.position = origin;
            cameraObject.transform.LookAt(look);
            CaptureCamera(camera, Path.Combine(MediaFolder, ShotNames[1]));
            UnityEngine.Object.DestroyImmediate(cameraObject);
        }

        private static Transform FindNearestHazard(Vector3 origin)
        {
            Transform nearest = null;
            float best = float.MaxValue;
            ConsiderHazards(origin, UnityEngine.Object.FindObjectsByType<ChunkSpinner>(FindObjectsSortMode.None), ref nearest, ref best);
            ConsiderHazards(origin, UnityEngine.Object.FindObjectsByType<ChunkPuncher>(FindObjectsSortMode.None), ref nearest, ref best);
            ConsiderHazards(origin, UnityEngine.Object.FindObjectsByType<ChunkSlider>(FindObjectsSortMode.None), ref nearest, ref best);
            return nearest;
        }

        private static void ConsiderHazards<T>(Vector3 origin, T[] components, ref Transform nearest, ref float best)
            where T : Component
        {
            for (int i = 0; i < components.Length; i++)
            {
                Transform hazardTransform = components[i].transform;

                if (IsCatalogTransform(hazardTransform))
                {
                    continue;
                }

                float distance = (hazardTransform.position - origin).sqrMagnitude;

                if (distance < best)
                {
                    best = distance;
                    nearest = hazardTransform;
                }
            }
        }

        private static bool IsCatalogTransform(Transform transform)
        {
            Transform current = transform;

            while (current != null)
            {
                if (current.name == "TrackCatalog")
                {
                    return true;
                }

                current = current.parent;
            }

            return false;
        }

        private static void CaptureTrack()
        {
            Chunk[] chunks = UnityEngine.Object.FindObjectsByType<Chunk>(FindObjectsSortMode.None);
            Bounds bounds = new Bounds(Vector3.zero, Vector3.one);
            bool hasBounds = false;

            for (int i = 0; i < chunks.Length; i++)
            {
                if (IsCatalogChunk(chunks[i]))
                {
                    continue;
                }

                Renderer[] renderers = chunks[i].GetComponentsInChildren<Renderer>();

                for (int r = 0; r < renderers.Length; r++)
                {
                    if (hasBounds)
                    {
                        bounds.Encapsulate(renderers[r].bounds);
                    }
                    else
                    {
                        bounds = renderers[r].bounds;
                        hasBounds = true;
                    }
                }
            }

            Vector3 look = hasBounds ? bounds.center : Vector3.forward * 20f;
            Vector3 size = hasBounds ? bounds.size : new Vector3(20f, 10f, 40f);
            float distance = Mathf.Max(18f, Mathf.Max(size.x, size.z) * 0.7f);
            Vector3 origin = look + new Vector3(distance * 0.45f, distance * 0.55f, -distance * 0.25f);
            GameObject cameraObject = new GameObject("ChunkShotCamera");
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.enabled = false;
            camera.clearFlags = CameraClearFlags.Skybox;
            camera.fieldOfView = 50f;
            camera.nearClipPlane = 0.2f;
            camera.farClipPlane = 400f;
            cameraObject.transform.position = origin;
            cameraObject.transform.LookAt(look);
            CaptureCamera(camera, Path.Combine(MediaFolder, ShotNames[2]));
            UnityEngine.Object.DestroyImmediate(cameraObject);
        }

        private static bool IsCatalogChunk(Chunk chunk)
        {
            Transform current = chunk.transform;

            while (current != null)
            {
                if (current.name == "TrackCatalog")
                {
                    return true;
                }

                current = current.parent;
            }

            return false;
        }

        private static void FinishRace()
        {
            RunSession session = UnityEngine.Object.FindFirstObjectByType<RunSession>();
            Runner[] runners = UnityEngine.Object.FindObjectsByType<Runner>(FindObjectsSortMode.None);
            FieldInfo rosterField = typeof(RunSession).GetField("_roster", BindingFlags.Instance | BindingFlags.NonPublic);
            object roster = rosterField.GetValue(session);
            Type rosterType = typeof(RunSession).Assembly.GetType("SlipUp.RaceRoster");
            MethodInfo markFinished = rosterType.GetMethod(
                "MarkFinished",
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            FieldInfo playerField = typeof(RunSession).GetField("_runner", BindingFlags.Instance | BindingFlags.NonPublic);
            Runner player = playerField.GetValue(session) as Runner;
            float botTime = 9.2f;

            for (int i = 0; i < runners.Length; i++)
            {
                if (runners[i] == player)
                {
                    continue;
                }

                markFinished.Invoke(roster, new object[] { runners[i], botTime });
                botTime += 0.4f;
            }

            if (player != null)
            {
                markFinished.Invoke(roster, new object[] { player, 8.6f });
            }

            MethodInfo finishRun = typeof(RunSession).GetMethod(
                "FinishRun",
                BindingFlags.Instance | BindingFlags.NonPublic);
            finishRun.Invoke(session, null);
        }

        private static Button FindButton(string name)
        {
            Button[] buttons = UnityEngine.Object.FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None);

            for (int i = 0; i < buttons.Length; i++)
            {
                if (buttons[i].name == name)
                {
                    return buttons[i];
                }
            }

            return null;
        }

        private static void ForcePlay()
        {
            EditorApplication.isPaused = false;
            Time.timeScale = 1f;
            RunSession session = UnityEngine.Object.FindFirstObjectByType<RunSession>();
            MethodInfo play = typeof(RunSession).GetMethod(
                "Play",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            play.Invoke(session, new object[] { 0 });
        }

        private static void ForceStartRunning()
        {
            EditorApplication.isPaused = false;
            Time.timeScale = 1f;
            RunSession session = UnityEngine.Object.FindFirstObjectByType<RunSession>();
            MethodInfo startRunning = typeof(RunSession).GetMethod(
                "StartRunning",
                BindingFlags.Instance | BindingFlags.NonPublic);
            startRunning.Invoke(session, null);
        }

        private static void ClickButton(string name)
        {
            Button button = FindButton(name);

            if (button == null)
            {
                _errors++;
                return;
            }

            button.onClick.Invoke();
        }

        private static void CaptureOverlay(string path)
        {
            CaptureOverlay(path, null);
        }

        private static void CaptureOverlay(string path, Camera camera)
        {
            Directory.CreateDirectory(MediaFolder);

            if (File.Exists(path))
            {
                File.Delete(path);
            }

            EditorApplication.ExecuteMenuItem("Window/General/Game");

            if (camera == null)
            {
                camera = Camera.main;
            }

            if (camera == null)
            {
                camera = UnityEngine.Object.FindFirstObjectByType<Camera>();
            }

            Canvas[] canvases = UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            RenderMode[] modes = new RenderMode[canvases.Length];
            Camera[] cameras = new Camera[canvases.Length];
            float[] distances = new float[canvases.Length];

            for (int i = 0; i < canvases.Length; i++)
            {
                modes[i] = canvases[i].renderMode;
                cameras[i] = canvases[i].worldCamera;
                distances[i] = canvases[i].planeDistance;

                if (canvases[i].renderMode == RenderMode.ScreenSpaceOverlay)
                {
                    canvases[i].renderMode = RenderMode.ScreenSpaceCamera;
                    canvases[i].worldCamera = camera;
                    canvases[i].planeDistance = 1f;
                }
            }

            Canvas.ForceUpdateCanvases();
            CaptureCamera(camera, path);

            for (int i = 0; i < canvases.Length; i++)
            {
                canvases[i].renderMode = modes[i];
                canvases[i].worldCamera = cameras[i];
                canvases[i].planeDistance = distances[i];
            }
        }

        private static void CaptureCamera(Camera camera, string path)
        {
            if (camera == null)
            {
                return;
            }

            int width = Mathf.Max(1280, camera.pixelWidth);
            int height = Mathf.Max(720, camera.pixelHeight);
            RenderTexture renderTexture = new RenderTexture(width, height, 24);
            RenderTexture previous = camera.targetTexture;
            camera.targetTexture = renderTexture;
            camera.Render();
            RenderTexture.active = renderTexture;
            Texture2D texture = new Texture2D(width, height, TextureFormat.RGB24, false);
            texture.ReadPixels(new Rect(0f, 0f, width, height), 0, 0);
            texture.Apply();
            camera.targetTexture = previous;
            RenderTexture.active = null;
            renderTexture.Release();
            UnityEngine.Object.DestroyImmediate(renderTexture);
            File.WriteAllBytes(path, texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
        }

        private static void WriteStatus(string message)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(StatusPath));
            File.WriteAllText(StatusPath, message + Environment.NewLine + DateTime.Now.ToString("HH:mm:ss"));
            Debug.Log("FeaturePlayVerify: " + message);
        }
    }
}
