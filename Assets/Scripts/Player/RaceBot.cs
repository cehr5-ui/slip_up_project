using UnityEngine;

namespace SlipUp
{
    internal sealed class RaceBot
    {
        private const float LookHeight = 1.1f;
        private const float GroundProbeHeight = 1.8f;
        private const float GroundProbeDistance = 2.4f;
        private const float ObstacleHeight = 0.9f;
        private const float ObstacleDistance = 3.2f;
        private const float LowObstacleMaxY = 1.7f;
        private const float GapLookDistance = 1.7f;
        private const float StrafeGain = 0.85f;
        private const int HitCapacity = 8;

        private static readonly Vector3[] LaneOffsets =
        {
            new Vector3(-1.35f, 0f, 0.35f),
            new Vector3(1.35f, 0f, 0.35f),
            new Vector3(0f, 0f, -1.1f),
        };

        private static readonly float[] LaneCenters =
        {
            -0.7f,
            0.7f,
            0f,
        };

        private readonly RaycastHit[] _hits = new RaycastHit[HitCapacity];
        private Runner _runner;
        private Track _track;
        private Transform _look;
        private GameplayInput _input;
        private BotProfile _profile;
        private float _laneCenter;
        private Vector2 _move;
        private float _jumpAt;
        private bool _hasJumpQueued;
        private float _mistakeAt;
        private float _mistakeStrafe;

        internal Runner Runner => _runner;

        internal GameplayInput Input => _input;

        internal Transform Look => _look;

        internal BotProfile Profile => _profile;

        internal static Vector3 GetSpawnOffset(int laneIndex)
        {
            return LaneOffsets[laneIndex];
        }

        internal void Initialize(Runner runner, Track track, BotProfile profile, int laneIndex)
        {
            _runner = runner;
            _track = track;
            _profile = profile;
            _input = new GameplayInput();
            _laneCenter = LaneCenters[laneIndex];
            _look = CreateLook(runner.transform);
            _move = new Vector2(0f, 1f);
            _jumpAt = 0f;
            _hasJumpQueued = false;
            _mistakeAt = 0f;
            _mistakeStrafe = 0f;
        }

        internal void Tick(float elapsed)
        {
            if (_runner == null || _look == null)
            {
                return;
            }

            _input.Move = Vector2.zero;
            _input.JumpPressed = false;
            _input.DashPressed = false;

            if (_runner.IsFrozen || _runner.IsRagdoll || _runner.IsControlEnabled == false)
            {
                return;
            }

            Vector3 position = _runner.transform.position;
            Vector3 lookAhead = _track.GetLookAhead(position, _profile.LookDistance);
            Vector3 tangent = Flatten(lookAhead - position);

            if (tangent.sqrMagnitude < 0.0001f)
            {
                tangent = Flatten(_look.forward);
            }

            _look.position = position + Vector3.up * LookHeight;
            _look.rotation = Quaternion.LookRotation(tangent, Vector3.up);
            RefreshMistake(elapsed);
            Vector2 desired = BuildMove(position, tangent);
            float reaction = Mathf.Max(_profile.ReactionDelay, 0.01f);
            _move = Vector2.MoveTowards(_move, desired, Time.deltaTime / reaction);
            _input.Move = _move;
            QueueJump(position, tangent, elapsed);
            TryDash(position, tangent);
        }

        internal void Dispose()
        {
            if (_look != null)
            {
                Object.Destroy(_look.gameObject);
            }

            _look = null;
            _runner = null;
            _track = null;
            _input = null;
        }

        private Vector2 BuildMove(Vector3 position, Vector3 tangent)
        {
            float lateral = MeasureLateral(position, tangent);
            float error = _laneCenter - lateral;
            float strafe = Mathf.Clamp(error * StrafeGain + _mistakeStrafe, -1f, 1f);
            Vector2 move = new Vector2(strafe, 1f);

            if (move.sqrMagnitude > 1f)
            {
                move.Normalize();
            }

            return move;
        }

        private float MeasureLateral(Vector3 position, Vector3 tangent)
        {
            Vector3 right = Vector3.Cross(Vector3.up, tangent);

            if (right.sqrMagnitude < 0.0001f)
            {
                return 0f;
            }

            right.Normalize();
            Vector3 sample = _track.GetLookAhead(position, 0.5f);
            Vector3 offset = position - sample;
            offset.y = 0f;
            return Vector3.Dot(offset, right);
        }

        private void QueueJump(Vector3 position, Vector3 tangent, float elapsed)
        {
            if (_hasJumpQueued)
            {
                if (elapsed >= _jumpAt)
                {
                    _input.JumpPressed = true;
                    _hasJumpQueued = false;
                }

                return;
            }

            if (ShouldJump(position, tangent) == false)
            {
                return;
            }

            if (Random.value < _profile.MistakeRate)
            {
                return;
            }

            _jumpAt = elapsed + Mathf.Max(_profile.JumpTiming, 0f);
            _hasJumpQueued = true;

            if (_profile.JumpTiming <= 0f)
            {
                _input.JumpPressed = true;
                _hasJumpQueued = false;
            }
        }

        private bool ShouldJump(Vector3 position, Vector3 tangent)
        {
            float look = GapLookDistance + Mathf.Max(_profile.JumpTiming, 0f) * 4f;
            Vector3 ahead = position + tangent * look;
            Vector3 origin = ahead + Vector3.up * GroundProbeHeight;

            if (Physics.Raycast(origin, Vector3.down, GroundProbeDistance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) == false)
            {
                return true;
            }

            return HasLowObstacle(position, tangent);
        }

        private bool HasLowObstacle(Vector3 position, Vector3 tangent)
        {
            Vector3 origin = position + Vector3.up * ObstacleHeight;
            int hitCount = Physics.RaycastNonAlloc(
                origin,
                tangent,
                _hits,
                ObstacleDistance,
                Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore);

            for (int i = 0; i < hitCount; i++)
            {
                if (IsOwnHit(_hits[i]))
                {
                    continue;
                }

                if (_hits[i].collider.gameObject.layer == PlayerMover.DashWallLayerIndex)
                {
                    continue;
                }

                if (_hits[i].point.y <= position.y + LowObstacleMaxY)
                {
                    return true;
                }
            }

            return false;
        }

        private void TryDash(Vector3 position, Vector3 tangent)
        {
            Vector3 origin = position + Vector3.up * ObstacleHeight;
            int hitCount = Physics.RaycastNonAlloc(
                origin,
                tangent,
                _hits,
                ObstacleDistance,
                1 << PlayerMover.DashWallLayerIndex,
                QueryTriggerInteraction.Ignore);

            for (int i = 0; i < hitCount; i++)
            {
                if (IsOwnHit(_hits[i]))
                {
                    continue;
                }

                if (Random.value < _profile.MistakeRate)
                {
                    return;
                }

                _input.DashPressed = true;
                return;
            }
        }

        private void RefreshMistake(float elapsed)
        {
            if (elapsed < _mistakeAt)
            {
                return;
            }

            _mistakeAt = elapsed + 0.45f + Random.value * 0.7f;

            if (Random.value < _profile.MistakeRate)
            {
                _mistakeStrafe = Random.Range(-0.85f, 0.85f);
                return;
            }

            _mistakeStrafe = 0f;
        }

        private bool IsOwnHit(RaycastHit hit)
        {
            if (hit.collider == null)
            {
                return true;
            }

            return hit.transform.IsChildOf(_runner.transform) || hit.transform == _runner.transform;
        }

        private static Transform CreateLook(Transform runner)
        {
            GameObject lookObject = new GameObject("BotLook");
            Transform look = lookObject.transform;
            look.SetParent(runner, false);
            look.localPosition = Vector3.up * LookHeight;
            look.localRotation = Quaternion.identity;
            look.localScale = Vector3.one;
            return look;
        }

        private static Vector3 Flatten(Vector3 value)
        {
            value.y = 0f;

            if (value.sqrMagnitude < 0.0001f)
            {
                return Vector3.forward;
            }

            return value.normalized;
        }
    }
}
