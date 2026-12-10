using UnityEngine;

namespace SlipUp
{
    public class Chunk : MonoBehaviour
    {
        private const float MarkerRadius = 0.5f;
        private const float ForwardLength = 2f;

        [SerializeField] private Transform _entry;
        [SerializeField] private Transform _exit;
        [SerializeField] private ConnectorType _entryType = ConnectorType.Straight8;
        [SerializeField] private ConnectorType _exitType = ConnectorType.Straight8;
        [SerializeField] private CoinField _coinField;
        [SerializeField] private FinishGate _finishGate;
        [SerializeField] private Transform _spawnPoint;

        private Track _track;
        private bool _arePickupsHidden;

        internal Transform Entry => _entry;

        internal Transform Exit => _exit;

        internal ConnectorType EntryType => _entryType;

        internal ConnectorType ExitType => _exitType;

        internal Transform SpawnPoint => _spawnPoint;

        internal float Length => Vector3.Distance(_entry.position, _exit.position);

        internal void Bind(
            Transform entry,
            Transform exit,
            ConnectorType entryType,
            ConnectorType exitType,
            FinishGate finishGate = null,
            Transform spawnPoint = null)
        {
            _entry = entry;
            _exit = exit;
            _entryType = entryType;
            _exitType = exitType;
            _finishGate = finishGate;
            _spawnPoint = spawnPoint;
        }

        internal void Initialize(Track track)
        {
            _track = track;

            if (_finishGate == null)
            {
                return;
            }

            _finishGate.Initialize(_track);
        }

        internal void HidePickups()
        {
            _arePickupsHidden = true;

            if (_coinField == null)
            {
                _coinField = GetComponentInChildren<CoinField>(true);
            }

            if (_coinField == null)
            {
                return;
            }

            _coinField.Hide();
        }

        internal void PrepareEmptyCorridor()
        {
            HidePickups();
            DisableChildBehaviours<Pusher>();
            DisableChildBehaviours<ChunkSlider>();
            DisableChildBehaviours<ChunkPuncher>();
            DisableChildBehaviours<ChunkSpinner>();
            DisableChildBehaviours<DisappearingPlatform>();
            DisableDashWalls();
        }

        internal void Restore()
        {
            if (_arePickupsHidden)
            {
                return;
            }

            if (_coinField == null)
            {
                _coinField = GetComponentInChildren<CoinField>(true);
            }

            if (_coinField == null)
            {
                return;
            }

            _coinField.Restore();
        }

        private void DisableChildBehaviours<T>()
            where T : Behaviour
        {
            T[] behaviours = GetComponentsInChildren<T>(true);

            for (int i = 0; i < behaviours.Length; i++)
            {
                T behaviour = behaviours[i];

                if (behaviour == null || behaviour.gameObject == gameObject)
                {
                    continue;
                }

                behaviour.enabled = false;
                behaviour.gameObject.SetActive(false);
            }
        }

        private void DisableDashWalls()
        {
            Transform[] children = GetComponentsInChildren<Transform>(true);

            for (int i = 0; i < children.Length; i++)
            {
                Transform child = children[i];

                if (child == transform)
                {
                    continue;
                }

                if (child.gameObject.layer != PlayerMover.DashWallLayerIndex)
                {
                    continue;
                }

                child.gameObject.SetActive(false);
            }
        }

        private void OnDestroy()
        {
            _track = null;
            _entry = null;
            _exit = null;
            _coinField = null;
            _finishGate = null;
            _spawnPoint = null;
        }

        private void OnDrawGizmos()
        {
            DrawConnector(_entry, Color.green);
            DrawConnector(_exit, Color.blue);
        }

        private static void DrawConnector(Transform connector, Color color)
        {
            if (connector == null)
            {
                return;
            }

            Gizmos.color = color;
            Gizmos.DrawSphere(connector.position, MarkerRadius);
            Gizmos.DrawLine(connector.position, connector.position + connector.forward * ForwardLength);
        }
    }
}

