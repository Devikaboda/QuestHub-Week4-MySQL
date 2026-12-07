
using System;
using System.IO;
using Xunit;

public class QuestHubTests
{
    private Player CreatePlayer(int health = 100, decimal coins = 10)
    {
        return new Player("TestPlayer", CharacterType.Ranger, health, coins);
    }

    [Fact]
    public void Healing_ShouldNotExceedMaximumHealth()
    {
        var player = CreatePlayer(95);

        player.Heal(20);

        Assert.Equal(player.MaxHealth, player.Health);
    }

    [Fact]
    public void SpendingMoreCoinsThanOwned_ShouldNotMakeCoinsNegative()
    {
        var player = CreatePlayer(coins: 5);

        bool result = player.SpendCoins(10);

        Assert.False(result);
        Assert.Equal(5, player.Coins);
    }

    [Fact]
    public void Inventory_ShouldNotFindAnUnownedItem()
    {
        var player = CreatePlayer();

        Assert.Null(player.Inventory.FindById(99));
        Assert.False(player.Inventory.RemoveQuantity(99, 1));
    }

    [Fact]
    public void UsingConsumable_ShouldDecreaseItsQuantity()
    {
        var player = CreatePlayer(health: 50);
        var potion = new HealingPotionItem(1, 2);
        player.Inventory.AddItem(potion);

        bool used = potion.Use(player);
        bool removed = player.Inventory.RemoveQuantity(1, 1);

        Assert.True(used);
        Assert.True(removed);
        Assert.Equal(1, player.Inventory.FindById(1)!.Quantity);
        Assert.Equal(60, player.Health);
    }

    [Fact]
    public void WinningBattle_ShouldAwardCoinsAndRecordVictory()
    {
        var player = CreatePlayer();
        var history = new AdventureHistory();
        var enemy = new TestEnemy("Test Enemy", 10, 0, 5, 10);

        var originalInput = Console.In;

        try
        {
            Console.SetIn(new StringReader("1\n"));

            var result = CombatService.StartCombat(player, enemy, history);

            Assert.True(result.Victory);
            Assert.Equal(15, player.Coins);
            Assert.Contains(history.GetAllRecords(),
                r => r.EventType == "Combat" && r.Outcome == "Victory");
        }
        finally
        {
            Console.SetIn(originalInput);
        }
    }

    [Fact]
    public void LosingBattle_ShouldRecordDefeat()
    {
        var player = CreatePlayer(health: 10);
        var history = new AdventureHistory();
        var enemy = new TestEnemy("Strong Enemy", 100, 100, 5, 10);

        var originalInput = Console.In;

        try
        {
            Console.SetIn(new StringReader("1\n"));

            var result = CombatService.StartCombat(player, enemy, history);

            Assert.True(result.PlayerDefeated);
            Assert.Contains(history.GetAllRecords(),
                r => r.EventType == "Combat" &&
                     r.Outcome == "Defeated by enemy");
        }
        finally
        {
            Console.SetIn(originalInput);
        }
    }

    [Fact]
    public void Quest_ShouldNotStartBeforePrerequisiteIsCompleted()
    {
        var player = CreatePlayer();

        var firstQuest = new Quest(
            1, "First Quest", "Complete this first",
            new QuestReward(5, 10));

        var secondQuest = new Quest(
            2, "Second Quest", "Requires first quest",
            new QuestReward(10, 20),
            new[] { 1 });

        player.QuestJournal.AddQuest(firstQuest);
        player.QuestJournal.AddQuest(secondQuest);

        Assert.False(player.QuestJournal.StartQuest(2, DateTime.Today));

        Assert.True(player.QuestJournal.StartQuest(1, DateTime.Today));
        Assert.True(player.QuestJournal.CompleteQuest(
            1, DateTime.Today, player));

        Assert.True(player.QuestJournal.StartQuest(2, DateTime.Today));
    }

    [Fact]
    public void CompletingQuestTwice_ShouldNotGiveDuplicateRewards()
    {
        var player = CreatePlayer();
        var quest = new Quest(
            1, "Reward Quest", "Test duplicate reward",
            new QuestReward(20, 10));

        player.QuestJournal.AddQuest(quest);
        Assert.True(player.QuestJournal.StartQuest(1, DateTime.Today));

        Assert.True(player.QuestJournal.CompleteQuest(
            1, DateTime.Today, player));

        decimal coinsAfterFirstCompletion = player.Coins;

        Assert.False(player.QuestJournal.CompleteQuest(
            1, DateTime.Today, player));

        Assert.Equal(coinsAfterFirstCompletion, player.Coins);
    }

    [Fact]
    public void Experience_ShouldIncreasePlayerLevel()
    {
        var player = CreatePlayer();

        player.AddExperience(100);

        Assert.Equal(2, player.Level);
        Assert.Equal(110, player.MaxHealth);
    }

    [Fact]
    public void AdventureHistory_ShouldSupportFilteringSortingAndGrouping()
    {
        var history = new AdventureHistory();

        history.AddRecord(DateTime.Today.AddDays(-2), "Combat",
            "Forest", "Tiger", null, 15, 5, "Victory");

        history.AddRecord(DateTime.Today.AddDays(-1), "Combat",
            "Cave", "Tiger", null, 0, 20, "Defeated by enemy");

        history.AddRecord(DateTime.Today, "Quest Completion",
            "Forest", null, 1, 20, 0, "Completed quest");

        var records = history.GetAllRecords();

        var victories = records.Where(r => r.Outcome == "Victory");
        var recent = records.OrderByDescending(r => r.DateTime).Take(2);
        var grouped = records.GroupBy(r => r.EventType);

        Assert.Single(victories);
        Assert.Equal(2, recent.Count());
        Assert.Equal(2, grouped.Count());
    }

    [Fact]
    public void AdventureHistory_ShouldSupportQuestJoinIncludingIncompleteQuests()
    {
        var player = CreatePlayer();
        var history = new AdventureHistory();

        var completedQuest = new Quest(
            1, "Completed Quest", "Test",
            new QuestReward(10, 10));

        var incompleteQuest = new Quest(
            2, "Incomplete Quest", "Test",
            new QuestReward(20, 20));

        player.QuestJournal.AddQuest(completedQuest);
        player.QuestJournal.AddQuest(incompleteQuest);

        history.AddRecord(DateTime.Today, "Quest Completion",
            "Forest", null, 1, 10, 0, "Completed quest");

        var report =
            from quest in player.QuestJournal.Quests
            join record in history.GetAllRecords()
                on quest.Id equals record.QuestId into matches
            from record in matches.DefaultIfEmpty()
            select new
            {
                quest.Title,
                CompletionDate = record == null
                    ? (DateTime?)null
                    : record.DateTime
            };

        Assert.Equal(2, report.Count());
        Assert.Contains(report, r =>
            r.Title == "Completed Quest" &&
            r.CompletionDate.HasValue);
        Assert.Contains(report, r =>
            r.Title == "Incomplete Quest" &&
            !r.CompletionDate.HasValue);
    }

    [Fact]
    public void CsvExport_ShouldCreateFileWithHistoryContent()
    {
        var history = new AdventureHistory();

        history.AddRecord(DateTime.Today, "Exploration",
            "Forest", null, null, 5, 0, "Successful exploration");

        string folder = Path.Combine(
            Path.GetTempPath(), Guid.NewGuid().ToString());

        string originalDirectory = Directory.GetCurrentDirectory();

        try
        {
            Directory.CreateDirectory(folder);
            Directory.SetCurrentDirectory(folder);

            AdventureReportExporter.ExportHistoryCsv(history);

            string file = Path.Combine(
                folder, "reports", "adventure-history.csv");

            Assert.True(File.Exists(file));

            string content = File.ReadAllText(file);
            Assert.Contains("EventType", content);
            Assert.Contains("Exploration", content);
            Assert.Contains("Forest", content);
        }
        finally
        {
            Directory.SetCurrentDirectory(originalDirectory);
            if (Directory.Exists(folder))
                Directory.Delete(folder, true);
        }
    }

    // Additional Day 13: Missing report file handling
    [Fact]
    public void ReadSavedReport_MissingFile_ShouldHandleError()
    {
        string folder = Path.Combine(
            Path.GetTempPath(), Guid.NewGuid().ToString());

        string originalDirectory = Directory.GetCurrentDirectory();
        var originalInput = Console.In;
        var originalOutput = Console.Out;

        try
        {
            Directory.CreateDirectory(folder);
            Directory.SetCurrentDirectory(folder);

            using var input = new StringReader("missing-report.txt");
            using var output = new StringWriter();

            Console.SetIn(input);
            Console.SetOut(output);

            AdventureReportExporter.ReadSavedReport();

            Assert.Contains(
                "Report file does not exist.",
                output.ToString());
        }
        finally
        {
            Console.SetIn(originalInput);
            Console.SetOut(originalOutput);
            Directory.SetCurrentDirectory(originalDirectory);

            if (Directory.Exists(folder))
                Directory.Delete(folder, true);
        }
    }

    // Additional Day 13: CSV export failure handling
    [Fact]
    public void CsvExport_WhenReportsPathIsAFile_ShouldHandleFailure()
    {
        var history = new AdventureHistory();

        string folder = Path.Combine(
            Path.GetTempPath(), Guid.NewGuid().ToString());

        string originalDirectory = Directory.GetCurrentDirectory();
        var originalOutput = Console.Out;

        try
        {
            Directory.CreateDirectory(folder);

            File.WriteAllText(
                Path.Combine(folder, "reports"), "blocking file");

            Directory.SetCurrentDirectory(folder);

            using var output = new StringWriter();
            Console.SetOut(output);

            AdventureReportExporter.ExportHistoryCsv(history);

            Assert.Contains("Export failed", output.ToString());
        }
        finally
        {
            Console.SetOut(originalOutput);
            Directory.SetCurrentDirectory(originalDirectory);

            if (Directory.Exists(folder))
                Directory.Delete(folder, true);
        }
    }

    // Additional Day 14: Successful asynchronous export
    [Fact]
    public async System.Threading.Tasks.Task AsyncExport_ShouldCreateCsvFile()
    {
        var history = new AdventureHistory();

        history.AddRecord(
            DateTime.Today,
            "Exploration",
            "Forest",
            null,
            null,
            5,
            0,
            "Successful exploration");

        string folder = Path.Combine(
            Path.GetTempPath(), Guid.NewGuid().ToString());

        string originalDirectory = Directory.GetCurrentDirectory();
        var originalOutput = Console.Out;

        try
        {
            Directory.CreateDirectory(folder);
            Directory.SetCurrentDirectory(folder);

            using var output = new StringWriter();
            Console.SetOut(output);

            await AsyncAdventureExporter.ExportHistoryAsync(history);

            string file = Path.Combine(
                folder, "reports", "async-adventure-history.csv");

            Assert.True(File.Exists(file));

            string content = File.ReadAllText(file);

            Assert.Contains("EventType", content);
            Assert.Contains("Exploration", content);
            Assert.Contains("Forest", content);
        }
        finally
        {
            Console.SetOut(originalOutput);
            Directory.SetCurrentDirectory(originalDirectory);

            if (Directory.Exists(folder))
                Directory.Delete(folder, true);
        }
    }

    // Additional Day 14: Asynchronous export failure handling
    [Fact]
    public async System.Threading.Tasks.Task AsyncExport_WhenReportsPathIsAFile_ShouldHandleFailure()
    {
        var history = new AdventureHistory();

        string folder = Path.Combine(
            Path.GetTempPath(), Guid.NewGuid().ToString());

        string originalDirectory = Directory.GetCurrentDirectory();
        var originalOutput = Console.Out;

        try
        {
            Directory.CreateDirectory(folder);

            File.WriteAllText(
                Path.Combine(folder, "reports"), "blocking file");

            Directory.SetCurrentDirectory(folder);

            using var output = new StringWriter();
            Console.SetOut(output);

            await AsyncAdventureExporter.ExportHistoryAsync(history);

            Assert.Contains(
                "Export failed due to a file error.",
                output.ToString());
        }
        finally
        {
            Console.SetOut(originalOutput);
            Directory.SetCurrentDirectory(originalDirectory);

            if (Directory.Exists(folder))
                Directory.Delete(folder, true);
        }
    }
}

internal class TestEnemy : Enemy
{
    public TestEnemy(
        string name, int health, int damage,
        int rewardCoins, int rewardExperience)
        : base(name, health, damage, rewardCoins, rewardExperience)
    {
    }
}
