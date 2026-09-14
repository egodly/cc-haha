using Microsoft.Extensions.Options;

namespace IntranetFeedback.Api.Infrastructure.Storage;

public class LocalStorageOptions
{
    /// <summary>私有存储根目录（不应放在可公开访问的 wwwroot 下）。</summary>
    public string RootPath { get; set; } = "storage/attachments";
}

/// <summary>本地私有磁盘存储。按日期分目录，文件名随机化，原始名保存在数据库。</summary>
public class LocalFileStorage : IFileStorage
{
    private readonly string _root;

    public LocalFileStorage(IOptions<LocalStorageOptions> options)
    {
        _root = Path.GetFullPath(options.Value.RootPath);
        Directory.CreateDirectory(_root);
    }

    public async Task<string> SaveAsync(Stream content, string suggestedFileName, CancellationToken ct = default)
    {
        var ext = Path.GetExtension(suggestedFileName);
        var datePart = DateTime.UtcNow.ToString("yyyy/MM/dd");
        var key = $"{datePart}/{Guid.NewGuid():N}{ext}";
        var full = ResolveSafe(key);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);

        await using var fs = new FileStream(full, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        await content.CopyToAsync(fs, ct);
        return key;
    }

    public Task<Stream?> OpenReadAsync(string storageKey, CancellationToken ct = default)
    {
        var full = ResolveSafe(storageKey);
        if (!File.Exists(full)) return Task.FromResult<Stream?>(null);
        Stream stream = new FileStream(full, FileMode.Open, FileAccess.Read, FileShare.Read);
        return Task.FromResult<Stream?>(stream);
    }

    public Task DeleteAsync(string storageKey, CancellationToken ct = default)
    {
        var full = ResolveSafe(storageKey);
        if (File.Exists(full)) File.Delete(full);
        return Task.CompletedTask;
    }

    /// <summary>阻止路径穿越，确保始终落在存储根目录内。</summary>
    private string ResolveSafe(string key)
    {
        var full = Path.GetFullPath(Path.Combine(_root, key));
        if (!full.StartsWith(_root, StringComparison.Ordinal))
            throw new InvalidOperationException("非法的存储键。");
        return full;
    }
}
