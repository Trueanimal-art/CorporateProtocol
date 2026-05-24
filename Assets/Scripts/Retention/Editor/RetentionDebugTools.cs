using System;
using UnityEditor;
using UnityEngine;

public static class RetentionDebugTools
{
    [MenuItem("WorkForUncle/Retention/Debug/Simulate New Day")]
    public static void SimulateNewDay()
    {
        string yesterday = DateTime.Now.AddDays(-1).ToString("yyyyMMdd");
        PlayerPrefs.SetString("Retention.LastLoginDate", yesterday);
        PlayerPrefs.SetString("Retention.LastDailyProtocolDate", yesterday);
        PlayerPrefs.Save();
        Debug.Log("[RetentionDebugTools] Next play session will behave like a new day.");
    }

    [MenuItem("WorkForUncle/Retention/Debug/Force Night Hour")]
    public static void ForceNightHour()
    {
        PlayerPrefs.SetInt(RareEventManager.DebugHourKey, 23);
        PlayerPrefs.Save();
        Debug.Log("[RetentionDebugTools] Debug hour set to 23:00.");
    }

    [MenuItem("WorkForUncle/Retention/Debug/Clear Debug Hour")]
    public static void ClearDebugHour()
    {
        PlayerPrefs.DeleteKey(RareEventManager.DebugHourKey);
        PlayerPrefs.Save();
        Debug.Log("[RetentionDebugTools] Debug hour cleared.");
    }

    [MenuItem("WorkForUncle/Retention/Debug/Force Next Anomaly")]
    public static void ForceNextAnomaly()
    {
        PlayerPrefs.SetInt(RareEventManager.DebugForceNextAnomalyKey, 1);
        PlayerPrefs.Save();
        Debug.Log("[RetentionDebugTools] Next quiz answer will trigger an anomaly alert.");
    }

    [MenuItem("WorkForUncle/Retention/Debug/Force Hidden Profile")]
    public static void ForceHiddenProfile()
    {
        PlayerPrefs.SetInt(HiddenPersonalityManager.DebugForceProfileKey, 1);
        PlayerPrefs.Save();
        Debug.Log("[RetentionDebugTools] Next quiz completion will unlock a rare hidden profile.");
    }

    [MenuItem("WorkForUncle/Retention/Debug/Force Ultra Hidden Profile")]
    public static void ForceUltraHiddenProfile()
    {
        PlayerPrefs.SetInt(HiddenPersonalityManager.DebugForceProfileKey, 2);
        PlayerPrefs.Save();
        Debug.Log("[RetentionDebugTools] Next quiz completion will unlock an ultra rare hidden profile.");
    }

    [MenuItem("WorkForUncle/Retention/Debug/Enable Retention")]
    public static void EnableRetention()
    {
        RetentionSaveStore.SetEnabled(true);
        Debug.Log("[RetentionDebugTools] Retention systems enabled.");
    }

    [MenuItem("WorkForUncle/Retention/Debug/Disable Retention")]
    public static void DisableRetention()
    {
        RetentionSaveStore.SetEnabled(false);
        Debug.Log("[RetentionDebugTools] Retention systems disabled.");
    }

    [MenuItem("WorkForUncle/Retention/Debug/Reset Retention Saves")]
    public static void ResetRetentionSaves()
    {
        string[] keys =
        {
            RetentionSaveStore.EnabledKey,
            "Retention.LastLoginDate",
            "Retention.LoginStreak",
            "Retention.VisitCount",
            "Retention.CompletedRuns",
            "Retention.LastDailyProtocolDate",
            "Retention.DailyProtocolId",
            "Retention.PreviousDailyProtocolId",
            "Retention.LastProfileTitle",
            "Retention.LastSessionTicks",
            RareEventManager.DebugHourKey,
            RareEventManager.DebugForceNextAnomalyKey,
            HiddenPersonalityManager.DebugForceProfileKey
        };

        for (int i = 0; i < keys.Length; i++)
            PlayerPrefs.DeleteKey(keys[i]);

        PlayerPrefs.Save();
        Debug.Log("[RetentionDebugTools] Retention PlayerPrefs cleared.");
    }
}
