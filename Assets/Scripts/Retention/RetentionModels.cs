using System;

public enum RetentionSceneMode
{
    Hidden,
    MainMenu,
    Quiz,
    Result
}

public enum RetentionAlertType
{
    Normal,
    Rare,
    Night,
    Anomaly,
    HiddenProfile
}

[Serializable]
public struct RetentionDailyProtocol
{
    public string id;
    public string title;
    public string description;
}

public struct RetentionSessionState
{
    public RetentionDailyProtocol dailyProtocol;
    public int streakDays;
    public int visitCount;
    public int completedRuns;
    public string memoryLine;
    public string clearanceCode;
    public int suspicionIndex;
    public string riskCategory;
    public bool isNight;
}

public struct HiddenPersonalityResult
{
    public bool unlocked;
    public bool ultraRare;
    public bool anomaly;
    public string title;
    public string message;
}
