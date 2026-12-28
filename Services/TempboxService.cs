using System.IO;

namespace voboX.Services;

/// <summary>一次拖出的临时副本。拖拽数据只包含副本路径，移出窗口后再复制。</summary>
public sealed class TempboxService : IDisposable
{
    private readonly string[] _sources;
    private readonly string[] _destinations;
    private int _createdCount;

    public string[] Destinations => _destinations.ToArray();

    public TempboxService(string directory, string[] sources)
    {
        _sources = sources;
        var timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmssfff");
        _destinations = sources.Select((path, index) => Path.Combine(directory,
            $"{Path.GetFileNameWithoutExtension(path)}_temp_{timestamp}_{index}{Path.GetExtension(path)}"))
            .ToArray();
    }

    public void CreateCopies()
    {
        while (_createdCount < _sources.Length)
        {
            // 先独占创建目标再记入清理列表，写到一半失败也能回收，源文件的只读属性不会传给副本。
            using var input = File.OpenRead(_sources[_createdCount]);
            using var output = new FileStream(_destinations[_createdCount], FileMode.CreateNew, FileAccess.Write);
            _createdCount++;
            input.CopyTo(output);
        }
    }

    // 外部程序确认接收后保留副本，其余情况由 Dispose 回收。
    public void KeepCopies() => _createdCount = 0;

    public void Dispose()
    {
        while (_createdCount > 0)
        {
            var path = _destinations[--_createdCount];
            try { File.Delete(path); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}
