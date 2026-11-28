using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SlipUp
{
    public class ResultView : MonoBehaviour
    {
        private const string FinishTitle = "Финиш";
        private const string FallTitle = "Fail";
        private const string TimeFormat = "Время: {0:00}:{1:00}.{2:000}";
        private const string BestTimeFormat = "Лучшее: {0:00}:{1:00}.{2:000}";
        private const string BestTimeMissing = "Лучшее: —";

        internal event Action AgainPressed;
        internal event Action MenuPressed;

        [SerializeField] private TextMeshProUGUI _titleLabel;
        [SerializeField] private TextMeshProUGUI _timeLabel;
        [SerializeField] private TextMeshProUGUI _bestTimeLabel;
        [SerializeField] private Button _againButton;
        [SerializeField] private Button _menuButton;

        private RunModel _model;
        private TextMeshProUGUI _seedLabel;

        internal void Initialize(RunModel model)
        {
            _model = model;
        }

        private void Awake()
        {
            _seedLabel = CreateSeedLabel();
            UiStyle.StyleButton(_againButton, UiStyle.Again);
            UiStyle.StyleButton(_menuButton, UiStyle.Menu);
            UiStyle.StyleLabel(_titleLabel, Color.white, 64f, FontStyles.Bold);
            UiStyle.StyleLabel(_timeLabel, UiStyle.Label, 32f, FontStyles.Normal);
            UiStyle.StyleLabel(_bestTimeLabel, UiStyle.Muted, 28f, FontStyles.Normal);
            Image panel = GetComponent<Image>();
            UiStyle.StylePanel(panel);
        }

        private TextMeshProUGUI CreateSeedLabel()
        {
            GameObject labelObject = Instantiate(_bestTimeLabel.gameObject, _bestTimeLabel.transform.parent);
            labelObject.name = "ResultSeedLabel";
            RectTransform source = _bestTimeLabel.rectTransform;
            RectTransform labelRect = labelObject.GetComponent<RectTransform>();
            labelRect.anchoredPosition = source.anchoredPosition + new Vector2(0f, -40f);
            TextMeshProUGUI label = labelObject.GetComponent<TextMeshProUGUI>();
            UiStyle.StyleLabel(label, UiStyle.Seed, 26f, FontStyles.Normal);
            return label;
        }

        private void OnEnable()
        {
            _againButton.onClick.AddListener(OnAgainClicked);
            _menuButton.onClick.AddListener(OnMenuClicked);
            ShowCurrent();
        }

        private void OnDisable()
        {
            _againButton.onClick.RemoveListener(OnAgainClicked);
            _menuButton.onClick.RemoveListener(OnMenuClicked);
        }

        private void OnDestroy()
        {
            AgainPressed = null;
            MenuPressed = null;
            _model = null;
            _seedLabel = null;
        }

        private void ShowCurrent()
        {
            if (_model.IsFinish)
            {
                _titleLabel.text = FinishTitle;
            }
            else
            {
                _titleLabel.text = FallTitle;
            }

            ShowTimes(_model.Time, _model.HasBestTime, _model.BestTime);
            ShowSeed(_model.Seed);
        }

        private void ShowSeed(int seed)
        {
            if (_seedLabel == null)
            {
                return;
            }

            _seedLabel.text = seed > 0 ? string.Format("Сид: {0}", seed) : "Сид: —";
        }

        private void ShowTimes(TimeSpan duration, bool hasBestTime, float bestTime)
        {
            _timeLabel.text = FormatDuration(TimeFormat, duration);

            if (hasBestTime)
            {
                TimeSpan bestDuration = TimeSpan.FromSeconds(bestTime);
                _bestTimeLabel.text = FormatDuration(BestTimeFormat, bestDuration);
                return;
            }

            _bestTimeLabel.text = BestTimeMissing;
        }

        private static string FormatDuration(string format, TimeSpan duration)
        {
            int minutes = (int)duration.TotalMinutes;
            int seconds = duration.Seconds;
            int milliseconds = duration.Milliseconds;
            return string.Format(format, minutes, seconds, milliseconds);
        }

        private void OnAgainClicked()
        {
            AgainPressed?.Invoke();
        }

        private void OnMenuClicked()
        {
            MenuPressed?.Invoke();
        }
    }
}
