using UnityEngine;
using UnityEngine.Advertisements;

public class AdsInitializer : MonoBehaviour, IUnityAdsInitializationListener
{
    [Header("Unity Ads Game IDs")]
    [SerializeField] private string androidGameId = "6032498";
    [SerializeField] private string iosGameId = "6032499";

    [Header("Config")]
    [SerializeField] private bool testMode = true;

    private bool _isInitialized;

    private void Awake()
    {
        DontDestroyOnLoad(gameObject);
        InitializeAds();
    }

    public void InitializeAds()
    {
        if (_isInitialized) return;

        string gameId = GetGameIdForCurrentPlatform();
        if (string.IsNullOrEmpty(gameId))
        {
            Debug.LogWarning("AdsInitializer: Unsupported platform for Unity Ads init.");
            return;
        }

        Advertisement.Initialize(gameId, testMode, this);
    }

    private string GetGameIdForCurrentPlatform()
    {
        // В Editor обычно тестим под Android, чтобы не страдать
        if (Application.platform == RuntimePlatform.IPhonePlayer) return iosGameId;
        if (Application.platform == RuntimePlatform.Android) return androidGameId;

#if UNITY_EDITOR
        return androidGameId;
#else
        return null;
#endif
    }

    public void OnInitializationComplete()
    {
        _isInitialized = true;
        Debug.Log("Unity Ads initialized ✅");
    }

    public void OnInitializationFailed(UnityAdsInitializationError error, string message)
    {
        Debug.LogError($"Unity Ads init failed: {error} - {message}");
    }
}
