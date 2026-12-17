using System.Text.Json;
using AquaPulse.Application;
using AquaPulse.Domain;
using Microsoft.Extensions.Logging;

namespace AquaPulse.Infrastructure;

public sealed class JsonAdmissionStore(string directory, ILogger<JsonAdmissionStore> logger) : IAdmissionStore
{
    private readonly SemaphoreSlim _gate = new(1, 1);

    public async Task<T> ExecuteAsync<T>(Func<AdmissionState, T> operation, CancellationToken cancellation)
    {
        await _gate.WaitAsync(cancellation);
        try
        {
            Directory.CreateDirectory(directory);
            await using var lease = File.Open(Path.Combine(directory, "admissions.lock"),
                FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            var path = Path.Combine(directory, "admissions.json");
            var state = await ReadAsync(path, cancellation);
            var count = state.Events.Count;
            var result = operation(state);
            if (state.Events.Count > count)
            {
                await SaveAsync(path, state, cancellation);
                foreach (var entry in state.Events.Skip(count))
                {
                    logger.LogInformation("Admission {Action} by {Actor} for {Target} at {At}",
                        entry.Action, entry.Actor, entry.Target, entry.At);
                }
            }
            return result;
        }
        finally
        {
            _gate.Release();
        }
    }

    private static async Task<AdmissionState> ReadAsync(string path, CancellationToken cancellation)
    {
        try
        {
            await using var input = File.OpenRead(path);
            var state = await JsonSerializer.DeserializeAsync<AdmissionState>(input, cancellationToken: cancellation);
            return state is { Accounts: not null, Invitations: not null, Events: not null }
                ? state : throw new InvalidDataException("Invalid admission state.");
        }
        catch (FileNotFoundException)
        {
            return new([], [], []);
        }
    }

    private static async Task SaveAsync(string path, AdmissionState state, CancellationToken cancellation)
    {
        var temp = path + ".tmp";
        await using (var stream = File.Create(temp))
        {
            await JsonSerializer.SerializeAsync(stream, state, cancellationToken: cancellation);
            stream.Flush(true);
        }
        File.Move(temp, path, overwrite: true);
    }
}
