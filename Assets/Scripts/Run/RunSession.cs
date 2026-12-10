using System;
using System.Collections;
using UnityEngine;

namespace SlipUp
{
    [DefaultExecutionOrder(-20)]
    public class RunSession : MonoBehaviour
    {
        private const int BounceLimit = 3;
        private const float CountStepDuration = 1f;
        private const float FallFreezeDuration = 1f;
        private const float RagdollResultDelay = 1.8f;
        private const int CountdownFrom = 3;
        private const string StartMessage = "Поехали";

        [SerializeField] private Track _track;
        [SerializeField] private Arena _arena;
        [SerializeField] private RunnerSpawner _spawner;
        [SerializeField] private CameraFollow _camera;
        [SerializeField] private ScreenRouter _screens;

        private RunModel _model;
        private SaveService _save;
        private GameplayInput _input;
        private Runner _runner;
        private DateTime _runStartedAt;
        private float _bestTime;
        private bool _hasBestTime;
        private int _bounceCount;
        private bool _isRunning;
        private bool _isFinished;
        private WaitForSeconds _countStep;
        private WaitForSeconds _fallFreeze;
        private WaitForSeconds _ragdollWait;
        private Coroutine _knockout;
        private Coroutine _countdown;
        private Coroutine _fallRecover;
        private RaceRoster _roster;
        private RacePodium _podium;

        internal PodiumHud PodiumHud
        {
            get
            {
                if (_screens == null)
                {
                    return null;
                }

                return _screens.PodiumHud;
            }
        }

        internal void ShowResultOverlay()
        {
            if (_screens != null)
            {
                _screens.ShowResultOverlay();
            }
        }

        internal void Initialize(RunModel model, SaveService save, GameplayInput input)
        {
            _model = model;
            _save = save;
            _input = input;
            _camera.Initialize(input);
            _countStep = new WaitForSeconds(CountStepDuration);
            _fallFreeze = new WaitForSeconds(FallFreezeDuration);
            _ragdollWait = new WaitForSeconds(RagdollResultDelay);
            _hasBestTime = _save.TryGetBestTime(out _bestTime);
            _roster = new RaceRoster();
            _screens.Initialize();
            _track.FinishReached -= OnFinishReached;
            _track.RunnerFinished -= OnRunnerFinished;
            _track.RunnerFinished += OnRunnerFinished;
        }

        internal void Play(int seed = 0)
        {
            StopCountdown();
            StopKnockout();
            StopFallRecover();
            _bounceCount = 0;
            _isFinished = false;
            _isRunning = false;
            HidePodium();
            SetPhase(RunPhase.Countdown);
            BuildTrack(seed, true);
            PrepareAttempt();
            _countdown = StartCoroutine(Countdown());
        }

        internal void OpenMenu()
        {
            StopCountdown();
            StopKnockout();
            StopFallRecover();
            _bounceCount = 0;
            _isRunning = false;
            _isFinished = false;
            HidePodium();
            int previewSeed = 0;

            if (_save != null)
            {
                _save.TryGetLastSeed(out previewSeed);
            }

            BuildTrack(previewSeed, false);
            PrepareAttempt();
            SetPhase(RunPhase.Menu);
        }

        private void Update()
        {
            if (_isRunning == false)
            {
                return;
            }

            float elapsed = (float)(DateTime.UtcNow - _runStartedAt).TotalSeconds;
            _roster.Tick(elapsed);
            ShowElapsed();
        }

        private void OnDestroy()
        {
            StopCountdown();
            StopFallRecover();
            StopKnockout();
            DetachRunner();

            HidePodium();

            if (_roster != null)
            {
                _roster.Dispose();
                _roster = null;
            }

            if (_track != null)
            {
                _track.RunnerFinished -= OnRunnerFinished;
            }

            _countStep = null;
            _fallFreeze = null;
            _ragdollWait = null;
        }

        private void BuildTrack(int requestedSeed, bool persistSeed)
        {
            int seed = requestedSeed;

            if (seed <= 0)
            {
                seed = UnityEngine.Random.Range(1, 1000000000);
            }

            if (persistSeed && _save != null)
            {
                _save.SetLastSeed(seed);
            }

            _track.Generate(seed);
            _track.Initialize();
            _model.SetSeed(seed);
            _arena.Bind(_track.SpawnPosition, _track.SpawnRotation, _track.KillHeight);
        }

        private void PrepareAttempt()
        {
            _model.SetScore(0);
            _model.SetTime(TimeSpan.Zero);
            _model.SetMessage(string.Empty);
            ShowLives();
            ReplaceRunner(true);
            _runner.PauseCollection();
            _roster.PauseCollection();
            _track.Restore();
        }

        private void ReplaceRunner(bool isFrozen)
        {
            _roster.Dispose();
            DetachRunner();
            Runner runner = _spawner.Spawn(_arena.StartPosition, _arena.StartRotation);
            AttachRunner(runner);
            runner.gameObject.SetActive(true);
            _roster.BindPlayer(_runner);
            _roster.SpawnBots(_spawner, _arena, _track, _save.BotDifficulty);

            if (isFrozen == false)
            {
                _roster.BeginRun();
                return;
            }

            _runner.Freeze();
            _camera.SetLookEnabled(false);
            _camera.LockToPlayer();
        }

        private void AttachRunner(Runner runner)
        {
            _runner = runner;
            _runner.Released += OnRunnerReleased;
            _runner.Fell += OnRunnerFell;
            _runner.KnockedOut += OnRunnerKnockedOut;
            _runner.Bounced += OnRunnerBounced;
            _runner.Initialize(_model, _arena, _camera.transform, _input);
            _camera.SetTarget(_runner.Focus);
            _model.SetRunnerPresent(true);
        }

        private void DetachRunner()
        {
            if (_runner == null)
            {
                _camera.ClearTarget();
                _model.SetRunnerPresent(false);
                return;
            }

            Runner runner = _runner;
            _runner = null;
            runner.Released -= OnRunnerReleased;
            runner.Fell -= OnRunnerFell;
            runner.KnockedOut -= OnRunnerKnockedOut;
            runner.Bounced -= OnRunnerBounced;
            _camera.ClearTarget();
            _model.SetRunnerPresent(false);
        }

        private void ShowElapsed()
        {
            TimeSpan duration = DateTime.UtcNow - _runStartedAt;
            _model.SetTime(duration);
        }

        private void ShowLives()
        {
            int livesLeft = BounceLimit - _bounceCount;

            if (livesLeft < 0)
            {
                livesLeft = 0;
            }

            _model.SetLives(livesLeft);
        }

        private void RememberBest(TimeSpan duration)
        {
            float time = (float)duration.TotalSeconds;

            if (_hasBestTime && time >= _bestTime)
            {
                return;
            }

            _bestTime = time;
            _hasBestTime = true;
            _save.SetBestTime(time);
        }

        private void StopCountdown()
        {
            if (_countdown == null)
            {
                return;
            }

            StopCoroutine(_countdown);
            _countdown = null;
        }

        private void StopKnockout()
        {
            if (_knockout == null)
            {
                return;
            }

            StopCoroutine(_knockout);
            _knockout = null;
        }

        private void FailRun()
        {
            StopCountdown();
            StopFallRecover();
            StopKnockout();
            _isFinished = true;
            _isRunning = false;
            TimeSpan duration = DateTime.UtcNow - _runStartedAt;
            _model.SetTime(duration);
            _model.SetResult(false, _hasBestTime, _bestTime);
            _roster.MarkEliminated(_runner);
            PublishStandings();
            FreezeRunner();
            ShowPodium();
        }

        private void FinishRun()
        {
            StopCountdown();
            StopKnockout();
            _isFinished = true;
            _isRunning = false;
            TimeSpan duration = DateTime.UtcNow - _runStartedAt;
            _model.SetTime(duration);
            RememberBest(duration);
            _save.AddFinish();
            _model.SetResult(true, _hasBestTime, _bestTime);
            PublishStandings();

            if (_runner != null)
            {
                _runner.PlayFinishFx();
            }

            FreezeRunner();
            ShowPodium();
        }

        private void FreezeRunner()
        {
            _camera.SetLookEnabled(false);

            if (_runner != null)
            {
                _runner.Freeze();
                _runner.PauseCollection();
            }

            _roster.FreezeAll();
        }

        private void PublishStandings()
        {
            float elapsed = (float)(DateTime.UtcNow - _runStartedAt).TotalSeconds;
            _model.SetStandings(_roster.BuildStandings(elapsed));
        }

        private void ShowPodium()
        {
            HidePodium();
            _podium = new RacePodium();
            _podium.Build(transform, _track.PodiumOrigin, _track.PodiumRotation);
            RaceStanding[] standings = _model.Standings;

            for (int i = 0; i < standings.Length; i++)
            {
                Runner runner = standings[i].Runner;

                if (runner == null)
                {
                    continue;
                }

                _podium.Place(runner, standings[i].Place);
            }

            _camera.FocusPodium(_podium.Focus, 12f, 16f);
            SetPhase(RunPhase.Podium);
        }

        private void HidePodium()
        {
            if (_podium == null)
            {
                return;
            }

            _podium.Dispose();
            _podium = null;
        }

        private void StopFallRecover()
        {
            if (_fallRecover == null)
            {
                return;
            }

            StopCoroutine(_fallRecover);
            _fallRecover = null;
        }

        private void SetPhase(RunPhase phase)
        {
            if (_model == null || _screens == null)
            {
                return;
            }

            _model.SetPhase(phase);
            _screens.Show(phase);
        }

        private IEnumerator RecoverAfterFall()
        {
            ReplaceRunner(true);
            _runner.PauseCollection();
            SetPhase(RunPhase.Recover);
            yield return _fallFreeze;

            if (_isFinished)
            {
                _fallRecover = null;
                yield break;
            }

            if (_runner == null)
            {
                ReplaceRunner(false);
            }

            _runner.ResumeCollection();
            _runner.BeginRun();
            _runner.Release();
            _roster.BeginRun();
            _camera.UnlockFollow();
            _camera.SetLookEnabled(_runner.IsControlEnabled);
            SetPhase(RunPhase.Running);
            _fallRecover = null;
        }

        private IEnumerator Countdown()
        {
            for (int count = CountdownFrom; count > 0; count--)
            {
                _model.SetMessage(count.ToString());
                yield return _countStep;
            }

            _model.SetMessage(StartMessage);
            StartRunning();
            yield return _countStep;
            _model.SetMessage(string.Empty);
            _countdown = null;
        }

        private void StartRunning()
        {
            if (_isFinished)
            {
                return;
            }

            if (_runner == null)
            {
                ReplaceRunner(true);
            }

            _runStartedAt = DateTime.UtcNow;
            _isRunning = true;
            _save.AddRun();
            _save.SetLastPlayedUtc(_runStartedAt);
            _runner.ResumeCollection();
            _runner.BeginRun();
            _runner.Release();
            _roster.BeginRun();
            _camera.UnlockFollow();
            _camera.SetLookEnabled(_runner.IsControlEnabled);
            SetPhase(RunPhase.Running);
            ShowElapsed();
        }

        private void OnRunnerBounced(Runner runner, Vector3 velocity)
        {
            if (_runner != runner)
            {
                return;
            }

            if (_isFinished)
            {
                return;
            }

            if (_isRunning == false)
            {
                return;
            }

            _bounceCount++;
            ShowLives();

            if (_bounceCount < BounceLimit)
            {
                return;
            }

            runner.KnockOut(velocity);
        }

        private void OnRunnerFell(Runner runner)
        {
            if (_runner != runner)
            {
                return;
            }

            if (_isFinished)
            {
                return;
            }

            if (_isRunning == false)
            {
                return;
            }

            runner.KnockOut(Vector3.down * 8f);
            BeginKnockoutResult();
        }

        private void OnRunnerKnockedOut(Runner runner)
        {
            if (_runner != runner)
            {
                return;
            }

            if (_isFinished)
            {
                return;
            }

            _camera.FollowRagdoll(runner.RagdollFollowBone, runner.transform);
            BeginKnockoutResult();
        }

        private void BeginKnockoutResult()
        {
            if (_knockout != null)
            {
                return;
            }

            _camera.SetLookEnabled(false);
            _knockout = StartCoroutine(KnockoutThenResult());
        }

        private IEnumerator KnockoutThenResult()
        {
            yield return _ragdollWait;
            _knockout = null;
            FailRun();
        }

        private void OnRunnerReleased(Runner runner)
        {
            runner.Released -= OnRunnerReleased;
            runner.Fell -= OnRunnerFell;
            runner.KnockedOut -= OnRunnerKnockedOut;
            runner.Bounced -= OnRunnerBounced;

            if (_runner != runner)
            {
                return;
            }

            _runner = null;
            _camera.ClearTarget();
            _model.SetRunnerPresent(false);
        }

        private void OnFinishReached()
        {
            OnRunnerFinished(_runner);
        }

        private void OnRunnerFinished(Runner runner)
        {
            if (_isFinished)
            {
                return;
            }

            if (_isRunning == false)
            {
                return;
            }

            float elapsed = (float)(DateTime.UtcNow - _runStartedAt).TotalSeconds;
            _roster.MarkFinished(runner, elapsed);

            if (runner != _runner)
            {
                return;
            }

            FinishRun();
        }
    }
}
