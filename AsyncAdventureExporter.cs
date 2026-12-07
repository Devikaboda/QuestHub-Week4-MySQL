
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

static class AsyncAdventureExporter
{
    public static async Task ExportHistoryAsync(AdventureHistory history)
    {
        try
        {
            string directory = "reports";
            Directory.CreateDirectory(directory);

            string path = Path.Combine(directory, "async-adventure-history.csv");

            var records = history.GetAllRecords();

            var lines = records.Select(r => string.Join(",",
                Csv(r.RecordId.ToString()),
                Csv(r.DateTime.ToString("g")),
                Csv(r.EventType),
                Csv(r.Location),
                Csv(r.EnemyName ?? ""),
                Csv(r.QuestId?.ToString() ?? ""),
                Csv(r.CoinsChange.ToString()),
                Csv(r.DamageReceived.ToString()),
                Csv(r.Outcome)
            )).ToList();

            lines.Insert(0,
                "RecordId,DateTime,EventType,Location,EnemyName,QuestId,CoinsChange,DamageReceived,Outcome");

            Console.WriteLine("Exporting adventure history...");

            await File.WriteAllLinesAsync(path, lines);

            Console.WriteLine("Async export completed successfully!");
            Console.WriteLine($"File: {Path.GetFullPath(path)}");
        }
        catch (IOException ex)
        {
            LogError("Async export I/O failure", ex);
            Console.WriteLine("Export failed due to a file error.");
        }
        catch (UnauthorizedAccessException ex)
        {
            LogError("Async export access failure", ex);
            Console.WriteLine("Export failed: access denied.");
        }
        catch (Exception ex)
        {
            LogError("Unexpected async export failure", ex);
            Console.WriteLine("Unexpected error during async export.");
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
                "logs/error.log",
                $"[{DateTime.Now:g}] {operation}\n" +
                $"{ex.Message}\n{ex.StackTrace}\n\n");
        }
        catch (Exception)
{
            Console.WriteLine("A diagnostic log could not be saved.");
}
    }
}
