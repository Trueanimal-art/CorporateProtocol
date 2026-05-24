using System;
using UnityEngine;

public sealed class RetentionSaveStore
{
    public const string EnabledKey = "Retention.Enabled";

    private const string LastLoginDateKey = "Retention.LastLoginDate";
    private const string LoginStreakKey = "Retention.LoginStreak";
    private const string VisitCountKey = "Retention.VisitCount";
    private const string CompletedRunsKey = "Retention.CompletedRuns";
    private const string LastDailyProtocolDateKey = "Retention.LastDailyProtocolDate";
    private const string DailyProtocolIdKey = "Retention.DailyProtocolId";
    private const string PreviousDailyProtocolIdKey = "Retention.PreviousDailyProtocolId";
    private const string LastProfileTitleKey = "Retention.LastProfileTitle";
    private const string LastSessionTicksKey = "Retention.LastSessionTicks";

    public bool IsEnabled
    {
        get { return PlayerPrefs.GetInt(EnabledKey, 1) == 1; }
    }

    public string TodayKey
    {
        get { return DateTime.Now.ToString("yyyyMMdd"); }
    }

    public string YesterdayKey
    {
        get { return DateTime.Now.AddDays(-1).ToString("yyyyMMdd"); }
    }

    public int LoginStreak
    {
        get { return PlayerPrefs.GetInt(LoginStreakKey, 0); }
        private set { PlayerPrefs.SetInt(LoginStreakKey, Mathf.Max(0, value)); }
    }

    public int VisitCount
    {
        get { return PlayerPrefs.GetInt(VisitCountKey, 0); }
        private set { PlayerPrefs.SetInt(VisitCountKey, Mathf.Max(0, value)); }
    }

    public int CompletedRuns
    {
        get { return PlayerPrefs.GetInt(CompletedRunsKey, 0); }
        private set { PlayerPrefs.SetInt(CompletedRunsKey, Mathf.Max(0, value)); }
    }

    public string CurrentDailyProtocolId
    {
        get { return PlayerPrefs.GetString(DailyProtocolIdKey, string.Empty); }
    }

    public string PreviousDailyProtocolId
    {
        get { return PlayerPrefs.GetString(PreviousDailyProtocolIdKey, string.Empty); }
    }

    public string LastProfileTitle
    {
        get { return PlayerPrefs.GetString(LastProfileTitleKey, string.Empty); }
    }

    public bool HasCompletedRuns
    {
        get { return CompletedRuns > 0; }
    }

    public void RegisterSessionStart()
    {
        VisitCount = VisitCount + 1;

        string today = TodayKey;
        string lastDate = PlayerPrefs.GetString(LastLoginDateKey, string.Empty);

        if (lastDate == today)
        {
            PlayerPrefs.SetString(LastSessionTicksKey, DateTime.Now.Ticks.ToString());
            PlayerPrefs.Save();
            return;
        }

        if (lastDate == YesterdayKey)
            LoginStreak = Mathf.Max(1, LoginStreak + 1);
        else
            LoginStreak = 1;

        PlayerPrefs.SetString(LastLoginDateKey, today);
        PlayerPrefs.SetString(LastSessionTicksKey, DateTime.Now.Ticks.ToString());
        PlayerPrefs.Save();
    }

    public bool NeedsNewDailyProtocol()
    {
        return PlayerPrefs.GetString(LastDailyProtocolDateKey, string.Empty) != TodayKey;
    }

    public void SaveDailyProtocol(string protocolId)
    {
        if (string.IsNullOrEmpty(protocolId))
            return;

        string current = CurrentDailyProtocolId;
        if (!string.IsNullOrEmpty(current) && current != protocolId)
            PlayerPrefs.SetString(PreviousDailyProtocolIdKey, current);

        PlayerPrefs.SetString(DailyProtocolIdKey, protocolId);
        PlayerPrefs.SetString(LastDailyProtocolDateKey, TodayKey);
        PlayerPrefs.Save();
    }

    public void RegisterQuizCompleted(string profileTitle)
    {
        CompletedRuns = CompletedRuns + 1;

        if (!string.IsNullOrEmpty(profileTitle))
            PlayerPrefs.SetString(LastProfileTitleKey, profileTitle);

        PlayerPrefs.Save();
    }

    public static void SetEnabled(bool enabled)
    {
        PlayerPrefs.SetInt(EnabledKey, enabled ? 1 : 0);
        PlayerPrefs.Save();
    }
}
