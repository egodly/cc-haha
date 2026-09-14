namespace IntranetFeedback.Api.Infrastructure.Storage;

/// <summary>私有文件存储抽象。默认本地磁盘实现，后续可替换为对象存储。</summary>
public interface IFileStorage
{
    /// <summary>保存文件并返回存储键（storage key）。</summary>
    Task<string> SaveAsync(Stream content, string suggestedFileName, CancellationToken ct = default);

    /// <summary>打开一个可读流；文件不存在返回 null。</summary>
    Task<Stream?> OpenReadAsync(string storageKey, CancellationToken ct = default);

    Task DeleteAsync(string storageKey, CancellationToken ct = default);
}
