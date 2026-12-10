using UnityEngine;

namespace SlipUp
{
    public sealed class ChunkFactory
    {
        public const int GameplayRecipeCount = 45;
        public const float PassageWidth = 4f;
        public const float TightWidth = 3f;
        public const float PassageHeight = 3f;
        public const float FloorThickness = 0.2f;
        public const float DefaultLength = 10f;

        public const int YellowPusherRecipe = 7;
        public const int DashWallRecipe = 6;
        public const int MovingPusherRecipe = 11;

        public const string StartPrefabName = "Chunk_StartA";
        public const string FinishPrefabName = "Chunk_FinishA";

        private readonly Transform _parent;
        private readonly Material _floorMaterial;
        private readonly Material _accentMaterial;
        private readonly Material _altFloorMaterial;
        private readonly Material _yellowMaterial;
        private readonly Material _dashWallMaterial;
        private readonly Material _flagDarkMaterial;
        private readonly Material _flagLightMaterial;
        private readonly GameObject _yellowPusherPrefab;
        private readonly GameObject _dashWallPrefab;
        private readonly GameObject _movingPusherPrefab;
        private readonly bool _ownsMaterials;

        public ChunkFactory(Transform parent)
            : this(parent, null, null, null, null)
        {
        }

        public ChunkFactory(Transform parent, GameObject yellowPusherPrefab, GameObject dashWallPrefab, GameObject movingPusherPrefab)
            : this(parent, yellowPusherPrefab, dashWallPrefab, movingPusherPrefab, null)
        {
        }

        public ChunkFactory(
            Transform parent,
            GameObject yellowPusherPrefab,
            GameObject dashWallPrefab,
            GameObject movingPusherPrefab,
            ChunkPalette palette)
        {
            _parent = parent;
            _yellowPusherPrefab = yellowPusherPrefab;
            _dashWallPrefab = dashWallPrefab;
            _movingPusherPrefab = movingPusherPrefab;
            _ownsMaterials = palette == null;
            _floorMaterial = palette != null && palette.Floor != null
                ? palette.Floor
                : CreateMaterial(new Color(0.35f, 0.7f, 0.42f, 1f));
            _altFloorMaterial = palette != null && palette.AltFloor != null
                ? palette.AltFloor
                : CreateMaterial(new Color(0.28f, 0.55f, 0.72f, 1f));
            _accentMaterial = palette != null && palette.Accent != null
                ? palette.Accent
                : CreateMaterial(new Color(0.95f, 0.35f, 0.2f, 1f));
            _yellowMaterial = palette != null && palette.Yellow != null
                ? palette.Yellow
                : CreateMaterial(new Color(1f, 0.85f, 0.05f, 1f));
            _dashWallMaterial = palette != null && palette.DashWall != null
                ? palette.DashWall
                : CreateMaterial(new Color(0.2f, 0.55f, 1f, 0.4f));
            _flagDarkMaterial = palette != null && palette.FlagDark != null
                ? palette.FlagDark
                : CreateMaterial(new Color(0.08f, 0.08f, 0.08f, 1f));
            _flagLightMaterial = palette != null && palette.FlagLight != null
                ? palette.FlagLight
                : CreateMaterial(new Color(0.95f, 0.95f, 0.95f, 1f));
        }

        public Chunk CreateStart()
        {
            return CreateStraight(StartPrefabName, DefaultLength, PassageWidth, ConnectorType.Straight8, true, false);
        }

        public Chunk CreateStraightB()
        {
            return CreateStraight("Chunk_StraightB", DefaultLength, PassageWidth, ConnectorType.Straight8, false, false);
        }

        public Chunk CreateFinish()
        {
            Chunk chunk = CreateStraight(FinishPrefabName, DefaultLength, PassageWidth, ConnectorType.Straight8, false, true);
            CreateFinishFlag(chunk.transform, DefaultLength);
            return chunk;
        }

        public static string GetRecipePrefabName(int recipe)
        {
            switch (recipe % GameplayRecipeCount)
            {
                case 0:
                    return "Chunk_StraightB";
                case 1:
                    return "Chunk_StraightLong";
                case 2:
                    return "Chunk_Tight";
                case 3:
                    return "Chunk_WideToTight";
                case 4:
                    return "Chunk_TightToWide";
                case 5:
                    return "Chunk_GapLong";
                case 6:
                    return "Chunk_DashWall";
                case 7:
                    return "Chunk_YellowPusher";
                case 8:
                    return "Chunk_BumperPair";
                case 9:
                    return "Chunk_SpinnerBar";
                case 10:
                    return "Chunk_SpinnerCross";
                case 11:
                    return "Chunk_MovingPusher";
                case 12:
                    return "Chunk_RampUp";
                case 13:
                    return "Chunk_RampDown";
                case 14:
                    return "Chunk_StairsUp";
                case 15:
                    return "Chunk_StairsDown";
                case 16:
                    return "Chunk_TurnRight";
                case 17:
                    return "Chunk_TurnLeft";
                case 18:
                    return "Chunk_TurnRightLong";
                case 19:
                    return "Chunk_TurnLeftLong";
                case 20:
                    return "Chunk_TightTurnLeft";
                case 21:
                    return "Chunk_Beam";
                case 22:
                    return "Chunk_OffsetPlatforms";
                case 23:
                    return "Chunk_Pendulum";
                case 24:
                    return "Chunk_LowBar";
                case 25:
                    return "Chunk_DashLaneTwin";
                case 26:
                    return "Chunk_ZigZagBumpers";
                case 27:
                    return "Chunk_DualSpinners";
                case 28:
                    return "Chunk_RampTurn";
                case 29:
                    return "Chunk_Drop";
                case 30:
                    return "Chunk_Snake";
                case 31:
                    return "Chunk_HexSteps";
                case 32:
                    return "Chunk_DisappearingPlatforms";
                case 33:
                    return "Chunk_HammerAlley";
                case 34:
                    return "Chunk_PuncherRow";
                case 35:
                    return "Chunk_GateDoors";
                case 36:
                    return "Chunk_MovingHexes";
                case 37:
                    return "Chunk_SpinningHammers";
                case 38:
                    return "Chunk_DoorGauntlet";
                case 39:
                    return "Chunk_TiltPlanks";
                case 40:
                    return "Chunk_HammerCircle";
                case 41:
                    return "Chunk_StaggeredDoors";
                case 42:
                    return "Chunk_NarrowCatwalk";
                case 43:
                    return "Chunk_PunchGauntlet";
                default:
                    return "Chunk_HexRise";
            }
        }

        public Chunk CreateGameplay(int recipe)
        {
            int kind = recipe % GameplayRecipeCount;
            Chunk chunk;

            switch (kind)
            {
                case 0:
                    chunk = CreateStraight("Straight", DefaultLength, PassageWidth, ConnectorType.Straight8, false, false);
                    break;
                case 1:
                    chunk = CreateStraight("StraightLong", 22f, PassageWidth, ConnectorType.Straight8, false, false);
                    break;
                case 2:
                    chunk = CreateStraight("Tight", 6f, TightWidth, ConnectorType.Tight3, false, false);
                    break;
                case 3:
                    chunk = CreateAdapter("WideToTight", PassageWidth, TightWidth, ConnectorType.Straight8, ConnectorType.Tight3);
                    break;
                case 4:
                    chunk = CreateAdapter("TightToWide", TightWidth, PassageWidth, ConnectorType.Tight3, ConnectorType.Straight8);
                    break;
                case 5:
                    chunk = CreateGap();
                    break;
                case 6:
                    chunk = CreateDashWall();
                    break;
                case 7:
                    chunk = CreateYellowPusher();
                    break;
                case 8:
                    chunk = CreateBumperPair();
                    break;
                case 9:
                    chunk = CreateSpinnerBar();
                    break;
                case 10:
                    chunk = CreateSpinnerCross();
                    break;
                case 11:
                    chunk = CreateMovingPusher();
                    break;
                case 12:
                    chunk = CreateRamp("RampUp", 3f);
                    break;
                case 13:
                    chunk = CreateRamp("RampDown", -3f);
                    break;
                case 14:
                    chunk = CreateStairs("StairsUp", 3f);
                    break;
                case 15:
                    chunk = CreateStairs("StairsDown", -3f);
                    break;
                case 16:
                    chunk = CreateTurn("TurnRight", 90f, PassageWidth, ConnectorType.Straight8);
                    break;
                case 17:
                    chunk = CreateTurn("TurnLeft", -90f, PassageWidth, ConnectorType.Straight8);
                    break;
                case 18:
                    chunk = CreateTurn("TurnRightLong", 90f, PassageWidth, ConnectorType.Straight8, 12f);
                    break;
                case 19:
                    chunk = CreateTurn("TurnLeftLong", -90f, PassageWidth, ConnectorType.Straight8, 12f);
                    break;
                case 20:
                    chunk = CreateTurn("TightTurnLeft", -90f, TightWidth, ConnectorType.Tight3);
                    break;
                case 21:
                    chunk = CreateBeam();
                    break;
                case 22:
                    chunk = CreateOffsetPlatforms();
                    break;
                case 23:
                    chunk = CreatePendulum();
                    break;
                case 24:
                    chunk = CreateLowBar();
                    break;
                case 25:
                    chunk = CreateDashLane();
                    break;
                case 26:
                    chunk = CreateZigZagBumpers();
                    break;
                case 27:
                    chunk = CreateDualSpinners();
                    break;
                case 28:
                    chunk = CreateRampTurn();
                    break;
                case 29:
                    chunk = CreateDrop();
                    break;
                case 30:
                    chunk = CreateSnake();
                    break;
                case 31:
                    chunk = CreateHexSteps();
                    break;
                case 32:
                    chunk = CreateDisappearingPlatforms();
                    break;
                case 33:
                    chunk = CreateHammerAlley();
                    break;
                case 34:
                    chunk = CreatePuncherRow();
                    break;
                case 35:
                    chunk = CreateGateDoors();
                    break;
                case 36:
                    chunk = CreateMovingHexes();
                    break;
                case 37:
                    chunk = CreateSpinningHammers();
                    break;
                case 38:
                    chunk = CreateDoorGauntlet();
                    break;
                case 39:
                    chunk = CreateTiltPlanks();
                    break;
                case 40:
                    chunk = CreateHammerCircle();
                    break;
                case 41:
                    chunk = CreateStaggeredDoors();
                    break;
                case 42:
                    chunk = CreateNarrowCatwalk();
                    break;
                case 43:
                    chunk = CreatePunchGauntlet();
                    break;
                default:
                    chunk = CreateHexRise();
                    break;
            }

            chunk.gameObject.name = GetRecipePrefabName(kind);
            return chunk;
        }

        public static void GetRecipeConnectors(int recipe, out ConnectorType entryType, out ConnectorType exitType)
        {
            int kind = recipe % GameplayRecipeCount;

            if (kind == 2 || kind == 20 || kind == 42)
            {
                entryType = ConnectorType.Tight3;
                exitType = ConnectorType.Tight3;
                return;
            }

            if (kind == 3)
            {
                entryType = ConnectorType.Straight8;
                exitType = ConnectorType.Tight3;
                return;
            }

            if (kind == 4)
            {
                entryType = ConnectorType.Tight3;
                exitType = ConnectorType.Straight8;
                return;
            }

            entryType = ConnectorType.Straight8;
            exitType = ConnectorType.Straight8;
        }

        public Chunk CreateStraight(string name, float length, float width, ConnectorType type, bool hasSpawn, bool hasFinish)
        {
            GameObject root = CreateRoot(name);
            Transform entry = CreateMarker(root.transform, "Entry", Vector3.zero, Quaternion.identity);
            Transform exit = CreateMarker(root.transform, "Exit", new Vector3(0f, 0f, length), Quaternion.identity);
            CreateFloor(root.transform, width, length, 0f);
            Transform spawn = hasSpawn ? CreateMarker(root.transform, "Spawn", new Vector3(0f, 1.8f, 2f), Quaternion.identity) : null;
            FinishGate finish = hasFinish ? CreateFinishGate(root.transform, length, width) : null;
            return BindChunk(root, entry, exit, type, type, finish, spawn);
        }

        public void ReleaseOwnedMaterials()
        {
            if (_ownsMaterials == false)
            {
                return;
            }

            DestroyMaterial(_floorMaterial);
            DestroyMaterial(_accentMaterial);
            DestroyMaterial(_altFloorMaterial);
            DestroyMaterial(_yellowMaterial);
            DestroyMaterial(_dashWallMaterial);
            DestroyMaterial(_flagDarkMaterial);
            DestroyMaterial(_flagLightMaterial);
        }

        private static void DestroyMaterial(Material material)
        {
            if (material == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                Object.Destroy(material);
                return;
            }

            Object.DestroyImmediate(material);
        }

        private Chunk CreateAdapter(string name, float entryWidth, float exitWidth, ConnectorType entryType, ConnectorType exitType)
        {
            float length = DefaultLength;
            GameObject root = CreateRoot(name);
            Transform entry = CreateMarker(root.transform, "Entry", Vector3.zero, Quaternion.identity);
            Transform exit = CreateMarker(root.transform, "Exit", new Vector3(0f, 0f, length), Quaternion.identity);
            CreateBox(root.transform, "Floor", new Vector3(0f, -FloorThickness * 0.5f, length * 0.5f), new Vector3((entryWidth + exitWidth) * 0.5f, FloorThickness, length), _floorMaterial);
            CreateBox(root.transform, "WallL", new Vector3(-entryWidth * 0.5f, 1f, 2f), new Vector3(0.4f, 2f, 4f), _accentMaterial);
            CreateBox(root.transform, "WallR", new Vector3(entryWidth * 0.5f, 1f, 2f), new Vector3(0.4f, 2f, 4f), _accentMaterial);
            return BindChunk(root, entry, exit, entryType, exitType);
        }

        private Chunk CreateGap()
        {
            float length = 18f;
            GameObject root = CreateRoot("Gap");
            Transform entry = CreateMarker(root.transform, "Entry", Vector3.zero, Quaternion.identity);
            Transform exit = CreateMarker(root.transform, "Exit", new Vector3(0f, 0f, length), Quaternion.identity);
            CreateBox(root.transform, "FloorStart", new Vector3(0f, -FloorThickness * 0.5f, 3f), new Vector3(PassageWidth, FloorThickness, 6f), _floorMaterial);
            CreateBox(root.transform, "FloorEnd", new Vector3(0f, -FloorThickness * 0.5f, 15f), new Vector3(PassageWidth, FloorThickness, 6f), _floorMaterial);
            return BindChunk(root, entry, exit, ConnectorType.Straight8, ConnectorType.Straight8);
        }

        private Chunk CreateDashWall()
        {
            Chunk chunk = CreateStraight("DashWall", DefaultLength, PassageWidth, ConnectorType.Straight8, false, false);

            if (TrySpawnPrefab(_dashWallPrefab, chunk.transform, new Vector3(0f, 0f, 5f), Quaternion.identity, Vector3.one) == false)
            {
                GameObject wall = CreateBox(chunk.transform, "DashWall", new Vector3(0f, 2f, 5f), new Vector3(PassageWidth, 4f, 0.25f), _dashWallMaterial);
                wall.layer = PlayerMover.DashWallLayerIndex;
            }

            return chunk;
        }

        private Chunk CreateYellowPusher()
        {
            Chunk chunk = CreateStraight("YellowPusher", DefaultLength, PassageWidth, ConnectorType.Straight8, false, false);

            if (TrySpawnPrefab(_yellowPusherPrefab, chunk.transform, new Vector3(1.5f, 2f, 5f), Quaternion.Euler(0f, 90f, 0f), new Vector3(1.2f, 4f, 4.5f)) == false)
            {
                GameObject bumper = CreateKinematicBox(chunk.transform, "PusherYellow", new Vector3(1.5f, 2f, 5f), new Vector3(1.2f, 4f, 4.5f), _yellowMaterial);
                Pusher pusher = bumper.AddComponent<Pusher>();
                pusher.BindVisual(bumper.transform, 2.5f);
            }

            return chunk;
        }

        private Chunk CreateMovingPusher()
        {
            Chunk chunk = CreateStraight("MovingPusher", DefaultLength, PassageWidth, ConnectorType.Straight8, false, false);

            if (TrySpawnPrefab(_movingPusherPrefab, chunk.transform, Vector3.zero, Quaternion.identity, Vector3.one) == false)
            {
                Transform pointA = CreateMarker(chunk.transform, "PusherPointA", new Vector3(-3f, 2f, 5f), Quaternion.identity);
                Transform pointB = CreateMarker(chunk.transform, "PusherPointB", new Vector3(3f, 2f, 5f), Quaternion.identity);
                GameObject body = CreateKinematicBox(chunk.transform, "PusherMove", new Vector3(-3f, 2f, 5f), new Vector3(1.2f, 4f, 2.5f), _accentMaterial);
                PusherMove mover = body.AddComponent<PusherMove>();
                mover.BindVisual(body.transform);
                mover.Bind(pointA, pointB, 2.5f);
            }

            return chunk;
        }

        private Chunk CreateDashLane()
        {
            Chunk chunk = CreateStraight("DashLane", 14f, PassageWidth, ConnectorType.Straight8, false, false);

            if (TrySpawnPrefab(_dashWallPrefab, chunk.transform, new Vector3(-1.5f, 0f, 5f), Quaternion.identity, new Vector3(0.35f, 1f, 1f)) == false)
            {
                GameObject wallA = CreateBox(chunk.transform, "DashWallA", new Vector3(-1.5f, 2f, 5f), new Vector3(1.2f, 4f, 0.25f), _dashWallMaterial);
                wallA.layer = PlayerMover.DashWallLayerIndex;
            }

            if (TrySpawnPrefab(_dashWallPrefab, chunk.transform, new Vector3(1.5f, 0f, 9f), Quaternion.identity, new Vector3(0.35f, 1f, 1f)) == false)
            {
                GameObject wallB = CreateBox(chunk.transform, "DashWallB", new Vector3(1.5f, 2f, 9f), new Vector3(1.2f, 4f, 0.25f), _dashWallMaterial);
                wallB.layer = PlayerMover.DashWallLayerIndex;
            }

            return chunk;
        }

        private Chunk CreateBumper(string name, float x)
        {
            Chunk chunk = CreateStraight(name, DefaultLength, PassageWidth, ConnectorType.Straight8, false, false);
            AddBumper(chunk.transform, new Vector3(x, 0.6f, 5f), new Vector3(1.6f, 1.2f, 1.6f));
            return chunk;
        }

        private Chunk CreateBumperPair()
        {
            Chunk chunk = CreateStraight("BumperPair", 8f, PassageWidth, ConnectorType.Straight8, false, false);
            AddBumper(chunk.transform, new Vector3(-2.2f, 0.6f, 4f), new Vector3(1.4f, 1.2f, 1.4f));
            AddBumper(chunk.transform, new Vector3(2.2f, 0.6f, 7f), new Vector3(1.4f, 1.2f, 1.4f));
            return chunk;
        }

        private Chunk CreateZigZagBumpers()
        {
            Chunk chunk = CreateStraight("ZigZagBumpers", 14f, PassageWidth, ConnectorType.Straight8, false, false);
            AddBumper(chunk.transform, new Vector3(-2.4f, 0.6f, 3.5f), new Vector3(2.4f, 1.2f, 1.2f));
            AddBumper(chunk.transform, new Vector3(2.4f, 0.6f, 7f), new Vector3(2.4f, 1.2f, 1.2f));
            AddBumper(chunk.transform, new Vector3(-2.4f, 0.6f, 10.5f), new Vector3(2.4f, 1.2f, 1.2f));
            return chunk;
        }

        private Chunk CreateSpinnerBar()
        {
            Chunk chunk = CreateStraight("SpinnerBar", 18f, PassageWidth, ConnectorType.Straight8, false, false);
            AddSpinningHammer(chunk.transform, "BarA", new Vector3(0f, 1.1f, 5f), Vector3.up, 70f, 3.5f);
            AddSpinningHammer(chunk.transform, "BarB", new Vector3(0f, 1.1f, 13f), Vector3.up, -85f, 3.5f);
            return chunk;
        }

        private Chunk CreateSpinnerCross()
        {
            Chunk chunk = CreateStraight("SpinnerCross", DefaultLength, PassageWidth, ConnectorType.Straight8, false, false);
            Transform hub = CreateMarker(chunk.transform, "Hub", new Vector3(0f, 1f, 5f), Quaternion.identity);
            Rigidbody hubBody = hub.gameObject.AddComponent<Rigidbody>();
            hubBody.isKinematic = true;
            hubBody.useGravity = false;
            CreateBox(hub, "ArmA", Vector3.zero, new Vector3(7.5f, 0.45f, 0.45f), _accentMaterial);
            CreateBox(hub, "ArmB", Vector3.zero, new Vector3(0.45f, 0.45f, 7.5f), _accentMaterial);
            hub.gameObject.AddComponent<ChunkSpinner>().Bind(Vector3.up, 55f);
            return chunk;
        }

        private Chunk CreateDualSpinners()
        {
            Chunk chunk = CreateStraight("DualSpinners", 20f, PassageWidth, ConnectorType.Straight8, false, false);
            AddSpinningHammer(chunk.transform, "BarA", new Vector3(0f, 1.1f, 4.5f), Vector3.up, 80f, 3.1f);
            AddSpinningHammer(chunk.transform, "BarB", new Vector3(0f, 1.1f, 10f), Vector3.up, -65f, 3.1f);
            AddSpinningHammer(chunk.transform, "BarC", new Vector3(0f, 1.1f, 15.5f), Vector3.up, 95f, 3.1f);
            return chunk;
        }

        private Chunk CreatePendulum()
        {
            Chunk chunk = CreateStraight("Pendulum", 8f, PassageWidth, ConnectorType.Straight8, false, false);
            AddHangingHammer(chunk.transform, "Hammer", new Vector3(0f, 2.6f, 4f), Vector3.forward, 110f, 2.2f);
            return chunk;
        }

        private Chunk CreateSweep()
        {
            Chunk chunk = CreateStraight("Sweep", DefaultLength, PassageWidth, ConnectorType.Straight8, false, false);
            GameObject sweeper = CreateKinematicBox(chunk.transform, "Sweeper", new Vector3(-3f, 0.7f, 5f), new Vector3(2.2f, 1.4f, 1.4f), _accentMaterial);
            ChunkSlider slider = sweeper.AddComponent<ChunkSlider>();
            slider.Bind(new Vector3(-3f, 0.7f, 5f), new Vector3(3f, 0.7f, 5f), 2.2f);
            return chunk;
        }

        private Chunk CreateRamp(string name, float height)
        {
            float length = 12f;
            GameObject root = CreateRoot(name);
            Transform entry = CreateMarker(root.transform, "Entry", Vector3.zero, Quaternion.identity);
            Transform exit = CreateMarker(root.transform, "Exit", new Vector3(0f, height, length), Quaternion.identity);
            float angle = Mathf.Atan2(height, length) * Mathf.Rad2Deg;
            float rampLength = Mathf.Sqrt(length * length + height * height);
            CreateBox(
                root.transform,
                "Ramp",
                new Vector3(0f, height * 0.5f - FloorThickness * 0.5f, length * 0.5f),
                new Vector3(PassageWidth, FloorThickness, rampLength),
                _altFloorMaterial).transform.localRotation = Quaternion.Euler(-angle, 0f, 0f);
            return BindChunk(root, entry, exit, ConnectorType.Straight8, ConnectorType.Straight8);
        }

        private Chunk CreateStairs(string name, float height)
        {
            float length = 10f;
            int steps = 5;
            GameObject root = CreateRoot(name);
            Transform entry = CreateMarker(root.transform, "Entry", Vector3.zero, Quaternion.identity);
            Transform exit = CreateMarker(root.transform, "Exit", new Vector3(0f, height, length), Quaternion.identity);
            float stepLength = length / steps;
            float stepHeight = height / steps;

            for (int i = 0; i < steps; i++)
            {
                float y = stepHeight * (i + 1) - FloorThickness * 0.5f;
                float z = stepLength * (i + 0.5f);
                CreateBox(root.transform, "Step" + i, new Vector3(0f, y, z), new Vector3(PassageWidth, FloorThickness + Mathf.Abs(stepHeight), stepLength), _floorMaterial);
            }

            return BindChunk(root, entry, exit, ConnectorType.Straight8, ConnectorType.Straight8);
        }

        private Chunk CreateTurn(string name, float yaw, float width, ConnectorType type, float size = 8f)
        {
            GameObject root = CreateRoot(name);
            Transform entry = CreateMarker(root.transform, "Entry", Vector3.zero, Quaternion.identity);
            float sign = Mathf.Sign(yaw);
            Vector3 exitPosition = new Vector3(sign * size, 0f, size);
            Transform exit = CreateMarker(root.transform, "Exit", exitPosition, Quaternion.Euler(0f, yaw, 0f));
            CreateBox(root.transform, "FloorA", new Vector3(0f, -FloorThickness * 0.5f, size * 0.5f), new Vector3(width, FloorThickness, size), _floorMaterial);
            CreateBox(root.transform, "FloorB", new Vector3(sign * size * 0.5f, -FloorThickness * 0.5f, size), new Vector3(size, FloorThickness, width), _floorMaterial);
            return BindChunk(root, entry, exit, type, type);
        }

        private Chunk CreateRampTurn()
        {
            GameObject root = CreateRoot("RampTurn");
            Transform entry = CreateMarker(root.transform, "Entry", Vector3.zero, Quaternion.identity);
            Transform exit = CreateMarker(root.transform, "Exit", new Vector3(8f, 2.5f, 8f), Quaternion.Euler(0f, 90f, 0f));
            CreateBox(root.transform, "FloorA", new Vector3(0f, 0.6f, 4f), new Vector3(PassageWidth, FloorThickness, 8f), _altFloorMaterial);
            CreateBox(root.transform, "FloorB", new Vector3(4f, 2.2f, 8f), new Vector3(8f, FloorThickness, PassageWidth), _altFloorMaterial);
            return BindChunk(root, entry, exit, ConnectorType.Straight8, ConnectorType.Straight8);
        }

        private Chunk CreateBeam()
        {
            GameObject root = CreateRoot("Beam");
            Transform entry = CreateMarker(root.transform, "Entry", Vector3.zero, Quaternion.identity);
            Transform exit = CreateMarker(root.transform, "Exit", new Vector3(0f, 0f, 12f), Quaternion.identity);
            CreateBox(root.transform, "Start", new Vector3(0f, -FloorThickness * 0.5f, 1.5f), new Vector3(PassageWidth, FloorThickness, 3f), _floorMaterial);
            AddMovingPlatform(root.transform, "BlueBeam", new Vector3(-2.2f, -FloorThickness * 0.5f, 6f), new Vector3(2.2f, -FloorThickness * 0.5f, 6f), new Vector3(2.4f, FloorThickness, 6f), 2.8f);
            CreateBox(root.transform, "End", new Vector3(0f, -FloorThickness * 0.5f, 10.5f), new Vector3(PassageWidth, FloorThickness, 3f), _floorMaterial);
            return BindChunk(root, entry, exit, ConnectorType.Straight8, ConnectorType.Straight8);
        }

        private Chunk CreateOffsetPlatforms()
        {
            GameObject root = CreateRoot("OffsetPlatforms");
            Transform entry = CreateMarker(root.transform, "Entry", Vector3.zero, Quaternion.identity);
            Transform exit = CreateMarker(root.transform, "Exit", new Vector3(0f, 0f, 14f), Quaternion.identity);
            CreateBox(root.transform, "A", new Vector3(-2f, -FloorThickness * 0.5f, 2f), new Vector3(4f, FloorThickness, 4f), _floorMaterial);
            AddMovingPlatform(root.transform, "BluePlatform", new Vector3(2f, -FloorThickness * 0.5f, 7f), new Vector3(-2f, -FloorThickness * 0.5f, 7f), new Vector3(4f, FloorThickness, 4f), 2.4f);
            AddMovingPlatform(root.transform, "BluePlatformB", new Vector3(-1.6f, 0.4f, 9.5f), new Vector3(1.6f, 0.4f, 9.5f), new Vector3(2.8f, FloorThickness, 2.8f), 1.8f);
            CreateBox(root.transform, "C", new Vector3(-1f, -FloorThickness * 0.5f, 12f), new Vector3(4.5f, FloorThickness, 4f), _floorMaterial);
            return BindChunk(root, entry, exit, ConnectorType.Straight8, ConnectorType.Straight8);
        }

        private Chunk CreateLowBar()
        {
            Chunk chunk = CreateStraight("LowBar", 7f, PassageWidth, ConnectorType.Straight8, false, false);
            CreateBox(chunk.transform, "Bar", new Vector3(0f, 1.35f, 5f), new Vector3(PassageWidth, 0.4f, 0.4f), _accentMaterial);
            return chunk;
        }

        private Chunk CreateDrop()
        {
            GameObject root = CreateRoot("Drop");
            Transform entry = CreateMarker(root.transform, "Entry", Vector3.zero, Quaternion.identity);
            Transform exit = CreateMarker(root.transform, "Exit", new Vector3(0f, -3f, 12f), Quaternion.identity);
            CreateBox(root.transform, "High", new Vector3(0f, -FloorThickness * 0.5f, 3f), new Vector3(PassageWidth, FloorThickness, 6f), _floorMaterial);
            CreateBox(root.transform, "Low", new Vector3(0f, -3f - FloorThickness * 0.5f, 9.5f), new Vector3(PassageWidth, FloorThickness, 5f), _altFloorMaterial);
            return BindChunk(root, entry, exit, ConnectorType.Straight8, ConnectorType.Straight8);
        }

        private Chunk CreateSnake()
        {
            GameObject root = CreateRoot("Snake");
            Transform entry = CreateMarker(root.transform, "Entry", Vector3.zero, Quaternion.identity);
            Transform exit = CreateMarker(root.transform, "Exit", new Vector3(0f, 0f, 16f), Quaternion.identity);
            CreateBox(root.transform, "A", new Vector3(-2f, -FloorThickness * 0.5f, 2.5f), new Vector3(4f, FloorThickness, 5f), _floorMaterial);
            AddMovingPlatform(root.transform, "BlueSnake", new Vector3(2f, -FloorThickness * 0.5f, 8f), new Vector3(-2f, -FloorThickness * 0.5f, 8f), new Vector3(4f, FloorThickness, 5f), 2.6f);
            CreateBox(root.transform, "C", new Vector3(-1.5f, -FloorThickness * 0.5f, 13.5f), new Vector3(5f, FloorThickness, 5f), _floorMaterial);
            return BindChunk(root, entry, exit, ConnectorType.Straight8, ConnectorType.Straight8);
        }

        private Chunk CreateDisappearingPlatforms()
        {
            float length = 16f;
            GameObject root = CreateRoot("DisappearingPlatforms");
            Transform entry = CreateMarker(root.transform, "Entry", Vector3.zero, Quaternion.identity);
            Transform exit = CreateMarker(root.transform, "Exit", new Vector3(0f, 0f, length), Quaternion.identity);
            CreateBox(
                root.transform,
                "Start",
                new Vector3(0f, -FloorThickness * 0.5f, 1.5f),
                new Vector3(PassageWidth, FloorThickness, 3f),
                _floorMaterial);
            AddDisappearingPlatform(
                root.transform,
                "PadA",
                new Vector3(0f, -FloorThickness * 0.5f, 5f),
                new Vector3(3.4f, FloorThickness, 3.2f));
            AddDisappearingPlatform(
                root.transform,
                "PadB",
                new Vector3(-2.3f, -FloorThickness * 0.5f, 8.6f),
                new Vector3(3.2f, FloorThickness, 3.2f));
            AddDisappearingPlatform(
                root.transform,
                "PadC",
                new Vector3(2.3f, -FloorThickness * 0.5f, 8.6f),
                new Vector3(3.2f, FloorThickness, 3.2f));
            AddDisappearingPlatform(
                root.transform,
                "PadD",
                new Vector3(0f, -FloorThickness * 0.5f, 12.2f),
                new Vector3(3.4f, FloorThickness, 3.2f));
            CreateBox(
                root.transform,
                "End",
                new Vector3(0f, -FloorThickness * 0.5f, 14.75f),
                new Vector3(PassageWidth, FloorThickness, 2.5f),
                _floorMaterial);
            return BindChunk(root, entry, exit, ConnectorType.Straight8, ConnectorType.Straight8);
        }

        private Chunk CreateHexSteps()
        {
            GameObject root = CreateRoot("HexSteps");
            Transform entry = CreateMarker(root.transform, "Entry", Vector3.zero, Quaternion.identity);
            Transform exit = CreateMarker(root.transform, "Exit", new Vector3(0f, 1.5f, 12f), Quaternion.identity);
            CreateBox(root.transform, "A", new Vector3(0f, -FloorThickness * 0.5f, 2f), new Vector3(4f, FloorThickness, 4f), _floorMaterial);
            AddMovingPlatform(root.transform, "BlueStep", new Vector3(-2f, 0.5f, 6f), new Vector3(2f, 0.5f, 6f), new Vector3(3.2f, FloorThickness, 3.2f), 2.2f);
            CreateBox(root.transform, "C", new Vector3(0f, 1.5f, 10f), new Vector3(4.5f, FloorThickness, 4f), _floorMaterial);
            AddSpinner(root.transform, "Bar", new Vector3(0f, 2.2f, 6f), new Vector3(5.5f, 0.4f, 0.4f), Vector3.up, 100f);
            return BindChunk(root, entry, exit, ConnectorType.Straight8, ConnectorType.Straight8);
        }

        private Chunk CreateHammerAlley()
        {
            Chunk chunk = CreateStraight("HammerAlley", 22f, PassageWidth, ConnectorType.Straight8, false, false);
            AddHangingHammer(chunk.transform, "HammerA", new Vector3(-0.8f, 2.6f, 4f), Vector3.forward, 95f, 2.1f);
            AddHangingHammer(chunk.transform, "HammerB", new Vector3(0.8f, 2.6f, 9f), Vector3.forward, -110f, 2.1f);
            AddHangingHammer(chunk.transform, "HammerC", new Vector3(-0.6f, 2.6f, 14f), Vector3.forward, 80f, 2.1f);
            AddHangingHammer(chunk.transform, "HammerD", new Vector3(0.6f, 2.6f, 18.5f), Vector3.forward, -90f, 2.1f);
            return chunk;
        }

        private Chunk CreatePuncherRow()
        {
            Chunk chunk = CreateStraight("PuncherRow", 18f, PassageWidth, ConnectorType.Straight8, false, false);
            AddPuncher(chunk.transform, "PunchL", new Vector3(-2.4f, 1.1f, 4.5f), new Vector3(-0.35f, 1.1f, 4.5f), new Vector3(1.6f, 1.4f, 1.1f), 0f);
            AddPuncher(chunk.transform, "PunchR", new Vector3(2.4f, 1.1f, 8f), new Vector3(0.35f, 1.1f, 8f), new Vector3(1.6f, 1.4f, 1.1f), 0.35f);
            AddPuncher(chunk.transform, "PunchL2", new Vector3(-2.4f, 1.1f, 11.5f), new Vector3(-0.35f, 1.1f, 11.5f), new Vector3(1.6f, 1.4f, 1.1f), 0.7f);
            AddPuncher(chunk.transform, "PunchR2", new Vector3(2.4f, 1.1f, 15f), new Vector3(0.35f, 1.1f, 15f), new Vector3(1.6f, 1.4f, 1.1f), 0.2f);
            return chunk;
        }

        private Chunk CreateGateDoors()
        {
            Chunk chunk = CreateStraight("GateDoors", 14f, PassageWidth, ConnectorType.Straight8, false, false);
            AddDoor(chunk.transform, "DoorL", new Vector3(-2.2f, 1.5f, 5f), new Vector3(-0.2f, 1.5f, 5f), new Vector3(1.8f, 3f, 0.35f), 1.6f);
            AddDoor(chunk.transform, "DoorR", new Vector3(2.2f, 1.5f, 5f), new Vector3(0.2f, 1.5f, 5f), new Vector3(1.8f, 3f, 0.35f), 1.6f);
            AddDoor(chunk.transform, "DoorL2", new Vector3(-2.2f, 1.5f, 10f), new Vector3(-0.2f, 1.5f, 10f), new Vector3(1.8f, 3f, 0.35f), 1.1f);
            AddDoor(chunk.transform, "DoorR2", new Vector3(2.2f, 1.5f, 10f), new Vector3(0.2f, 1.5f, 10f), new Vector3(1.8f, 3f, 0.35f), 1.1f);
            return chunk;
        }

        private Chunk CreateMovingHexes()
        {
            GameObject root = CreateRoot("MovingHexes");
            Transform entry = CreateMarker(root.transform, "Entry", Vector3.zero, Quaternion.identity);
            Transform exit = CreateMarker(root.transform, "Exit", new Vector3(0f, 0f, 16f), Quaternion.identity);
            CreateBox(root.transform, "Start", new Vector3(0f, -FloorThickness * 0.5f, 1.5f), new Vector3(PassageWidth, FloorThickness, 3f), _floorMaterial);
            AddMovingPlatform(root.transform, "HexA", new Vector3(-1.6f, -FloorThickness * 0.5f, 5.5f), new Vector3(1.6f, -FloorThickness * 0.5f, 5.5f), new Vector3(2.6f, FloorThickness, 2.6f), 1.8f);
            AddMovingPlatform(root.transform, "HexB", new Vector3(1.6f, 0.4f, 9f), new Vector3(-1.6f, 0.4f, 9f), new Vector3(2.6f, FloorThickness, 2.6f), 2.1f);
            AddMovingPlatform(root.transform, "HexC", new Vector3(-1.4f, -FloorThickness * 0.5f, 12.5f), new Vector3(1.4f, -FloorThickness * 0.5f, 12.5f), new Vector3(2.6f, FloorThickness, 2.6f), 1.6f);
            CreateBox(root.transform, "End", new Vector3(0f, -FloorThickness * 0.5f, 15f), new Vector3(PassageWidth, FloorThickness, 2f), _floorMaterial);
            return BindChunk(root, entry, exit, ConnectorType.Straight8, ConnectorType.Straight8);
        }

        private Chunk CreateSpinningHammers()
        {
            Chunk chunk = CreateStraight("SpinningHammers", 16f, PassageWidth, ConnectorType.Straight8, false, false);
            AddSpinningHammer(chunk.transform, "SpinA", new Vector3(0f, 1.1f, 4.5f), Vector3.up, 85f, 3.4f);
            AddSpinningHammer(chunk.transform, "SpinB", new Vector3(0f, 1.1f, 8.5f), Vector3.up, -70f, 3.4f);
            AddSpinningHammer(chunk.transform, "SpinC", new Vector3(0f, 1.1f, 12.5f), Vector3.up, 100f, 3.4f);
            return chunk;
        }

        private Chunk CreateDoorGauntlet()
        {
            Chunk chunk = CreateStraight("DoorGauntlet", 16f, PassageWidth, ConnectorType.Straight8, false, false);
            AddDoor(chunk.transform, "GateL", new Vector3(-2.2f, 1.5f, 4.5f), new Vector3(-0.25f, 1.5f, 4.5f), new Vector3(1.8f, 3f, 0.35f), 1.4f);
            AddDoor(chunk.transform, "GateR", new Vector3(2.2f, 1.5f, 4.5f), new Vector3(0.25f, 1.5f, 4.5f), new Vector3(1.8f, 3f, 0.35f), 1.4f);
            AddPuncher(chunk.transform, "PunchL", new Vector3(-2.4f, 1.1f, 8.5f), new Vector3(-0.4f, 1.1f, 8.5f), new Vector3(1.6f, 1.4f, 1.1f), 0.2f);
            AddPuncher(chunk.transform, "PunchR", new Vector3(2.4f, 1.1f, 8.5f), new Vector3(0.4f, 1.1f, 8.5f), new Vector3(1.6f, 1.4f, 1.1f), 0.55f);
            AddHangingHammer(chunk.transform, "Hammer", new Vector3(0f, 2.6f, 12.5f), Vector3.forward, 100f, 2.1f);
            return chunk;
        }

        private Chunk CreateTiltPlanks()
        {
            GameObject root = CreateRoot("TiltPlanks");
            Transform entry = CreateMarker(root.transform, "Entry", Vector3.zero, Quaternion.identity);
            Transform exit = CreateMarker(root.transform, "Exit", new Vector3(0f, 0f, 18f), Quaternion.identity);
            CreateBox(root.transform, "Start", new Vector3(0f, -FloorThickness * 0.5f, 1.5f), new Vector3(PassageWidth, FloorThickness, 3f), _floorMaterial);
            AddMovingPlatform(root.transform, "PlankA", new Vector3(-1.5f, 0.3f, 5.5f), new Vector3(1.5f, 0.3f, 5.5f), new Vector3(3.2f, FloorThickness, 3.4f), 1.7f);
            AddMovingPlatform(root.transform, "PlankB", new Vector3(1.5f, -FloorThickness * 0.5f, 9.5f), new Vector3(-1.5f, -FloorThickness * 0.5f, 9.5f), new Vector3(3.2f, FloorThickness, 3.4f), 2f);
            AddMovingPlatform(root.transform, "PlankC", new Vector3(-1.2f, 0.5f, 13.5f), new Vector3(1.2f, 0.5f, 13.5f), new Vector3(3.2f, FloorThickness, 3.4f), 1.5f);
            CreateBox(root.transform, "End", new Vector3(0f, -FloorThickness * 0.5f, 16.5f), new Vector3(PassageWidth, FloorThickness, 3f), _floorMaterial);
            AddHangingHammer(root.transform, "Hammer", new Vector3(0f, 2.6f, 9.5f), Vector3.forward, 90f, 2f);
            return BindChunk(root, entry, exit, ConnectorType.Straight8, ConnectorType.Straight8);
        }

        private Chunk CreateHammerCircle()
        {
            Chunk chunk = CreateStraight("HammerCircle", 12f, PassageWidth, ConnectorType.Straight8, false, false);
            AddSpinningHammer(chunk.transform, "Ring", new Vector3(0f, 1.15f, 6f), Vector3.up, 60f, 3.6f);
            AddHangingHammer(chunk.transform, "Drop", new Vector3(0f, 2.7f, 6f), Vector3.forward, 75f, 1.8f);
            return chunk;
        }

        private Chunk CreateStaggeredDoors()
        {
            Chunk chunk = CreateStraight("StaggeredDoors", 20f, PassageWidth, ConnectorType.Straight8, false, false);
            AddDoor(chunk.transform, "DoorA", new Vector3(-2.2f, 1.5f, 4f), new Vector3(-0.2f, 1.5f, 4f), new Vector3(1.8f, 3f, 0.35f), 1.5f);
            AddDoor(chunk.transform, "DoorB", new Vector3(2.2f, 1.5f, 8f), new Vector3(0.2f, 1.5f, 8f), new Vector3(1.8f, 3f, 0.35f), 1.2f);
            AddDoor(chunk.transform, "DoorC", new Vector3(-2.2f, 1.5f, 12f), new Vector3(-0.2f, 1.5f, 12f), new Vector3(1.8f, 3f, 0.35f), 1.7f);
            AddDoor(chunk.transform, "DoorD", new Vector3(2.2f, 1.5f, 16f), new Vector3(0.2f, 1.5f, 16f), new Vector3(1.8f, 3f, 0.35f), 1.1f);
            return chunk;
        }

        private Chunk CreateNarrowCatwalk()
        {
            Chunk chunk = CreateStraight("NarrowCatwalk", 8f, TightWidth, ConnectorType.Tight3, false, false);
            AddSpinningHammer(chunk.transform, "Sweep", new Vector3(0f, 1.1f, 4f), Vector3.up, 110f, 2.4f);
            return chunk;
        }

        private Chunk CreatePunchGauntlet()
        {
            Chunk chunk = CreateStraight("PunchGauntlet", 22f, PassageWidth, ConnectorType.Straight8, false, false);
            AddPuncher(chunk.transform, "A", new Vector3(-2.4f, 1.1f, 3.5f), new Vector3(-0.3f, 1.1f, 3.5f), new Vector3(1.6f, 1.4f, 1.1f), 0f);
            AddPuncher(chunk.transform, "B", new Vector3(2.4f, 1.1f, 7f), new Vector3(0.3f, 1.1f, 7f), new Vector3(1.6f, 1.4f, 1.1f), 0.25f);
            AddPuncher(chunk.transform, "C", new Vector3(-2.4f, 1.1f, 10.5f), new Vector3(-0.3f, 1.1f, 10.5f), new Vector3(1.6f, 1.4f, 1.1f), 0.5f);
            AddPuncher(chunk.transform, "D", new Vector3(2.4f, 1.1f, 14f), new Vector3(0.3f, 1.1f, 14f), new Vector3(1.6f, 1.4f, 1.1f), 0.75f);
            AddPuncher(chunk.transform, "E", new Vector3(-2.4f, 1.1f, 17.5f), new Vector3(-0.3f, 1.1f, 17.5f), new Vector3(1.6f, 1.4f, 1.1f), 0.15f);
            return chunk;
        }

        private Chunk CreateHexRise()
        {
            GameObject root = CreateRoot("HexRise");
            Transform entry = CreateMarker(root.transform, "Entry", Vector3.zero, Quaternion.identity);
            Transform exit = CreateMarker(root.transform, "Exit", new Vector3(0f, 2.4f, 14f), Quaternion.identity);
            CreateBox(root.transform, "Start", new Vector3(0f, -FloorThickness * 0.5f, 1.5f), new Vector3(PassageWidth, FloorThickness, 3f), _floorMaterial);
            AddMovingPlatform(root.transform, "HexA", new Vector3(-1.4f, 0.4f, 5f), new Vector3(1.4f, 0.4f, 5f), new Vector3(2.5f, FloorThickness, 2.5f), 1.6f);
            AddMovingPlatform(root.transform, "HexB", new Vector3(1.4f, 1.2f, 8.5f), new Vector3(-1.4f, 1.2f, 8.5f), new Vector3(2.5f, FloorThickness, 2.5f), 1.9f);
            CreateBox(root.transform, "Top", new Vector3(0f, 2.4f - FloorThickness * 0.5f, 12.5f), new Vector3(PassageWidth, FloorThickness, 3f), _altFloorMaterial);
            AddHangingHammer(root.transform, "Hammer", new Vector3(0f, 3.6f, 8.5f), Vector3.forward, 85f, 1.7f);
            return BindChunk(root, entry, exit, ConnectorType.Straight8, ConnectorType.Straight8);
        }

        private void CreateFloor(Transform parent, float width, float length, float y)
        {
            CreateBox(parent, "Floor", new Vector3(0f, y - FloorThickness * 0.5f, length * 0.5f), new Vector3(width, FloorThickness, length), _floorMaterial);
        }

        private void AddBumper(Transform parent, Vector3 localPosition, Vector3 size)
        {
            GameObject bumper = CreateKinematicBox(parent, "Bumper", localPosition, size, _accentMaterial);
            Pusher pusher = bumper.AddComponent<Pusher>();
            pusher.BindVisual(bumper.transform);
        }

        private void AddDisappearingPlatform(Transform parent, string name, Vector3 localPosition, Vector3 size)
        {
            GameObject platform = CreateBox(parent, name, localPosition, size, _altFloorMaterial);
            DisappearingPlatform fading = platform.AddComponent<DisappearingPlatform>();
            fading.Bind(platform.GetComponent<MeshRenderer>(), platform.GetComponent<Collider>());
        }

        private void AddMovingPlatform(Transform parent, string name, Vector3 pointA, Vector3 pointB, Vector3 size, float duration)
        {
            GameObject platform = CreateKinematicBox(parent, name, pointA, size, _altFloorMaterial);
            ChunkSlider slider = platform.AddComponent<ChunkSlider>();
            slider.Bind(pointA, pointB, duration);
        }

        private void AddSpinner(Transform parent, string name, Vector3 localPosition, Vector3 size, Vector3 axis, float speed)
        {
            GameObject bar = CreateKinematicBox(parent, name, localPosition, size, _accentMaterial);
            ChunkSpinner spinner = bar.AddComponent<ChunkSpinner>();
            spinner.Bind(axis, speed);
        }

        private void AddSpinningHammer(Transform parent, string name, Vector3 localPosition, Vector3 axis, float speed, float arm)
        {
            Transform hub = CreateMarker(parent, name, localPosition, Quaternion.identity);
            Rigidbody body = hub.gameObject.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            CreateBox(hub, "Arm", Vector3.zero, new Vector3(arm * 2f, 0.32f, 0.32f), _accentMaterial);
            CreateBox(hub, "HeadL", new Vector3(-arm, 0f, 0f), new Vector3(1.05f, 1.05f, 1.05f), _yellowMaterial);
            CreateBox(hub, "HeadR", new Vector3(arm, 0f, 0f), new Vector3(1.05f, 1.05f, 1.05f), _yellowMaterial);
            hub.gameObject.AddComponent<ChunkSpinner>().Bind(axis, speed);
        }

        private void AddHangingHammer(Transform parent, string name, Vector3 localPosition, Vector3 axis, float speed, float poleLength)
        {
            Transform hub = CreateMarker(parent, name, localPosition, Quaternion.identity);
            Rigidbody body = hub.gameObject.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            CreateBox(hub, "Pole", new Vector3(0f, -poleLength * 0.5f, 0f), new Vector3(0.28f, poleLength, 0.28f), _accentMaterial);
            CreateBox(hub, "Head", new Vector3(0f, -poleLength, 0f), new Vector3(1.15f, 0.95f, 1.15f), _yellowMaterial);
            hub.gameObject.AddComponent<ChunkSpinner>().Bind(axis, speed);
        }

        private void AddPuncher(Transform parent, string name, Vector3 retracted, Vector3 extended, Vector3 size, float phaseOffset)
        {
            GameObject body = CreateKinematicBox(parent, name, retracted, size, _yellowMaterial);
            ChunkPuncher puncher = body.AddComponent<ChunkPuncher>();
            puncher.BindVisual(body.transform, 2.2f);
            puncher.Bind(retracted, extended, 0.16f, 0.22f, 0.4f, 0.65f, phaseOffset);
        }

        private void AddDoor(Transform parent, string name, Vector3 openPosition, Vector3 closedPosition, Vector3 size, float duration)
        {
            GameObject door = CreateKinematicBox(parent, name, openPosition, size, _accentMaterial);
            ChunkSlider slider = door.AddComponent<ChunkSlider>();
            slider.Bind(openPosition, closedPosition, duration);
        }

        private GameObject CreateRoot(string name)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(_parent, false);
            root.transform.localScale = Vector3.one;
            return root;
        }

        private Transform CreateMarker(Transform parent, string name, Vector3 localPosition, Quaternion localRotation)
        {
            GameObject marker = new GameObject(name);
            Transform transform = marker.transform;
            transform.SetParent(parent, false);
            transform.localPosition = localPosition;
            transform.localRotation = localRotation;
            transform.localScale = Vector3.one;
            return transform;
        }

        private GameObject CreateBox(Transform parent, string name, Vector3 localPosition, Vector3 size, Material material)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.transform.SetParent(parent, false);
            box.transform.localPosition = localPosition;
            box.transform.localRotation = Quaternion.identity;
            box.transform.localScale = size;
            box.GetComponent<MeshRenderer>().sharedMaterial = material;
            return box;
        }

        private GameObject CreateKinematicBox(Transform parent, string name, Vector3 localPosition, Vector3 size, Material material)
        {
            GameObject box = CreateBox(parent, name, localPosition, size, material);
            Rigidbody body = box.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            return box;
        }

        private bool TrySpawnPrefab(GameObject prefab, Transform parent, Vector3 localPosition, Quaternion localRotation, Vector3 localScale)
        {
            if (prefab == null)
            {
                return false;
            }

            GameObject instance = Object.Instantiate(prefab, parent);
            instance.name = prefab.name;
            instance.transform.localPosition = localPosition;
            instance.transform.localRotation = localRotation;
            instance.transform.localScale = localScale;
            return true;
        }

        private FinishGate CreateFinishGate(Transform parent, float length, float width)
        {
            GameObject trigger = new GameObject("Finish");
            trigger.transform.SetParent(parent, false);
            trigger.transform.localPosition = new Vector3(0f, PassageHeight * 0.5f, length - 0.5f);
            trigger.transform.localScale = Vector3.one;
            BoxCollider collider = trigger.AddComponent<BoxCollider>();
            collider.isTrigger = true;
            collider.size = new Vector3(width, PassageHeight, 1f);
            return trigger.AddComponent<FinishGate>();
        }

        private void CreateFinishFlag(Transform parent, float length)
        {
            Transform flag = CreateMarker(parent, "FinishFlag", new Vector3(-PassageWidth * 0.45f, 0f, length - 0.5f), Quaternion.identity);
            flag.localScale = new Vector3(2f, 3.2f, 2f);
            CreateBox(flag, "Pole", new Vector3(0f, 0.85f, 0f), new Vector3(0.04f, 1.7f, 0.04f), _flagDarkMaterial);
            CreateBox(flag, "ClothTopLeft", new Vector3(0.16f, 1.62f, 0f), new Vector3(0.24f, 0.16f, 0.015f), _flagLightMaterial);
            CreateBox(flag, "ClothTopRight", new Vector3(0.4f, 1.62f, 0f), new Vector3(0.24f, 0.16f, 0.015f), _flagDarkMaterial);
            CreateBox(flag, "ClothBottomLeft", new Vector3(0.16f, 1.46f, 0f), new Vector3(0.24f, 0.16f, 0.015f), _flagDarkMaterial);
            CreateBox(flag, "ClothBottomRight", new Vector3(0.4f, 1.46f, 0f), new Vector3(0.24f, 0.16f, 0.015f), _flagLightMaterial);
        }

        private static Chunk BindChunk(
            GameObject root,
            Transform entry,
            Transform exit,
            ConnectorType entryType,
            ConnectorType exitType,
            FinishGate finish = null,
            Transform spawn = null)
        {
            Chunk chunk = root.AddComponent<Chunk>();
            chunk.Bind(entry, exit, entryType, exitType, finish, spawn);
            return chunk;
        }

        private static Material CreateMaterial(Color color)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");

            if (shader == null)
            {
                shader = Shader.Find("Sprites/Default");
            }

            Material material = new Material(shader);
            material.color = color;

            if (material.HasProperty("_BaseColor"))
            {
                material.SetColor("_BaseColor", color);
            }

            return material;
        }
    }

    public sealed class ChunkPalette
    {
        public Material Floor;
        public Material AltFloor;
        public Material Accent;
        public Material Yellow;
        public Material DashWall;
        public Material FlagDark;
        public Material FlagLight;
    }
}
