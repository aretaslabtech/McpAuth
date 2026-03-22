#if NET9_0_OR_GREATER
using System.Text.Json;

namespace McpAuth.Dcr;

/// <summary>
/// Reads and writes DCR client registration data to a local JSON file.
/// Used to persist client_id across server restarts so DCR is not repeated.
/// </summary>
internal class DcrPersistence
{
    /// <summary>
    /// Name of the JSON file used for client_id persistence.
    /// </summary>
    public const string FileName = "mcp-oauth-client.json";

    private static readonly JsonSerializerOptions s_writeOptions = new()
    {
        WriteIndented = true
    };

    private readonly string _filePath;

    /// <summary>
    /// Creates a new DcrPersistence instance.
    /// </summary>
    /// <param name="basePath">Directory where the JSON file is stored.</param>
    public DcrPersistence(string basePath)
    {
        _filePath = Path.Combine(basePath, FileName);
    }

    /// <summary>
    /// Loads persisted DCR response from the JSON file.
    /// Returns null if the file does not exist or contains invalid JSON.
    /// </summary>
    public async Task<DcrResponse?> LoadAsync()
    {
        if (!File.Exists(_filePath))
            return null;

        try
        {
            var json = await File.ReadAllTextAsync(_filePath);
            return JsonSerializer.Deserialize<DcrResponse>(json);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>
    /// Saves a DCR response to the JSON file, setting RegisteredAt to the current UTC time.
    /// </summary>
    public async Task SaveAsync(DcrResponse response)
    {
        response.RegisteredAt = DateTimeOffset.UtcNow;

        var directory = Path.GetDirectoryName(_filePath);
        if (directory is not null && !Directory.Exists(directory))
            Directory.CreateDirectory(directory);

        var json = JsonSerializer.Serialize(response, s_writeOptions);
        await File.WriteAllTextAsync(_filePath, json);
    }
}
#endif
