using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SlipUp
{
    public class PodiumHud : MonoBehaviour
    {
        private const string ResultsLabel = "Итоги";
        private const float ButtonWidth = 220f;
        private const float ButtonHeight = 72f;
        private const float SideOffset = 48f;

        internal event Action ResultsPressed;

        private Button _resultsButton;

        internal void Build(Transform canvas, Button template)
        {
            GameObject buttonObject = Instantiate(template.gameObject, canvas);
            buttonObject.name = "PodiumResultsButton";
            RectTransform rect = buttonObject.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 0.5f);
            rect.anchorMax = new Vector2(0f, 0.5f);
            rect.pivot = new Vector2(0f, 0.5f);
            rect.sizeDelta = new Vector2(ButtonWidth, ButtonHeight);
            rect.anchoredPosition = new Vector2(SideOffset, 0f);
            TextMeshProUGUI label = buttonObject.GetComponentInChildren<TextMeshProUGUI>();
            label.text = ResultsLabel;
            _resultsButton = buttonObject.GetComponent<Button>();
            _resultsButton.onClick.RemoveAllListeners();
            _resultsButton.onClick.AddListener(OnResultsClicked);
            UiStyle.StyleButton(_resultsButton, UiStyle.Menu);
            Hide();
        }

        internal void Show()
        {
            if (_resultsButton != null)
            {
                _resultsButton.gameObject.SetActive(true);
            }
        }

        internal void Hide()
        {
            if (_resultsButton != null)
            {
                _resultsButton.gameObject.SetActive(false);
            }
        }

        private void OnDestroy()
        {
            if (_resultsButton != null)
            {
                _resultsButton.onClick.RemoveListener(OnResultsClicked);
            }

            ResultsPressed = null;
            _resultsButton = null;
        }

        private void OnResultsClicked()
        {
            ResultsPressed?.Invoke();
        }
    }
}
