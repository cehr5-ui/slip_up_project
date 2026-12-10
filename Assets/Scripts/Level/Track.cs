using System;
using UnityEngine;

namespace SlipUp
{
    public class Track : MonoBehaviour
    {
        internal event Action FinishReached;
        internal event Action<Runner> RunnerFinished;

        [SerializeField] private TrackGenerator _generator;

        private Chunk[] _chunks;

        internal int Seed => _generator == null ? 0 : _generator.Seed;

        internal Vector3 SpawnPosition => _generator.SpawnPosition;

        internal Quaternion SpawnRotation => _generator.SpawnRotation;

        internal float KillHeight => _generator.KillHeight;

        internal Vector3 PodiumOrigin { get; private set; }

        internal Quaternion PodiumRotation { get; private set; }

        internal void Generate(int seed)
        {
            _chunks = _generator.Build(seed);
        }

        internal void Initialize()
        {
            if (_chunks == null)
            {
                return;
            }

            for (int i = 0; i < _chunks.Length; i++)
            {
                _chunks[i].Initialize(this);
            }

            if (_chunks.Length == 0)
            {
                return;
            }

            Chunk finish = _chunks[_chunks.Length - 1];
            Vector3 exitPosition = finish.Exit.position;
            Vector3 right = finish.Exit.right;
            PodiumOrigin = exitPosition + right * 8f + Vector3.up * 0.1f;
            PodiumRotation = Quaternion.LookRotation(-right, Vector3.up);
        }

        internal void Restore()
        {
            for (int i = 0; i < _chunks.Length; i++)
            {
                _chunks[i].Restore();
            }
        }

        internal void RaiseFinish()
        {
            FinishReached?.Invoke();
        }

        internal void NotifyRunnerFinished(Runner runner)
        {
            RunnerFinished?.Invoke(runner);
        }

        internal float GetProgress(Vector3 worldPosition)
        {
            if (_chunks == null || _chunks.Length == 0)
            {
                return 0f;
            }

            float bestSqr = float.MaxValue;
            float bestProgress = 0f;

            for (int i = 0; i < _chunks.Length; i++)
            {
                Chunk chunk = _chunks[i];
                Vector3 start = chunk.Entry.position;
                Vector3 end = chunk.Exit.position;
                Vector3 span = end - start;
                float spanSqr = span.sqrMagnitude;
                float t = 0f;

                if (spanSqr > 0.0001f)
                {
                    t = Mathf.Clamp01(Vector3.Dot(worldPosition - start, span) / spanSqr);
                }

                Vector3 projected = start + span * t;
                float sqr = (worldPosition - projected).sqrMagnitude;
                float progress = i + t;

                if (sqr < bestSqr - 0.36f)
                {
                    bestSqr = sqr;
                    bestProgress = progress;
                    continue;
                }

                if (sqr > bestSqr + 0.36f)
                {
                    continue;
                }

                if (progress > bestProgress)
                {
                    bestProgress = progress;
                }
            }

            return bestProgress;
        }

        internal Vector3 GetLookAhead(Vector3 worldPosition, float distance)
        {
            if (_chunks == null || _chunks.Length == 0)
            {
                return worldPosition;
            }

            float remaining = Mathf.Max(distance, 0f);
            float progress = GetProgress(worldPosition);
            int index = Mathf.Clamp((int)progress, 0, _chunks.Length - 1);
            float t = Mathf.Clamp01(progress - index);

            while (index < _chunks.Length)
            {
                Chunk chunk = _chunks[index];
                Vector3 start = chunk.Entry.position;
                Vector3 end = chunk.Exit.position;
                float length = Vector3.Distance(start, end);

                if (length < 0.0001f)
                {
                    index++;
                    t = 0f;
                    continue;
                }

                float leftover = (1f - t) * length;

                if (remaining <= leftover)
                {
                    float nextT = t + remaining / length;
                    return Vector3.Lerp(start, end, nextT);
                }

                remaining -= leftover;
                index++;
                t = 0f;
            }

            return _chunks[_chunks.Length - 1].Exit.position;
        }

        private void OnDestroy()
        {
            FinishReached = null;
            RunnerFinished = null;
            _generator = null;

            if (_chunks == null)
            {
                return;
            }

            for (int i = 0; i < _chunks.Length; i++)
            {
                _chunks[i] = null;
            }

            _chunks = null;
        }
    }
}
