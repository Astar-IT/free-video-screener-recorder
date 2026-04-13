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
    public static string ApplicationWindow => IsEnglish ? "Application window" : "Окно программы";
    public static string AllMonitors => IsEnglish ? "All monitors" : "Все мониторы";
    public static string PrimaryTag => IsEnglish ? "(primary)" : "(основной)";

    // Buttons
    public static string SelectRegion => IsEnglish ? "Select" : "Выбрать";
    public static string SelectWindow => IsEnglish ? "Select window" : "Выбрать окно";
    public static string StartRecording => IsEnglish
        ? "\u25CF  START RECORDING  (F9)"
        : "\u25CF  \u041D\u0410\u0427\u0410\u0422\u042C \u0417\u0410\u041F\u0418\u0421\u042C  (F9)";
    public static string StopRecording => IsEnglish
        ? "\u25A0  STOP RECORDING  (F9)"
        : "\u25A0  \u041E\u0421\u0422\u0410\u041D\u041E\u0412\u0418\u0422\u042C  (F9)";
    public static string RecordMicrophone => IsEnglish
        ? "Record microphone audio"
        : "Записывать звук с микрофона";
    public static string TestMic => IsEnglish ? "Test" : "Тест";
    public static string Testing => IsEnglish ? "Testing..." : "Тест...";
    public static string OpenFolder => IsEnglish ? "\uD83D\uDCC2 Open folder" : "\uD83D\uDCC2 Открыть папку";
    public static string VideoEditor => IsEnglish ? "\uD83C\uDFAC Video editor" : "\uD83C\uDFAC Видеоредактор";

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
    public static string NoWindowWarning => IsEnglish
        ? "Please select an application window first."
        : "Сначала выберите окно программы.";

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
    public static string NoWindowSelected => IsEnglish ? "window not selected" : "окно не выбрано";

    // Mic test
    public static string MicTestTitle => IsEnglish ? "Microphone Test" : "Тест микрофона";
    public static string MicFormatFound => IsEnglish ? "Format" : "Формат";
    public static string MicDataReceived => IsEnglish ? "Data received" : "Данные получены";
    public static string MicPeakLevel => IsEnglish ? "Peak level" : "Пиковый уровень";
    public static string MicWorking => IsEnglish
        ? "Microphone is working! Sound signal detected."
        : "Микрофон работает! Звуковой сигнал обнаружен.";
    public static string MicNoSignal => IsEnglish
        ? "Microphone opened, but no sound signal detected.\nCheck if the microphone is not muted and try speaking into it."
        : "Микрофон открыт, но звуковой сигнал не обнаружен.\nПроверьте, что микрофон не отключён, и попробуйте говорить в него.";
    public static string MicFailed => IsEnglish
        ? "Failed to open microphone. No supported audio format found."
        : "Не удалось открыть микрофон. Не найден поддерживаемый формат.";
    public static string MicNoDevice => IsEnglish
        ? "No microphone selected."
        : "Микрофон не выбран.";

    // Mic playback
    public static string MicPlaybackPrompt => IsEnglish
        ? "Play back the recording to hear yourself?\n(Click Yes to listen)"
        : "Воспроизвести запись, чтобы услышать себя?\n(Нажмите Да для прослушивания)";

    // Audio status during recording
    public static string AudioBlocks => IsEnglish ? "audio blocks" : "аудиоблоков";
    public static string NoAudio => IsEnglish ? "no audio" : "без звука";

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
    public static string WindowInfoFormat(string title, int w, int h) => $"{title} ({w}x{h})";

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
