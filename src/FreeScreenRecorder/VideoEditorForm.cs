using System.Diagnostics;

namespace FreeScreenRecorder;

public sealed class VideoEditorForm : Form
{
    private readonly TextBox _txtFolder = new();
    private readonly Button _btnBrowse = new();
    private readonly Button _btnRefresh = new();
    private readonly ListBox _lstVideos = new();
    private readonly Button _btnOpenVideo = new();
    private readonly Label _lblSelectedFile = new();
    private readonly Label _lblDurationValue = new();
    private readonly Label _lblStartValue = new();
    private readonly Label _lblEndValue = new();
    private readonly Label _lblRange = new();
    private readonly Label _lblStatus = new();
    private readonly TrackBar _trkStart = new();
    private readonly TrackBar _trkEnd = new();
    private readonly Button _btnSaveAvi = new();
    private readonly Button _btnSaveGif = new();

    private readonly List<string> _videoFiles = new();
    private string _folderPath;
    private string? _selectedVideoPath;
    private double _durationSeconds;
    private bool _updatingTimeline;
    private bool _busy;
    private bool _autoSetupAttempted;

    public VideoEditorForm(string outputFolder)
    {
        _folderPath = outputFolder;
        InitializeLayout();
        ApplyLocalization();
        _txtFolder.Text = _folderPath;
        ReloadVideoList();
    }

    protected override async void OnShown(EventArgs e)
    {
        base.OnShown(e);
        await EnsureFfmpegConfiguredAsync();
    }

    private void InitializeLayout()
    {
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(760, 470);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;

        var lblFolder = new Label
        {
            AutoSize = true,
            Location = new Point(12, 15)
        };

        _txtFolder.Location = new Point(70, 12);
        _txtFolder.Size = new Size(555, 23);
        _txtFolder.ReadOnly = true;

        _btnBrowse.Location = new Point(632, 11);
        _btnBrowse.Size = new Size(35, 25);
        _btnBrowse.Text = "...";
        _btnBrowse.Click += BtnBrowse_Click;

        _btnRefresh.Location = new Point(674, 11);
        _btnRefresh.Size = new Size(74, 25);
        _btnRefresh.Click += BtnRefresh_Click;

        var lblFiles = new Label
        {
            AutoSize = true,
            Location = new Point(12, 47)
        };

        _lstVideos.Location = new Point(12, 68);
        _lstVideos.Size = new Size(336, 304);
        _lstVideos.SelectedIndexChanged += LstVideos_SelectedIndexChanged;

        _btnOpenVideo.Location = new Point(12, 378);
        _btnOpenVideo.Size = new Size(336, 30);
        _btnOpenVideo.Enabled = false;
        _btnOpenVideo.Click += BtnOpenVideo_Click;

        var lblSelectedTitle = new Label
        {
            AutoSize = true,
            Location = new Point(365, 47)
        };

        _lblSelectedFile.Location = new Point(365, 68);
        _lblSelectedFile.Size = new Size(383, 34);

        var lblDurationTitle = new Label
        {
            AutoSize = true,
            Location = new Point(365, 108)
        };

        _lblDurationValue.AutoSize = true;
        _lblDurationValue.Location = new Point(458, 108);
        _lblDurationValue.Font = new Font("Segoe UI", 9F, FontStyle.Bold);

        var lblStartTitle = new Label
        {
            AutoSize = true,
            Location = new Point(365, 140)
        };

        _lblStartValue.AutoSize = true;
        _lblStartValue.Location = new Point(458, 140);
        _lblStartValue.Font = new Font("Segoe UI", 9F, FontStyle.Bold);

        _trkStart.Location = new Point(365, 160);
        _trkStart.Size = new Size(383, 45);
        _trkStart.Minimum = 0;
        _trkStart.Maximum = 10;
        _trkStart.Enabled = false;
        _trkStart.Scroll += TrkStart_Scroll;

        var lblEndTitle = new Label
        {
            AutoSize = true,
            Location = new Point(365, 205)
        };

        _lblEndValue.AutoSize = true;
        _lblEndValue.Location = new Point(458, 205);
        _lblEndValue.Font = new Font("Segoe UI", 9F, FontStyle.Bold);

        _trkEnd.Location = new Point(365, 225);
        _trkEnd.Size = new Size(383, 45);
        _trkEnd.Minimum = 0;
        _trkEnd.Maximum = 10;
        _trkEnd.Enabled = false;
        _trkEnd.Scroll += TrkEnd_Scroll;

        _lblRange.Location = new Point(365, 268);
        _lblRange.Size = new Size(383, 22);
        _lblRange.ForeColor = Color.FromArgb(0, 120, 215);

        _btnSaveAvi.Location = new Point(365, 298);
        _btnSaveAvi.Size = new Size(184, 34);
        _btnSaveAvi.Enabled = false;
        _btnSaveAvi.Click += BtnSaveAvi_Click;

        _btnSaveGif.Location = new Point(564, 298);
        _btnSaveGif.Size = new Size(184, 34);
        _btnSaveGif.Enabled = false;
        _btnSaveGif.Click += BtnSaveGif_Click;

        _lblStatus.Location = new Point(365, 343);
        _lblStatus.Size = new Size(383, 70);
        _lblStatus.ForeColor = Color.Gray;

        var btnClose = new Button
        {
            Location = new Point(674, 425),
            Size = new Size(74, 28),
            DialogResult = DialogResult.OK
        };

        Controls.Add(lblFolder);
        Controls.Add(_txtFolder);
        Controls.Add(_btnBrowse);
        Controls.Add(_btnRefresh);
        Controls.Add(lblFiles);
        Controls.Add(_lstVideos);
        Controls.Add(_btnOpenVideo);
        Controls.Add(lblSelectedTitle);
        Controls.Add(_lblSelectedFile);
        Controls.Add(lblDurationTitle);
        Controls.Add(_lblDurationValue);
        Controls.Add(lblStartTitle);
        Controls.Add(_lblStartValue);
        Controls.Add(_trkStart);
        Controls.Add(lblEndTitle);
        Controls.Add(_lblEndValue);
        Controls.Add(_trkEnd);
        Controls.Add(_lblRange);
        Controls.Add(_btnSaveAvi);
        Controls.Add(_btnSaveGif);
        Controls.Add(_lblStatus);
        Controls.Add(btnClose);

        AcceptButton = _btnSaveAvi;
        CancelButton = btnClose;

        void ApplyStaticTexts()
        {
            Text = T("Видеоредактор (обрезка + GIF)", "Video Editor (trim + GIF)");
            lblFolder.Text = T("Папка:", "Folder:");
            _btnRefresh.Text = T("Обновить", "Refresh");
            lblFiles.Text = T("Видео в папке:", "Videos in folder:");
            _btnOpenVideo.Text = T("Открыть видео", "Open video");
            lblSelectedTitle.Text = T("Файл:", "File:");
            lblDurationTitle.Text = T("Длительность:", "Duration:");
            lblStartTitle.Text = T("Левая граница (Start):", "Left trim boundary (Start):");
            lblEndTitle.Text = T("Правая граница (End):", "Right trim boundary (End):");
            _btnSaveAvi.Text = T("Сохранить обрезку в AVI", "Save trimmed AVI");
            _btnSaveGif.Text = T("Сохранить фрагмент в GIF", "Save segment as GIF");
            btnClose.Text = T("Закрыть", "Close");
        }

        ApplyStaticTexts();
    }

    private void ApplyLocalization()
    {
        if (FfmpegVideoTools.EnsureAvailable(out _))
        {
            _lblStatus.Text = T(
                "Выберите файл, задайте границы start/end и сохраните AVI или GIF.",
                "Select a file, adjust start/end boundaries, then save AVI or GIF.");
        }
        else
        {
            _lblStatus.Text = T(
                "FFmpeg не найден. Сейчас будет выполнена автонастройка.",
                "FFmpeg is missing. Auto-setup will run now.");
        }
    }

    private async Task EnsureFfmpegConfiguredAsync()
    {
        if (_autoSetupAttempted)
            return;
        _autoSetupAttempted = true;

        if (FfmpegVideoTools.EnsureAvailable(out _))
            return;

        var progress = new Progress<string>(msg =>
        {
            if (IsDisposed) return;
            _lblStatus.Text = msg;
            _lblStatus.ForeColor = Color.FromArgb(0, 120, 215);
        });

        SetBusy(true, T("Автонастройка FFmpeg...", "Auto-configuring FFmpeg..."));

        var result = await FfmpegVideoTools.TryAutoSetupAsync(progress);

        SetBusy(false, result.Success
            ? T("FFmpeg настроен автоматически.", "FFmpeg configured automatically.")
            : result.Error);

        if (result.Success)
        {
            _lblStatus.ForeColor = Color.FromArgb(40, 167, 69);
            if (_lstVideos.SelectedIndex >= 0)
                LstVideos_SelectedIndexChanged(null, EventArgs.Empty);
            else
                ReloadVideoList();
        }
        else
        {
            _lblStatus.ForeColor = Color.FromArgb(220, 53, 69);
        }
    }

    private void BtnBrowse_Click(object? sender, EventArgs e)
    {
        using var dialog = new FolderBrowserDialog
        {
            SelectedPath = _folderPath,
            Description = T("Выберите папку с видеофайлами", "Select folder with videos")
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
            return;

        _folderPath = dialog.SelectedPath;
        _txtFolder.Text = _folderPath;
        ReloadVideoList();
    }

    private void BtnRefresh_Click(object? sender, EventArgs e) => ReloadVideoList();

    private void ReloadVideoList()
    {
        _folderPath = _txtFolder.Text.Trim();
        _videoFiles.Clear();
        _lstVideos.Items.Clear();
        _selectedVideoPath = null;
        ResetTimeline();

        if (!Directory.Exists(_folderPath))
            Directory.CreateDirectory(_folderPath);

        List<string> files = FfmpegVideoTools.GetVideoFiles(_folderPath);
        _videoFiles.AddRange(files);

        foreach (string path in files)
            _lstVideos.Items.Add(Path.GetFileName(path));

        if (_videoFiles.Count == 0)
        {
            _lblStatus.Text = T(
                "В папке нет видеофайлов (.avi/.mp4/.mov/.mkv/.wmv/.webm).",
                "No video files found (.avi/.mp4/.mov/.mkv/.wmv/.webm).");
        }
        else
        {
            _lblStatus.Text = T(
                $"Найдено файлов: {_videoFiles.Count}. Выберите файл для обрезки.",
                $"Files found: {_videoFiles.Count}. Select a file to trim.");
        }
    }

    private async void LstVideos_SelectedIndexChanged(object? sender, EventArgs e)
    {
        int index = _lstVideos.SelectedIndex;
        if (index < 0 || index >= _videoFiles.Count)
            return;

        _selectedVideoPath = _videoFiles[index];
        _lblSelectedFile.Text = Path.GetFileName(_selectedVideoPath);
        _btnOpenVideo.Enabled = true;
        _btnSaveAvi.Enabled = false;
        _btnSaveGif.Enabled = false;
        _trkStart.Enabled = false;
        _trkEnd.Enabled = false;

        _lblStatus.Text = T("Чтение длительности видео...", "Reading video duration...");
        _lblStatus.ForeColor = Color.Gray;

        double durationSeconds = 0;
        string error = string.Empty;
        string selectedPath = _selectedVideoPath;

        bool ok = await Task.Run(() =>
            FfmpegVideoTools.TryGetDuration(selectedPath, out durationSeconds, out error));

        if (_selectedVideoPath != selectedPath)
            return;

        if (!ok)
        {
            _lblStatus.Text = error;
            _lblStatus.ForeColor = Color.FromArgb(220, 53, 69);
            return;
        }

        ConfigureTimeline(durationSeconds);
        _btnSaveAvi.Enabled = true;
        _btnSaveGif.Enabled = true;
        _lblStatus.Text = T("Границы обрезки готовы.", "Trim boundaries are ready.");
        _lblStatus.ForeColor = Color.FromArgb(40, 167, 69);
    }

    private void ConfigureTimeline(double durationSeconds)
    {
        _durationSeconds = Math.Max(0.1, durationSeconds);
        int maxTicks = Math.Max(10, (int)Math.Ceiling(_durationSeconds * 10.0));
        int tickFrequency = Math.Max(1, maxTicks / 10);

        _updatingTimeline = true;
        try
        {
            _trkStart.Minimum = 0;
            _trkStart.Maximum = maxTicks;
            _trkStart.TickFrequency = tickFrequency;
            _trkStart.Value = 0;
            _trkStart.Enabled = true;

            _trkEnd.Minimum = 0;
            _trkEnd.Maximum = maxTicks;
            _trkEnd.TickFrequency = tickFrequency;
            _trkEnd.Value = maxTicks;
            _trkEnd.Enabled = true;
        }
        finally
        {
            _updatingTimeline = false;
        }

        UpdateTimelineLabels();
    }

    private void ResetTimeline()
    {
        _durationSeconds = 0;
        _updatingTimeline = true;
        try
        {
            _trkStart.Value = _trkStart.Minimum;
            _trkEnd.Value = _trkEnd.Maximum;
        }
        finally
        {
            _updatingTimeline = false;
        }

        _btnOpenVideo.Enabled = false;
        _btnSaveAvi.Enabled = false;
        _btnSaveGif.Enabled = false;

        _lblSelectedFile.Text = "-";
        _lblDurationValue.Text = "00:00.0";
        _lblStartValue.Text = "00:00.0";
        _lblEndValue.Text = "00:00.0";
        _lblRange.Text = string.Empty;
    }

    private void TrkStart_Scroll(object? sender, EventArgs e)
    {
        if (_updatingTimeline)
            return;

        if (_trkStart.Value >= _trkEnd.Value)
            _trkStart.Value = Math.Max(0, _trkEnd.Value - 1);

        UpdateTimelineLabels();
    }

    private void TrkEnd_Scroll(object? sender, EventArgs e)
    {
        if (_updatingTimeline)
            return;

        if (_trkEnd.Value <= _trkStart.Value)
            _trkEnd.Value = Math.Min(_trkEnd.Maximum, _trkStart.Value + 1);

        UpdateTimelineLabels();
    }

    private void UpdateTimelineLabels()
    {
        double start = StartSeconds;
        double end = EndSeconds;
        double cutDuration = Math.Max(0, end - start);

        _lblDurationValue.Text = FormatTime(_durationSeconds);
        _lblStartValue.Text = FormatTime(start);
        _lblEndValue.Text = FormatTime(end);
        _lblRange.Text = T(
            $"Фрагмент: {FormatTime(start)} - {FormatTime(end)} ({FormatTime(cutDuration)})",
            $"Segment: {FormatTime(start)} - {FormatTime(end)} ({FormatTime(cutDuration)})");
    }

    private async void BtnSaveAvi_Click(object? sender, EventArgs e)
    {
        if (!TryGetSelectedRange(out string inputPath, out double startSeconds, out double endSeconds))
            return;

        using var dialog = new SaveFileDialog
        {
            Filter = "AVI video|*.avi",
            InitialDirectory = _folderPath,
            FileName = $"{Path.GetFileNameWithoutExtension(inputPath)}_trim.avi"
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
            return;

        SetBusy(true, T("Обрезка видео в AVI...", "Trimming AVI..."));

        string outputPath = dialog.FileName;
        string error = string.Empty;
        bool ok = await Task.Run(() =>
            FfmpegVideoTools.TryTrimToAvi(inputPath, outputPath, startSeconds, endSeconds, out error));

        SetBusy(false, ok
            ? T($"Сохранено: {Path.GetFileName(outputPath)}", $"Saved: {Path.GetFileName(outputPath)}")
            : error);
    }

    private async void BtnSaveGif_Click(object? sender, EventArgs e)
    {
        if (!TryGetSelectedRange(out string inputPath, out double startSeconds, out double endSeconds))
            return;

        using var dialog = new SaveFileDialog
        {
            Filter = "GIF image|*.gif",
            InitialDirectory = _folderPath,
            FileName = $"{Path.GetFileNameWithoutExtension(inputPath)}_clip.gif"
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
            return;

        SetBusy(true, T("Экспорт GIF...", "Exporting GIF..."));

        string outputPath = dialog.FileName;
        string error = string.Empty;
        bool ok = await Task.Run(() =>
            FfmpegVideoTools.TryExportGif(inputPath, outputPath, startSeconds, endSeconds, out error));

        SetBusy(false, ok
            ? T($"Сохранено: {Path.GetFileName(outputPath)}", $"Saved: {Path.GetFileName(outputPath)}")
            : error);
    }

    private void BtnOpenVideo_Click(object? sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(_selectedVideoPath) || !File.Exists(_selectedVideoPath))
            return;

        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = _selectedVideoPath,
                UseShellExecute = true
            });
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, Strings.Error, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private bool TryGetSelectedRange(out string inputPath, out double startSeconds, out double endSeconds)
    {
        inputPath = string.Empty;
        startSeconds = 0;
        endSeconds = 0;

        if (_busy)
            return false;

        if (string.IsNullOrWhiteSpace(_selectedVideoPath) || !File.Exists(_selectedVideoPath))
        {
            MessageBox.Show(
                T("Выберите исходное видео.", "Select source video."),
                Strings.Error,
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
            return false;
        }

        startSeconds = StartSeconds;
        endSeconds = EndSeconds;
        if (endSeconds - startSeconds < 0.1)
        {
            MessageBox.Show(
                T("Слишком короткий интервал. Разведите границы start/end.", "Selected interval is too short."),
                Strings.Error,
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
            return false;
        }

        if (!FfmpegVideoTools.EnsureAvailable(out string toolError))
        {
            MessageBox.Show(toolError, Strings.Error, MessageBoxButtons.OK, MessageBoxIcon.Error);
            return false;
        }

        inputPath = _selectedVideoPath;
        return true;
    }

    private void SetBusy(bool busy, string statusText)
    {
        _busy = busy;
        UseWaitCursor = busy;
        _btnBrowse.Enabled = !busy;
        _btnRefresh.Enabled = !busy;
        _lstVideos.Enabled = !busy;
        _btnOpenVideo.Enabled = !busy && !string.IsNullOrWhiteSpace(_selectedVideoPath);
        _btnSaveAvi.Enabled = !busy && !string.IsNullOrWhiteSpace(_selectedVideoPath) && _durationSeconds > 0;
        _btnSaveGif.Enabled = !busy && !string.IsNullOrWhiteSpace(_selectedVideoPath) && _durationSeconds > 0;
        _trkStart.Enabled = !busy && _durationSeconds > 0;
        _trkEnd.Enabled = !busy && _durationSeconds > 0;

        _lblStatus.Text = statusText;
        _lblStatus.ForeColor = busy
            ? Color.FromArgb(0, 120, 215)
            : (statusText.StartsWith("Saved", StringComparison.OrdinalIgnoreCase) ||
               statusText.StartsWith("Сохранено", StringComparison.OrdinalIgnoreCase)
                ? Color.FromArgb(40, 167, 69)
                : Color.Gray);
    }

    private double StartSeconds => _trkStart.Value / 10.0;
    private double EndSeconds => _trkEnd.Value / 10.0;

    private static string FormatTime(double seconds)
    {
        TimeSpan t = TimeSpan.FromSeconds(Math.Max(0, seconds));
        if (t.TotalHours >= 1)
            return t.ToString(@"hh\:mm\:ss\.f");
        return t.ToString(@"mm\:ss\.f");
    }

    private static string T(string ru, string en) => Strings.IsEnglish ? en : ru;
}
