using UnityEngine;

namespace SlipUp
{
    [DefaultExecutionOrder(-100)]
    public class GameBootstrap : MonoBehaviour
    {
        [SerializeField] private RunSession _session;
        [SerializeField] private AudioService _audio;
        [SerializeField] private MainMenuView _menu;
        [SerializeField] private HudView _hud;
        [SerializeField] private ResultView _result;

        private SaveService _save;
        private RunModel _model;
        private GameplayInput _input;

        private void Awake()
        {
            Screen.orientation = ScreenOrientation.LandscapeLeft;

            if (GetComponent<FxPool>() == null)
            {
                gameObject.AddComponent<FxPool>();
            }

            _save = new SaveService();
            _model = new RunModel();
            _input = new GameplayInput();
            _audio.Initialize(_save);
            _menu.Initialize(_save, _audio, OnPlayPressed);
            _hud.Initialize(_model, _input);
            _result.Initialize(_model);
            _session.Initialize(_model, _save, _input);
            _menu.PlayPressed += OnPlayPressed;
            _result.AgainPressed += OnAgainPressed;
            _result.MenuPressed += OnMenuPressed;
        }

        private void Start()
        {
            _session.OpenMenu();
        }

        private void OnDestroy()
        {
            if (_menu != null)
            {
                _menu.PlayPressed -= OnPlayPressed;
            }

            if (_result != null)
            {
                _result.AgainPressed -= OnAgainPressed;
                _result.MenuPressed -= OnMenuPressed;
            }

            if (_model != null)
            {
                _model.Clear();
                _model = null;
            }

            _save = null;
            _input = null;
        }

        private void OnPlayPressed()
        {
            _session.Play(_menu.ReadSeed());
        }

        private void OnAgainPressed()
        {
            int seed = _model.Seed;

            if (seed <= 0 && _save != null)
            {
                _save.TryGetLastSeed(out seed);
            }

            _session.Play(seed);
        }

        private void OnMenuPressed()
        {
            _session.OpenMenu();
        }
    }
}
