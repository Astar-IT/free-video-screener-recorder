using System.Diagnostics;
using System.Globalization;
using System.IO.Compression;
using System.Net.Http;

namespace FreeScreenRecorder;

internal static class FfmpegVideoTools
{
    private static readonly string[] _videoExtensions =
    [
        ".avi", ".mp4", ".mov", ".mkv", ".wmv", ".webm", ".m4v"
    ];

    private static string? _ffmpegPath;
    private static string? _ffprobePath;
    private static bool _probed;
    private static readonly SemaphoreSlim _setupLock = new(1, 1);

    private const string AutoSetupUrl =
        "https://github.com/BtbN/FFmpeg-Builds/releases/download/latest/ffmpeg-master-latest-win64-gpl.zip";

    private static string LocalToolsRoot =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "FreeScreenRecorder", "tools", "ffmpeg");

    private static string LocalBinDir => Path.Combine(LocalToolsRoot, "bin");

    public static IReadOnlyList<string> VideoExtensions => _videoExtensions;

    public static List<string> GetVideoFiles(string folderPath)
    {
        if (!Directory.Exists(folderPath))
            return new List<string>();

        return Directory
            .EnumerateFiles(folderPath)
            .Where(path => _videoExtensions.Contains(Path.GetExtension(path), StringComparer.OrdinalIgnoreCase))
            .OrderByDescending(File.GetCreationTimeUtc)
            .ToList();
    }

    public static bool EnsureAvailable(out string error)
    {
        if (!_probed)
        {
            _ffmpegPath = FindExecutable("ffmpeg.exe");
            _ffprobePath = FindExecutable("ffprobe.exe");
            _probed = true;
        }

        if (_ffmpegPath == null || _ffprobePath == null)
        {
            error = Strings.IsEnglish
                ? "ffmpeg/ffprobe not found. Install FFmpeg and add it to PATH."
                : "ffmpeg/ffprobe не найдены. Установите FFmpeg и добавьте в PATH.";
            return false;
        }

        error = string.Empty;
        return true;
    }

    public static async Task<(bool Success, string Error)> TryAutoSetupAsync(
        IProgress<string>? progress = null,
        CancellationToken cancellationToken = default)
    {
        await _setupLock.WaitAsync(cancellationToken);
        try
        {
            if (EnsureAvailable(out _))
                return (true, string.Empty);

            Directory.CreateDirectory(LocalToolsRoot);
            string zipPath = Path.Combine(LocalToolsRoot, "ffmpeg-portable.zip");
            string extractDir = Path.Combine(LocalToolsRoot, "extract");

            progress?.Report(Strings.IsEnglish
                ? "Auto setup: downloading FFmpeg..."
                : "Автонастройка: скачивание FFmpeg...");

            using (var client = new HttpClient { Timeout = TimeSpan.FromMinutes(10) })
            using (var response = await client.GetAsync(AutoSetupUrl, HttpCompletionOption.ResponseHeadersRead, cancellationToken))
            {
                response.EnsureSuccessStatusCode();
                await using var fs = new FileStream(zipPath, FileMode.Create, FileAccess.Write, FileShare.None, 65536);
                await response.Content.CopyToAsync(fs, cancellationToken);
            }

            progress?.Report(Strings.IsEnglish
                ? "Auto setup: extracting tools..."
                : "Автонастройка: распаковка...");

            if (Directory.Exists(extractDir))
                Directory.Delete(extractDir, recursive: true);
            Directory.CreateDirectory(extractDir);
            ZipFile.ExtractToDirectory(zipPath, extractDir, overwriteFiles: true);

            string? ffmpegSrc = Directory
                .EnumerateFiles(extractDir, "ffmpeg.exe", SearchOption.AllDirectories)
                .FirstOrDefault();
            string? ffprobeSrc = Directory
                .EnumerateFiles(extractDir, "ffprobe.exe", SearchOption.AllDirectories)
                .FirstOrDefault();

            if (ffmpegSrc == null || ffprobeSrc == null)
            {
                return (false, Strings.IsEnglish
                    ? "Auto setup failed: ffmpeg.exe or ffprobe.exe not found in archive."
                    : "Автонастройка не удалась: ffmpeg.exe или ffprobe.exe не найдены в архиве.");
            }

            Directory.CreateDirectory(LocalBinDir);
            File.Copy(ffmpegSrc, Path.Combine(LocalBinDir, "ffmpeg.exe"), overwrite: true);
            File.Copy(ffprobeSrc, Path.Combine(LocalBinDir, "ffprobe.exe"), overwrite: true);

            try { File.Delete(zipPath); } catch { }
            try { Directory.Delete(extractDir, recursive: true); } catch { }

            _probed = false;
            if (EnsureAvailable(out var ensureError))
                return (true, string.Empty);

            return (false, ensureError);
        }
        catch (Exception ex)
        {
            return (false, Strings.IsEnglish
                ? $"Auto setup failed: {ex.Message}"
                : $"Ошибка автонастройки: {ex.Message}");
        }
        finally
        {
            _setupLock.Release();
        }
    }

    public static bool TryGetDuration(string inputFile, out double durationSeconds, out string error)
    {
        durationSeconds = 0;

        if (!EnsureAvailable(out error))
            return false;

        string args =
            $"-v error -show_entries format=duration -of default=noprint_wrappers=1:nokey=1 {Q(inputFile)}";

        if (!TryRunProcess(_ffprobePath!, args, out var stdout, out var stderr, out var exitCode))
        {
            error = stderr;
            return false;
        }

        if (exitCode != 0)
        {
            error = $"{(Strings.IsEnglish ? "ffprobe failed" : "Ошибка ffprobe")}: {stderr}";
            return false;
        }

        if (!double.TryParse(stdout.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out durationSeconds))
        {
            error = Strings.IsEnglish
                ? "Cannot read video duration."
                : "Не удалось определить длительность видео.";
            return false;
        }

        durationSeconds = Math.Max(0.1, durationSeconds);
        error = string.Empty;
        return true;
    }

    public static bool TryTrimToAvi(string inputFile, string outputFile, double startSeconds, double endSeconds,
        out string error)
    {
        if (!EnsureAvailable(out error))
            return false;

        double start = Math.Max(0, startSeconds);
        double duration = Math.Max(0.1, endSeconds - start);

        string args =
            $"-y -hide_banner -loglevel error -ss {F(start)} -i {Q(inputFile)} -t {F(duration)} " +
            "-c:v mjpeg -q:v 3 -c:a pcm_s16le " +
            Q(outputFile);

        if (!TryRunProcess(_ffmpegPath!, args, out _, out var stderr, out var exitCode))
        {
            error = stderr;
            return false;
        }

        if (exitCode != 0 || !File.Exists(outputFile))
        {
            error = $"{(Strings.IsEnglish ? "FFmpeg trim failed" : "Ошибка обрезки FFmpeg")}: {stderr}";
            return false;
        }

        error = string.Empty;
        return true;
    }

    public static bool TryExportGif(string inputFile, string outputFile, double startSeconds, double endSeconds,
        out string error)
    {
        if (!EnsureAvailable(out error))
            return false;

        double start = Math.Max(0, startSeconds);
        double duration = Math.Max(0.1, endSeconds - start);

        string args =
            $"-y -hide_banner -loglevel error -ss {F(start)} -i {Q(inputFile)} -t {F(duration)} " +
            "-vf \"fps=10,scale=960:-1:flags=lanczos\" -loop 0 " +
            Q(outputFile);

        if (!TryRunProcess(_ffmpegPath!, args, out _, out var stderr, out var exitCode))
        {
            error = stderr;
            return false;
        }

        if (exitCode != 0 || !File.Exists(outputFile))
        {
            error = $"{(Strings.IsEnglish ? "FFmpeg GIF export failed" : "Ошибка экспорта GIF через FFmpeg")}: {stderr}";
            return false;
        }

        error = string.Empty;
        return true;
    }

    private static string? FindExecutable(string executableName)
    {
        string baseDir = AppContext.BaseDirectory;
        string[] directCandidates =
        [
            Path.Combine(LocalBinDir, executableName),
            Path.Combine(baseDir, executableName),
            Path.Combine(baseDir, "ffmpeg", executableName),
            Path.Combine(baseDir, "tools", executableName),
            Path.Combine(baseDir, "tools", "ffmpeg", executableName),
            Path.Combine(baseDir, "tools", "ffmpeg", "bin", executableName)
        ];

        foreach (string path in directCandidates)
        {
            if (File.Exists(path))
                return path;
        }

        string? pathVar = Environment.GetEnvironmentVariable("PATH");
        if (string.IsNullOrWhiteSpace(pathVar))
            return null;

        foreach (string dir in pathVar.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
        {
            try
            {
                string candidate = Path.Combine(dir.Trim(), executableName);
                if (File.Exists(candidate))
                    return candidate;
            }
            catch
            {
                // ignore invalid path entries
            }
        }

        return null;
    }

    private static bool TryRunProcess(string fileName, string arguments, out string stdout, out string stderr,
        out int exitCode)
    {
        stdout = string.Empty;
        stderr = string.Empty;
        exitCode = -1;

        try
        {
            using var process = new Process
            {
                StartInfo = new ProcessStartInfo
                {
                    FileName = fileName,
                    Arguments = arguments,
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true
                }
            };

            process.Start();
            Task<string> outTask = process.StandardOutput.ReadToEndAsync();
            Task<string> errTask = process.StandardError.ReadToEndAsync();
            process.WaitForExit();
            Task.WaitAll(outTask, errTask);

            stdout = outTask.Result;
            stderr = errTask.Result;
            exitCode = process.ExitCode;
            return true;
        }
        catch (Exception ex)
        {
            stderr = ex.Message;
            return false;
        }
    }

    private static string F(double value) => value.ToString("0.###", CultureInfo.InvariantCulture);

    private static string Q(string path) => $"\"{path}\"";
}
