using System;
using CardGame.App.Input;
using CardGame.App.Play;
using CardGame.App.Presentation;
using CardGame.App.Screens;
using CardGame.App.Tutorial;
using CardGame.App.Ui;
using CardGame.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

namespace CardGame.App
{
    /// <summary>画面一式。同時に表示する画面は1つだけ（＋オーバーレイ）。</summary>
    public sealed class ScreenSet
    {
        public TitleScreen Title { get; set; }
        public SetupScreen Setup { get; set; }
        public MatchScreen Match { get; set; }
        public ResultScreen Result { get; set; }
        public BlindfoldScreen Blindfold { get; set; }
        public PauseMenu Pause { get; set; }
        public ConfirmDialog Confirm { get; set; }

        public void Show(GameObject screen)
        {
            Title.Root.SetActive(Title.Root == screen);
            Setup.Root.SetActive(Setup.Root == screen);
            Match.Root.SetActive(Match.Root == screen);
            Result.Root.SetActive(Result.Root == screen);
            Blindfold.Hide();
            Pause.Close();
            Confirm.Close();
        }
    }

    /// <summary>アプリの根。キャンバス・画面・試合の進行・キー操作をまとめる。</summary>
    public sealed class AppRoot : MonoBehaviour
    {
        private Coroutine _running;
        private Coroutine _tutorialRun;
        private TutorialPanel _tutorialPanel;
        private IRandom _random;
        private GameObject _selectionBeforePause;

        /// <summary>チュートリアル中の進行役（それ以外は null）。</summary>
        public TutorialController Tutorial { get; private set; }

        public AppSettings Settings { get; private set; }
        public PausableClock Clock { get; } = new PausableClock();
        public SymbolSpriteFactory Sprites { get; private set; }
        public GameInput Keys { get; private set; }
        public SfxPlayer Sfx { get; private set; }
        public AnimatedPresentation Presentation { get; private set; }
        public ScreenSet Screens { get; private set; }
        public MatchController Controller { get; private set; }
        public IMatchView CurrentMatch => Controller?.View;
        public MatchConfig LastConfig { get; private set; }
        public MatchResult LastResult { get; private set; }
        public Canvas Canvas { get; private set; }

        public static AppRoot Create(AppSettings settings)
        {
            var go = new GameObject("AppRoot");
            var app = go.AddComponent<AppRoot>();
            app.Initialize(settings ?? new AppSettings());
            return app;
        }

        private void Initialize(AppSettings settings)
        {
            Settings = settings;
            _random = new SeededRandom(settings.Seed ?? Environment.TickCount);
            Sprites = new SymbolSpriteFactory();
            Keys = new GameInput();

            var camera = new GameObject("Camera").AddComponent<Camera>();
            camera.transform.SetParent(transform, false);
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Palette.Background;
            camera.gameObject.AddComponent<AudioListener>();
            Sfx = new SfxPlayer(gameObject.AddComponent<AudioSource>());
            Presentation = new AnimatedPresentation(Sfx, Clock, Settings);

            UiFactory.CreateEventSystem(transform);
            Canvas = UiFactory.CreateCanvas(transform);
            Screens = new ScreenSet
            {
                Title = new TitleScreen(Canvas.transform, ShowSetup, StartTutorial, Application.Quit),
                Setup = new SetupScreen(Canvas.transform, StartMatch, ShowTitle),
                Match = new MatchScreen(Canvas.transform, Sprites),
                Result = new ResultScreen(Canvas.transform, Again, ShowTitle),
                Blindfold = new BlindfoldScreen(Canvas.transform, () => Controller?.ConfirmReady()),
                Pause = new PauseMenu(Canvas.transform, ResumeFromPause, RestartFromPause, AskToTitle),
                Confirm = new ConfirmDialog(Canvas.transform, ConfirmToTitle, CancelToTitle),
            };
            _tutorialPanel = new TutorialPanel(Screens.Match.Root.transform, () => Tutorial?.OnNext(), ShowTitle, ShowTitle, ShowSetup);
            ShowTitle();
        }

        private void Update()
        {
            Clock.Tick(Time.unscaledDeltaTime);
            HandleKeys();
        }

        private void HandleKeys()
        {
            if (Keys.Fullscreen.WasPressedThisFrame())
            {
                Screen.fullScreen = !Screen.fullScreen;
            }
            var inMatch = Screens.Match.Root.activeSelf && Controller != null && Controller.IsRunning;
            if (Tutorial != null && Keys.Pause.WasPressedThisFrame())
            {
                // チュートリアル中の Esc はポーズを開かずにタイトルへ（003 FR-208）
                ShowTitle();
                return;
            }
            if (Keys.Pause.WasPressedThisFrame() && inMatch)
            {
                if (Screens.Confirm.IsOpen)
                {
                    CancelToTitle();
                }
                else if (Screens.Pause.IsOpen)
                {
                    ResumeFromPause();
                }
                else
                {
                    OpenPause();
                }
            }
            if (inMatch && !Clock.Paused)
            {
                if (Keys.BidUp.WasPressedThisFrame())
                {
                    Controller.AdjustBid(1);
                }
                if (Keys.BidDown.WasPressedThisFrame())
                {
                    Controller.AdjustBid(-1);
                }
            }
        }

        /// <summary>席の設定で試合を始める。</summary>
        public void StartMatch(MatchConfig config)
        {
            BeginMatch(config, Settings);
            LastConfig = config;
        }

        /// <summary>練習試合（003）: 固定の盤面と台本どおりの先生で始め、説明の進行役を動かす。</summary>
        public void StartTutorial()
        {
            var settings = new AppSettings
            {
                TimeScale = Settings.TimeScale,
                Seed = Settings.Seed,
                MatchFactory = TutorialScript.CreateMatch,
                CpuFactory = (seat, rng) => new TutorialCpu(seat.Seat),
            };
            BeginMatch(TutorialScript.CreateConfig(), settings);
            Tutorial = new TutorialController(this, _tutorialPanel);
            _tutorialRun = StartCoroutine(Tutorial.Run());
        }

        private void BeginMatch(MatchConfig config, AppSettings settings)
        {
            StopMatch();
            LastResult = null;
            var match = settings.MatchFactory != null ? settings.MatchFactory(config) : Match.Start(config, _random);
            Controller = new MatchController(match, Screens.Match, Clock, settings, _random, Presentation);
            Controller.Finished += OnFinished;
            Controller.BlindfoldRequested += Screens.Blindfold.Show;
            Controller.BlindfoldDismissed += Screens.Blindfold.Hide;
            Screens.Show(Screens.Match.Root);
            _running = StartCoroutine(Controller.Run());
        }

        /// <summary>同じ設定でもう一度。</summary>
        public void Again()
        {
            if (LastConfig != null)
            {
                StartMatch(LastConfig);
            }
        }

        public void ShowTitle()
        {
            StopMatch();
            Screens.Show(Screens.Title.Root);
            Screens.Title.OnShown();
        }

        public void ShowSetup()
        {
            StopMatch();
            Screens.Show(Screens.Setup.Root);
            Screens.Setup.OnShown();
        }

        private void OpenPause()
        {
            _selectionBeforePause = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            Clock.Paused = true;
            Screens.Pause.Open();
        }

        private void ResumeFromPause()
        {
            Screens.Confirm.Close();
            Screens.Pause.Close();
            Clock.Paused = false;
            if (EventSystem.current != null && _selectionBeforePause != null && _selectionBeforePause.activeInHierarchy)
            {
                EventSystem.current.SetSelectedGameObject(_selectionBeforePause);
            }
        }

        private void RestartFromPause() => Again();

        private void AskToTitle() => Screens.Confirm.Open("タイトルに戻りますか？\n対戦の内容は保存されません。");

        private void ConfirmToTitle() => ShowTitle();

        private void CancelToTitle()
        {
            Screens.Confirm.Close();
            Screens.Pause.FocusToTitle();
        }

        private void OnFinished(MatchResult result)
        {
            LastResult = result;
            Screens.Result.Show(result);
            Screens.Show(Screens.Result.Root);
        }

        private void StopMatch()
        {
            if (Tutorial != null)
            {
                Tutorial.Stop();
                if (_tutorialRun != null)
                {
                    StopCoroutine(_tutorialRun);
                    _tutorialRun = null;
                }
                Tutorial = null;
            }
            if (Controller != null)
            {
                Controller.Finished -= OnFinished;
                Controller.BlindfoldRequested -= Screens.Blindfold.Show;
                Controller.BlindfoldDismissed -= Screens.Blindfold.Hide;
                Controller.Stop();
            }
            if (_running != null)
            {
                StopCoroutine(_running);
                _running = null;
            }
            Clock.Paused = false;
            Presentation?.Reset();
        }

        private void OnDestroy()
        {
            StopMatch();
            Sprites?.Dispose();
            Keys?.Dispose();
            Sfx?.Dispose();
        }
    }

    /// <summary>シーン読み込み後にアプリを起動する（PlayMode テストのシーンでは起動しない）。</summary>
    public static class AppBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void OnSceneLoaded()
        {
            if (!ShouldAutoStart(SceneManager.GetActiveScene().name) || UnityEngine.Object.FindAnyObjectByType<AppRoot>() != null)
            {
                return;
            }
            AppRoot.Create(new AppSettings());
        }

        public static bool ShouldAutoStart(string sceneName) => !sceneName.StartsWith("InitTestScene", StringComparison.Ordinal);
    }
}
