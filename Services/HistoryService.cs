using System.Text.Json;
using W0ltDriverInstaller.Models;

namespace W0ltDriverInstaller.Services;

public sealed class HistoryService
{
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };
    private readonly string _historyPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "W0ltDriverInstaller", "history.json");
    private readonly SemaphoreSlim _gate = new(1, 1);

    public async Task<IReadOnlyList<HistoryEntry>> GetEntriesAsync(CancellationToken token = default)
    {
        await _gate.WaitAsync(token);
        try
        {
            if (!File.Exists(_historyPath)) return [];
            await using var stream = File.OpenRead(_historyPath);
            return await JsonSerializer.DeserializeAsync<List<HistoryEntry>>(stream, Options, token) ?? [];
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task AddAsync(HistoryEntry entry, CancellationToken token = default)
    {
        await _gate.WaitAsync(token);
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_historyPath)!);
            List<HistoryEntry> entries;
            if (File.Exists(_historyPath))
            {
                await using var input = File.OpenRead(_historyPath);
                entries = await JsonSerializer.DeserializeAsync<List<HistoryEntry>>(input, Options, token) ?? [];
            }
            else
            {
                entries = [];
            }
            entries.Insert(0, entry);
            if (entries.Count > 500) entries.RemoveRange(500, entries.Count - 500);
            var temporary = _historyPath + ".tmp";
            await using (var output = new FileStream(temporary, FileMode.Create, FileAccess.Write, FileShare.None,
                4096, FileOptions.Asynchronous | FileOptions.WriteThrough))
            {
                await JsonSerializer.SerializeAsync(output, entries, Options, token);
                await output.FlushAsync(token);
            }
            File.Move(temporary, _historyPath, overwrite: true);
        }
        finally
        {
            _gate.Release();
        }
    }
}
