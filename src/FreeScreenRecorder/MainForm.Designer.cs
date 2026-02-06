namespace FreeScreenRecorder;

partial class MainForm
{
    private System.ComponentModel.IContainer components = null;

    protected override void Dispose(bool disposing)
    {
        if (disposing && (components != null))
        {
            components.Dispose();
        }
        base.Dispose(disposing);
    }

    #region Windows Form Designer generated code

    private void InitializeComponent()
    {
        components = new System.ComponentModel.Container();

        cmbLanguage = new ComboBox();
        lblMonitor = new Label();
        cmbMonitor = new ComboBox();
        lblMode = new Label();
        cmbMode = new ComboBox();
        btnSelectRegion = new Button();
        lblRegionInfo = new Label();
        lblFps = new Label();
        cmbFps = new ComboBox();
        lblQuality = new Label();
        trkQuality = new TrackBar();
        lblQualityValue = new Label();
        chkMicrophone = new CheckBox();
        lblMic = new Label();
        cmbMicrophone = new ComboBox();
        lblFolder = new Label();
        txtOutputFolder = new TextBox();
        btnBrowse = new Button();
        btnRecord = new Button();
        lblStatus = new Label();
        statusStrip = new StatusStrip();
        tsslDuration = new ToolStripStatusLabel();
        tsslSeparator = new ToolStripStatusLabel();
        tsslFileSize = new ToolStripStatusLabel();
        tmrUpdate = new System.Windows.Forms.Timer(components);

        ((System.ComponentModel.ISupportInitialize)trkQuality).BeginInit();
        statusStrip.SuspendLayout();
        SuspendLayout();

        // === cmbLanguage ===
        cmbLanguage.DropDownStyle = ComboBoxStyle.DropDownList;
        cmbLanguage.Location = new Point(393, 14);
        cmbLanguage.Name = "cmbLanguage";
        cmbLanguage.Size = new Size(62, 23);
        cmbLanguage.Font = new Font("Segoe UI", 9F);
        cmbLanguage.SelectedIndexChanged += cmbLanguage_SelectedIndexChanged;

        // === lblMonitor ===
        lblMonitor.AutoSize = true;
        lblMonitor.Location = new Point(15, 17);
        lblMonitor.Name = "lblMonitor";
        lblMonitor.Text = "\u041C\u043E\u043D\u0438\u0442\u043E\u0440:";

        // === cmbMonitor ===
        cmbMonitor.DropDownStyle = ComboBoxStyle.DropDownList;
        cmbMonitor.Location = new Point(110, 14);
        cmbMonitor.Name = "cmbMonitor";
        cmbMonitor.Size = new Size(270, 23);

        // === lblMode ===
        lblMode.AutoSize = true;
        lblMode.Location = new Point(15, 49);
        lblMode.Name = "lblMode";
        lblMode.Text = "\u0420\u0435\u0436\u0438\u043C:";

        // === cmbMode ===
        cmbMode.DropDownStyle = ComboBoxStyle.DropDownList;
        cmbMode.Location = new Point(110, 46);
        cmbMode.Name = "cmbMode";
        cmbMode.Size = new Size(145, 23);
        cmbMode.SelectedIndexChanged += cmbMode_SelectedIndexChanged;

        // === btnSelectRegion ===
        btnSelectRegion.Location = new Point(264, 45);
        btnSelectRegion.Name = "btnSelectRegion";
        btnSelectRegion.Size = new Size(75, 25);
        btnSelectRegion.Text = "\u0412\u044B\u0431\u0440\u0430\u0442\u044C";
        btnSelectRegion.UseVisualStyleBackColor = true;
        btnSelectRegion.Enabled = false;
        btnSelectRegion.Click += btnSelectRegion_Click;

        // === lblRegionInfo ===
        lblRegionInfo.AutoSize = true;
        lblRegionInfo.Location = new Point(348, 49);
        lblRegionInfo.Name = "lblRegionInfo";
        lblRegionInfo.ForeColor = Color.Gray;
        lblRegionInfo.Text = "";

        // === lblFps ===
        lblFps.AutoSize = true;
        lblFps.Location = new Point(15, 81);
        lblFps.Name = "lblFps";
        lblFps.Text = "FPS:";

        // === cmbFps ===
        cmbFps.DropDownStyle = ComboBoxStyle.DropDownList;
        cmbFps.Location = new Point(110, 78);
        cmbFps.Name = "cmbFps";
        cmbFps.Size = new Size(70, 23);

        // === lblQuality ===
        lblQuality.AutoSize = true;
        lblQuality.Location = new Point(200, 81);
        lblQuality.Name = "lblQuality";
        lblQuality.Text = "\u041A\u0430\u0447\u0435\u0441\u0442\u0432\u043E:";

        // === trkQuality ===
        trkQuality.Location = new Point(275, 75);
        trkQuality.Maximum = 100;
        trkQuality.Minimum = 10;
        trkQuality.Name = "trkQuality";
        trkQuality.Size = new Size(135, 45);
        trkQuality.TickFrequency = 10;
        trkQuality.Value = 70;
        trkQuality.Scroll += trkQuality_Scroll;

        // === lblQualityValue ===
        lblQualityValue.AutoSize = true;
        lblQualityValue.Location = new Point(415, 81);
        lblQualityValue.Name = "lblQualityValue";
        lblQualityValue.Text = "70";
        lblQualityValue.Font = new Font(Font.FontFamily, Font.Size, FontStyle.Bold);

        // === chkMicrophone ===
        chkMicrophone.Location = new Point(15, 114);
        chkMicrophone.Name = "chkMicrophone";
        chkMicrophone.Size = new Size(300, 22);
        chkMicrophone.Text = "\u0417\u0430\u043F\u0438\u0441\u044B\u0432\u0430\u0442\u044C \u0437\u0432\u0443\u043A \u0441 \u043C\u0438\u043A\u0440\u043E\u0444\u043E\u043D\u0430";
        chkMicrophone.CheckedChanged += chkMicrophone_CheckedChanged;

        // === lblMic ===
        lblMic.AutoSize = true;
        lblMic.Location = new Point(15, 145);
        lblMic.Name = "lblMic";
        lblMic.Text = "\u041C\u0438\u043A\u0440\u043E\u0444\u043E\u043D:";

        // === cmbMicrophone ===
        cmbMicrophone.DropDownStyle = ComboBoxStyle.DropDownList;
        cmbMicrophone.Enabled = false;
        cmbMicrophone.Location = new Point(110, 142);
        cmbMicrophone.Name = "cmbMicrophone";
        cmbMicrophone.Size = new Size(345, 23);

        // === lblFolder ===
        lblFolder.AutoSize = true;
        lblFolder.Location = new Point(15, 177);
        lblFolder.Name = "lblFolder";
        lblFolder.Text = "\u041F\u0430\u043F\u043A\u0430:";

        // === txtOutputFolder ===
        txtOutputFolder.Location = new Point(110, 174);
        txtOutputFolder.Name = "txtOutputFolder";
        txtOutputFolder.ReadOnly = true;
        txtOutputFolder.Size = new Size(305, 23);
        txtOutputFolder.BackColor = SystemColors.Window;

        // === btnBrowse ===
        btnBrowse.Location = new Point(420, 173);
        btnBrowse.Name = "btnBrowse";
        btnBrowse.Size = new Size(35, 25);
        btnBrowse.Text = "...";
        btnBrowse.UseVisualStyleBackColor = true;
        btnBrowse.Click += btnBrowse_Click;

        // === btnRecord ===
        btnRecord.FlatStyle = FlatStyle.Flat;
        btnRecord.BackColor = Color.FromArgb(40, 167, 69);
        btnRecord.ForeColor = Color.White;
        btnRecord.Font = new Font("Segoe UI", 13F, FontStyle.Bold);
        btnRecord.Location = new Point(15, 212);
        btnRecord.Name = "btnRecord";
        btnRecord.Size = new Size(440, 50);
        btnRecord.Text = "\u25CF  \u041D\u0410\u0427\u0410\u0422\u042C \u0417\u0410\u041F\u0418\u0421\u042C  (F9)";
        btnRecord.FlatAppearance.BorderSize = 0;
        btnRecord.Cursor = Cursors.Hand;
        btnRecord.Click += btnRecord_Click;

        // === lblStatus ===
        lblStatus.Location = new Point(15, 274);
        lblStatus.Name = "lblStatus";
        lblStatus.Size = new Size(440, 20);
        lblStatus.Text = "\u0413\u043E\u0442\u043E\u0432 \u043A \u0437\u0430\u043F\u0438\u0441\u0438";
        lblStatus.ForeColor = Color.Gray;

        // === statusStrip ===
        statusStrip.Items.AddRange(new ToolStripItem[] {
            tsslDuration, tsslSeparator, tsslFileSize
        });
        statusStrip.Name = "statusStrip";

        // === tsslDuration ===
        tsslDuration.Name = "tsslDuration";
        tsslDuration.Text = "00:00:00";

        // === tsslSeparator ===
        tsslSeparator.Name = "tsslSeparator";
        tsslSeparator.Spring = true;
        tsslSeparator.Text = "";

        // === tsslFileSize ===
        tsslFileSize.Name = "tsslFileSize";
        tsslFileSize.Text = "0 \u0411";

        // === tmrUpdate ===
        tmrUpdate.Interval = 500;
        tmrUpdate.Tick += tmrUpdate_Tick;

        // === MainForm ===
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(470, 325);
        Controls.Add(cmbLanguage);
        Controls.Add(lblMonitor);
        Controls.Add(cmbMonitor);
        Controls.Add(lblMode);
        Controls.Add(cmbMode);
        Controls.Add(btnSelectRegion);
        Controls.Add(lblRegionInfo);
        Controls.Add(lblFps);
        Controls.Add(cmbFps);
        Controls.Add(lblQuality);
        Controls.Add(trkQuality);
        Controls.Add(lblQualityValue);
        Controls.Add(chkMicrophone);
        Controls.Add(lblMic);
        Controls.Add(cmbMicrophone);
        Controls.Add(lblFolder);
        Controls.Add(txtOutputFolder);
        Controls.Add(btnBrowse);
        Controls.Add(btnRecord);
        Controls.Add(lblStatus);
        Controls.Add(statusStrip);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        Text = "Free Screen Recorder";
        Name = "MainForm";

        ((System.ComponentModel.ISupportInitialize)trkQuality).EndInit();
        statusStrip.ResumeLayout(false);
        statusStrip.PerformLayout();
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private ComboBox cmbLanguage;
    private Label lblMonitor;
    private ComboBox cmbMonitor;
    private Label lblMode;
    private ComboBox cmbMode;
    private Button btnSelectRegion;
    private Label lblRegionInfo;
    private Label lblFps;
    private ComboBox cmbFps;
    private Label lblQuality;
    private TrackBar trkQuality;
    private Label lblQualityValue;
    private CheckBox chkMicrophone;
    private Label lblMic;
    private ComboBox cmbMicrophone;
    private Label lblFolder;
    private TextBox txtOutputFolder;
    private Button btnBrowse;
    private Button btnRecord;
    private Label lblStatus;
    private StatusStrip statusStrip;
    private ToolStripStatusLabel tsslDuration;
    private ToolStripStatusLabel tsslSeparator;
    private ToolStripStatusLabel tsslFileSize;
    private System.Windows.Forms.Timer tmrUpdate;
}
