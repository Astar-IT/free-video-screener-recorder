using System.Runtime.InteropServices;
using System.Text;
using NAudio.Wave;

namespace FreeScreenRecorder;

public partial class MainForm : Form
{
    private ScreenRecorder? _recorder;
    private string _outputFolder = string.Empty;
    private string? _currentFile;
    private Rectangle _customRegion = Rectangle.Empty;
    private nint _selectedWindowHandle = IntPtr.Zero;
    private string _selectedWindowTitle = string.Empty;
    private Rectangle _selectedWindowBounds = Rectangle.Empty;

    #region Win32 Hotkey

    [DllImport("user32.dll")]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll")]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    private const int HOTKEY_ID = 9001;
    private const uint VK_F9 = 0x78;
    private const int WM_HOTKEY = 0x0312;

    #endregion

    public MainForm()
    {
        InitializeComponent();
        PopulateControls();
        ApplyLocalization();
    }

    #region Initialization

    private void PopulateControls()
    {
        // Язык
        cmbLanguage.Items.AddRange(new object[] { "RU", "EN" });
        cmbLanguage.SelectedIndex = 0;

        // FPS
        cmbFps.Items.AddRange(new object[] { "10", "15", "20", "24", "30" });
        cmbFps.SelectedIndex = 2; // 20

        // Качество
        trkQuality.Value = 70;
        lblQualityValue.Text = "70";

        // Микрофоны
        for (int i = 0; i < WaveInEvent.DeviceCount; i++)
        {
            var caps = WaveInEvent.GetCapabilities(i);
            cmbMicrophone.Items.Add(caps.ProductName);
        }
        if (cmbMicrophone.Items.Count > 0)
            cmbMicrophone.SelectedIndex = 0;

        // Папка
        _outputFolder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.MyVideos),
            "ScreenRecordings");
        txtOutputFolder.Text = _outputFolder;
    }

    /// <summary>
    /// Применяет текущую локализацию ко всем элементам интерфейса.
    /// </summary>
    private void ApplyLocalization()
    {
        Text = Strings.FormTitle;
        lblMonitor.Text = Strings.Monitor;
        lblMode.Text = Strings.Mode;

        // Режим записи
        int modeIdx = Math.Clamp(cmbMode.SelectedIndex, 0, 2);
        cmbMode.Items.Clear();
        cmbMode.Items.Add(Strings.FullScreen);
        cmbMode.Items.Add(Strings.ScreenRegion);
        cmbMode.Items.Add(Strings.ApplicationWindow);
        cmbMode.SelectedIndex = modeIdx;

        btnSelectRegion.Text = cmbMode.SelectedIndex == 2
            ? Strings.SelectWindow
            : Strings.SelectRegion;
        UpdateRegionInfoLabel();

        lblFps.Text = Strings.Fps;
        lblQuality.Text = Strings.Quality;
        chkMicrophone.Text = Strings.RecordMicrophone;
        lblMic.Text = Strings.Microphone;
        btnTestMic.Text = Strings.TestMic;
        lblFolder.Text = Strings.Folder;
        btnOpenFolder.Text = Strings.OpenFolder;
        btnVideoEditor.Text = Strings.VideoEditor;

        if (_recorder is { IsRecording: true })
            btnRecord.Text = Strings.StopRecording;
        else
            btnRecord.Text = Strings.StartRecording;

        if (_recorder is not { IsRecording: true })
            lblStatus.Text = Strings.Ready;

        RefreshMonitorList();
    }

    /// <summary>
    /// Обновляет список мониторов, включая опцию «Все мониторы».
    /// </summary>
    private void RefreshMonitorList()
    {
        int selectedIdx = cmbMonitor.SelectedIndex;
        cmbMonitor.Items.Clear();

        for (int i = 0; i < Screen.AllScreens.Length; i++)
        {
            var s = Screen.AllScreens[i];
            cmbMonitor.Items.Add(
                Strings.MonitorFormat(i + 1, s.Bounds.Width, s.Bounds.Height, s.Primary));
        }

        // «Все мониторы» при наличии нескольких
        if (Screen.AllScreens.Length > 1)
        {
            var vs = SystemInformation.VirtualScreen;
            cmbMonitor.Items.Add(Strings.AllMonitorsFormat(vs.Width, vs.Height));
        }

        if (selectedIdx >= 0 && selectedIdx < cmbMonitor.Items.Count)
            cmbMonitor.SelectedIndex = selectedIdx;
        else
        {
            int primaryIdx = Array.FindIndex(Screen.AllScreens, s => s.Primary);
            cmbMonitor.SelectedIndex = Math.Max(0, primaryIdx);
        }
    }

    private void UpdateRegionInfoLabel()
    {
        if (cmbMode.SelectedIndex == 1 && _customRegion != Rectangle.Empty)
        {
            lblRegionInfo.Text = Strings.RegionInfoFormat(_customRegion.Width, _customRegion.Height);
            lblRegionInfo.ForeColor = Color.FromArgb(0, 120, 215);
        }
        else if (cmbMode.SelectedIndex == 1)
        {
            lblRegionInfo.Text = Strings.NoRegionSelected;
            lblRegionInfo.ForeColor = Color.Gray;
        }
        else if (cmbMode.SelectedIndex == 2 && _selectedWindowHandle != IntPtr.Zero)
        {
            if (WindowCaptureHelper.TryGetWindowBounds(_selectedWindowHandle, out var liveBounds))
            {
                _selectedWindowBounds = liveBounds;
                lblRegionInfo.Text = Strings.WindowInfoFormat(
                    TrimText(_selectedWindowTitle, 28),
                    _selectedWindowBounds.Width,
                    _selectedWindowBounds.Height);
                lblRegionInfo.ForeColor = Color.FromArgb(0, 120, 215);
            }
            else
            {
                lblRegionInfo.Text = Strings.NoWindowSelected;
                lblRegionInfo.ForeColor = Color.Gray;
            }
        }
        else if (cmbMode.SelectedIndex == 2)
        {
            lblRegionInfo.Text = Strings.NoWindowSelected;
            lblRegionInfo.ForeColor = Color.Gray;
        }
        else
        {
            lblRegionInfo.Text = "";
        }
    }

    #endregion

    #region Form Lifecycle

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        RegisterHotKey(Handle, HOTKEY_ID, 0, VK_F9);
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (_recorder is { IsRecording: true })
            StopRecording();

        UnregisterHotKey(Handle, HOTKEY_ID);
        _recorder?.Dispose();
        base.OnFormClosing(e);
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == WM_HOTKEY && m.WParam.ToInt32() == HOTKEY_ID)
            ToggleRecording();

        base.WndProc(ref m);
    }

    #endregion

    #region Recording Control

    private void ToggleRecording()
    {
        if (_recorder is { IsRecording: true })
            StopRecording();
        else
            StartRecording();
    }

    private void StartRecording()
    {
        try
        {
            if (!Directory.Exists(_outputFolder))
                Directory.CreateDirectory(_outputFolder);

            Rectangle captureArea;
            Func<Rectangle>? dynamicCaptureAreaProvider = null;

            if (cmbMode.SelectedIndex == 1)
            {
                if (_customRegion == Rectangle.Empty)
                {
                    MessageBox.Show(
                        Strings.NoRegionWarning,
                        Strings.Error,
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);
                    return;
                }
                captureArea = _customRegion;
            }
            else if (cmbMode.SelectedIndex == 2)
            {
                if (_selectedWindowHandle == IntPtr.Zero ||
                    !WindowCaptureHelper.TryGetWindowBounds(_selectedWindowHandle, out captureArea))
                {
                    MessageBox.Show(
                        Strings.NoWindowWarning,
                        Strings.Error,
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);
                    return;
                }

                _selectedWindowBounds = captureArea;
                dynamicCaptureAreaProvider = () =>
                {
                    if (WindowCaptureHelper.TryGetWindowBounds(_selectedWindowHandle, out var bounds))
                    {
                        _selectedWindowBounds = bounds;
                        return bounds;
                    }

                    return _selectedWindowBounds;
                };
            }
            else if (Screen.AllScreens.Length > 1 && cmbMonitor.SelectedIndex >= Screen.AllScreens.Length)
            {
                captureArea = SystemInformation.VirtualScreen;
            }
            else
            {
                captureArea = Screen.AllScreens[cmbMonitor.SelectedIndex].Bounds;
            }

            int fps = int.Parse(cmbFps.SelectedItem!.ToString()!);
            int quality = trkQuality.Value;
            int micIndex = chkMicrophone.Checked && cmbMicrophone.SelectedIndex >= 0
                ? cmbMicrophone.SelectedIndex
                : -1;

            _currentFile = Path.Combine(_outputFolder,
                $"Recording_{DateTime.Now:yyyy-MM-dd_HH-mm-ss}.avi");

            _recorder = new ScreenRecorder();
            _recorder.StartRecording(_currentFile, fps, quality, captureArea, micIndex, dynamicCaptureAreaProvider);

            btnRecord.Text = Strings.StopRecording;
            btnRecord.BackColor = Color.FromArgb(220, 53, 69);
            btnRecord.Enabled = true;
            SetControlsEnabled(false);

            lblStatus.Text = $"{Strings.Recording} {Path.GetFileName(_currentFile)}";
            lblStatus.ForeColor = Color.FromArgb(220, 53, 69);

            tmrUpdate.Start();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"{Strings.ErrorStarting}\n{ex.Message}",
                Strings.Error,
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }

    private async void StopRecording()
    {
        try
        {
            tmrUpdate.Stop();

            // Сохраняем диагностику ДО остановки
            string audioStatus = _recorder?.AudioStatus ?? "";
            int audioCallbacks = _recorder?.AudioCallbackCount ?? 0;
            float audioPeak = _recorder?.AudioPeakLevel ?? 0;
            int frames = _recorder?.FrameCount ?? 0;

            _recorder?.StopRecording();

            btnRecord.Text = Strings.StartRecording;
            btnRecord.BackColor = Color.FromArgb(40, 167, 69);
            btnRecord.Enabled = false; // блокируем на время склейки

            // Склейка видео + аудио → финальный AVI
            lblStatus.Text = Strings.IsEnglish
                ? $"Processing {frames} frames..."
                : $"Обработка {frames} кадров...";
            lblStatus.ForeColor = Color.FromArgb(0, 120, 215);

            var recorder = _recorder;
            await Task.Run(() => recorder?.MergeToAvi());

            // Формируем статус
            var sb = new StringBuilder();
            if (_currentFile != null && File.Exists(_currentFile))
            {
                var fi = new FileInfo(_currentFile);
                sb.Append($"{Strings.Saved} {fi.Name} ({Strings.FormatSize(fi.Length)})");
            }
            else
            {
                sb.Append(Strings.RecordingFinished);
            }

            // Аудио-диагностика
            if (audioStatus != "")
            {
                if (audioCallbacks > 0)
                    sb.Append($" | \uD83C\uDFA4 {audioCallbacks} cb, peak={audioPeak:P0}");
                else
                    sb.Append($" | \uD83C\uDFA4 {Strings.NoAudio}: {audioStatus}");
            }

            sb.Append($" | {frames} {(Strings.IsEnglish ? "frames" : "кадров")}");

            lblStatus.Text = sb.ToString();
            lblStatus.ForeColor = Color.FromArgb(40, 167, 69);

            UpdateStatusBar(TimeSpan.Zero, 0);
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"{Strings.ErrorStopping}\n{ex.Message}",
                Strings.Error,
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
        finally
        {
            _recorder?.Dispose();
            _recorder = null;

            // Важно: после склейки всегда возвращаем кнопку записи,
            // иначе следующую запись запустить нельзя.
            btnRecord.Text = Strings.StartRecording;
            btnRecord.BackColor = Color.FromArgb(40, 167, 69);
            btnRecord.Enabled = true;
            SetControlsEnabled(true);
        }
    }

    private void SetControlsEnabled(bool enabled)
    {
        cmbLanguage.Enabled = true; // всегда доступно
        // btnRecord управляется отдельно (активна во время записи для Stop)
        cmbMonitor.Enabled = enabled && cmbMode.SelectedIndex == 0;
        cmbMode.Enabled = enabled;
        btnSelectRegion.Enabled = enabled && (cmbMode.SelectedIndex == 1 || cmbMode.SelectedIndex == 2);
        cmbFps.Enabled = enabled;
        trkQuality.Enabled = enabled;
        chkMicrophone.Enabled = enabled;
        cmbMicrophone.Enabled = enabled && chkMicrophone.Checked;
        btnTestMic.Enabled = enabled;
        txtOutputFolder.Enabled = enabled;
        btnBrowse.Enabled = enabled;
        btnOpenFolder.Enabled = enabled;
        btnVideoEditor.Enabled = enabled;
    }

    #endregion

    #region Event Handlers

    private void cmbLanguage_SelectedIndexChanged(object? sender, EventArgs e)
    {
        Strings.IsEnglish = cmbLanguage.SelectedIndex == 1;
        ApplyLocalization();
    }

    private void cmbMode_SelectedIndexChanged(object? sender, EventArgs e)
    {
        bool isRegion = cmbMode.SelectedIndex == 1;
        bool isWindow = cmbMode.SelectedIndex == 2;
        btnSelectRegion.Enabled = isRegion || isWindow;
        btnSelectRegion.Text = isWindow ? Strings.SelectWindow : Strings.SelectRegion;
        cmbMonitor.Enabled = cmbMode.SelectedIndex == 0;
        UpdateRegionInfoLabel();
    }

    private void btnSelectRegion_Click(object? sender, EventArgs e)
    {
        if (cmbMode.SelectedIndex == 1)
        {
            Hide();
            Application.DoEvents();
            Thread.Sleep(300);

            using var selector = new RegionSelectorForm();
            if (selector.ShowDialog() == DialogResult.OK)
            {
                _customRegion = selector.SelectedRegion;
            }

            Show();
            Activate();
        }
        else if (cmbMode.SelectedIndex == 2)
        {
            using var picker = new WindowPickerForm();
            if (picker.ShowDialog(this) == DialogResult.OK && picker.SelectedWindow != null)
            {
                _selectedWindowHandle = picker.SelectedWindow.Handle;
                _selectedWindowTitle = picker.SelectedWindow.Title;
                _selectedWindowBounds = picker.SelectedWindow.Bounds;
            }
        }
        UpdateRegionInfoLabel();
    }

    private void chkMicrophone_CheckedChanged(object? sender, EventArgs e)
    {
        cmbMicrophone.Enabled = chkMicrophone.Checked;
    }

    private void trkQuality_Scroll(object? sender, EventArgs e)
    {
        lblQualityValue.Text = trkQuality.Value.ToString();
    }

    private void btnBrowse_Click(object? sender, EventArgs e)
    {
        using var dialog = new FolderBrowserDialog
        {
            SelectedPath = _outputFolder,
            Description = Strings.SelectFolderDesc
        };

        if (dialog.ShowDialog() == DialogResult.OK)
        {
            _outputFolder = dialog.SelectedPath;
            txtOutputFolder.Text = _outputFolder;
        }
    }

    private void btnRecord_Click(object? sender, EventArgs e)
    {
        ToggleRecording();
    }

    /// <summary>
    /// Тест микрофона: записывает ~2.5 сек, показывает результат,
    /// предлагает прослушать запись.
    /// </summary>
    private async void btnTestMic_Click(object? sender, EventArgs e)
    {
        if (cmbMicrophone.Items.Count == 0 || cmbMicrophone.SelectedIndex < 0)
        {
            MessageBox.Show(Strings.MicNoDevice, Strings.MicTestTitle,
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        btnTestMic.Enabled = false;
        btnTestMic.Text = Strings.Testing;
        lblStatus.Text = Strings.IsEnglish
            ? "Recording mic test... Speak now!"
            : "Запись теста микрофона... Говорите!";
        lblStatus.ForeColor = Color.FromArgb(220, 53, 69);

        int deviceIndex = cmbMicrophone.SelectedIndex;
        var result = await Task.Run(() => ScreenRecorder.TestMicrophone(deviceIndex));

        btnTestMic.Enabled = true;
        btnTestMic.Text = Strings.TestMic;
        lblStatus.Text = Strings.Ready;
        lblStatus.ForeColor = Color.Gray;

        var sb = new StringBuilder();
        if (result.Success)
        {
            sb.AppendLine($"\u2713 {Strings.MicFormatFound}: {result.Format}");
            sb.AppendLine($"  {Strings.MicDataReceived}: {Strings.FormatSize(result.BytesRecorded)}");
            sb.AppendLine($"  {Strings.MicPeakLevel}: {result.PeakLevel:P0}");
            sb.AppendLine();

            if (result.HasSignal)
                sb.AppendLine($"\u2713 {Strings.MicWorking}");
            else
                sb.AppendLine($"\u26A0 {Strings.MicNoSignal}");

            sb.AppendLine();
            sb.AppendLine(Strings.MicPlaybackPrompt);
        }
        else
        {
            sb.AppendLine($"\u2717 {Strings.MicFailed}");
            foreach (var err in result.Errors)
                sb.AppendLine($"  - {err}");
        }

        // Показываем результат; если тест успешен — предлагаем прослушать
        if (result.Success && result.TempWavPath != null && File.Exists(result.TempWavPath))
        {
            var answer = MessageBox.Show(sb.ToString(), Strings.MicTestTitle,
                MessageBoxButtons.YesNo,
                result.HasSignal ? MessageBoxIcon.Information : MessageBoxIcon.Warning);

            if (answer == DialogResult.Yes)
            {
                try
                {
                    lblStatus.Text = Strings.IsEnglish ? "Playing back..." : "Воспроизведение...";
                    lblStatus.ForeColor = Color.FromArgb(0, 120, 215);

                    using var player = new System.Media.SoundPlayer(result.TempWavPath);
                    player.PlaySync();

                    lblStatus.Text = Strings.Ready;
                    lblStatus.ForeColor = Color.Gray;
                }
                catch (Exception ex)
                {
                    MessageBox.Show(
                        (Strings.IsEnglish ? "Playback error: " : "Ошибка воспроизведения: ") + ex.Message,
                        Strings.Error, MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }

            // Удаляем temp файл
            try { File.Delete(result.TempWavPath); } catch { }
        }
        else
        {
            MessageBox.Show(sb.ToString(), Strings.MicTestTitle,
                MessageBoxButtons.OK,
                result.Success ? MessageBoxIcon.Warning : MessageBoxIcon.Error);
        }
    }

    /// <summary>
    /// Открывает папку с записями в Проводнике.
    /// </summary>
    private void btnOpenFolder_Click(object? sender, EventArgs e)
    {
        if (!Directory.Exists(_outputFolder))
            Directory.CreateDirectory(_outputFolder);

        System.Diagnostics.Process.Start("explorer.exe", _outputFolder);
    }

    /// <summary>
    /// Открывает примитивный редактор видео:
    /// выбор файла из папки, обрезка start/end, экспорт AVI/GIF.
    /// </summary>
    private void btnVideoEditor_Click(object? sender, EventArgs e)
    {
        if (!Directory.Exists(_outputFolder))
            Directory.CreateDirectory(_outputFolder);

        using var editor = new VideoEditorForm(_outputFolder);
        editor.ShowDialog(this);
    }

    /// <summary>
    /// Открывает окно «О программе» с брендингом ASTAR IT.
    /// </summary>
    private void tsslAbout_Click(object? sender, EventArgs e)
    {
        using var about = new AboutForm();
        about.ShowDialog(this);
    }

    private void tmrUpdate_Tick(object? sender, EventArgs e)
    {
        if (_recorder is { IsRecording: true })
        {
            UpdateStatusBar(_recorder.Duration, _recorder.FileSize);

            // Показываем аудио-статус во время записи
            var statusText = $"{Strings.Recording} {Path.GetFileName(_currentFile)}";
            if (_recorder.AudioStatus != "")
            {
                statusText += $" | \uD83C\uDFA4 {_recorder.AudioStatus}";
                if (_recorder.AudioCallbackCount > 0)
                    statusText += $", {_recorder.AudioCallbackCount} cb";
            }
            lblStatus.Text = statusText;
        }
    }

    #endregion

    #region Helpers

    private void UpdateStatusBar(TimeSpan duration, long fileSize)
    {
        tsslDuration.Text = duration.ToString(@"hh\:mm\:ss");
        tsslFileSize.Text = Strings.FormatSize(fileSize);
    }

    private static string TrimText(string value, int maxLen)
    {
        if (string.IsNullOrEmpty(value) || value.Length <= maxLen)
            return value;
        return value[..(maxLen - 3)] + "...";
    }

    #endregion
}
