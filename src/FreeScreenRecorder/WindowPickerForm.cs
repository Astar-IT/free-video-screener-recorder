namespace FreeScreenRecorder;

public sealed class WindowPickerForm : Form
{
    private readonly ListBox _lstWindows = new();
    private readonly Label _lblInfo = new();
    private readonly Button _btnRefresh = new();
    private readonly Button _btnSelect = new();
    private readonly Button _btnCancel = new();
    private readonly int _excludeProcessId = Environment.ProcessId;

    internal WindowCaptureTarget? SelectedWindow { get; private set; }

    public WindowPickerForm()
    {
        InitializeLayout();
        ReloadWindows();
    }

    private void InitializeLayout()
    {
        Text = T("Выбор окна программы", "Select application window");
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MinimizeBox = false;
        MaximizeBox = false;
        ShowInTaskbar = false;
        ClientSize = new Size(720, 420);

        var lblTitle = new Label
        {
            AutoSize = true,
            Location = new Point(12, 12),
            Text = T("Выберите окно для записи:", "Select a window to record:")
        };

        _lstWindows.Location = new Point(12, 35);
        _lstWindows.Size = new Size(696, 304);
        _lstWindows.SelectedIndexChanged += (_, _) =>
            _btnSelect.Enabled = _lstWindows.SelectedItem is WindowCaptureTarget;
        _lstWindows.DoubleClick += (_, _) => TrySelectCurrent();

        _lblInfo.Location = new Point(12, 345);
        _lblInfo.Size = new Size(696, 30);
        _lblInfo.ForeColor = Color.Gray;

        _btnRefresh.Location = new Point(12, 382);
        _btnRefresh.Size = new Size(96, 28);
        _btnRefresh.Text = T("Обновить", "Refresh");
        _btnRefresh.Click += (_, _) => ReloadWindows();

        _btnCancel.Location = new Point(612, 382);
        _btnCancel.Size = new Size(96, 28);
        _btnCancel.Text = T("Отмена", "Cancel");
        _btnCancel.Click += (_, _) => DialogResult = DialogResult.Cancel;

        _btnSelect.Location = new Point(510, 382);
        _btnSelect.Size = new Size(96, 28);
        _btnSelect.Text = T("Выбрать", "Select");
        _btnSelect.Enabled = false;
        _btnSelect.Click += (_, _) => TrySelectCurrent();

        Controls.Add(lblTitle);
        Controls.Add(_lstWindows);
        Controls.Add(_lblInfo);
        Controls.Add(_btnRefresh);
        Controls.Add(_btnSelect);
        Controls.Add(_btnCancel);

        CancelButton = _btnCancel;
        AcceptButton = _btnSelect;
    }

    private void ReloadWindows()
    {
        var windows = WindowCaptureHelper.GetCapturableWindows(_excludeProcessId);

        _lstWindows.BeginUpdate();
        _lstWindows.Items.Clear();
        foreach (var window in windows)
            _lstWindows.Items.Add(window);
        _lstWindows.EndUpdate();

        _btnSelect.Enabled = false;

        if (windows.Count == 0)
        {
            _lblInfo.Text = T(
                "Подходящие окна не найдены. Откройте программу и нажмите Обновить.",
                "No capturable windows found. Open a program and click Refresh.");
            _lblInfo.ForeColor = Color.FromArgb(220, 53, 69);
        }
        else
        {
            _lblInfo.Text = T(
                $"Найдено окон: {windows.Count}.",
                $"Windows found: {windows.Count}.");
            _lblInfo.ForeColor = Color.FromArgb(40, 167, 69);
        }
    }

    private void TrySelectCurrent()
    {
        if (_lstWindows.SelectedItem is not WindowCaptureTarget selected)
            return;

        SelectedWindow = selected;
        DialogResult = DialogResult.OK;
    }

    private static string T(string ru, string en) => Strings.IsEnglish ? en : ru;
}
