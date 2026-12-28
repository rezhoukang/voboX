using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace voboX.Models;

/// <summary>
/// 音频条目（指向磁盘上的音频文件）
/// </summary>
public class AudioItem : INotifyPropertyChanged
{
    private bool _isPlaying;
    private bool _isSelected;

    /// <summary>条目所属的 Box 文件夹。全局搜索时每个条目也保留自己的归属。</summary>
    public required string FolderPath { get; init; }

    /// <summary>外部索引只操作所属文件夹的 log.txt，保留源文件。</summary>
    public required bool IsIndexed { get; init; }

    public required string FilePath { get; init; }

    /// <summary>时长（毫秒）</summary>
    public long DurationMs { get; set; }

    /// <summary>加入仓库时间</summary>
    public DateTime AddedAt { get; set; } = DateTime.Now;

    /// <summary>文件名（含扩展名）</summary>
    public string FileName => System.IO.Path.GetFileName(FilePath);

    /// <summary>显示别名（重命名用，存于所在文件夹 log.txt；空 = 显示物理文件名）</summary>
    public string Alias { get; set; } = "";

    /// <summary>显示名：别名优先，否则物理文件名（始终带扩展名，供列表/播放栏/搜索/排序/拷贝使用）</summary>
    public string DisplayName => !string.IsNullOrWhiteSpace(Alias) ? Alias : FileName;

    /// <summary>时长文本：小于 1s 用毫秒（如 850ms），大于等于 1s 用秒（如 23s）</summary>
    public string DurationText => DurationMs switch
    {
        <= 0 => "--:--",
        < 1000 => $"{DurationMs}ms",
        _ => $"{DurationMs / 1000.0:0.#}s",
    };

    /// <summary>是否正在播放（驱动列表播放按钮状态）</summary>
    public bool IsPlaying
    {
        get => _isPlaying;
        set { _isPlaying = value; OnPropertyChanged(); }
    }

    /// <summary>是否被选中（驱动列表复选框）</summary>
    public bool IsSelected
    {
        get => _isSelected;
        set { _isSelected = value; OnPropertyChanged(); }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}