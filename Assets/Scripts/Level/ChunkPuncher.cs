using UnityEngine;

namespace SlipUp
{
    public class ChunkPuncher : Pusher
    {
        private enum Phase
        {
            None = 0,
            Rest = 1,
            Punch = 2,
            Hold = 3,
            Retract = 4,
        }

        [SerializeField] private Vector3 _retracted;
        [SerializeField] private Vector3 _extended;
        [SerializeField] private float _punchDuration = 0.18f;
        [SerializeField] private float _holdDuration = 0.22f;
        [SerializeField] private float _retractDuration = 0.45f;
        [SerializeField] private float _restDuration = 0.7f;
        [SerializeField] private float _phaseOffset;

        private Rigidbody _body;
        private Phase _phase;
        private float _elapsed;
        private Vector3 _worldVelocity;

        internal void Bind(
            Vector3 retracted,
            Vector3 extended,
            float punchDuration,
            float holdDuration,
            float retractDuration,
            float restDuration,
            float phaseOffset)
        {
            _retracted = retracted;
            _extended = extended;
            _punchDuration = punchDuration;
            _holdDuration = holdDuration;
            _retractDuration = retractDuration;
            _restDuration = restDuration;
            _phaseOffset = phaseOffset;
        }

        internal void RestartTravel()
        {
            _phase = Phase.Rest;
            _elapsed = _phaseOffset;
            _worldVelocity = Vector3.zero;
            ApplyLocalPosition(_retracted);
        }

        protected override void Awake()
        {
            base.Awake();
            _body = GetComponent<Rigidbody>();

            if (_body == null)
            {
                _body = gameObject.AddComponent<Rigidbody>();
            }

            _body.isKinematic = true;
            _body.useGravity = false;
            _body.interpolation = RigidbodyInterpolation.Interpolate;
        }

        private void OnEnable()
        {
            RestartTravel();
        }

        private void FixedUpdate()
        {
            if (_phase == Phase.None)
            {
                _phase = Phase.Rest;
            }

            _elapsed += Time.fixedDeltaTime;

            if (_phase == Phase.Rest)
            {
                HoldAt(_retracted, _restDuration, Phase.Punch);
                return;
            }

            if (_phase == Phase.Punch)
            {
                MoveToward(_retracted, _extended, _punchDuration, Phase.Hold);
                return;
            }

            if (_phase == Phase.Hold)
            {
                HoldAt(_extended, _holdDuration, Phase.Retract);
                return;
            }

            MoveToward(_extended, _retracted, _retractDuration, Phase.Rest);
        }

        protected override Vector3 GetWorldVelocity(Vector3 point)
        {
            return _worldVelocity;
        }

        private void HoldAt(Vector3 localPosition, float duration, Phase next)
        {
            ApplyLocalPosition(localPosition);
            _worldVelocity = Vector3.zero;

            if (_elapsed < duration)
            {
                return;
            }

            _elapsed = 0f;
            _phase = next;
        }

        private void MoveToward(Vector3 from, Vector3 to, float duration, Phase next)
        {
            float safeDuration = Mathf.Max(duration, 0.01f);
            float progress = Mathf.Clamp01(_elapsed / safeDuration);
            Vector3 localPosition = Vector3.Lerp(from, to, progress);
            Vector3 previous = transform.position;
            ApplyLocalPosition(localPosition);
            _worldVelocity = (transform.position - previous) / Time.fixedDeltaTime;

            if (_elapsed < safeDuration)
            {
                return;
            }

            _elapsed = 0f;
            _phase = next;
        }

        private void ApplyLocalPosition(Vector3 localPosition)
        {
            Vector3 worldPosition = transform.parent == null
                ? localPosition
                : transform.parent.TransformPoint(localPosition);

            if (_body == null)
            {
                transform.position = worldPosition;
                return;
            }

            _body.MovePosition(worldPosition);
        }

        private void OnDrawGizmos()
        {
            Vector3 from = transform.parent == null ? _retracted : transform.parent.TransformPoint(_retracted);
            Vector3 to = transform.parent == null ? _extended : transform.parent.TransformPoint(_extended);
            Gizmos.color = Color.magenta;
            Gizmos.DrawLine(from, to);
            Gizmos.DrawWireSphere(from, 0.2f);
            Gizmos.DrawWireSphere(to, 0.2f);
        }
    }
}
