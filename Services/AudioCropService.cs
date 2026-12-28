using System.IO;
using NAudio.Wave;
using voboX.Models;

namespace voboX.Services;

/// <summary>音频裁剪：统一输出 WAV（源支持 MP3/WAV，经 AudioFileReader 转 PCM 后直接写切片）</summary>
public static class AudioCropService
{
    /// <summary>另存为 WAV，覆盖现有文件前由保存对话框确认。</summary>
    public static void Crop(string sourcePath, double startSec, double endSec, string outputPath)
    {
        if (sourcePath.Equals(outputPath, StringComparison.OrdinalIgnoreCase))
            throw new IOException("另存时请选择与原文件不同的路径。");
        SaveSegment(sourcePath, startSec, endSec, outputPath, overwrite: true);
    }

    /// <summary>在条目所属目录裁剪。同名时原子替换，改名或解除索引时先写成新文件。</summary>
    public static string CropInPlace(AudioItem item, double startSec, double endSec, string name)
    {
        FolderService.EnsureNameAvailable(item, name);
        var outputPath = Path.Combine(item.FolderPath, name);
        bool replace = !item.IsIndexed && outputPath.Equals(item.FilePath, StringComparison.OrdinalIgnoreCase);
        SaveSegment(item.FilePath, startSec, endSec, outputPath, overwrite: replace);
        if (replace) return outputPath;

        try
        {
            FolderService.RemoveEntry(item);
        }
        catch
        {
            // 原件仍在时回滚本次新增的输出，便于直接重试。
            if (File.Exists(item.FilePath)) File.Delete(outputPath);
            throw;
        }
        return outputPath;
    }

    private static void SaveSegment(string sourcePath, double startSec, double endSec, string outputPath, bool overwrite)
    {
        var directory = Path.GetDirectoryName(Path.GetFullPath(outputPath))!;
        var tempPath = Path.Combine(directory, $".voboX_crop_{Guid.NewGuid():N}.tmp");
        try
        {
            WriteSegment(sourcePath, startSec, endSec, tempPath);
            File.Move(tempPath, outputPath, overwrite);
        }
        finally
        {
            if (File.Exists(tempPath)) File.Delete(tempPath);
        }
    }

    private static void WriteSegment(string sourcePath, double startSec, double endSec, string outputPath)
    {
        startSec = Math.Max(0, startSec);
        endSec = Math.Max(startSec + 0.05, endSec);

        using var reader = new AudioFileReader(sourcePath);
        var start = TimeSpan.FromSeconds(startSec);
        var span = TimeSpan.FromSeconds(endSec - startSec);
        reader.CurrentTime = start;

        using var writer = new WaveFileWriter(outputPath, reader.WaveFormat);
        var buffer = new byte[reader.WaveFormat.AverageBytesPerSecond];
        long remaining = (long)(span.TotalSeconds * reader.WaveFormat.AverageBytesPerSecond);
        // 对齐到块边界：AudioFileReader 内部的 BlockAlignReductionStream 要求
        // 每次读取必须是 block align 的整数倍，否则抛 "Must read complete blocks"
        remaining -= remaining % reader.WaveFormat.BlockAlign;
        while (remaining > 0)
        {
            int toRead = (int)Math.Min(buffer.Length, remaining);
            int read = reader.Read(buffer, 0, toRead);
            if (read == 0) break;
            writer.Write(buffer, 0, read);
            remaining -= read;
        }
        if (writer.Length == 0)
            throw new InvalidDataException("选区内没有可保存的音频。");
    }
}
