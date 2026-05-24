using UnityEngine;

public static class RetentionBootstrap
{
    private const string SystemPrefabPath = "Retention/RetentionSystem";
    private static bool _spawned;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState()
    {
        _spawned = false;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void EnsureRetentionSystem()
    {
        if (_spawned && Object.FindObjectOfType<RetentionSystem>() != null)
            return;

        if (PlayerPrefs.GetInt(RetentionSaveStore.EnabledKey, 1) == 0)
            return;

        GameObject prefab = Resources.Load<GameObject>(SystemPrefabPath);
        GameObject instance;

        if (prefab != null)
            instance = Object.Instantiate(prefab);
        else
            instance = new GameObject("RetentionSystem", typeof(RetentionSystem));

        instance.name = "RetentionSystem";
        Object.DontDestroyOnLoad(instance);
        _spawned = true;
    }
}
