using System;
using DG.Tweening;
using TMPro;
using UnityEngine;

namespace SlipUp
{
    public class HudView : MonoBehaviour
    {
        private const string ScoreFormat = "Монеты: {0}";
        private const string TimeFormat = "Время: {0:00}:{1:00}";
        private const string DashReadyText = "Рывок";
        private const string DashCooldownFormat = "Рывок {0:0.0}";
        private const string LivesFormat = "Жизни  {0}";
        private const string SeedFormat = "Сид  {0}";
        private const char LifeFilled = '●';
        private const char LifeEmpty = '○';
        private const int LifePips = 3;

        private static readonly Color DashReadyColor = Color.white;
        private static readonly Color DashCooldownColor = new Color(1f, 1f, 1f, 0.35f);

        [SerializeField] private TextMeshProUGUI _label;
        [SerializeField] private TextMeshProUGUI _timeLabel;
        [SerializeField] private TextMeshProUGUI _messageLabel;
        [SerializeField] private TextMeshProUGUI _dashLabel;
        [SerializeField] private TextMeshProUGUI _livesLabel;
        [SerializeField] private MobileControlsView _controls;
        [SerializeField] private float _punchStrength = 0.3f;
        [SerializeField] private float _punchDuration = 0.35f;

        private RunModel _model;
        private GameplayInput _input;
        private RectTransform _labelTransform;
        private Vector3 _labelScale;
        private Tween _punch;
        private TextMeshProUGUI _seedLabel;

        internal void Initialize(RunModel model, GameplayInput input)
        {
            _model = model;
            _input = input;
            _controls.Initialize(_input);
        }

        private void Awake()
        {
            _labelTransform = _label.rectTransform;
            _labelScale = _labelTransform.localScale;
            _seedLabel = Instantiate(_livesLabel, _livesLabel.transform.parent);
            _seedLabel.name = "SeedLabel";
            RectTransform seedRect = _seedLabel.rectTransform;
            seedRect.anchorMin = new Vector2(0f, 1f);
            seedRect.anchorMax = new Vector2(0f, 1f);
            seedRect.pivot = new Vector2(0f, 1f);
            seedRect.anchoredPosition = new Vector2(72f, -216f);
            seedRect.sizeDelta = new Vector2(460f, 48f);
            RectTransform livesRect = _livesLabel.rectTransform;
            livesRect.anchorMin = new Vector2(1f, 1f);
            livesRect.anchorMax = new Vector2(1f, 1f);
            livesRect.pivot = new Vector2(1f, 1f);
            livesRect.anchoredPosition = new Vector2(-36f, -24f);
            livesRect.sizeDelta = new Vector2(460f, 56f);
            UiStyle.StyleLabel(_label, UiStyle.Label, 34f, FontStyles.Bold);
            UiStyle.StyleLabel(_timeLabel, UiStyle.Muted, 30f, FontStyles.Normal);
            UiStyle.StyleLabel(_livesLabel, UiStyle.Lives, 32f, FontStyles.Bold);
            _livesLabel.alignment = TextAlignmentOptions.TopRight;
            UiStyle.StyleLabel(_seedLabel, UiStyle.Seed, 28f, FontStyles.Normal);
            UiStyle.StyleLabel(_dashLabel, UiStyle.Label, 28f, FontStyles.Bold);
            UiStyle.StyleLabel(_messageLabel, Color.white, 72f, FontStyles.Bold);
        }

        private void OnEnable()
        {
            _model.ScoreChanged += OnScoreChanged;
            _model.TimeChanged += OnTimeChanged;
            _model.LivesChanged += OnLivesChanged;
            _model.DashChanged += OnDashChanged;
            _model.MessageChanged += OnMessageChanged;
            _model.RunnerPresenceChanged += OnRunnerPresenceChanged;
            _model.SeedChanged += OnSeedChanged;
            Refresh();
        }

        private void OnDisable()
        {
            _model.ScoreChanged -= OnScoreChanged;
            _model.TimeChanged -= OnTimeChanged;
            _model.LivesChanged -= OnLivesChanged;
            _model.DashChanged -= OnDashChanged;
            _model.MessageChanged -= OnMessageChanged;
            _model.RunnerPresenceChanged -= OnRunnerPresenceChanged;
            _model.SeedChanged -= OnSeedChanged;

            if (_punch != null)
            {
                _punch.Kill();
                _punch = null;
            }

            _labelTransform.localScale = _labelScale;
        }

        private void OnDestroy()
        {
            _model = null;
            _input = null;
            _controls = null;
        }

        private void Refresh()
        {
            ApplyScore(_model.Score);
            ApplyTime(_model.Time);
            ApplyLives(_model.Lives);
            ApplyMessage(_model.Message);
            ApplyDash(_model.IsDashReady, _model.DashCooldownLeft);
            ApplySeed(_model.Seed);
        }

        private void OnScoreChanged(int score)
        {
            ApplyScore(score);
            Punch();
        }

        private void OnTimeChanged(TimeSpan duration)
        {
            ApplyTime(duration);
        }

        private void OnLivesChanged(int livesLeft)
        {
            ApplyLives(livesLeft);
        }

        private void OnDashChanged(bool isReady, float cooldownLeft)
        {
            ApplyDash(isReady, cooldownLeft);
        }

        private void OnMessageChanged(string message)
        {
            ApplyMessage(message);
        }

        private void OnRunnerPresenceChanged()
        {
            ApplyDash(_model.IsDashReady, _model.DashCooldownLeft);
        }

        private void OnSeedChanged(int seed)
        {
            ApplySeed(seed);
        }

        private void ApplyScore(int score)
        {
            _label.text = string.Format(ScoreFormat, score);
        }

        private void ApplyTime(TimeSpan duration)
        {
            int minutes = (int)duration.TotalMinutes;
            int seconds = duration.Seconds;
            _timeLabel.text = string.Format(TimeFormat, minutes, seconds);
        }

        private void ApplyMessage(string message)
        {
            _messageLabel.text = message;
        }

        private void ApplyLives(int livesLeft)
        {
            _livesLabel.text = string.Format(LivesFormat, FormatLifePips(livesLeft));
            _livesLabel.color = livesLeft <= 1 ? UiStyle.Lives : new Color(1f, 0.62f, 0.66f, 1f);
        }

        private static string FormatLifePips(int livesLeft)
        {
            char[] pips = new char[LifePips];

            for (int i = 0; i < LifePips; i++)
            {
                pips[i] = i < livesLeft ? LifeFilled : LifeEmpty;
            }

            return new string(pips);
        }

        private void ApplySeed(int seed)
        {
            _seedLabel.text = string.Format(SeedFormat, seed);
        }

        private void ApplyDash(bool isReady, float cooldownLeft)
        {
            if (_model.HasRunner == false)
            {
                _dashLabel.text = DashReadyText;
                _dashLabel.color = DashCooldownColor;
                return;
            }

            if (isReady)
            {
                _dashLabel.text = DashReadyText;
                _dashLabel.color = DashReadyColor;
                return;
            }

            _dashLabel.text = string.Format(DashCooldownFormat, cooldownLeft);
            _dashLabel.color = DashCooldownColor;
        }

        private void Punch()
        {
            if (_punch != null)
            {
                _punch.Kill();
                _punch = null;
            }

            _labelTransform.localScale = _labelScale;
            _punch = _labelTransform.DOPunchScale(new Vector3(_punchStrength, _punchStrength, 0f), _punchDuration);
        }
    }
}
