using UnityEngine;

namespace SlipUp
{
    public class ChunkSlider : MonoBehaviour
    {
        [SerializeField] private Vector3 _pointA;
        [SerializeField] private Vector3 _pointB;
        [SerializeField] private float _duration = 2.5f;

        private Rigidbody _body;
        private float _time;

        internal void Bind(Vector3 pointA, Vector3 pointB, float duration)
        {
            _pointA = pointA;
            _pointB = pointB;
            _duration = duration;
        }

        internal void RestartTravel()
        {
            _time = 0f;
            Apply(0f);
        }

        private void Awake()
        {
            _body = GetComponent<Rigidbody>();
        }

        private void OnEnable()
        {
            Apply(0f);
        }

        private void FixedUpdate()
        {
            _time += Time.fixedDeltaTime;
            float duration = Mathf.Max(_duration, 0.01f);
            float progress = Mathf.PingPong(_time / duration, 1f);
            Apply(progress);
        }

        private void Apply(float progress)
        {
            Vector3 localPosition = Vector3.Lerp(_pointA, _pointB, progress);

            if (_body != null)
            {
                Vector3 worldPosition = transform.parent == null
                    ? localPosition
                    : transform.parent.TransformPoint(localPosition);
                _body.MovePosition(worldPosition);
                return;
            }

            transform.localPosition = localPosition;
        }
    }
}
