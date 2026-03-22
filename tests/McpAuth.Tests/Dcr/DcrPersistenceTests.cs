#if NET9_0_OR_GREATER
using McpAuth.Dcr;
using System.Text.Json;

namespace McpAuth.Tests.Dcr;

[Trait("Category", "Phase3")]
public class DcrPersistenceTests : IDisposable
{
    private readonly string _tempDir;
    private readonly DcrPersistence _persistence;

    public DcrPersistenceTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "dcr-test-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempDir);
        _persistence = new DcrPersistence(_tempDir);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
            Directory.Delete(_tempDir, recursive: true);
    }

    [Fact]
    public async Task SaveAsync_And_LoadAsync_Roundtrip_PreservesAllFields()
    {
        var original = new DcrResponse
        {
            ClientId = "test-client-id-123",
            ClientName = "MCP Server - TestApp",
            RegistrationAccessToken = "eyJhbGciOi.test.token",
            AuthServerUrl = "https://auth.example.com/realms/mcp-dice"
        };

        await _persistence.SaveAsync(original);
        var loaded = await _persistence.LoadAsync();

        Assert.NotNull(loaded);
        Assert.Equal(original.ClientId, loaded!.ClientId);
        Assert.Equal(original.ClientName, loaded.ClientName);
        Assert.Equal(original.RegistrationAccessToken, loaded.RegistrationAccessToken);
        Assert.Equal(original.AuthServerUrl, loaded.AuthServerUrl);
        Assert.NotNull(loaded.RegisteredAt);
    }

    [Fact]
    public async Task SaveAsync_WritesValidJsonFile_WithExpectedFileName()
    {
        var response = new DcrResponse
        {
            ClientId = "file-check-client",
            ClientName = "Test"
        };

        await _persistence.SaveAsync(response);

        var filePath = Path.Combine(_tempDir, DcrPersistence.FileName);
        Assert.True(File.Exists(filePath));

        var json = await File.ReadAllTextAsync(filePath);
        var doc = JsonDocument.Parse(json);
        Assert.Equal("file-check-client", doc.RootElement.GetProperty("client_id").GetString());
    }

    [Fact]
    public async Task LoadAsync_NonExistentDirectory_ReturnsNull()
    {
        var nonExistentPath = Path.Combine(Path.GetTempPath(), "dcr-nonexistent-" + Guid.NewGuid().ToString("N"));
        var persistence = new DcrPersistence(nonExistentPath);

        var result = await persistence.LoadAsync();

        Assert.Null(result);
    }

    [Fact]
    public async Task LoadAsync_NonExistentFile_ReturnsNull()
    {
        // _tempDir exists but has no file
        var result = await _persistence.LoadAsync();

        Assert.Null(result);
    }

    [Fact]
    public async Task LoadAsync_CorruptedFile_ReturnsNull()
    {
        var filePath = Path.Combine(_tempDir, DcrPersistence.FileName);
        await File.WriteAllTextAsync(filePath, "this is not valid JSON {{{");

        var result = await _persistence.LoadAsync();

        Assert.Null(result);
    }

    [Fact]
    public async Task SaveAsync_SetsRegisteredAt_ToUtcNow()
    {
        var before = DateTimeOffset.UtcNow;

        var response = new DcrResponse { ClientId = "timestamp-test" };
        await _persistence.SaveAsync(response);

        var after = DateTimeOffset.UtcNow;
        var loaded = await _persistence.LoadAsync();

        Assert.NotNull(loaded?.RegisteredAt);
        Assert.InRange(loaded!.RegisteredAt!.Value, before, after);
    }

    [Fact]
    public void FileName_IsMcpOauthClientJson()
    {
        Assert.Equal("mcp-oauth-client.json", DcrPersistence.FileName);
    }
}
#endif
