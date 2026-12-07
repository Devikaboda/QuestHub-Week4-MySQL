
using System;
using System.IO;
using System.Linq;

static class AdventureReportExporter
{
    private const string LogPath = "logs/error.log";

    public static void ExportHistoryCsv(AdventureHistory history)
    {
        ExportFile(history, "reports/adventure-history.csv", false);
    }

    public static void ExportSummaryReport(AdventureHistory history)
    {
        ExportFile(history, "reports/adventure-report.txt", true);
    }

    private static void ExportFile(
        AdventureHistory history, string path, bool summary)
    {
        try
        {
            string fullPath = Path.GetFullPath(path);
            string? directory = Path.GetDirectoryName(fullPath);

            if (!string.IsNullOrEmpty(directory))
                Directory.CreateDirectory(directory);

            var records = history.GetAllRecords();

            using (StreamWriter writer = new StreamWriter(fullPath))
            {
                if (!summary)
                {
                    writer.WriteLine(
                        "RecordId,DateTime,EventType,Location,EnemyName,QuestId,CoinsChange,DamageReceived,Outcome");

                    foreach (var r in records)
                    {
                        writer.WriteLine(string.Join(",",
                            Csv(r.RecordId.ToString()),
                            Csv(r.DateTime.ToString("g")),
                            Csv(r.EventType),
                            Csv(r.Location),
                            Csv(r.EnemyName ?? ""),
                            Csv(r.QuestId?.ToString() ?? ""),
                            Csv(r.CoinsChange.ToString()),
                            Csv(r.DamageReceived.ToString()),
                            Csv(r.Outcome)));
                    }
                }
                else
                {
                    int wins = records.Count(r =>
                        r.EventType == "Combat" &&
                        r.Outcome.Contains("Victory",
                            StringComparison.OrdinalIgnoreCase));

                    int losses = records.Count(r =>
                        r.EventType == "Combat" &&
                        r.Outcome.Contains("Defeated",
                            StringComparison.OrdinalIgnoreCase));

                    decimal earned = records.Sum(r =>
                        r.CoinsChange > 0 ? r.CoinsChange : 0);

                    decimal spent = records.Sum(r =>
                        r.CoinsChange < 0 ? -r.CoinsChange : 0);

                    int completedQuests = records.Count(r =>
                        r.EventType == "Quest Completion");

                    writer.WriteLine("QUESTHUB ADVENTURE SUMMARY");
                    writer.WriteLine($"Total Events: {records.Count}");
                    writer.WriteLine($"Completed Quests: {completedQuests}");
                    writer.WriteLine($"Battles Won: {wins}");
                    writer.WriteLine($"Battles Lost: {losses}");
                    writer.WriteLine($"Coins Earned: {earned}");
                    writer.WriteLine($"Coins Spent: {spent}");
                    writer.WriteLine(
                        $"Total Damage Received: {records.Sum(r => r.DamageReceived)}");
                }
            }

            Console.WriteLine("\nReport exported successfully!");
            Console.WriteLine($"File: {fullPath}");
        }
        catch (Exception ex) when (
            ex is IOException ||
            ex is UnauthorizedAccessException ||
            ex is ArgumentException ||
            ex is NotSupportedException)
        {
            LogError("Report export failed", ex);
            Console.WriteLine("Export failed. Check the file path or permissions.");
        }
        catch (Exception ex)
        {
            LogError("Unexpected export error", ex);
            Console.WriteLine("An unexpected error occurred during export.");
        }
    }

    public static void ReadSavedReport()
    {
        Console.Write("Enter report file path: ");
        string path = Console.ReadLine() ?? "";

        if (string.IsNullOrWhiteSpace(path))
        {
            Console.WriteLine("File path cannot be empty.");
            return;
        }

        try
        {
            Console.WriteLine(File.ReadAllText(path));
        }
        catch (FileNotFoundException ex)
        {
            LogError("Report file not found", ex);
            Console.WriteLine("Report file does not exist.");
        }
        catch (DirectoryNotFoundException ex)
        {
            LogError("Report directory not found", ex);
            Console.WriteLine("Directory does not exist.");
        }
        catch (UnauthorizedAccessException ex)
        {
            LogError("Report access denied", ex);
            Console.WriteLine("You do not have permission to read this file.");
        }
        catch (IOException ex)
        {
            LogError("Report read failed", ex);
            Console.WriteLine("Unable to read the report.");
        }
        catch (Exception ex)
        {
            LogError("Unexpected read error", ex);
            Console.WriteLine("An unexpected error occurred.");
        }
    }

    private static string Csv(string value)
    {
        return "\"" + value.Replace("\"", "\"\"") + "\"";
    }

    private static void LogError(string operation, Exception ex)
    {
        try
        {
            Directory.CreateDirectory("logs");

            File.AppendAllText(
                LogPath,
                $"[{DateTime.Now:g}] {operation}\n" +
                $"{ex.Message}\n{ex.StackTrace}\n\n");
        }
        catch (Exception)
        {
            // Logging failure must not expose diagnostic details to the player.
            // The original operation already displays a friendly message.
        }
    }
}
