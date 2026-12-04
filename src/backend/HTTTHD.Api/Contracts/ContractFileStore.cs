using System.Text.RegularExpressions;

namespace HTTTHD.Api.Contracts;

/// <summary>Non-public storage for contract PDFs. Keys are opaque 32-character hex ids.</summary>
public interface IContractFileStore
{
    Task SaveAsync(string key, byte[] content, CancellationToken cancellationToken = default);
    Task<Stream?> OpenReadAsync(string key, CancellationToken cancellationToken = default);
    Task DeleteAsync(string key, CancellationToken cancellationToken = default);
}

/// <summary>
/// Stores files under a directory outside any web root (configured by <c>Contracts:FileRoot</c>, default
/// <c>App_Data/contract-files</c>). Files are only reachable through the permission-checked API.
/// </summary>
public sealed partial class LocalContractFileStore(string root) : IContractFileStore
{
    [GeneratedRegex("^[0-9a-f]{32}$")]
    private static partial Regex KeyFormat();

    public async Task SaveAsync(string key, byte[] content, CancellationToken cancellationToken = default)
    {
        var path = PathOf(key);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var temp = path + ".tmp";
        try
        {
            await File.WriteAllBytesAsync(temp, content, cancellationToken);
            File.Move(temp, path, overwrite: false);
        }
        finally
        {
            if (File.Exists(temp)) File.Delete(temp);
        }
    }

    public Task<Stream?> OpenReadAsync(string key, CancellationToken cancellationToken = default)
    {
        var path = PathOf(key);
        Stream? stream = File.Exists(path)
            ? new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 4096, useAsync: true)
            : null;
        return Task.FromResult(stream);
    }

    public Task DeleteAsync(string key, CancellationToken cancellationToken = default)
    {
        var path = PathOf(key);
        if (File.Exists(path)) File.Delete(path);
        return Task.CompletedTask;
    }

    private string PathOf(string key)
    {
        if (!KeyFormat().IsMatch(key)) throw new ArgumentException("Invalid storage key.", nameof(key));
        return Path.Combine(root, key[..2], key);
    }
}
