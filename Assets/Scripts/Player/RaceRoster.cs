using System;
using UnityEngine;

namespace SlipUp
{
    internal sealed class RaceRoster
    {
        private const int BotCount = 3;
        private const int BounceLimit = 3;
        private const string PlayerName = "Вы";
        private const float TieTime = 0.05f;
        private const float TieProgress = 0.02f;

        private static readonly string[] BotNames =
        {
            "Бот 1",
            "Бот 2",
            "Бот 3",
        };

        private static readonly int[] BotSkinIndices =
        {
            1,
            2,
            3,
        };

        private readonly RaceEntry[] _entries = new RaceEntry[BotCount + 1];
        private readonly RaceBot[] _bots = new RaceBot[BotCount];
        private Track _track;
        private int _entryCount;

        internal void BindPlayer(Runner player)
        {
            ClearBots();
            _entries[0] = new RaceEntry
            {
                Name = PlayerName,
                Runner = player,
                IsPlayer = true,
                Status = RacerStatus.Racing,
                BounceCount = 0,
            };
            _entryCount = 1;
        }

        internal void SpawnBots(RunnerSpawner spawner, Arena arena, Track track, BotDifficulty difficulty)
        {
            _track = track;
            Quaternion rotation = arena.StartRotation;

            for (int i = 0; i < BotCount; i++)
            {
                BotProfile profile = BotProfile.FromDifficulty(difficulty, i);
                Vector3 position = arena.StartPosition + rotation * RaceBot.GetSpawnOffset(i);
                Runner runner = spawner.SpawnExtra(position, rotation);
                runner.gameObject.SetActive(true);
                runner.LockSkin(BotSkinIndices[i]);
                RaceBot bot = new RaceBot();
                bot.Initialize(runner, track, profile, i);
                runner.Initialize(new RunModel(), arena, bot.Look, bot.Input, false, profile.SpeedScale);
                runner.Bounced += OnBotBounced;
                runner.Fell += OnBotFell;
                runner.KnockedOut += OnBotKnockedOut;
                runner.Freeze();
                runner.PauseCollection();
                _bots[i] = bot;
                _entries[_entryCount] = new RaceEntry
                {
                    Name = BotNames[i],
                    Runner = runner,
                    Bot = bot,
                    IsPlayer = false,
                    Status = RacerStatus.Racing,
                    BounceCount = 0,
                };
                _entryCount++;
            }
        }

        internal void BeginRun()
        {
            for (int i = 0; i < _bots.Length; i++)
            {
                RaceBot bot = _bots[i];

                if (bot == null || bot.Runner == null)
                {
                    continue;
                }

                bot.Runner.ResumeCollection();
                bot.Runner.BeginRun();
                bot.Runner.Release();
            }
        }

        internal void PauseCollection()
        {
            for (int i = 0; i < _bots.Length; i++)
            {
                if (_bots[i] == null || _bots[i].Runner == null)
                {
                    continue;
                }

                _bots[i].Runner.PauseCollection();
            }
        }

        internal void FreezeAll()
        {
            for (int i = 0; i < _bots.Length; i++)
            {
                if (_bots[i] == null || _bots[i].Runner == null)
                {
                    continue;
                }

                if (_bots[i].Runner.IsRagdoll)
                {
                    continue;
                }

                _bots[i].Runner.Freeze();
                _bots[i].Runner.PauseCollection();
            }
        }

        internal void Tick(float elapsed)
        {
            for (int i = 0; i < _bots.Length; i++)
            {
                if (_bots[i] == null)
                {
                    continue;
                }

                _bots[i].Tick(elapsed);
            }
        }

        internal bool MarkFinished(Runner runner, float seconds)
        {
            RaceEntry entry = Find(runner);

            if (entry == null)
            {
                return false;
            }

            if (entry.Status == RacerStatus.Finished)
            {
                return false;
            }

            entry.Status = RacerStatus.Finished;
            entry.FinishSeconds = seconds;
            entry.Progress = ReadProgress(entry);
            return true;
        }

        internal void MarkEliminated(Runner runner)
        {
            RaceEntry entry = Find(runner);

            if (entry == null)
            {
                return;
            }

            if (entry.Status == RacerStatus.Finished)
            {
                return;
            }

            entry.Status = RacerStatus.Eliminated;
            entry.Progress = ReadProgress(entry);
        }

        internal RaceStanding[] BuildStandings(float elapsedSeconds)
        {
            RaceEntry[] snapshot = new RaceEntry[_entryCount];

            for (int i = 0; i < _entryCount; i++)
            {
                RaceEntry entry = _entries[i];

                if (entry.Status == RacerStatus.Racing)
                {
                    entry.Progress = ReadProgress(entry);
                    entry.FinishSeconds = elapsedSeconds;
                }

                snapshot[i] = entry;
            }

            Array.Sort(snapshot, CompareEntries);
            int[] places = new int[snapshot.Length];

            for (int i = 0; i < snapshot.Length; i++)
            {
                if (i > 0 && CompareEntries(snapshot[i - 1], snapshot[i]) == 0)
                {
                    places[i] = places[i - 1];
                    continue;
                }

                places[i] = i + 1;
            }

            RaceStanding[] standings = new RaceStanding[snapshot.Length];

            for (int i = 0; i < snapshot.Length; i++)
            {
                RaceEntry entry = snapshot[i];
                standings[i] = new RaceStanding
                {
                    Name = entry.Name,
                    Place = places[i],
                    IsPlayer = entry.IsPlayer,
                    Status = entry.Status,
                    TimeSeconds = entry.FinishSeconds,
                    Progress = entry.Progress,
                    Runner = entry.Runner,
                };
            }

            return standings;
        }

        internal bool Contains(Runner runner)
        {
            return Find(runner) != null;
        }

        internal void Dispose()
        {
            ClearBots();
            _entries[0] = null;
            _entryCount = 0;
            _track = null;
        }

        private void ClearBots()
        {
            for (int i = 0; i < _bots.Length; i++)
            {
                RaceBot bot = _bots[i];

                if (bot == null)
                {
                    continue;
                }

                if (bot.Runner != null)
                {
                    bot.Runner.Bounced -= OnBotBounced;
                    bot.Runner.Fell -= OnBotFell;
                    bot.Runner.KnockedOut -= OnBotKnockedOut;
                }

                bot.Dispose();
                _bots[i] = null;
            }

            for (int i = 1; i < _entries.Length; i++)
            {
                _entries[i] = null;
            }

            if (_entryCount > 1)
            {
                _entryCount = 1;
            }
        }

        private RaceEntry Find(Runner runner)
        {
            for (int i = 0; i < _entryCount; i++)
            {
                if (_entries[i] != null && _entries[i].Runner == runner)
                {
                    return _entries[i];
                }
            }

            return null;
        }

        private float ReadProgress(RaceEntry entry)
        {
            if (entry.Runner == null || _track == null)
            {
                return entry.Progress;
            }

            return _track.GetProgress(entry.Runner.transform.position);
        }

        private static int CompareEntries(RaceEntry left, RaceEntry right)
        {
            bool isLeftFinished = left.Status == RacerStatus.Finished;
            bool isRightFinished = right.Status == RacerStatus.Finished;

            if (isLeftFinished != isRightFinished)
            {
                return isLeftFinished ? -1 : 1;
            }

            if (isLeftFinished)
            {
                if (Mathf.Abs(left.FinishSeconds - right.FinishSeconds) <= TieTime)
                {
                    return 0;
                }

                return left.FinishSeconds.CompareTo(right.FinishSeconds);
            }

            if (Mathf.Abs(left.Progress - right.Progress) <= TieProgress)
            {
                return 0;
            }

            return right.Progress.CompareTo(left.Progress);
        }

        private void OnBotBounced(Runner runner, Vector3 velocity)
        {
            RaceEntry entry = Find(runner);

            if (entry == null || entry.IsPlayer)
            {
                return;
            }

            if (entry.Status != RacerStatus.Racing)
            {
                return;
            }

            entry.BounceCount++;

            if (entry.BounceCount < BounceLimit)
            {
                return;
            }

            runner.KnockOut(velocity);
        }

        private void OnBotFell(Runner runner)
        {
            RaceEntry entry = Find(runner);

            if (entry == null || entry.IsPlayer)
            {
                return;
            }

            if (entry.Status != RacerStatus.Racing)
            {
                return;
            }

            runner.KnockOut(Vector3.down * 8f);
        }

        private void OnBotKnockedOut(Runner runner)
        {
            MarkEliminated(runner);
        }

        private sealed class RaceEntry
        {
            public string Name;
            public Runner Runner;
            public RaceBot Bot;
            public bool IsPlayer;
            public RacerStatus Status;
            public float FinishSeconds;
            public float Progress;
            public int BounceCount;
        }
    }
}
