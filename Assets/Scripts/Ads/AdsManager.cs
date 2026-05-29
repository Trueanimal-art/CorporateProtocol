using System;
using UnityEngine;

#if !UNITY_WEBGL
using UnityEngine.Advertisements;
#endif

public class AdsManager : MonoBehaviour
#if !UNITY_WEBGL
    , IUnityAdsInitializationListener
    , IUnityAdsLoadListener
    , IUnityAdsShowListener
#endif
{
    public static AdsManager Instance { get; private set; }

    [Header("Common")]
    [SerializeField] private bool testMode = true;

#if !UNITY_WEBGL
    [Header("Unity Ads (Android/iOS)")]
    [SerializeField] private string androidGameId = "6032498";
    [SerializeField] private string iosGameId = "6032499";

    [Header("Placement IDs (Unity Dashboard)")]
    [SerializeField] private string rewardedAndroidPlacementId = "Rewarded_Android";
    [SerializeField] private string rewardedIosPlacementId = "Rewarded_iOS";
    [SerializeField] private string interstitialAndroidPlacementId = "Interstitial_Android";
    [SerializeField] private string interstitialIosPlacementId = "Interstitial_iOS";

    private bool _initialized;

    private Action _onRewardedSuccess;
    private Action _onRewardedFailOrClosed;

    private Action _onInterstitialClosedOrShown;
    private Action _onInterstitialFail;

    private bool _pendingShowRewarded;
    private bool _pendingShowInterstitial;

    private string RewardedPlacementId =>
    #if UNITY_IOS
        rewardedIosPlacementId;
    #else
        rewardedAndroidPlacementId;
    #endif

    private string InterstitialPlacementId =>
    #if UNITY_IOS
        interstitialIosPlacementId;
    #else
        interstitialAndroidPlacementId;
    #endif

    private string GameId =>
    #if UNITY_IOS
        iosGameId;
    #else
        androidGameId;
    #endif
#endif

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void Start()
    {
#if UNITY_EDITOR
        return;
#else
        Initialize();
#endif
    }

    private void Initialize()
    {
#if UNITY_WEBGL
        EnsureYandexBridge();
        return;
#else
        if (_initialized) return;

        Debug.Log($"[AdsManager] Unity Ads Initialize GameId={GameId} testMode={testMode}");
        Advertisement.Initialize(GameId, testMode, this);
#endif
    }

#if UNITY_WEBGL
    private void EnsureYandexBridge()
    {
        if (YandexAdsBridge.Instance != null) return;

        Debug.LogWarning("[AdsManager] WebGL: YandexAdsBridge.Instance == null -> creating runtime instance");
        var go = new GameObject("YandexAdsBridge");
        go.AddComponent<YandexAdsBridge>(); // сам сделает DontDestroyOnLoad
    }
#endif

    // =========================
    // PUBLIC API (ЕДИНЫЙ)
    // =========================

    public void TryShowRewarded(Action onSuccess, Action onFailOrClosed)
    {
#if UNITY_EDITOR
        onSuccess?.Invoke();
        return;

#elif UNITY_WEBGL
        EnsureYandexBridge();

        if (YandexAdsBridge.Instance == null)
        {
            Debug.LogWarning("[AdsManager] WebGL: YandexAdsBridge still null (unexpected)");
            onFailOrClosed?.Invoke();
            return;
        }

        bool started = YandexAdsBridge.Instance.ShowRewarded(
            onSuccess: onSuccess,
            onClosed: onFailOrClosed
        );

        if (!started)
        {
            // если уже “показывается/залипло” — считаем как fail/closed, чтобы UI не зависал
            onFailOrClosed?.Invoke();
        }

        return;

#else
        if (!_initialized)
        {
            Debug.LogWarning("[AdsManager] Rewarded: not initialized");
            onFailOrClosed?.Invoke();
            return;
        }

        _onRewardedSuccess = onSuccess;
        _onRewardedFailOrClosed = onFailOrClosed;

        _pendingShowRewarded = true;
        Advertisement.Load(RewardedPlacementId, this);
#endif
    }

    public void TryShowInterstitial(Action onClosedOrShown = null, Action onFail = null)
    {
#if UNITY_EDITOR
        onClosedOrShown?.Invoke();
        return;

#elif UNITY_WEBGL
        EnsureYandexBridge();

        if (YandexAdsBridge.Instance == null)
        {
            Debug.LogWarning("[AdsManager] WebGL: YandexAdsBridge still null (unexpected)");
            onFail?.Invoke();
            return;
        }

        bool started = YandexAdsBridge.Instance.ShowInterstitial(onClosedOrShown);
        if (!started) onFail?.Invoke();
        return;

#else
        if (!_initialized)
        {
            Debug.LogWarning("[AdsManager] Interstitial: not initialized");
            onFail?.Invoke();
            return;
        }

        _onInterstitialClosedOrShown = onClosedOrShown;
        _onInterstitialFail = onFail;

        _pendingShowInterstitial = true;
        Advertisement.Load(InterstitialPlacementId, this);
#endif
    }

    // =========================
    // WEBGL-friendly: bool результат старта показа
    // =========================
    public bool TryShowInterstitialWithResult(Action onClosedOrShown = null, Action onFail = null)
    {
#if UNITY_EDITOR
        onClosedOrShown?.Invoke();
        return true;

#elif UNITY_WEBGL
        EnsureYandexBridge();

        if (YandexAdsBridge.Instance == null)
        {
            onFail?.Invoke();
            return false;
        }

        bool started = YandexAdsBridge.Instance.ShowInterstitial(onClosedOrShown);
        if (!started) onFail?.Invoke();
        return started;

#else
        TryShowInterstitial(onClosedOrShown, onFail);
        return true;
#endif
    }

    // совместимость
    public void ShowInterstitial() => TryShowInterstitial();
    public void ShowRewarded(Action onSuccess) => TryShowRewarded(onSuccess, null);

#if !UNITY_WEBGL
    // =========================
    // UNITY ADS CALLBACKS
    // =========================
    public void OnInitializationComplete()
    {
        _initialized = true;
        Debug.Log("[AdsManager] Unity Ads Init complete ✅");

        Advertisement.Load(RewardedPlacementId, this);
        Advertisement.Load(InterstitialPlacementId, this);
    }

    public void OnInitializationFailed(UnityAdsInitializationError error, string message)
    {
        _initialized = false;
        Debug.LogError($"[AdsManager] Unity Ads Init failed: {error} - {message}");
    }

    public void OnUnityAdsAdLoaded(string placementId)
    {
        Debug.Log($"[AdsManager] Loaded: {placementId}");

        if (placementId == RewardedPlacementId && _pendingShowRewarded)
        {
            _pendingShowRewarded = false;
            AdAudioController.PauseGameAudioForAd();
            try
            {
                Advertisement.Show(RewardedPlacementId, this);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[AdsManager] Rewarded show exception: {e.Message}");
                AdAudioController.ResumeGameAudioAfterAd();
                _onRewardedFailOrClosed?.Invoke();
                ClearRewardedCallbacks();
            }
            return;
        }

        if (placementId == InterstitialPlacementId && _pendingShowInterstitial)
        {
            _pendingShowInterstitial = false;
            AdAudioController.PauseGameAudioForAd();
            try
            {
                Advertisement.Show(InterstitialPlacementId, this);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[AdsManager] Interstitial show exception: {e.Message}");
                AdAudioController.ResumeGameAudioAfterAd();
                _onInterstitialFail?.Invoke();
                ClearInterstitialCallbacks();
            }
        }
    }

    public void OnUnityAdsFailedToLoad(string placementId, UnityAdsLoadError error, string message)
    {
        Debug.LogWarning($"[AdsManager] Load failed: {placementId} {error} - {message}");

        if (placementId == RewardedPlacementId)
        {
            _pendingShowRewarded = false;
            _onRewardedFailOrClosed?.Invoke();
            ClearRewardedCallbacks();
        }

        if (placementId == InterstitialPlacementId)
        {
            _pendingShowInterstitial = false;
            _onInterstitialFail?.Invoke();
            ClearInterstitialCallbacks();
        }
    }

    public void OnUnityAdsShowFailure(string placementId, UnityAdsShowError error, string message)
    {
        Debug.LogWarning($"[AdsManager] Show failed: {placementId} {error} - {message}");

        if (placementId == RewardedPlacementId)
        {
            AdAudioController.ResumeGameAudioAfterAd();
            _onRewardedFailOrClosed?.Invoke();
            ClearRewardedCallbacks();
        }
        else if (placementId == InterstitialPlacementId)
        {
            AdAudioController.ResumeGameAudioAfterAd();
            _onInterstitialFail?.Invoke();
            ClearInterstitialCallbacks();
        }
    }

    public void OnUnityAdsShowStart(string placementId) { }
    public void OnUnityAdsShowClick(string placementId) { }

    public void OnUnityAdsShowComplete(string placementId, UnityAdsShowCompletionState state)
    {
        Debug.Log($"[AdsManager] Show complete: {placementId} state={state}");

        if (placementId == RewardedPlacementId)
        {
            AdAudioController.ResumeGameAudioAfterAd();

            if (state == UnityAdsShowCompletionState.COMPLETED)
                _onRewardedSuccess?.Invoke();
            else
                _onRewardedFailOrClosed?.Invoke();

            ClearRewardedCallbacks();
            Advertisement.Load(RewardedPlacementId, this);
            return;
        }

        if (placementId == InterstitialPlacementId)
        {
            AdAudioController.ResumeGameAudioAfterAd();
            _onInterstitialClosedOrShown?.Invoke();
            ClearInterstitialCallbacks();
            Advertisement.Load(InterstitialPlacementId, this);
        }
    }

    private void ClearRewardedCallbacks()
    {
        _onRewardedSuccess = null;
        _onRewardedFailOrClosed = null;
    }

    private void ClearInterstitialCallbacks()
    {
        _onInterstitialClosedOrShown = null;
        _onInterstitialFail = null;
    }
#endif
}
