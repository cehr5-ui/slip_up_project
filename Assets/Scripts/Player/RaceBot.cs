using UnityEngine;

namespace SlipUp
{
    internal sealed class RaceBot
    {
        private const float LookHeight = 1.1f;
        private const float GroundProbeHeight = 1.8f;
        private const float GroundProbeDistance = 3.2f;
        private const float BodyHeight = 0.95f;
        private const float ProbeRadius = 0.28f;
        private const float LowObstacleMaxY = 1.65f;
        private const float GapLookDistance = 1.6f;
        private const float JumpLandDistance = 3.6f;
        private const float StrafeGain = 1.45f;
        private const float WaitForward = 0.02f;
        private const float BlockScore = 4f;
        private const float HazardScore = 7f;
        private const float FallScore = 12f;
        private const float LanePenalty = 0.12f;
        private const float TrackHalfWidth = 1.55f;
        private const float DoorHeight = 1.2f;
        private const float CloseHazardDistance = 2.6f;
        private const int HitCapacity = 16;
        private const int LaneCount = 5;

        private static readonly Vector3[] LaneOffsets =
        {
            new Vector3(-1.35f, 0f, 0.35f),
            new Vector3(1.35f, 0f, 0.35f),
            new Vector3(0f, 0f, -1.1f),
        };

        private static readonly float[] LaneCenters =
        {
            -1.4f,
            -0.7f,
            0f,
            0.7f,
            1.4f,
        };

        private static readonly float[] GroundLooks =
        {
            1.1f,
            2.2f,
            3.5f,
            5.2f,
        };

        private readonly RaycastHit[] _hits = new RaycastHit[HitCapacity];
        private readonly float[] _laneScores = new float[LaneCount];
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
        private bool _shouldWait;
        private bool _shouldJumpPath;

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
            _shouldWait = false;
            _shouldJumpPath = false;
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
            ChooseLane(position, tangent);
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

        private void ChooseLane(Vector3 position, Vector3 tangent)
        {
            _shouldWait = false;
            _shouldJumpPath = false;
            Vector3 right = Vector3.Cross(Vector3.up, tangent);

            if (right.sqrMagnitude < 0.0001f)
            {
                return;
            }

            right.Normalize();
            int bestLane = 0;
            float bestScore = float.MinValue;
            bool anyClear = false;
            bool bestIsBlocked = false;

            for (int i = 0; i < LaneCount; i++)
            {
                float lane = LaneCenters[i];
                float score = ScoreLane(position, tangent, right, lane);
                score -= Mathf.Abs(lane - _laneCenter) * LanePenalty;
                _laneScores[i] = score;

                if (score > -BlockScore)
                {
                    anyClear = true;
                }

                if (score > bestScore)
                {
                    bestScore = score;
                    bestLane = i;
                    bestIsBlocked = score < -HazardScore * 0.5f;
                }
            }

            _laneCenter = Mathf.Clamp(LaneCenters[bestLane], -TrackHalfWidth, TrackHalfWidth);
            Vector3 lanePosition = position + right * _laneCenter;
            _shouldJumpPath = CanJumpGap(lanePosition, tangent) || HasLowObstacle(lanePosition, tangent);

            if (HasFloor(lanePosition + tangent * 1.2f) == false && CanJumpGap(lanePosition, tangent) == false)
            {
                _laneCenter = Mathf.Clamp(_laneCenter * 0.35f, -TrackHalfWidth, TrackHalfWidth);
            }

            if ((anyClear == false || bestIsBlocked) && ShouldCommitAvoid())
            {
                _shouldWait = true;
            }
        }

        private float ScoreLane(Vector3 position, Vector3 tangent, Vector3 right, float lane)
        {
            Vector3 origin = position + right * lane + Vector3.up * BodyHeight;
            float look = _profile.LookDistance;
            int hitCount = Physics.SphereCastNonAlloc(
                origin,
                ProbeRadius,
                tangent,
                _hits,
                look,
                Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Collide);
            float score = ScoreGround(position + right * lane, tangent);
            bool isBlocked = false;

            for (int i = 0; i < hitCount; i++)
            {
                RaycastHit hit = _hits[i];

                if (IsOwnHit(hit))
                {
                    continue;
                }

                if (hit.collider.gameObject.layer == PlayerMover.DashWallLayerIndex)
                {
                    continue;
                }

                Transform hitTransform = hit.collider.transform;

                if (HasParentBehaviour<Runner>(hitTransform))
                {
                    continue;
                }

                float near = Mathf.Clamp01(1f - hit.distance / look);

                if (HasParentBehaviour<ChunkPuncher>(hitTransform))
                {
                    score -= HazardScore * (0.7f + near);
                    isBlocked = hit.distance < CloseHazardDistance;
                    continue;
                }

                if (HasParentBehaviour<ChunkSpinner>(hitTransform))
                {
                    score -= HazardScore * (0.9f + near);
                    isBlocked = hit.distance < CloseHazardDistance;
                    continue;
                }

                if (HasParentBehaviour<ChunkSlider>(hitTransform))
                {
                    if (IsDoor(hit.collider))
                    {
                        score -= HazardScore * (0.85f + near);
                        isBlocked = hit.distance < 2.8f;
                    }

                    continue;
                }

                if (hit.point.y <= position.y + LowObstacleMaxY)
                {
                    score -= BlockScore * 0.3f * near;
                    continue;
                }

                score -= BlockScore * near;
                isBlocked = hit.distance < 1.6f;
            }

            if (isBlocked)
            {
                score -= BlockScore;
            }

            return score;
        }

        private float ScoreGround(Vector3 origin, Vector3 tangent)
        {
            float score = 0f;
            bool hasNearVoid = false;
            bool hasLanding = false;

            for (int i = 0; i < GroundLooks.Length; i++)
            {
                if (HasFloor(origin + tangent * GroundLooks[i]))
                {
                    if (GroundLooks[i] >= JumpLandDistance - 0.2f)
                    {
                        hasLanding = true;
                    }

                    continue;
                }

                float weight = 1f - GroundLooks[i] / 7f;
                score -= FallScore * weight;

                if (i < 2)
                {
                    hasNearVoid = true;
                }
            }

            if (hasNearVoid && hasLanding)
            {
                score += FallScore * 0.4f;
            }

            return score;
        }

        private Vector2 BuildMove(Vector3 position, Vector3 tangent)
        {
            float lateral = MeasureLateral(position, tangent);
            float desired = _laneCenter;

            if (lateral > TrackHalfWidth)
            {
                desired = Mathf.Min(desired, TrackHalfWidth * 0.5f);
            }
            else if (lateral < -TrackHalfWidth)
            {
                desired = Mathf.Max(desired, -TrackHalfWidth * 0.5f);
            }

            float error = desired - lateral;
            float mistake = _mistakeStrafe;

            if (Mathf.Abs(lateral + mistake) > TrackHalfWidth)
            {
                mistake = 0f;
            }

            float strafe = Mathf.Clamp(error * StrafeGain + mistake, -1f, 1f);
            float forward = 1f;

            if (_shouldWait)
            {
                forward = WaitForward;
            }

            Vector2 move = new Vector2(strafe, forward);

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

            if (_shouldJumpPath == false && CanJumpGap(position, tangent) == false && HasLowObstacle(position, tangent) == false)
            {
                return;
            }

            if (ShouldCommitAvoid() == false)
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

        private bool CanJumpGap(Vector3 position, Vector3 tangent)
        {
            float look = GapLookDistance + Mathf.Max(_profile.JumpTiming, 0f) * 3.5f;
            Vector3 near = position + tangent * look;
            Vector3 land = position + tangent * JumpLandDistance;

            if (HasFloor(near))
            {
                return false;
            }

            return HasFloor(land);
        }

        private bool HasFloor(Vector3 worldPosition)
        {
            Vector3 origin = worldPosition;
            origin.y = _runner.transform.position.y + GroundProbeHeight;
            int hitCount = Physics.RaycastNonAlloc(
                origin,
                Vector3.down,
                _hits,
                GroundProbeDistance,
                Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore);

            for (int i = 0; i < hitCount; i++)
            {
                if (IsOwnHit(_hits[i]))
                {
                    continue;
                }

                if (HasParentBehaviour<Runner>(_hits[i].collider.transform))
                {
                    continue;
                }

                if (_hits[i].normal.y > 0.45f)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsDoor(Collider collider)
        {
            return collider.bounds.size.y >= DoorHeight;
        }

        private bool HasLowObstacle(Vector3 position, Vector3 tangent)
        {
            Vector3 origin = position + Vector3.up * BodyHeight;
            int hitCount = Physics.RaycastNonAlloc(
                origin,
                tangent,
                _hits,
                2.4f,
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

                if (HasParentBehaviour<Runner>(_hits[i].collider.transform))
                {
                    continue;
                }

                if (HasParentBehaviour<ChunkSpinner>(_hits[i].collider.transform)
                    || HasParentBehaviour<ChunkPuncher>(_hits[i].collider.transform))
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
            Vector3 origin = position + Vector3.up * BodyHeight;
            int hitCount = Physics.RaycastNonAlloc(
                origin,
                tangent,
                _hits,
                3.2f,
                1 << PlayerMover.DashWallLayerIndex,
                QueryTriggerInteraction.Ignore);

            for (int i = 0; i < hitCount; i++)
            {
                if (IsOwnHit(_hits[i]))
                {
                    continue;
                }

                if (ShouldCommitAvoid() == false)
                {
                    return;
                }

                _input.DashPressed = true;
                return;
            }
        }

        private bool ShouldCommitAvoid()
        {
            return Random.value >= _profile.MistakeRate;
        }

        private void RefreshMistake(float elapsed)
        {
            if (elapsed < _mistakeAt)
            {
                return;
            }

            _mistakeAt = elapsed + 0.4f + Random.value * 0.65f;

            if (Random.value < _profile.MistakeRate)
            {
                float range = Mathf.Lerp(0.16f, 0.85f, Mathf.Clamp01(_profile.MistakeRate / 0.34f));
                _mistakeStrafe = Random.Range(-range, range);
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

        private static bool HasParentBehaviour<T>(Transform transform)
            where T : Behaviour
        {
            Transform current = transform;

            while (current != null)
            {
                if (current.GetComponent<T>() != null)
                {
                    return true;
                }

                current = current.parent;
            }

            return false;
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
