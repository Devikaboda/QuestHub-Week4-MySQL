
using System;
using System.Linq;
using System.Collections.Generic;

static class AdventureAnalytics
{
    public static void Run(Player player, AdventureHistory history)
    {
        bool running = true;

        while (running)
        {
            Console.WriteLine("\n===== ADVENTURE ANALYTICS =====");
            Console.WriteLine("1. Filter Events");
            Console.WriteLine("2. View Rankings");
            Console.WriteLine("3. Grouped Summaries");
            Console.WriteLine("4. Overall Statistics");
            Console.WriteLine("5. Quest Completion Report");
            Console.WriteLine("6. Deferred Execution Demo");
            Console.WriteLine("7. Return to Main Menu");
            Console.Write("Choose: ");

            if (!int.TryParse(Console.ReadLine(), out int choice))
            {
                Console.WriteLine("Enter a valid number.");
                continue;
            }

            var records = history.GetAllRecords();

            switch (choice)
            {
                case 1:
                    FilterEvents(records);
                    break;
                case 2:
                    ShowRankings(records, player);
                    break;
                case 3:
                    ShowGroupedSummaries(records, player);
                    break;
                case 4:
                    ShowOverallStatistics(records);
                    break;
                case 5:
                    ShowQuestCompletionReport(records, player);
                    break;
                case 6:
                    DemonstrateDeferredExecution();
                    break;
                case 7:
                    running = false;
                    break;
                default:
                    Console.WriteLine("Invalid choice.");
                    break;
            }
        }
    }

    static void FilterEvents(IReadOnlyList<AdventureRecord> records)
    {
        Console.WriteLine("\n1. Quest completions");
        Console.WriteLine("2. Battles won");
        Console.WriteLine("3. Battles lost");
        Console.WriteLine("4. Events by location");
        Console.WriteLine("5. Events earning more than 10 coins");
        Console.WriteLine("6. Compact event report");
        Console.Write("Choose filter: ");

        if (!int.TryParse(Console.ReadLine(), out int choice))
            return;

        IEnumerable<AdventureRecord> result = records;

        switch (choice)
        {
            case 1:
                result = records.Where(r => r.EventType == "Quest Completion");
                break;
            case 2:
                result = records.Where(r =>
                    r.EventType == "Combat" &&
                    r.Outcome.Contains("Victory", StringComparison.OrdinalIgnoreCase));
                break;
            case 3:
                result = records.Where(r =>
                    r.EventType == "Combat" &&
                    r.Outcome.Contains("Defeated", StringComparison.OrdinalIgnoreCase));
                break;
            case 4:
                Console.Write("Enter location: ");
                string location = Console.ReadLine() ?? "";
                result = records.Where(r =>
                    r.Location.Contains(location, StringComparison.OrdinalIgnoreCase));
                break;
            case 5:
                result = records.Where(r => r.CoinsChange > 10);
                break;
            case 6:
                var compact = records
                    .Select(r => new
                    {
                        r.EventType,
                        r.Location,
                        r.Outcome
                    });

                foreach (var item in compact)
                    Console.WriteLine($"{item.EventType} | {item.Location} | {item.Outcome}");
                return;
            default:
                Console.WriteLine("Invalid filter.");
                return;
        }

        DisplayRecords(result);
    }

    static void ShowRankings(
        IReadOnlyList<AdventureRecord> records, Player player)
    {
        Console.WriteLine("\n1. Five most recent events");
        Console.WriteLine("2. Enemies ranked by victories");
        Console.WriteLine("3. Completed quests ranked by coin rewards");
        Console.WriteLine("4. Locations ranked by coins earned");
        Console.Write("Choose: ");

        if (!int.TryParse(Console.ReadLine(), out int choice))
            return;

        switch (choice)
        {
            case 1:
                DisplayRecords(records
                    .OrderByDescending(r => r.DateTime)
                    .Take(5));
                break;

            case 2:
                var enemies = records
                    .Where(r => r.EventType == "Combat" &&
                        r.Outcome.Contains("Victory", StringComparison.OrdinalIgnoreCase) &&
                        !string.IsNullOrWhiteSpace(r.EnemyName))
                    .GroupBy(r => r.EnemyName)
                    .Select(g => new { Enemy = g.Key, Wins = g.Count() })
                    .OrderByDescending(x => x.Wins);

                foreach (var enemy in enemies)
                    Console.WriteLine($"{enemy.Enemy}: {enemy.Wins} wins");
                break;

            case 3:
                var quests = player.QuestJournal.Quests
                    .Where(q => q.Status == QuestStatus.Completed)
                    .OrderByDescending(q => q.Reward.Coins);

                foreach (var quest in quests)
                    Console.WriteLine($"{quest.Title}: {quest.Reward.Coins} coins");
                break;

            case 4:
                var locations = records
                    .GroupBy(r => r.Location)
                    .Select(g => new
                    {
                        Location = g.Key,
                        CoinsEarned = g.Sum(r =>
                            r.CoinsChange > 0 ? r.CoinsChange : 0)
                    })
                    .OrderByDescending(x => x.CoinsEarned);

                foreach (var location in locations)
                    Console.WriteLine($"{location.Location}: {location.CoinsEarned} coins");
                break;

            default:
                Console.WriteLine("Invalid choice.");
                break;
        }
    }

    static void ShowGroupedSummaries(
        IReadOnlyList<AdventureRecord> records, Player player)
    {
        Console.WriteLine("\n--- Events by Type ---");
        var eventGroups = records.GroupBy(r => r.EventType);

        foreach (var group in eventGroups)
            Console.WriteLine($"{group.Key}: {group.Count()} events");

        Console.WriteLine("\n--- Events by Location ---");
        var locationGroups = records.GroupBy(r => r.Location);

        foreach (var group in locationGroups)
        {
            decimal earned = group.Sum(r => r.CoinsChange > 0 ? r.CoinsChange : 0);
            decimal spent = group.Sum(r => r.CoinsChange < 0 ? -r.CoinsChange : 0);

            Console.WriteLine($"{group.Key}: Earned {earned}, Spent {spent}");
        }

        Console.WriteLine("\n--- Battle Summary by Enemy ---");
        var battles = records
            .Where(r => r.EventType == "Combat")
            .GroupBy(r => r.EnemyName ?? "Unknown");

        foreach (var group in battles)
        {
            int wins = group.Count(r =>
                r.Outcome.Contains("Victory", StringComparison.OrdinalIgnoreCase));

            int losses = group.Count(r =>
                r.Outcome.Contains("Defeated", StringComparison.OrdinalIgnoreCase));

            int damage = group.Sum(r => r.DamageReceived);
            double averageDamage = group.Any()
                ? group.Average(r => r.DamageReceived)
                : 0;

            Console.WriteLine(
                $"{group.Key}: Wins {wins}, Losses {losses}, " +
                $"Damage {damage}, Average damage {averageDamage:F2}");
        }

        Console.WriteLine("\n--- Quests by Status ---");
        var questGroups = player.QuestJournal.Quests.GroupBy(q => q.Status);

        foreach (var group in questGroups)
        {
            int rewards = group
                .Where(q => q.Status == QuestStatus.Completed)
                .Sum(q => q.Reward.Coins);

            Console.WriteLine(
                $"{group.Key}: {group.Count()} quests, Rewards: {rewards} coins");
        }
    }

    static void ShowOverallStatistics(
        IReadOnlyList<AdventureRecord> records)
    {
        decimal earned = records.Sum(r =>
            r.CoinsChange > 0 ? r.CoinsChange : 0);

        decimal spent = records.Sum(r =>
            r.CoinsChange < 0 ? -r.CoinsChange : 0);

        int totalDamage = records.Sum(r => r.DamageReceived);

        var battles = records.Where(r => r.EventType == "Combat").ToList();

        int wins = battles.Count(r =>
            r.Outcome.Contains("Victory", StringComparison.OrdinalIgnoreCase));

        int losses = battles.Count(r =>
            r.Outcome.Contains("Defeated", StringComparison.OrdinalIgnoreCase));

        double averageDamage = battles.Count > 0
            ? battles.Average(r => r.DamageReceived)
            : 0;

        Console.WriteLine($"\nTotal events: {records.Count}");
        Console.WriteLine($"Coins earned: {earned}");
        Console.WriteLine($"Coins spent: {spent}");
        Console.WriteLine($"Total damage received: {totalDamage}");
        Console.WriteLine($"Battles won: {wins}");
        Console.WriteLine($"Battles lost: {losses}");
        Console.WriteLine($"Average damage per battle: {averageDamage:F2}");
    }

    static void ShowQuestCompletionReport(
        IReadOnlyList<AdventureRecord> records, Player player)
    {
        var completions = records.Where(r =>
            r.EventType == "Quest Completion" && r.QuestId.HasValue);

        var report =
            from quest in player.QuestJournal.Quests
            join completion in completions
                on quest.Id equals completion.QuestId into matches
            from completion in matches.DefaultIfEmpty()
            select new
            {
                quest.Title,
                quest.Status,
                CompletionDate = completion == null
                    ? (DateTime?)null
                    : completion.DateTime,
                RewardEarned = completion == null
                    ? 0
                    : quest.Reward.Coins
            };

        Console.WriteLine("\n--- Quest Report ---");

        foreach (var item in report)
        {
            string date = item.CompletionDate.HasValue
                ? item.CompletionDate.Value.ToString("g")
                : "Not completed";

            Console.WriteLine(
                $"{item.Title} | {item.Status} | {date} | " +
                $"Reward: {item.RewardEarned} coins");
        }
    }

    static void DemonstrateDeferredExecution()
    {
        List<string> activities = new List<string>
        {
            "Explore Forest",
            "Visit Village"
        };

        var deferredQuery = activities.Where(a => a.Contains("Battle"));
        var materializedQuery = deferredQuery.ToList();

        activities.Add("Battle won");

        Console.WriteLine(
            $"Deferred query count: {deferredQuery.Count()}");

        Console.WriteLine(
            $"Materialized query count: {materializedQuery.Count}");

        Console.WriteLine("Deferred query checks the updated collection.");
        Console.WriteLine("ToList() stores a snapshot of the earlier results.");
    }

    static void DisplayRecords(IEnumerable<AdventureRecord> records)
    {
        bool found = false;

        foreach (var record in records)
        {
            found = true;
            Console.WriteLine(
                $"ID: {record.RecordId} | {record.DateTime:g} | " +
                $"{record.EventType} | {record.Location} | " +
                $"{record.Outcome} | Coins: {record.CoinsChange} | " +
                $"Damage: {record.DamageReceived}");
        }

        if (!found)
            Console.WriteLine("No matching records found.");
    }
}