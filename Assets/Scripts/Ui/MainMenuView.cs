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
        private const string DifficultyTitle = "Сложность ботов";
        private const string EasyLabel = "Легко";
        private const string MediumLabel = "Нормально";
        private const string HardLabel = "Сложно";
        private const int SeedCharacterLimit = 9;
        private const float SeedFieldOffsetX = -384f;
        private const float DifficultyOffsetY = 118f;
        private const float DifficultySpacingX = 216f;
        private const float SkinPreviewOffsetX = 268f;
        private const float SkinPreviewSize = 72f;

        internal event Action PlayPressed;

        [SerializeField] private Button _playButton;
        [SerializeField] private Toggle _soundToggle;
        [SerializeField] private TextMeshProUGUI _lastRunLabel;
        [SerializeField] private TextMeshProUGUI _controlsLabel;
        [SerializeField] private AudioService _audio;

        private SaveService _save;
        private Button _skinButton;
        private Image _skinPreview;
        private TextMeshProUGUI _skinNameLabel;
        private TMP_InputField _seedInput;
        private TextMeshProUGUI _lastSeedLabel;
        private TextMeshProUGUI _difficultyLabel;
        private Button _easyButton;
        private Button _mediumButton;
        private Button _hardButton;
        private BotDifficulty _selectedDifficulty = BotDifficulty.Medium;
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
            ApplyStoredDifficulty();
        }

        internal int ReadSeed()
        {
            if (_seedInput == null)
            {
                return 0;
            }

            if (_seedInput.isFocused)
            {
                _seedInput.DeactivateInputField();
            }

            string text = _seedInput.text;

            if (string.IsNullOrWhiteSpace(text) && _seedInput.textComponent != null)
            {
                text = _seedInput.textComponent.text;
            }

            if (string.IsNullOrWhiteSpace(text))
            {
                return 0;
            }

            return ParseSeed(text);
        }

        private void Awake()
        {
            _skinButton = CreateSkinButton();
            CreateSkinPreview();
            _seedInput = CreateSeedInput();
            _lastSeedLabel = CreateLastSeedLabel();
            _difficultyLabel = CreateDifficultyLabel();
            _easyButton = CreateDifficultyButton(EasyLabel, -DifficultySpacingX);
            _mediumButton = CreateDifficultyButton(MediumLabel, 0f);
            _hardButton = CreateDifficultyButton(HardLabel, DifficultySpacingX);
            StyleMenu();
        }

        private void StyleMenu()
        {
            Image panel = GetComponent<Image>();
            UiStyle.StylePanel(panel);
            UiStyle.StyleButton(_playButton, UiStyle.Play);
            UiStyle.StyleButton(_skinButton, UiStyle.Skin);
            RefreshSkinPreview();
            UiStyle.StyleField(_seedInput != null ? _seedInput.targetGraphic as Image : null);
            UiStyle.StyleLabel(_lastRunLabel, UiStyle.Muted, 26f, FontStyles.Normal);
            UiStyle.StyleLabel(_lastSeedLabel, UiStyle.Seed, 26f, FontStyles.Normal);
            UiStyle.StyleLabel(_difficultyLabel, UiStyle.Label, 24f, FontStyles.Bold);
            UiStyle.StyleLabel(_controlsLabel, UiStyle.Muted, 22f, FontStyles.Normal, true);
            RefreshDifficultyButtons();

            TextMeshProUGUI seedText = _seedInput != null ? _seedInput.textComponent as TextMeshProUGUI : null;

            if (seedText != null)
            {
                UiStyle.StyleLabel(seedText, Color.white, 30f, FontStyles.Bold);
            }
        }

        private void OnEnable()
        {
            _playButton.onClick.RemoveListener(OnPlayClicked);
            _playButton.onClick.AddListener(OnPlayClicked);
            _skinButton.onClick.RemoveListener(OnSkinClicked);
            _skinButton.onClick.AddListener(OnSkinClicked);
            CharacterSkin.PaletteChanged -= OnPaletteChanged;
            CharacterSkin.PaletteChanged += OnPaletteChanged;
            RefreshSkinPreview();
            _easyButton.onClick.RemoveListener(OnEasyClicked);
            _easyButton.onClick.AddListener(OnEasyClicked);
            _mediumButton.onClick.RemoveListener(OnMediumClicked);
            _mediumButton.onClick.AddListener(OnMediumClicked);
            _hardButton.onClick.RemoveListener(OnHardClicked);
            _hardButton.onClick.AddListener(OnHardClicked);
            _soundToggle.onValueChanged.AddListener(OnSoundChanged);
            ShowControls();

            if (_save != null)
            {
                ApplyStoredSound();
                ShowLastPlayed();
                ShowLastSeed();
                ApplyStoredDifficulty();
            }
        }

        private void OnDisable()
        {
            _playButton.onClick.RemoveListener(OnPlayClicked);
            _skinButton.onClick.RemoveListener(OnSkinClicked);
            CharacterSkin.PaletteChanged -= OnPaletteChanged;
            _easyButton.onClick.RemoveListener(OnEasyClicked);
            _mediumButton.onClick.RemoveListener(OnMediumClicked);
            _hardButton.onClick.RemoveListener(OnHardClicked);
            _soundToggle.onValueChanged.RemoveListener(OnSoundChanged);
        }

        private void OnDestroy()
        {
            PlayPressed = null;
            _onPlay = null;
            _save = null;
            _controlsLabel = null;
            _audio = null;
            CharacterSkin.PaletteChanged -= OnPaletteChanged;
            _skinButton = null;
            _skinPreview = null;
            _skinNameLabel = null;
            _seedInput = null;
            _lastSeedLabel = null;
            _difficultyLabel = null;
            _easyButton = null;
            _mediumButton = null;
            _hardButton = null;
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

        private void CreateSkinPreview()
        {
            RectTransform skinRect = _skinButton.GetComponent<RectTransform>();
            GameObject previewObject = new GameObject("SkinPreview");
            previewObject.layer = _skinButton.gameObject.layer;
            RectTransform previewRect = previewObject.AddComponent<RectTransform>();
            previewRect.SetParent(skinRect.parent, false);
            previewRect.anchorMin = skinRect.anchorMin;
            previewRect.anchorMax = skinRect.anchorMax;
            previewRect.pivot = skinRect.pivot;
            previewRect.sizeDelta = new Vector2(SkinPreviewSize, SkinPreviewSize);
            previewRect.anchoredPosition = skinRect.anchoredPosition + new Vector2(SkinPreviewOffsetX, 0f);
            _skinPreview = previewObject.AddComponent<Image>();
            _skinPreview.raycastTarget = false;
            GameObject nameObject = Instantiate(_lastRunLabel.gameObject, skinRect.parent);
            nameObject.name = "SkinNameLabel";
            RectTransform nameRect = nameObject.GetComponent<RectTransform>();
            nameRect.anchorMin = skinRect.anchorMin;
            nameRect.anchorMax = skinRect.anchorMax;
            nameRect.pivot = skinRect.pivot;
            nameRect.sizeDelta = new Vector2(200f, 40f);
            nameRect.anchoredPosition = previewRect.anchoredPosition + new Vector2(0f, -56f);
            _skinNameLabel = nameObject.GetComponent<TextMeshProUGUI>();
            _skinNameLabel.alignment = TextAlignmentOptions.Center;
        }

        private void RefreshSkinPreview()
        {
            if (_skinPreview != null)
            {
                UiStyle.StyleField(_skinPreview);
                _skinPreview.color = CharacterSkin.SelectedColor;
            }

            if (_skinNameLabel != null)
            {
                _skinNameLabel.text = CharacterSkin.SelectedName;
                UiStyle.StyleLabel(_skinNameLabel, Color.white, 26f, FontStyles.Bold);
            }
        }

        private TMP_InputField CreateSeedInput()
        {
            RectTransform playRect = _playButton.GetComponent<RectTransform>();
            GameObject fieldObject = new GameObject("SeedInput");
            fieldObject.layer = _playButton.gameObject.layer;
            RectTransform fieldRect = fieldObject.AddComponent<RectTransform>();
            fieldRect.SetParent(playRect.parent, false);
            fieldRect.anchorMin = playRect.anchorMin;
            fieldRect.anchorMax = playRect.anchorMax;
            fieldRect.pivot = playRect.pivot;
            fieldRect.sizeDelta = playRect.sizeDelta;
            fieldRect.anchoredPosition = playRect.anchoredPosition + new Vector2(SeedFieldOffsetX, 0f);
            fieldObject.SetActive(false);
            Image background = fieldObject.AddComponent<Image>();
            background.raycastTarget = true;
            RectTransform viewportRect = CreateSeedViewport(fieldRect);
            TextMeshProUGUI text = CreateSeedLabel("Text", viewportRect, Color.white, string.Empty);
            TextMeshProUGUI placeholder = CreateSeedLabel("Placeholder", viewportRect, new Color(1f, 1f, 1f, 0.45f), SeedPlaceholder);
            TMP_InputField input = fieldObject.AddComponent<TMP_InputField>();
            input.targetGraphic = background;
            input.textViewport = viewportRect;
            input.textComponent = text;
            input.placeholder = placeholder;
            input.contentType = TMP_InputField.ContentType.IntegerNumber;
            input.lineType = TMP_InputField.LineType.SingleLine;
            input.characterLimit = SeedCharacterLimit;
            input.caretWidth = 2;
            input.richText = false;
            fieldObject.SetActive(true);
            return input;
        }

        private static RectTransform CreateSeedViewport(RectTransform parent)
        {
            GameObject viewportObject = new GameObject("Text Area");
            viewportObject.layer = parent.gameObject.layer;
            RectTransform viewportRect = viewportObject.AddComponent<RectTransform>();
            viewportRect.SetParent(parent, false);
            viewportRect.anchorMin = Vector2.zero;
            viewportRect.anchorMax = Vector2.one;
            viewportRect.offsetMin = new Vector2(16f, 8f);
            viewportRect.offsetMax = new Vector2(-16f, -8f);
            viewportObject.AddComponent<RectMask2D>();
            return viewportRect;
        }

        private TextMeshProUGUI CreateSeedLabel(string name, RectTransform parent, Color color, string text)
        {
            GameObject labelObject = new GameObject(name);
            labelObject.layer = parent.gameObject.layer;
            RectTransform labelRect = labelObject.AddComponent<RectTransform>();
            labelRect.SetParent(parent, false);
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;
            TextMeshProUGUI label = labelObject.AddComponent<TextMeshProUGUI>();
            label.font = _lastRunLabel.font;
            label.fontSize = 30f;
            label.fontStyle = FontStyles.Bold;
            label.alignment = TextAlignmentOptions.Center;
            label.color = color;
            label.text = text;
            label.raycastTarget = false;
            return label;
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

        private TextMeshProUGUI CreateDifficultyLabel()
        {
            GameObject labelObject = Instantiate(_lastRunLabel.gameObject, _playButton.transform.parent);
            labelObject.name = "DifficultyLabel";
            RectTransform playRect = _playButton.GetComponent<RectTransform>();
            RectTransform labelRect = labelObject.GetComponent<RectTransform>();
            labelRect.anchorMin = playRect.anchorMin;
            labelRect.anchorMax = playRect.anchorMax;
            labelRect.pivot = playRect.pivot;
            labelRect.sizeDelta = new Vector2(520f, 40f);
            labelRect.anchoredPosition = playRect.anchoredPosition + new Vector2(0f, DifficultyOffsetY + 52f);
            TextMeshProUGUI label = labelObject.GetComponent<TextMeshProUGUI>();
            label.text = DifficultyTitle;
            label.alignment = TextAlignmentOptions.Center;
            return label;
        }

        private Button CreateDifficultyButton(string text, float offsetX)
        {
            GameObject buttonObject = Instantiate(_playButton.gameObject, _playButton.transform.parent);
            buttonObject.name = text + "Button";
            RectTransform playRect = _playButton.GetComponent<RectTransform>();
            RectTransform buttonRect = buttonObject.GetComponent<RectTransform>();
            buttonRect.sizeDelta = new Vector2(playRect.sizeDelta.x * 0.62f, playRect.sizeDelta.y * 0.72f);
            buttonRect.anchoredPosition = playRect.anchoredPosition + new Vector2(offsetX, DifficultyOffsetY);
            TextMeshProUGUI label = buttonObject.GetComponentInChildren<TextMeshProUGUI>();
            label.text = text;
            Button button = buttonObject.GetComponent<Button>();
            button.onClick.RemoveAllListeners();
            return button;
        }

        private void ApplyStoredDifficulty()
        {
            if (_save == null)
            {
                return;
            }

            _selectedDifficulty = _save.BotDifficulty;
            RefreshDifficultyButtons();
        }

        private void RefreshDifficultyButtons()
        {
            StyleDifficultyButton(_easyButton, UiStyle.Easy, _selectedDifficulty == BotDifficulty.Easy);
            StyleDifficultyButton(_mediumButton, UiStyle.Medium, _selectedDifficulty == BotDifficulty.Medium);
            StyleDifficultyButton(_hardButton, UiStyle.Hard, _selectedDifficulty == BotDifficulty.Hard);
        }

        private static void StyleDifficultyButton(Button button, Color color, bool isSelected)
        {
            if (button == null)
            {
                return;
            }

            Color fill = isSelected ? color : new Color(color.r * 0.45f, color.g * 0.45f, color.b * 0.45f, 1f);
            UiStyle.StyleButton(button, fill);
            TextMeshProUGUI label = button.GetComponentInChildren<TextMeshProUGUI>();
            UiStyle.StyleLabel(label, Color.white, isSelected ? 28f : 24f, FontStyles.Bold);
        }

        private void SelectDifficulty(BotDifficulty difficulty)
        {
            _selectedDifficulty = difficulty;

            if (_save != null)
            {
                _save.SetBotDifficulty(difficulty);
            }

            RefreshDifficultyButtons();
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

        private static int ParseSeed(string text)
        {
            int seed = 0;
            bool hasDigit = false;

            for (int i = 0; i < text.Length; i++)
            {
                char character = text[i];

                if (character < '0' || character > '9')
                {
                    continue;
                }

                hasDigit = true;
                int next = seed * 10 + (character - '0');

                if (next < seed)
                {
                    return 0;
                }

                seed = next;
            }

            return hasDigit ? seed : 0;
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

        private void OnPaletteChanged()
        {
            RefreshSkinPreview();
        }

        private void OnEasyClicked()
        {
            SelectDifficulty(BotDifficulty.Easy);
        }

        private void OnMediumClicked()
        {
            SelectDifficulty(BotDifficulty.Medium);
        }

        private void OnHardClicked()
        {
            SelectDifficulty(BotDifficulty.Hard);
        }

        private void OnSoundChanged(bool isEnabled)
        {
            _save.SetIsSoundEnabled(isEnabled);
            ApplySound(isEnabled);
        }
    }
}
