using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class RetentionSystem : MonoBehaviour
{
    [Header("Runtime")]
    [SerializeField] private bool retentionEnabled = true;
    [SerializeField] private float menuMessageInterval = 7.5f;
    [SerializeField] private float firstAlertDelay = 1.15f;

    private const string OverlayPrefabPath = "Retention/RetentionOverlayCanvas";

    private RetentionSaveStore _store;
    private DailyProtocolManager _dailyProtocols;
    private LoginStreakManager _streaks;
    private SecurityClearanceManager _clearance;
    private RareEventManager _rareEvents;
    private HiddenPersonalityManager _hiddenProfiles;
    private RetentionOverlayView _view;
    private QuizManager _quizManager;
    private PlayerProfileSystem _profileSystem;
    private Coroutine _menuMessageRoutine;
    private Coroutine _launchAlertRoutine;
    private Coroutine _gameplayStatusRoutine;
    private Coroutine _resultReactionRoutine;
    private string _lastRotatingMessage;
    private string _lastGameplayStatus;
    private int _menuMessageIndex;
    private bool _sessionRegistered;

    private void Awake()
    {
        if (!retentionEnabled || PlayerPrefs.GetInt(RetentionSaveStore.EnabledKey, 1) == 0)
        {
            gameObject.SetActive(false);
            return;
        }

        _store = new RetentionSaveStore();
        _dailyProtocols = new DailyProtocolManager(_store);
        _streaks = new LoginStreakManager(_store);
        _clearance = new SecurityClearanceManager(_store);
        _rareEvents = new RareEventManager();
        _hiddenProfiles = new HiddenPersonalityManager(_store, _rareEvents);

        if (!_sessionRegistered)
        {
            _streaks.RegisterSession();
            _sessionRegistered = true;
        }

        EnsureOverlayView();
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
        RetentionEventHub.AlertRaised += OnAlertRaised;
        RetentionEventHub.HiddenProfileUnlocked += OnHiddenProfileUnlocked;
        ConfigureForScene(SceneManager.GetActiveScene());
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        RetentionEventHub.AlertRaised -= OnAlertRaised;
        RetentionEventHub.HiddenProfileUnlocked -= OnHiddenProfileUnlocked;
        DetachQuiz();
        StopMenuMessageRoutine();
        StopGameplayStatusRoutine();
        StopResultReactionRoutine();
    }

    public void DisableRetentionRuntime()
    {
        RetentionSaveStore.SetEnabled(false);

        if (_view != null)
            _view.gameObject.SetActive(false);

        gameObject.SetActive(false);
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        ConfigureForScene(scene);
    }

    private void ConfigureForScene(Scene scene)
    {
        if (_store == null || !_store.IsEnabled)
            return;

        EnsureOverlayView();
        DetachQuiz();
        StopResultReactionRoutine();

        RetentionSessionState state = BuildSessionState();
        bool isMainMenu = IsMainMenuScene(scene);
        bool isQuizScene = !isMainMenu && FindObjectOfType<QuizManager>() != null;

        if (_view != null)
        {
            _view.SetSessionState(state);
            _view.SetMode(isMainMenu ? RetentionSceneMode.MainMenu : (isQuizScene ? RetentionSceneMode.Quiz : RetentionSceneMode.Hidden));
        }

        if (isMainMenu)
        {
            StartMenuMessageRoutine();
            ScheduleLaunchAlert();
            return;
        }

        StopMenuMessageRoutine();

        if (isQuizScene)
            AttachQuiz();
    }

    private RetentionSessionState BuildSessionState()
    {
        RetentionSessionState state = new RetentionSessionState();
        state.dailyProtocol = _dailyProtocols.GetOrCreateTodayProtocol();
        state.streakDays = Mathf.Max(1, _store.LoginStreak);
        state.visitCount = _store.VisitCount;
        state.completedRuns = _store.CompletedRuns;
        state.isNight = _rareEvents.IsNightNow();
        state.clearanceCode = _clearance.BuildClearanceCode();
        state.suspicionIndex = _clearance.BuildSuspicionIndex();
        state.riskCategory = _clearance.BuildRiskCategory(state.suspicionIndex);
        state.memoryLine = BuildMemoryLine();
        return state;
    }

    private string BuildMemoryLine()
    {
        if (!_store.HasCompletedRuns)
            return "Архив пуст. Система готовит первичный профиль.";

        string profile = _store.LastProfileTitle;
        if (!string.IsNullOrEmpty(profile))
            return "Предыдущий профиль пересмотрен: " + profile + ".";

        if (_store.CompletedRuns == 1)
            return "Архив прошлой проверки обновлен.";

        return "Система сравнивает результаты " + _store.CompletedRuns + " проверок.";
    }

    private void AttachQuiz()
    {
        _quizManager = FindObjectOfType<QuizManager>();
        _profileSystem = FindObjectOfType<PlayerProfileSystem>();

        if (_quizManager == null)
            return;

        _quizManager.AnswerSelected += OnAnswerSelected;
        _quizManager.QuizCompleted += OnQuizCompleted;
        StartGameplayStatusRoutine();
    }

    private void DetachQuiz()
    {
        if (_quizManager != null)
        {
            _quizManager.AnswerSelected -= OnAnswerSelected;
            _quizManager.QuizCompleted -= OnQuizCompleted;
            _quizManager = null;
        }

        _profileSystem = null;
        StopGameplayStatusRoutine();
    }

    private void OnAnswerSelected(int questionIndex, int answerIndex)
    {
        RetentionEventHub.RaiseAnswerObserved(questionIndex, answerIndex);

        string alert;
        RetentionAlertType type;
        if (_rareEvents.TryRollAnswerAlert(out alert, out type))
            RetentionEventHub.RaiseAlert(alert, type);
        else if (_view != null)
            _view.SetGameplayStatus("Ответ принят · анализ", false);
    }

    private void OnQuizCompleted()
    {
        RetentionEventHub.RaiseQuizCompleted();

        if (_view != null)
            _view.SetMode(RetentionSceneMode.Result);

        StopGameplayStatusRoutine();

        HiddenPersonalityResult profile = _hiddenProfiles.Roll(_profileSystem);
        string profileTitle = profile.unlocked ? profile.title : BuildDominantProfileMemory();
        _store.RegisterQuizCompleted(profileTitle);

        if (profile.unlocked)
            RetentionEventHub.RaiseHiddenProfileUnlocked(profile);
        else
            RetentionEventHub.RaiseAlert("Система завершила анализ", RetentionAlertType.Normal);

        if (_view != null)
        {
            _view.SetSessionState(BuildSessionState());
            StartResultReactionRoutine(profile);
        }
    }

    private string BuildDominantProfileMemory()
    {
        if (_profileSystem == null)
            return "стандартный корпоративный профиль";

        switch (_profileSystem.GetDominantAxis())
        {
            case PlayerProfileSystem.ProfileAxis.Aggression:
                return "директивный контур";
            case PlayerProfileSystem.ProfileAxis.Stress:
                return "напряженный контур";
            case PlayerProfileSystem.ProfileAxis.Passivity:
                return "выжидательный контур";
            default:
                return "нейтральный контур";
        }
    }

    private void StartMenuMessageRoutine()
    {
        StopMenuMessageRoutine();
        _menuMessageRoutine = StartCoroutine(MenuMessageRoutine());
    }

    private void StopMenuMessageRoutine()
    {
        if (_menuMessageRoutine != null)
        {
            StopCoroutine(_menuMessageRoutine);
            _menuMessageRoutine = null;
        }

        if (_launchAlertRoutine != null)
        {
            StopCoroutine(_launchAlertRoutine);
            _launchAlertRoutine = null;
        }
    }

    private void StartGameplayStatusRoutine()
    {
        StopGameplayStatusRoutine();
        _gameplayStatusRoutine = StartCoroutine(GameplayStatusRoutine());
    }

    private void StopGameplayStatusRoutine()
    {
        if (_gameplayStatusRoutine != null)
        {
            StopCoroutine(_gameplayStatusRoutine);
            _gameplayStatusRoutine = null;
        }
    }

    private void StartResultReactionRoutine(HiddenPersonalityResult profile)
    {
        StopResultReactionRoutine();
        _resultReactionRoutine = StartCoroutine(ResultReactionRoutine(profile));
    }

    private void StopResultReactionRoutine()
    {
        if (_resultReactionRoutine != null)
        {
            StopCoroutine(_resultReactionRoutine);
            _resultReactionRoutine = null;
        }
    }

    private IEnumerator ResultReactionRoutine(HiddenPersonalityResult profile)
    {
        yield return new WaitForSecondsRealtime(2.7f);

        if (_view == null || !_view.IsShowingResult)
        {
            _resultReactionRoutine = null;
            yield break;
        }

        bool rareReaction = profile.unlocked || Random.value < (_rareEvents.IsNightNow() ? 0.2f : 0.1f);
        string message;
        RetentionAlertType type;

        if (profile.unlocked)
        {
            message = "Обнаружен нестандартный паттерн";
            type = RetentionAlertType.Rare;
        }
        else if (rareReaction)
        {
            message = Random.value < 0.5f ? "Архив обновлен" : "Рекомендован повторный протокол";
            type = RetentionAlertType.Rare;
        }
        else
        {
            message = "Профиль внесен в архив наблюдения";
            type = RetentionAlertType.Normal;
        }

        _view.ShowAlert(message, type);
        _resultReactionRoutine = null;
    }

    private IEnumerator GameplayStatusRoutine()
    {
        yield return new WaitForSecondsRealtime(0.35f);

        while (_quizManager != null)
        {
            bool rare;
            string message = PickGameplayStatus(out rare);

            if (message == _lastGameplayStatus)
                message = "Система анализирует ответы";

            _lastGameplayStatus = message;

            if (_view != null)
                _view.SetGameplayStatus(message, rare);

            yield return new WaitForSecondsRealtime(rare ? 5.5f : 7.5f);
        }

        _gameplayStatusRoutine = null;
    }

    private string PickGameplayStatus(out bool rare)
    {
        rare = Random.value < (_rareEvents.IsNightNow() ? 0.12f : 0.055f);
        if (rare)
        {
            string[] rareMessages =
            {
                "Нестандартный паттерн",
                "Скрытый анализ активен",
                "Сигнал архива изменился"
            };

            return rareMessages[Random.Range(0, rareMessages.Length)];
        }

        string[] messages =
        {
            "Наблюдение активно",
            "Система анализирует ответы",
            "Протокол активен",
            "Поведенческий анализ выполняется"
        };

        return messages[Random.Range(0, messages.Length)];
    }

    private IEnumerator MenuMessageRoutine()
    {
        while (true)
        {
            bool rare;
            string message = PickMenuRotationMessage(out rare);

            if (message == _lastRotatingMessage)
                message = _rareEvents.PickSystemMessage(_store.CompletedRuns);

            _lastRotatingMessage = message;

            if (_view != null)
                _view.SetSystemMessage(message, rare);

            yield return new WaitForSecondsRealtime(Mathf.Max(5.5f, menuMessageInterval));
        }
    }

    private string PickMenuRotationMessage(out bool rare)
    {
        _menuMessageIndex++;

        if (_menuMessageIndex % 4 == 0)
        {
            rare = false;
            return BuildMemoryLine();
        }

        rare = Random.value < (_rareEvents.IsNightNow() ? 0.16f : 0.08f);
        return rare ? _rareEvents.PickRareSystemMessage() : _rareEvents.PickSystemMessage(_store.CompletedRuns);
    }

    private void ScheduleLaunchAlert()
    {
        if (_launchAlertRoutine != null)
            StopCoroutine(_launchAlertRoutine);

        _launchAlertRoutine = StartCoroutine(LaunchAlertRoutine());
    }

    private IEnumerator LaunchAlertRoutine()
    {
        yield return new WaitForSecondsRealtime(firstAlertDelay);

        string message;
        RetentionAlertType type;
        if (_rareEvents.TryRollLaunchAlert(out message, out type))
            RetentionEventHub.RaiseAlert(message, type);

        _launchAlertRoutine = null;
    }

    private void OnAlertRaised(string message, RetentionAlertType type)
    {
        if (_view != null)
            _view.ShowAlert(message, type);
    }

    private void OnHiddenProfileUnlocked(HiddenPersonalityResult result)
    {
        if (_view != null)
            _view.ShowHiddenProfile(result);
    }

    private void EnsureOverlayView()
    {
        if (_view != null)
            return;

        RetentionOverlayView existing = FindObjectOfType<RetentionOverlayView>();
        if (existing != null)
        {
            _view = existing;
            DontDestroyOnLoad(_view.gameObject);
            return;
        }

        GameObject prefab = Resources.Load<GameObject>(OverlayPrefabPath);
        GameObject instance;

        if (prefab != null)
            instance = Instantiate(prefab);
        else
            instance = RetentionOverlayViewFallback.Create();

        instance.name = "RetentionOverlayCanvas";
        DontDestroyOnLoad(instance);
        _view = instance.GetComponent<RetentionOverlayView>();
    }

    private static bool IsMainMenuScene(Scene scene)
    {
        return scene.name.ToLowerInvariant().Contains("mainmenu");
    }
}
