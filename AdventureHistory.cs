
using System;
using System.Collections.Generic;

class AdventureHistory
{
    private readonly List<AdventureRecord> records =
        new List<AdventureRecord>();

    private int nextRecordId = 1;

    public AdventureRecord AddRecord(
        DateTime dateTime,
        string eventType,
        string location,
        string? enemyName,
        int? questId,
        decimal coinsChange,
        int damageReceived,
        string outcome)
    {
        AdventureRecord record = new AdventureRecord(
            nextRecordId,
            dateTime,
            eventType,
            location,
            enemyName,
            questId,
            coinsChange,
            damageReceived,
            outcome
        );

        records.Add(record);
        nextRecordId++;

        return record;
    }

    public IReadOnlyList<AdventureRecord> GetAllRecords()
    {
        return records.AsReadOnly();
    }
}
