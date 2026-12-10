using UnityEngine;
using UnityEngine.UI;

namespace SlipUp
{
    public class ScreenRouter : MonoBehaviour
    {
        [SerializeField] private GameObject _menu;
        [SerializeField] private GameObject _hud;
        [SerializeField] private GameObject _result;

        private PodiumHud _podiumHud;

        internal PodiumHud PodiumHud => _podiumHud;

        internal void Initialize()
        {
            if (_podiumHud != null)
            {
                return;
            }

            Button template = _result.GetComponentInChildren<Button>(true);
            GameObject hudObject = new GameObject("PodiumHud");
            hudObject.transform.SetParent(_result.transform.parent, false);
            _podiumHud = hudObject.AddComponent<PodiumHud>();
            _podiumHud.Build(_result.transform.parent, template);
        }

        internal void Show(RunPhase phase)
        {
            bool isMenu = phase == RunPhase.Menu;
            bool isResult = phase == RunPhase.Result;
            bool isPodium = phase == RunPhase.Podium;
            _menu.SetActive(isMenu);
            _hud.SetActive(isMenu == false && isResult == false && isPodium == false);
            _result.SetActive(isResult);

            if (_podiumHud != null)
            {
                if (isPodium)
                {
                    _podiumHud.Show();
                }
                else
                {
                    _podiumHud.Hide();
                }
            }
        }

        internal void ShowResultOverlay()
        {
            _result.SetActive(true);

            if (_podiumHud != null)
            {
                _podiumHud.Hide();
            }
        }

        private void OnDestroy()
        {
            _podiumHud = null;
        }
    }
}
