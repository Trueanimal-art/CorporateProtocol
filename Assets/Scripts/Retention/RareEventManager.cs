using System;
using UnityEngine;

public sealed class RareEventManager
{
    public const string DebugHourKey = "Retention.DebugHour";
    public const string DebugForceNextAnomalyKey = "Retention.DebugForceNextAnomaly";

    private readonly string[] _standardAlerts =
    {
        "Обнаружены нестандартные паттерны поведения.",
        "Уровень подозрительности повышен.",
        "Архив предыдущих проверок синхронизирован.",
        "Система сравнивает текущую реакцию с прошлым профилем.",
        "Рекомендуется повторная проверка после обновления протоколов."
    };

    private readonly string[] _rareAlerts =
    {
        "Аномалия: ответ принят до завершения внутренней сверки.",
        "Скрытый анализатор запросил дополнительный образец поведения.",
        "Протокол не был объявлен публично. Наблюдение продолжается.",
        "Несовпадение профиля: архив ведет повторную индексацию."
    };

    private readonly string[] _nightAlerts =
    {
        "Ночной протокол активен. Порог подозрения снижен.",
        "Скрытый режим анализа включен до 05:00.",
        "Ночная смена системы обнаружила изменение поведения.",
        "Тихий контур наблюдения принимает решения без уведомлений."
    };

    public bool IsNightNow()
    {
        int debugHour = PlayerPrefs.GetInt(DebugHourKey, -1);
        int hour = debugHour >= 0 && debugHour <= 23 ? debugHour : DateTime.Now.Hour;
        return hour >= 22 || hour < 5;
    }

    public bool TryRollLaunchAlert(out string message, out RetentionAlertType type)
    {
        bool isNight = IsNightNow();
        float chance = isNight ? 0.22f : 0.10f;
        if (UnityEngine.Random.value > chance)
        {
            message = string.Empty;
            type = RetentionAlertType.Normal;
            return false;
        }

        if (isNight && UnityEngine.Random.value < 0.65f)
        {
            message = Pick(_nightAlerts);
            type = RetentionAlertType.Night;
            return true;
        }

        message = Pick(_rareAlerts);
        type = RetentionAlertType.Rare;
        return true;
    }

    public bool TryRollAnswerAlert(out string message, out RetentionAlertType type)
    {
        if (PlayerPrefs.GetInt(DebugForceNextAnomalyKey, 0) == 1)
        {
            PlayerPrefs.SetInt(DebugForceNextAnomalyKey, 0);
            PlayerPrefs.Save();
            message = "Отладочная аномалия: скрытый анализатор принудительно активирован.";
            type = RetentionAlertType.Anomaly;
            return true;
        }

        bool isNight = IsNightNow();
        float chance = isNight ? 0.075f : 0.035f;
        if (UnityEngine.Random.value > chance)
        {
            message = string.Empty;
            type = RetentionAlertType.Normal;
            return false;
        }

        if (UnityEngine.Random.value < 0.28f)
        {
            message = Pick(_rareAlerts);
            type = RetentionAlertType.Anomaly;
            return true;
        }

        if (isNight && UnityEngine.Random.value < 0.55f)
        {
            message = Pick(_nightAlerts);
            type = RetentionAlertType.Night;
            return true;
        }

        message = Pick(_standardAlerts);
        type = RetentionAlertType.Rare;
        return true;
    }

    public string PickSystemMessage(int completedRuns)
    {
        string[] messages =
        {
            "Система наблюдения активна.",
            "Протокол анализа обновлен.",
            "Архив предыдущих проверок синхронизирован.",
            "Система продолжает анализ.",
            "Некоторые протоколы обновляются ежедневно.",
            "Не все профили доступны постоянно.",
            "Архив наблюдения обновится завтра.",
            completedRuns > 0 ? "Предыдущий профиль пересмотрен." : "Первичная проверка ожидает подтверждения."
        };

        return Pick(messages);
    }

    public string PickRareSystemMessage()
    {
        if (IsNightNow() && UnityEngine.Random.value < 0.6f)
            return Pick(_nightAlerts);

        return Pick(_rareAlerts);
    }

    private static string Pick(string[] source)
    {
        if (source == null || source.Length == 0)
            return string.Empty;

        return source[UnityEngine.Random.Range(0, source.Length)];
    }
}
