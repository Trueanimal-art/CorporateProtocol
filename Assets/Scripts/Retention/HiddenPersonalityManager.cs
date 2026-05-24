using UnityEngine;

public sealed class HiddenPersonalityManager
{
    public const string DebugForceProfileKey = "Retention.DebugForceHiddenProfile";

    private readonly RetentionSaveStore _store;
    private readonly RareEventManager _rareEvents;

    private readonly HiddenPersonalityResult[] _rareProfiles =
    {
        new HiddenPersonalityResult
        {
            unlocked = true,
            title = "Редкий профиль: Теневой координатор",
            message = "Система обнаружила управление процессами без формального участия."
        },
        new HiddenPersonalityResult
        {
            unlocked = true,
            title = "Редкий профиль: Архивный свидетель",
            message = "Поведение совпало с закрытым контуром старых проверок."
        },
        new HiddenPersonalityResult
        {
            unlocked = true,
            title = "Редкий профиль: Спящий аудитор",
            message = "Реакции выглядят пассивно, но система фиксирует скрытый контроль."
        }
    };

    private readonly HiddenPersonalityResult[] _ultraProfiles =
    {
        new HiddenPersonalityResult
        {
            unlocked = true,
            ultraRare = true,
            title = "Ultra rare: Нулевой сотрудник",
            message = "Профиль отсутствует в открытом реестре. Доступ к объяснению ограничен."
        },
        new HiddenPersonalityResult
        {
            unlocked = true,
            ultraRare = true,
            anomaly = true,
            title = "Hidden anomaly: Протокол без владельца",
            message = "Система не смогла назначить ответственность и продолжает наблюдение."
        }
    };

    public HiddenPersonalityManager(RetentionSaveStore store, RareEventManager rareEvents)
    {
        _store = store;
        _rareEvents = rareEvents;
    }

    public HiddenPersonalityResult Roll(PlayerProfileSystem profileSystem)
    {
        int forcedProfile = PlayerPrefs.GetInt(DebugForceProfileKey, 0);
        if (forcedProfile > 0)
        {
            PlayerPrefs.SetInt(DebugForceProfileKey, 0);
            PlayerPrefs.Save();

            if (forcedProfile >= 2)
                return Pick(_ultraProfiles);

            return Pick(_rareProfiles);
        }

        float baseChance = _rareEvents.IsNightNow() ? 0.12f : 0.075f;

        if (_store.CompletedRuns >= 3)
            baseChance += 0.025f;

        if (profileSystem != null && profileSystem.Stress >= 7)
            baseChance += 0.02f;

        if (Random.value > baseChance)
            return new HiddenPersonalityResult();

        if (Random.value < 0.12f)
            return Pick(_ultraProfiles);

        return Pick(_rareProfiles);
    }

    private static HiddenPersonalityResult Pick(HiddenPersonalityResult[] source)
    {
        if (source == null || source.Length == 0)
            return new HiddenPersonalityResult();

        return source[Random.Range(0, source.Length)];
    }
}
