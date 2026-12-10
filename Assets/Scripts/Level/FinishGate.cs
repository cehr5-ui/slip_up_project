using UnityEngine;

namespace SlipUp
{
    public class FinishGate : MonoBehaviour
    {
        private Track _track;

        internal void Initialize(Track track)
        {
            _track = track;
        }

        private void OnDestroy()
        {
            _track = null;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_track == null)
            {
                return;
            }

            if (TryGetRunner(other, out Runner runner) == false)
            {
                return;
            }

            _track.NotifyRunnerFinished(runner);
        }

        private static bool TryGetRunner(Collider other, out Runner runner)
        {
            if (other.TryGetComponent(out runner))
            {
                return true;
            }

            Rigidbody body = other.attachedRigidbody;

            if (body == null)
            {
                runner = null;
                return false;
            }

            return body.TryGetComponent(out runner);
        }
    }
}
