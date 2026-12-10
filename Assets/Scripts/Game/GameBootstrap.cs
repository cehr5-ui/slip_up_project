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
        private bool _hasOpenedMenu;

        private void Boot()
        {
            if (_save != null)
            {
                return;
            }

            Screen.orientation = ScreenOrientation.LandscapeLeft;
            _save = new SaveService();
            _model = new RunModel();
            _input = new GameplayInput();
            _session.Initialize(_model, _save, _input);
            _audio.Initialize(_save);
            _menu.Initialize(_save, _audio, OnPlayPressed);
            _hud.Initialize(_model, _input);
            _result.Initialize(_model);
            _menu.PlayPressed -= OnPlayPressed;
            _menu.PlayPressed += OnPlayPressed;
            _result.AgainPressed -= OnAgainPressed;
            _result.AgainPressed += OnAgainPressed;
            _result.MenuPressed -= OnMenuPressed;
            _result.MenuPressed += OnMenuPressed;
            BindPodiumHud();
        }

        private void Awake()
        {
            Boot();
        }

        private void OnEnable()
        {
            Boot();

            if (_hasOpenedMenu)
            {
                return;
            }

            _session.OpenMenu();
            _hasOpenedMenu = true;
        }

        private void Start()
        {
            if (_hasOpenedMenu)
            {
                return;
            }

            _session.OpenMenu();
            _hasOpenedMenu = true;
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

            UnbindPodiumHud();

            if (_model != null)
            {
                _model.Clear();
                _model = null;
            }

            _save = null;
            _input = null;
            _hasOpenedMenu = false;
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

        private void BindPodiumHud()
        {
            UnbindPodiumHud();
            PodiumHud podiumHud = _session != null ? GetPodiumHud() : null;

            if (podiumHud == null)
            {
                return;
            }

            podiumHud.ResultsPressed += OnPodiumResultsPressed;
        }

        private void UnbindPodiumHud()
        {
            PodiumHud podiumHud = GetPodiumHud();

            if (podiumHud == null)
            {
                return;
            }

            podiumHud.ResultsPressed -= OnPodiumResultsPressed;
        }

        private PodiumHud GetPodiumHud()
        {
            if (_session == null)
            {
                return null;
            }

            return _session.PodiumHud;
        }

        private void OnPodiumResultsPressed()
        {
            _session.ShowResultOverlay();
        }
    }
}

