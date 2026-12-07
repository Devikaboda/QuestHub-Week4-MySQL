
using System;

class AdventureRecord
{
    public int RecordId { get; private set; }

    public DateTime DateTime { get; private set; }

    public string EventType { get; private set; }

    public string Location { get; private set; }

    public string? EnemyName { get; private set; }

    public int? QuestId { get; private set; }

    public decimal CoinsChange { get; private set; }

    public int DamageReceived { get; private set; }

    public string Outcome { get; private set; }

    public AdventureRecord(
        int recordId,
        DateTime dateTime,
        string eventType,
        string location,
        string? enemyName,
        int? questId,
        decimal coinsChange,
        int damageReceived,
        string outcome)
    {
        if (recordId <= 0)
            throw new ArgumentException("Record ID must be positive.");

        if (string.IsNullOrWhiteSpace(eventType))
            throw new ArgumentException("Event type cannot be empty.");

        if (string.IsNullOrWhiteSpace(location))
            throw new ArgumentException("Location cannot be empty.");

        if (damageReceived < 0)
            throw new ArgumentException("Damage cannot be negative.");

        if (string.IsNullOrWhiteSpace(outcome))
            throw new ArgumentException("Outcome cannot be empty.");

        RecordId = recordId;
        DateTime = dateTime;
        EventType = eventType;
        Location = location;
        EnemyName = enemyName;
        QuestId = questId;
        CoinsChange = coinsChange;
        DamageReceived = damageReceived;
        Outcome = outcome;
    }
}
