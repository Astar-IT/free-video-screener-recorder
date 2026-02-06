using System.Diagnostics;
using System.Reflection;

namespace FreeScreenRecorder;

/// <summary>
/// Окно «О программе» с брендингом ASTAR IT.
/// </summary>
public sealed class AboutForm : Form
{
    public AboutForm()
    {
        InitUI();
    }

    private void InitUI()
    {
        Text = Strings.IsEnglish ? "About" : "О программе";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        ClientSize = new Size(420, 310);
        BackColor = Color.White;

        string version = Assembly.GetExecutingAssembly().GetName().Version?.ToString(3) ?? "1.0.0";

        // === Заголовок ===
        var lblTitle = new Label
        {
            Text = "Free Screen Recorder",
            Font = new Font("Segoe UI", 18F, FontStyle.Bold),
            ForeColor = Color.FromArgb(30, 30, 30),
            Location = new Point(20, 20),
            AutoSize = true
        };

        // === Версия ===
        var lblVersion = new Label
        {
            Text = $"v{version}",
            Font = new Font("Segoe UI", 11F),
            ForeColor = Color.FromArgb(100, 100, 100),
            Location = new Point(22, 55),
            AutoSize = true
        };

        // === Подзаголовок ===
        var lblSubtitle = new Label
        {
            Text = Strings.IsEnglish
                ? "Free alternative to Bandicam — no limits, no watermarks"
                : "Бесплатная альтернатива Bandicam — без ограничений, без водяных знаков",
            Font = new Font("Segoe UI", 9F),
            ForeColor = Color.FromArgb(80, 80, 80),
            Location = new Point(22, 82),
            Size = new Size(380, 36)
        };

        // === Разделитель ===
        var separator1 = new Label
        {
            BorderStyle = BorderStyle.Fixed3D,
            Location = new Point(20, 122),
            Size = new Size(380, 2)
        };

        // === Разработчик ===
        var lblDeveloper = new Label
        {
            Text = Strings.IsEnglish ? "Developed by:" : "Разработчик:",
            Font = new Font("Segoe UI", 9F),
            ForeColor = Color.FromArgb(120, 120, 120),
            Location = new Point(22, 135),
            AutoSize = true
        };

        var lblCompany = new Label
        {
            Text = "ASTAR IT",
            Font = new Font("Segoe UI", 14F, FontStyle.Bold),
            ForeColor = Color.FromArgb(0, 120, 215),
            Location = new Point(20, 155),
            AutoSize = true
        };

        var lblCity = new Label
        {
            Text = Strings.IsEnglish
                ? "IT company, Chelyabinsk, Russia"
                : "IT-компания, Челябинск, Россия",
            Font = new Font("Segoe UI", 9F),
            ForeColor = Color.FromArgb(100, 100, 100),
            Location = new Point(22, 182),
            AutoSize = true
        };

        // === Ссылка на сайт ===
        var lnkWebsite = new LinkLabel
        {
            Text = "astar-it.com",
            Font = new Font("Segoe UI", 10F),
            Location = new Point(20, 208),
            AutoSize = true
        };
        lnkWebsite.LinkClicked += (_, _) =>
            Process.Start(new ProcessStartInfo("https://astar-it.com") { UseShellExecute = true });

        // === Ссылка на GitHub ===
        var lnkGithub = new LinkLabel
        {
            Text = "github.com/Astar-IT/free-video-screener-recorder",
            Font = new Font("Segoe UI", 9F),
            Location = new Point(20, 232),
            AutoSize = true
        };
        lnkGithub.LinkClicked += (_, _) =>
            Process.Start(new ProcessStartInfo("https://github.com/Astar-IT/free-video-screener-recorder") { UseShellExecute = true });

        // === Лицензия ===
        var lblLicense = new Label
        {
            Text = Strings.IsEnglish
                ? "License: MIT — 100% free and open source"
                : "Лицензия: MIT — 100% бесплатно и с открытым кодом",
            Font = new Font("Segoe UI", 8.5F),
            ForeColor = Color.FromArgb(100, 100, 100),
            Location = new Point(22, 258),
            AutoSize = true
        };

        // === Кнопка OK ===
        var btnOk = new Button
        {
            Text = "OK",
            DialogResult = DialogResult.OK,
            Size = new Size(80, 30),
            Location = new Point(320, 270),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(0, 120, 215),
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 9F, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        btnOk.FlatAppearance.BorderSize = 0;

        AcceptButton = btnOk;
        CancelButton = btnOk;

        Controls.AddRange(new Control[]
        {
            lblTitle, lblVersion, lblSubtitle, separator1,
            lblDeveloper, lblCompany, lblCity,
            lnkWebsite, lnkGithub, lblLicense, btnOk
        });
    }
}
