#nullable enable

using System.Text;

namespace GreenhouseSystem;

public readonly record struct LogEntry(int CycleNumber, string Message, bool IsCritical);

public sealed class EventLog
{
    private const int PollsPerDay = 2;
    private const int FirstDayOffset = 1;

    private readonly List<LogEntry> _entries = [];

    public string LogFilePath { get; }
    public IReadOnlyList<LogEntry> AllEntries => _entries;

    public EventLog(string logFilePath = "event_log.txt")
    {
        LogFilePath = logFilePath;

        if (string.IsNullOrEmpty(LogFilePath) || !File.Exists(LogFilePath))
        {
            return;
        }

        const string pollTag = "опрос #";
        const string critTag = "[КРИТИЧНО] ";
        const string infoTag = "[ИНФО] ";

        using var reader = new StreamReader(LogFilePath, Encoding.UTF8);
        string? line;
        while ((line = reader.ReadLine()) is not null)
        {
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            int cycle = 0;
            int pollPos = line.IndexOf(pollTag, StringComparison.Ordinal);
            if (pollPos >= 0)
            {
                int start = pollPos + pollTag.Length;
                int end = start;
                while (end < line.Length && char.IsDigit(line[end]))
                {
                    end++;
                }

                if (end > start && int.TryParse(line.AsSpan(start, end - start), out int parsedCycle))
                {
                    cycle = parsedCycle;
                }
            }

            int critPos = line.IndexOf(critTag, StringComparison.Ordinal);
            if (critPos >= 0)
            {
                _entries.Add(new LogEntry(cycle, line[(critPos + critTag.Length)..], true));
                continue;
            }

            int infoPos = line.IndexOf(infoTag, StringComparison.Ordinal);
            if (infoPos >= 0)
            {
                _entries.Add(new LogEntry(cycle, line[(infoPos + infoTag.Length)..], false));
            }
        }
    }

    public void AddEntry(int cycleNumber, string message, bool isCritical = false)
    {
        var entry = new LogEntry(cycleNumber, message, isCritical);
        _entries.Add(entry);
        AppendToFile(entry);
    }

    public List<LogEntry> GetCriticalEntries() =>
        _entries.Where(entry => entry.IsCritical).ToList();

    public bool HasCriticalEntries() =>
        _entries.Any(entry => entry.IsCritical);

    private void AppendToFile(LogEntry entry)
    {
        if (string.IsNullOrEmpty(LogFilePath))
        {
            return;
        }

        using var writer = new StreamWriter(LogFilePath, append: true, Encoding.UTF8);
        int day = (entry.CycleNumber / PollsPerDay) + FirstDayOffset;
        string levelTag = entry.IsCritical ? "[КРИТИЧНО] " : "[ИНФО] ";
        writer.WriteLine($"[День {day}, опрос #{entry.CycleNumber}] {levelTag}{entry.Message}");
    }
}
