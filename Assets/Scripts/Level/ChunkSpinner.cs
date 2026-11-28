using UnityEngine;

namespace SlipUp
{
    public class ChunkSpinner : Pusher
    {
        [SerializeField] private Vector3 _axis = Vector3.up;
        [SerializeField] private float _degreesPerSecond = 80f;

        private Rigidbody _body;

        internal void Bind(Vector3 axis, float degreesPerSecond)
        {
            _axis = axis;
            _degreesPerSecond = degreesPerSecond;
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
            Collider[] colliders = GetComponentsInChildren<Collider>();

            for (int i = 0; i < colliders.Length; i++)
            {
                if (colliders[i] == null)
                {
                    continue;
                }

                colliders[i].isTrigger = true;
            }
        }

        private void FixedUpdate()
        {
            float degrees = _degreesPerSecond * Time.fixedDeltaTime;
            Quaternion delta = Quaternion.AngleAxis(degrees, AxisWorld);

            if (_body == null)
            {
                transform.Rotate(AxisWorld, degrees, Space.World);
                return;
            }

            _body.MoveRotation(delta * _body.rotation);
        }

        protected override Vector3 GetWorldVelocity(Vector3 point)
        {
            Vector3 offset = point - transform.position;
            return Vector3.Cross(AxisWorld * (_degreesPerSecond * Mathf.Deg2Rad), offset);
        }

        private Vector3 AxisWorld
        {
            get
            {
                if (_axis.sqrMagnitude < 0.0001f)
                {
                    return transform.up;
                }

                return transform.TransformDirection(_axis.normalized);
            }
        }
    }
}
