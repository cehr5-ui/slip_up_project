using System;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SlipUp
{
    public class MainMenuView : MonoBehaviour
    {
        private const string LastRunMissing = "Последняя игра: —";
        private const string LastRunFormat = "Последняя игра: {0}";
        private const string LastRunStampFormat = "dd.MM.yyyy, HH:mm:ss";
        private const string LastRunTodaySuffix = " (сегодня)";
        private const string LastRunYesterdaySuffix = " (вчера)";
        private const string ControlsHint = "Слева — движение, справа — камера\nПрыжок и рывок — кнопки справа\nКлавиатура: WASD, пробел, F";
        private const string LastSeedFormat = "Последний сид: {0}";
        private const string LastSeedMissing = "Последний сид: —";
        private const string SeedPlaceholder = "Сид";

        internal event Action PlayPressed;

        [SerializeField] private Button _playButton;
        [SerializeField] private Toggle _soundToggle;
        [SerializeField] private TextMeshProUGUI _lastRunLabel;
        [SerializeField] private TextMeshProUGUI _controlsLabel;
        [SerializeField] private AudioService _audio;

        private SaveService _save;
        private Button _skinButton;
        private TMP_InputField _seedInput;
        private TextMeshProUGUI _lastSeedLabel;
        private Action _onPlay;

        internal void Initialize(SaveService save, AudioService audio, Action onPlay)
        {
            _save = save;
            _audio = audio;
            _onPlay = onPlay;
            _playButton.onClick.RemoveListener(OnPlayClicked);
            _playButton.onClick.AddListener(OnPlayClicked);
            ApplyStoredSound();
            ShowLastPlayed();
            ShowLastSeed();
        }

        internal int ReadSeed()
        {
            if (_seedInput == null)
            {
                return 0;
            }

            string text = _seedInput.text;

            if (string.IsNullOrWhiteSpace(text))
            {
                return 0;
            }

            int seed;
            return int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out seed) ? seed : 0;
        }

        private void Awake()
        {
            _skinButton = CreateSkinButton();
            _seedInput = CreateSeedInput();
            _lastSeedLabel = CreateLastSeedLabel();
            StyleMenu();
        }

        private void StyleMenu()
        {
            Image panel = GetComponent<Image>();
            UiStyle.StylePanel(panel);
            UiStyle.StyleButton(_playButton, UiStyle.Play);
            UiStyle.StyleButton(_skinButton, UiStyle.Skin);
            UiStyle.StyleField(_seedInput != null ? _seedInput.targetGraphic as Image : null);
            UiStyle.StyleLabel(_lastRunLabel, UiStyle.Muted, 26f, FontStyles.Normal);
            UiStyle.StyleLabel(_lastSeedLabel, UiStyle.Seed, 26f, FontStyles.Normal);
            UiStyle.StyleLabel(_controlsLabel, UiStyle.Muted, 22f, FontStyles.Normal, true);

            TextMeshProUGUI seedText = _seedInput != null ? _seedInput.textComponent as TextMeshProUGUI : null;

            if (seedText != null)
            {
                UiStyle.StyleLabel(seedText, Color.white, 30f, FontStyles.Bold);
            }
        }

        private void OnEnable()
        {
            if (_save != null)
            {
                ApplyStoredSound();
                ShowLastPlayed();
                ShowLastSeed();
            }

            _playButton.onClick.AddListener(OnPlayClicked);
            _skinButton.onClick.AddListener(OnSkinClicked);
            _soundToggle.onValueChanged.AddListener(OnSoundChanged);
            ShowControls();
        }

        private void OnDisable()
        {
            _playButton.onClick.RemoveListener(OnPlayClicked);
            _skinButton.onClick.RemoveListener(OnSkinClicked);
            _soundToggle.onValueChanged.RemoveListener(OnSoundChanged);
        }

        private void OnDestroy()
        {
            PlayPressed = null;
            _onPlay = null;
            _save = null;
            _controlsLabel = null;
            _audio = null;
            _skinButton = null;
            _seedInput = null;
            _lastSeedLabel = null;
        }

        private Button CreateSkinButton()
        {
            GameObject buttonObject = Instantiate(_playButton.gameObject, _playButton.transform.parent);
            buttonObject.name = "SkinButton";
            RectTransform playRect = _playButton.GetComponent<RectTransform>();
            RectTransform skinRect = buttonObject.GetComponent<RectTransform>();
            skinRect.anchoredPosition = playRect.anchoredPosition + new Vector2(384f, 0f);
            TextMeshProUGUI label = buttonObject.GetComponentInChildren<TextMeshProUGUI>();
            label.text = "Скин";
            Button button = buttonObject.GetComponent<Button>();
            button.onClick.RemoveAllListeners();
            return button;
        }

        private TMP_InputField CreateSeedInput()
        {
            GameObject fieldObject = Instantiate(_playButton.gameObject, _playButton.transform.parent);
            fieldObject.name = "SeedInput";
            RectTransform playRect = _playButton.GetComponent<RectTransform>();
            RectTransform fieldRect = fieldObject.GetComponent<RectTransform>();
            fieldRect.anchoredPosition = playRect.anchoredPosition + new Vector2(-384f, 0f);
            Button button = fieldObject.GetComponent<Button>();
            button.onClick.RemoveAllListeners();
            DestroyImmediate(button);
            TextMeshProUGUI text = fieldObject.GetComponentInChildren<TextMeshProUGUI>();
            text.text = string.Empty;
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;
            TMP_InputField input = fieldObject.AddComponent<TMP_InputField>();
            input.textComponent = text;
            input.textViewport = text.rectTransform;
            input.contentType = TMP_InputField.ContentType.IntegerNumber;
            input.characterLimit = 9;
            input.targetGraphic = fieldObject.GetComponent<Image>();
            input.placeholder = CreatePlaceholder(text);
            return input;
        }

        private static TextMeshProUGUI CreatePlaceholder(TextMeshProUGUI text)
        {
            GameObject placeholderObject = Instantiate(text.gameObject, text.transform.parent);
            placeholderObject.name = "Placeholder";
            TextMeshProUGUI placeholder = placeholderObject.GetComponent<TextMeshProUGUI>();
            placeholder.text = SeedPlaceholder;
            placeholder.color = new Color(1f, 1f, 1f, 0.45f);
            placeholder.raycastTarget = false;
            return placeholder;
        }

        private TextMeshProUGUI CreateLastSeedLabel()
        {
            GameObject labelObject = Instantiate(_lastRunLabel.gameObject, _lastRunLabel.transform.parent);
            labelObject.name = "LastSeedLabel";
            RectTransform source = _lastRunLabel.rectTransform;
            RectTransform labelRect = labelObject.GetComponent<RectTransform>();
            labelRect.anchoredPosition = source.anchoredPosition + new Vector2(0f, -36f);
            return labelObject.GetComponent<TextMeshProUGUI>();
        }

        private void ApplyStoredSound()
        {
            bool isSoundEnabled = _save.IsSoundEnabled;
            _soundToggle.SetIsOnWithoutNotify(isSoundEnabled);
            ApplySound(isSoundEnabled);
        }

        private void ShowLastPlayed()
        {
            if (_save.TryGetLastPlayedUtc(out DateTime lastPlayedUtc) == false)
            {
                _lastRunLabel.text = LastRunMissing;
                return;
            }

            _lastRunLabel.text = FormatLastPlayed(lastPlayedUtc);
        }

        private void ShowLastSeed()
        {
            if (_lastSeedLabel == null)
            {
                return;
            }

            int lastSeed;

            if (_save == null || _save.TryGetLastSeed(out lastSeed) == false)
            {
                _lastSeedLabel.text = LastSeedMissing;
                return;
            }

            _lastSeedLabel.text = string.Format(LastSeedFormat, lastSeed);
        }

        private void ShowControls()
        {
            _controlsLabel.text = ControlsHint;
        }

        private static string FormatLastPlayed(DateTime lastPlayedUtc)
        {
            DateTime lastPlayedLocal = lastPlayedUtc.ToUniversalTime().ToLocalTime();
            DateTime nowLocal = DateTime.UtcNow.ToLocalTime();
            int dayCount = (nowLocal.Date - lastPlayedLocal.Date).Days;
            string stamp = lastPlayedLocal.ToString(LastRunStampFormat, CultureInfo.InvariantCulture);
            string text = string.Format(LastRunFormat, stamp);

            if (dayCount == 0)
            {
                return text + LastRunTodaySuffix;
            }

            if (dayCount == 1)
            {
                return text + LastRunYesterdaySuffix;
            }

            return text;
        }

        private void ApplySound(bool isEnabled)
        {
            _audio.SetEnabled(isEnabled);
        }

        private void OnPlayClicked()
        {
            if (_onPlay != null)
            {
                _onPlay.Invoke();
                return;
            }

            PlayPressed?.Invoke();
        }

        private void OnSkinClicked()
        {
            CharacterSkin.Cycle();
        }

        private void OnSoundChanged(bool isEnabled)
        {
            _save.SetIsSoundEnabled(isEnabled);
            ApplySound(isEnabled);
        }
    }
}
