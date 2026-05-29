using System;
using System.Collections;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.SceneManagement;

public class YandexSdkBridge : MonoBehaviour
{
    public const string LanguagePrefsKey = "YandexGames.Language";

    public static YandexSdkBridge Instance { get; private set; }
    public static string CurrentLanguage { get; private set; } = "ru";

#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")] private static extern int YG_GetPreferredLanguageCode();
    [DllImport("__Internal")] private static extern void YG_RequestSdkLanguage();
    [DllImport("__Internal")] private static extern void YG_LoadingReady();
    [DllImport("__Internal")] private static extern void YG_GameplayStart();
    [DllImport("__Internal")] private static extern void YG_GameplayStop();
#endif

    private bool _loadingReadySent;
    private bool _gameplayStarted;
    private bool _sceneAllowsGameplay;
    private bool _blockedByMenu;
    private bool _blockedByPause;
    private bool _blockedByFocus;
    private bool _blockedByAd;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void EnsureExistsBeforeSceneLoad()
    {
        EnsureExists();
    }

    public static YandexSdkBridge EnsureExists()
    {
        if (Instance != null)
            return Instance;

        var go = new GameObject("YandexSdkBridge");
        return go.AddComponent<YandexSdkBridge>();
    }

    public static void NotifyAdStarted()
    {
        EnsureExists().SetAdBlocked(true);
    }

    public static void NotifyAdFinished()
    {
        EnsureExists().SetAdBlocked(false);
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        gameObject.name = "YandexSdkBridge";
        DontDestroyOnLoad(gameObject);

        ApplyLanguageCode(GetInitialLanguageCode(), "initial");
        RequestSdkLanguage();
    }

    private IEnumerator Start()
    {
        yield return null;
        yield return new WaitForEndOfFrame();

        NotifyLoadingReady();
        RefreshSceneState(SceneManager.GetActiveScene());
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        _blockedByFocus = !hasFocus;
        EvaluateGameplayState();
    }

    private void OnApplicationPause(bool pauseStatus)
    {
        _blockedByPause = pauseStatus;
        EvaluateGameplayState();
    }

    public void OnSdkLanguageReceived(string language)
    {
        ApplyLanguage(language, "sdk");
    }

    public void OnBrowserGameplayStop()
    {
        _blockedByFocus = true;
        EvaluateGameplayState();
    }

    public void OnBrowserGameplayStart()
    {
        _blockedByFocus = false;
        _blockedByPause = false;
        EvaluateGameplayState();
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        StartCoroutine(RefreshSceneStateNextFrame(scene));
    }

    private IEnumerator RefreshSceneStateNextFrame(Scene scene)
    {
        yield return null;
        RefreshSceneState(scene);
    }

    private void RefreshSceneState(Scene scene)
    {
        _blockedByMenu = IsMainMenuScene(scene);
        _sceneAllowsGameplay = IsGameplayScene(scene);
        EvaluateGameplayState();
    }

    private static bool IsMainMenuScene(Scene scene)
    {
        return string.Equals(scene.name, "MainMenu", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsGameplayScene(Scene scene)
    {
        return string.Equals(scene.name, "Game", StringComparison.OrdinalIgnoreCase)
               || string.Equals(scene.name, "GameSecret", StringComparison.OrdinalIgnoreCase)
               || string.Equals(scene.name, "Game Secret", StringComparison.OrdinalIgnoreCase);
    }

    private void SetAdBlocked(bool blocked)
    {
        if (_blockedByAd == blocked)
            return;

        _blockedByAd = blocked;
        EvaluateGameplayState();
    }

    private void EvaluateGameplayState()
    {
        bool shouldStart = _sceneAllowsGameplay && !_blockedByMenu && !_blockedByPause && !_blockedByFocus && !_blockedByAd;
        if (shouldStart == _gameplayStarted)
            return;

        _gameplayStarted = shouldStart;

        if (shouldStart)
            GameplayStart();
        else
            GameplayStop();
    }

    private void NotifyLoadingReady()
    {
        if (_loadingReadySent)
            return;

        _loadingReadySent = true;

#if UNITY_WEBGL && !UNITY_EDITOR
        try
        {
            YG_LoadingReady();
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[YandexSdkBridge] LoadingAPI.ready skipped: {e.Message}");
        }
#else
        Debug.Log("[YandexSdkBridge] LoadingAPI.ready skipped outside WebGL");
#endif
    }

    private static void GameplayStart()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        try
        {
            YG_GameplayStart();
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[YandexSdkBridge] GameplayAPI.start skipped: {e.Message}");
        }
#endif
    }

    private static void GameplayStop()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        try
        {
            YG_GameplayStop();
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[YandexSdkBridge] GameplayAPI.stop skipped: {e.Message}");
        }
#endif
    }

    private static int GetInitialLanguageCode()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        try
        {
            return YG_GetPreferredLanguageCode();
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[YandexSdkBridge] SDK language unavailable: {e.Message}");
        }
#endif
        return SystemLanguageToCode(Application.systemLanguage);
    }

    private static void RequestSdkLanguage()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        try
        {
            YG_RequestSdkLanguage();
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[YandexSdkBridge] SDK language request skipped: {e.Message}");
        }
#endif
    }

    private static void ApplyLanguageCode(int languageCode, string source)
    {
        ApplyLanguage(languageCode == 0 ? "ru" : "en", source);
    }

    private static void ApplyLanguage(string language, string source)
    {
        string normalized = NormalizeLanguage(language);
        if (CurrentLanguage == normalized && PlayerPrefs.GetString(LanguagePrefsKey, "") == normalized)
            return;

        CurrentLanguage = normalized;
        PlayerPrefs.SetString(LanguagePrefsKey, CurrentLanguage);
        PlayerPrefs.Save();
        Debug.Log($"[YandexSdkBridge] Language set to {CurrentLanguage} ({source})");
    }

    private static string NormalizeLanguage(string language)
    {
        string raw = (language ?? string.Empty).Trim().ToLowerInvariant();
        string primary = raw.Split('-', '_')[0];

        switch (primary)
        {
            case "ru":
            case "be":
            case "uk":
            case "kk":
            case "uz":
                return "ru";
            default:
                return "en";
        }
    }

    private static int SystemLanguageToCode(SystemLanguage language)
    {
        switch (language)
        {
            case SystemLanguage.Russian:
            case SystemLanguage.Belarusian:
            case SystemLanguage.Ukrainian:
                return 0;
            default:
                return 1;
        }
    }
}
