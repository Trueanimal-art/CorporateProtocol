using UnityEngine;

public sealed class SecurityClearanceManager
{
    private readonly RetentionSaveStore _store;

    public SecurityClearanceManager(RetentionSaveStore store)
    {
        _store = store;
    }

    public string BuildClearanceCode()
    {
        int seed = _store.VisitCount * 11 + _store.LoginStreak * 7 + _store.CompletedRuns * 19;
        int tier = Mathf.Abs(seed % 4) + 1;
        char category = (char)('C' + Mathf.Abs(seed % 3));
        return category.ToString() + tier;
    }

    public int BuildSuspicionIndex()
    {
        int value = 28 + (_store.VisitCount * 5) + (_store.CompletedRuns * 9) + (_store.LoginStreak * 3);
        return Mathf.Clamp(value % 87, 12, 86);
    }

    public string BuildRiskCategory(int suspicionIndex)
    {
        if (suspicionIndex >= 70)
            return "высокая";

        if (suspicionIndex >= 42)
            return "средняя";

        return "низкая";
    }
}
