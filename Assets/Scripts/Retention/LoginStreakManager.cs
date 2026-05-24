public sealed class LoginStreakManager
{
    private readonly RetentionSaveStore _store;

    public LoginStreakManager(RetentionSaveStore store)
    {
        _store = store;
    }

    public void RegisterSession()
    {
        _store.RegisterSessionStart();
    }

    public string BuildStatusLine()
    {
        int streak = _store.LoginStreak;

        if (streak <= 1)
            return "Серия проверок: 1. Активность сотрудника зафиксирована.";

        if (streak < 5)
            return "Наблюдение непрерывно: " + streak + " дня.";

        return "Наблюдение непрерывно: " + streak + " дней. Активность сотрудника стабильна.";
    }
}
