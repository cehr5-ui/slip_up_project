using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SlipUp
{
    public class ResultView : MonoBehaviour
    {
        private const string PodiumTitle = "Подиум";
        private const string FallTitle = "Fail";
        private const string TimeFormat = "Время: {0:00}:{1:00}.{2:000}";
        private const string BestTimeFormat = "Лучшее: {0:00}:{1:00}.{2:000}";
        private const string BestTimeMissing = "Лучшее: —";
        private const string PlaceFormat = "{0}.  {1}   {2}";
        private const string DnfText = "DNF";
        private const int StandingRows = 4;
        private const float PlaceRowOffset = 40f;
        private const float BestTimeExtraGap = 8f;
        private const float ActionButtonGap = 56f;

        internal event Action AgainPressed;
        internal event Action MenuPressed;

        [SerializeField] private TextMeshProUGUI _titleLabel;
        [SerializeField] private TextMeshProUGUI _timeLabel;
        [SerializeField] private TextMeshProUGUI _bestTimeLabel;
        [SerializeField] private Button _againButton;
        [SerializeField] private Button _menuButton;

        private RunModel _model;
        private TextMeshProUGUI _seedLabel;
        private TextMeshProUGUI[] _placeLabels;

        internal void Initialize(RunModel model)
        {
            _model = model;
        }

        private void Awake()
        {
            _placeLabels = CreatePlaceLabels();
            _seedLabel = CreateSeedLabel();
            LayoutActionButtons();
            UiStyle.StyleButton(_againButton, UiStyle.Again);
            UiStyle.StyleButton(_menuButton, UiStyle.Menu);
            UiStyle.StyleLabel(_titleLabel, Color.white, 64f, FontStyles.Bold);
            UiStyle.StyleLabel(_timeLabel, UiStyle.Label, 32f, FontStyles.Normal);
            UiStyle.StyleLabel(_bestTimeLabel, UiStyle.Muted, 28f, FontStyles.Normal);
            Image panel = GetComponent<Image>();
            UiStyle.StylePanel(panel);
        }

        private TextMeshProUGUI[] CreatePlaceLabels()
        {
            TextMeshProUGUI[] labels = new TextMeshProUGUI[StandingRows];
            RectTransform source = _timeLabel.rectTransform;

            for (int i = 0; i < labels.Length; i++)
            {
                GameObject labelObject = Instantiate(_timeLabel.gameObject, _timeLabel.transform.parent);
                labelObject.name = "PlaceLabel" + (i + 1);
                RectTransform labelRect = labelObject.GetComponent<RectTransform>();
                labelRect.anchoredPosition = source.anchoredPosition + new Vector2(0f, -PlaceRowOffset * (i + 1));
                labels[i] = labelObject.GetComponent<TextMeshProUGUI>();
            }

            RectTransform bestRect = _bestTimeLabel.rectTransform;
            bestRect.anchoredPosition = source.anchoredPosition + new Vector2(0f, -PlaceRowOffset * (StandingRows + 1) - BestTimeExtraGap);
            return labels;
        }

        private void LayoutActionButtons()
        {
            RectTransform againRect = (RectTransform)_againButton.transform;
            RectTransform menuRect = (RectTransform)_menuButton.transform;
            RectTransform seedRect = (RectTransform)_seedLabel.transform;
            float stackGap = againRect.anchoredPosition.y - menuRect.anchoredPosition.y;
            float againY = seedRect.anchoredPosition.y - ActionButtonGap;
            againRect.anchoredPosition = new Vector2(againRect.anchoredPosition.x, againY);
            menuRect.anchoredPosition = new Vector2(menuRect.anchoredPosition.x, againY - stackGap);
        }

        private TextMeshProUGUI CreateSeedLabel()
        {
            GameObject labelObject = Instantiate(_bestTimeLabel.gameObject, _bestTimeLabel.transform.parent);
            labelObject.name = "ResultSeedLabel";
            RectTransform source = _bestTimeLabel.rectTransform;
            RectTransform labelRect = labelObject.GetComponent<RectTransform>();
            labelRect.anchoredPosition = source.anchoredPosition + new Vector2(0f, -PlaceRowOffset);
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
            _placeLabels = null;
        }

        private void ShowCurrent()
        {
            if (_model.IsFinish)
            {
                _titleLabel.text = PodiumTitle;
            }
            else
            {
                _titleLabel.text = FallTitle;
            }

            ShowTimes(_model.Time, _model.HasBestTime, _model.BestTime);
            ShowStandings(_model.Standings);
            ShowSeed(_model.Seed);
        }

        private void ShowStandings(RaceStanding[] standings)
        {
            if (_placeLabels == null)
            {
                return;
            }

            for (int i = 0; i < _placeLabels.Length; i++)
            {
                if (standings == null || i >= standings.Length)
                {
                    _placeLabels[i].text = string.Empty;
                    continue;
                }

                RaceStanding standing = standings[i];
                string timeText = standing.Status == RacerStatus.Finished
                    ? FormatClock(standing.TimeSeconds)
                    : DnfText;
                _placeLabels[i].text = string.Format(PlaceFormat, standing.Place, standing.Name, timeText);
                UiStyle.StyleLabel(_placeLabels[i], PlaceColor(standing), standing.IsPlayer ? 30f : 28f, FontStyles.Bold);
            }
        }

        private static Color PlaceColor(RaceStanding standing)
        {
            if (standing.Place == 1)
            {
                return UiStyle.Gold;
            }

            if (standing.Place == 2)
            {
                return UiStyle.Silver;
            }

            if (standing.Place == 3)
            {
                return UiStyle.Bronze;
            }

            return UiStyle.Muted;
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

        private static string FormatClock(float seconds)
        {
            return FormatDuration("{0:00}:{1:00}.{2:000}", TimeSpan.FromSeconds(seconds));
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

