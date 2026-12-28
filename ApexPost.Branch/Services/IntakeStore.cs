using System.Diagnostics;
using System.Text.Json;
using ApexPost.Branch.Models;

namespace ApexPost.Branch.Services;

/// <summary>
/// The intake records and their photos, in the app's own folder on this device (AppDataDirectory). Other apps cannot read it,
/// it is not in the phone's gallery, and allowBackup is off, so it is in no cloud backup.
/// </summary>
public sealed class IntakeStore
{
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };
    private readonly SemaphoreSlim _gate = new(1, 1);
    private List<IntakeRecord>? _records;

    public static string PhotoFolder { get; } = Path.Combine(FileSystem.AppDataDirectory, "intake", "photos");

    private static string RecordFile { get; } = Path.Combine(FileSystem.AppDataDirectory, "intake", "records.json");

    /// <summary>The records of one shipment, newest first.</summary>
    public async Task<IReadOnlyList<IntakeRecord>> ForShipmentAsync(string trackingNumber) =>
        [.. (await AllAsync()).Where(record => record.TrackingNumber == trackingNumber).OrderByDescending(record => record.ReceivedAt)];

    /// <summary>The records of one day on this device's clock, in the order they came in.</summary>
    public async Task<IReadOnlyList<IntakeRecord>> ForDayAsync(DateTime day) =>
        [.. (await AllAsync()).Where(record => record.ReceivedAt.LocalDateTime.Date == day.Date).OrderBy(record => record.ReceivedAt)];

    public async Task AddAsync(IntakeRecord record)
    {
        await _gate.WaitAsync();
        try
        {
            var records = await LoadAsync();
            records.Add(record);
            await SaveAsync(records);
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <summary>
    /// At start-up: deletes the records and photos that are older than the days they are kept, and photos that belong to no
    /// record, which an intake that was never saved leaves behind. A fault here must not stop the app from starting.
    /// </summary>
    public async Task CleanUpAsync()
    {
        await _gate.WaitAsync();
        try
        {
            var oldest = DateTimeOffset.Now.AddDays(-AppSettings.IntakeKeptDays);
            var records = await LoadAsync();
            if (records.RemoveAll(record => record.ReceivedAt < oldest) > 0)
            {
                await SaveAsync(records);
            }

            var wanted = records.Select(record => record.PhotoFile).ToHashSet();
            foreach (var photo in Directory.Exists(PhotoFolder) ? Directory.GetFiles(PhotoFolder) : [])
            {
                if (!wanted.Contains(Path.GetFileName(photo)))
                {
                    File.Delete(photo);
                }
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
        {
            Debug.WriteLine(exception);
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task<List<IntakeRecord>> AllAsync()
    {
        await _gate.WaitAsync();
        try
        {
            return [.. await LoadAsync()];
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task<List<IntakeRecord>> LoadAsync()
    {
        if (_records is null)
        {
            if (File.Exists(RecordFile))
            {
                await using var stream = File.OpenRead(RecordFile);
                _records = await JsonSerializer.DeserializeAsync<List<IntakeRecord>>(stream, Json);
            }

            _records ??= [];
        }

        return _records;
    }

    /// <summary>Writes a new file and then swaps it in, so a crash halfway leaves the old records whole.</summary>
    private static async Task SaveAsync(List<IntakeRecord> records)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(RecordFile)!);
        var fresh = RecordFile + ".new";
        await using (var stream = File.Create(fresh))
        {
            await JsonSerializer.SerializeAsync(stream, records, Json);
        }

        File.Move(fresh, RecordFile, overwrite: true);
    }
}
