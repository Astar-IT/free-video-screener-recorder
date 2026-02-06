namespace FreeScreenRecorder;

/// <summary>
/// Локализация интерфейса (русский / английский).
/// </summary>
public static class Strings
{
    public static bool IsEnglish { get; set; }

    // Form
    public static string FormTitle => "Free Screen Recorder";

    // Labels
    public static string Monitor => IsEnglish ? "Monitor:" : "Монитор:";
    public static string Mode => IsEnglish ? "Mode:" : "Режим:";
    public static string Fps => "FPS:";
    public static string Quality => IsEnglish ? "Quality:" : "Качество:";
    public static string Microphone => IsEnglish ? "Microphone:" : "Микрофон:";
    public static string Folder => IsEnglish ? "Folder:" : "Папка:";

    // Combo items
    public static string FullScreen => IsEnglish ? "Full screen" : "Весь экран";
    public static string ScreenRegion => IsEnglish ? "Screen region" : "Область экрана";
    public static string AllMonitors => IsEnglish ? "All monitors" : "Все мониторы";
    public static string PrimaryTag => IsEnglish ? "(primary)" : "(основной)";

    // Buttons
    public static string SelectRegion => IsEnglish ? "Select" : "Выбрать";
    public static string StartRecording => IsEnglish
        ? "\u25CF  START RECORDING  (F9)"
        : "\u25CF  \u041D\u0410\u0427\u0410\u0422\u042C \u0417\u0410\u041F\u0418\u0421\u042C  (F9)";
    public static string StopRecording => IsEnglish
        ? "\u25A0  STOP RECORDING  (F9)"
        : "\u25A0  \u041E\u0421\u0422\u0410\u041D\u041E\u0412\u0418\u0422\u042C  (F9)";
    public static string RecordMicrophone => IsEnglish
        ? "Record microphone audio"
        : "Записывать звук с микрофона";

    // Status
    public static string Ready => IsEnglish ? "Ready to record" : "Готов к записи";
    public static string Recording => IsEnglish ? "Recording:" : "Запись:";
    public static string Saved => IsEnglish ? "Saved:" : "Сохранено:";
    public static string RecordingFinished => IsEnglish ? "Recording finished" : "Запись завершена";

    // Errors
    public static string Error => IsEnglish ? "Error" : "Ошибка";
    public static string ErrorStarting => IsEnglish
        ? "Failed to start recording:"
        : "Ошибка начала записи:";
    public static string ErrorStopping => IsEnglish
        ? "Failed to stop recording:"
        : "Ошибка остановки записи:";
    public static string NoRegionWarning => IsEnglish
        ? "Please select a recording region first."
        : "Сначала выберите область записи.";

    // Dialogs
    public static string SelectFolderDesc => IsEnglish
        ? "Select folder for recordings"
        : "Выберите папку для сохранения записей";

    // Region selector
    public static string RegionHint => IsEnglish
        ? "Drag to select recording area. ESC \u2014 cancel."
        : "Выделите область для записи. ESC \u2014 отмена.";

    // Region info
    public static string NoRegionSelected => IsEnglish ? "not selected" : "не выбрана";

    // Format helpers
    public static string MonitorFormat(int index, int w, int h, bool primary)
    {
        string name = IsEnglish ? "Monitor" : "Монитор";
        string result = $"{name} {index}: {w}x{h}";
        if (primary) result += $" {PrimaryTag}";
        return result;
    }

    public static string AllMonitorsFormat(int w, int h) => $"{AllMonitors}: {w}x{h}";

    public static string RegionInfoFormat(int w, int h) => $"{w} x {h}";

    public static string FormatSize(long bytes)
    {
        string b = IsEnglish ? "B" : "Б";
        string kb = IsEnglish ? "KB" : "КБ";
        string mb = IsEnglish ? "MB" : "МБ";
        string gb = IsEnglish ? "GB" : "ГБ";

        return bytes switch
        {
            < 1024 => $"{bytes} {b}",
            < 1024 * 1024 => $"{bytes / 1024.0:F1} {kb}",
            < 1024L * 1024 * 1024 => $"{bytes / (1024.0 * 1024):F1} {mb}",
            _ => $"{bytes / (1024.0 * 1024 * 1024):F2} {gb}"
        };
    }
}
