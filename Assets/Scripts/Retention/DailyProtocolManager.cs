using UnityEngine;

public sealed class DailyProtocolManager
{
    private readonly RetentionSaveStore _store;

    private readonly RetentionDailyProtocol[] _protocols =
    {
        new RetentionDailyProtocol { id = "manipulators", title = "Протокол дня", description = "Сегодня система ищет манипуляторов." },
        new RetentionDailyProtocol { id = "p17", title = "Протокол №17", description = "Активирован анализ скрытых офисных паттернов." },
        new RetentionDailyProtocol { id = "overwatch", title = "Режим наблюдения", description = "Усиленный контроль эмоциональных отклонений." },
        new RetentionDailyProtocol { id = "instability", title = "Приоритет", description = "Эмоциональная нестабильность и смена тактики." },
        new RetentionDailyProtocol { id = "archive", title = "Архив сверки", description = "Прошлые проверки сравниваются с текущим профилем." },
        new RetentionDailyProtocol { id = "night-shift", title = "Скрытый регламент", description = "Система отслеживает нестандартные решения." }
    };

    public DailyProtocolManager(RetentionSaveStore store)
    {
        _store = store;
    }

    public RetentionDailyProtocol GetOrCreateTodayProtocol()
    {
        if (_store.NeedsNewDailyProtocol())
            _store.SaveDailyProtocol(ChooseProtocolId());

        RetentionDailyProtocol current;
        if (TryFind(_store.CurrentDailyProtocolId, out current))
            return current;

        current = _protocols[0];
        _store.SaveDailyProtocol(current.id);
        return current;
    }

    private string ChooseProtocolId()
    {
        string previous = _store.CurrentDailyProtocolId;

        if (string.IsNullOrEmpty(previous))
            previous = _store.PreviousDailyProtocolId;

        if (_protocols.Length <= 1)
            return _protocols[0].id;

        int guard = 0;
        while (guard < 16)
        {
            int index = Random.Range(0, _protocols.Length);
            string candidate = _protocols[index].id;

            if (candidate != previous)
                return candidate;

            guard++;
        }

        for (int i = 0; i < _protocols.Length; i++)
        {
            if (_protocols[i].id != previous)
                return _protocols[i].id;
        }

        return _protocols[0].id;
    }

    private bool TryFind(string id, out RetentionDailyProtocol protocol)
    {
        for (int i = 0; i < _protocols.Length; i++)
        {
            if (_protocols[i].id == id)
            {
                protocol = _protocols[i];
                return true;
            }
        }

        protocol = default(RetentionDailyProtocol);
        return false;
    }
}
