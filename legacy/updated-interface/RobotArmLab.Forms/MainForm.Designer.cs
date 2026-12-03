namespace RobotArmLab.Forms
{
    partial class MainForm
    {
        /// <summary>Required designer variable.</summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>Clean up any resources being used.</summary>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            components = new System.ComponentModel.Container();
            header = new GradientHeader();
            headerTools = new System.Windows.Forms.FlowLayoutPanel();
            btnStart = new PillButton();
            btnPause = new PillButton();
            btnReset = new PillButton();
            lblSpeed = new System.Windows.Forms.Label();
            cmbSpeed = new System.Windows.Forms.ComboBox();
            chkGravity = new ToggleSwitch();
            btnSaveCsv = new PillButton();
            lblSimTime = new System.Windows.Forms.Label();
            quickBar = new System.Windows.Forms.FlowLayoutPanel();
            lblQuick = new System.Windows.Forms.Label();
            txtQuick = new System.Windows.Forms.TextBox();
            btnWrite = new PillButton();
            lblStatus = new System.Windows.Forms.Label();
            splitMain = new System.Windows.Forms.SplitContainer();
            cardSettings = new Card();
            settingsPages = new PageSwitcher();
            pageParameters = new System.Windows.Forms.Panel();
            propertyGrid = new System.Windows.Forms.PropertyGrid();
            btnDefaults = new System.Windows.Forms.Button();
            environmentPanel = new EnvironmentPanel();
            solverPanel = new SolverPanel();
            inputPanel = new InputPanel();
            controlPanel = new ControlPanel();
            taskPanel = new TaskPanel();
            splitRight = new System.Windows.Forms.SplitContainer();
            splitTop = new System.Windows.Forms.SplitContainer();
            cardScene = new Card();
            statusChip = new StatusChip();
            view3DHost = new System.Windows.Forms.Panel();
            readoutPanel = new ReadoutPanel();
            cardScopes = new Card();
            scopeHost = new System.Windows.Forms.Panel();
            cardDetails = new Card();
            detailPages = new PageSwitcher();
            aboutPanel = new AboutPanel();
            armView2D = new ArmView2D();
            timer = new System.Windows.Forms.Timer(components);
            saveCsvDialog = new System.Windows.Forms.SaveFileDialog();
            SuspendLayout();
            //
            // header: renk geçişli başlık; sağda koşu düğmeleri, hız, yerçekimi anahtarı, CSV, zaman
            //
            header.Dock = System.Windows.Forms.DockStyle.Top;
            header.Height = 74;
            header.Text = "Robot Kol Sanal Laboratuvarı";
            header.Subtitle = "ROBOTIS OpenMANIPULATOR-X  ·  KON 445E  ·  dinamik, kontrol ve görevler";
            header.Controls.Add(headerTools);
            headerTools.Dock = System.Windows.Forms.DockStyle.Right;
            headerTools.AutoSize = true;
            headerTools.WrapContents = false;
            headerTools.BackColor = System.Drawing.Color.Transparent;
            headerTools.Padding = new System.Windows.Forms.Padding(0, 19, 16, 0);
            headerTools.Controls.AddRange(new System.Windows.Forms.Control[] { btnStart, btnPause, btnReset, lblSpeed, cmbSpeed, chkGravity, btnSaveCsv, lblSimTime });
            btnStart.Configure("▶  Başlat", Theme.GoGradient, 112);
            btnStart.Click += btnStart_Click;
            btnPause.Configure("❚❚  Duraklat", Theme.PauseGradient, 116);
            btnPause.Click += btnPause_Click;
            btnReset.Configure("↺  Sıfırla", Theme.NeutralGradient, 104);
            btnReset.Click += btnReset_Click;
            lblSpeed.Text = "Hız";
            lblSpeed.AutoSize = true;
            lblSpeed.ForeColor = System.Drawing.Color.White;
            lblSpeed.BackColor = System.Drawing.Color.Transparent;
            lblSpeed.Margin = new System.Windows.Forms.Padding(14, 9, 4, 0);
            cmbSpeed.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            cmbSpeed.Items.AddRange(new object[] { "0,25×", "0,5×", "1×", "2×", "4×" });
            cmbSpeed.Width = 70;
            cmbSpeed.Margin = new System.Windows.Forms.Padding(0, 5, 10, 0);
            cmbSpeed.SelectedIndexChanged += cmbSpeed_SelectedIndexChanged;
            chkGravity.Text = "Yerçekimi ileri besleme (PD+G)";
            chkGravity.Width = 250;
            chkGravity.Height = 34;
            chkGravity.CheckedChanged += chkGravity_CheckedChanged;
            btnSaveCsv.Configure("CSV kaydet", Theme.NeutralGradient, 104);
            btnSaveCsv.Click += btnSaveCsv_Click;
            lblSimTime.Text = "t = 0,000 s";
            lblSimTime.AutoSize = false;
            lblSimTime.Size = new System.Drawing.Size(140, 34);
            lblSimTime.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
            lblSimTime.Font = Theme.Mono;
            lblSimTime.ForeColor = System.Drawing.Color.White;
            lblSimTime.BackColor = System.Drawing.Color.Transparent;
            //
            // quickBar: kalemle yaz, kategori menüleri (MainForm.TaskMenus.cs) ve ileti
            //
            quickBar.Dock = System.Windows.Forms.DockStyle.Top;
            quickBar.AutoSize = true;   // dar pencerede düğmeler ikinci satıra geçer
            quickBar.WrapContents = true;
            quickBar.Padding = new System.Windows.Forms.Padding(12, 10, 12, 0);
            quickBar.BackColor = Theme.Background;
            quickBar.Controls.AddRange(new System.Windows.Forms.Control[] { lblQuick, txtQuick, btnWrite, lblStatus });
            lblQuick.Text = "✎  Kalemle yaz:";
            lblQuick.AutoSize = true;
            lblQuick.Font = Theme.BodyBold;
            lblQuick.ForeColor = Theme.Accent;
            lblQuick.Margin = new System.Windows.Forms.Padding(0, 9, 6, 0);
            txtQuick.Width = 140;   // en çok 10 karakter; 1366 genişlikte çubuk tek satıra sığsın
            txtQuick.Font = Theme.Title;
            txtQuick.MaxLength = 10;
            txtQuick.Text = "KON445E";
            txtQuick.Margin = new System.Windows.Forms.Padding(0, 4, 8, 0);
            txtQuick.KeyDown += txtQuick_KeyDown;
            btnWrite.Configure("✍  Yaz", Theme.MainGradient, 96);
            btnWrite.Click += btnWrite_Click;
            lblStatus.AutoSize = true;
            lblStatus.ForeColor = Theme.Warn;
            lblStatus.Margin = new System.Windows.Forms.Padding(14, 9, 0, 0);
            //
            // splitMain: solda ayarlar kartı, sağda sahne, grafikler ve ayrıntılar
            //
            splitMain.Dock = System.Windows.Forms.DockStyle.Fill;
            splitMain.FixedPanel = System.Windows.Forms.FixedPanel.Panel1;
            splitMain.Size = new System.Drawing.Size(1440, 800);
            splitMain.SplitterDistance = 420;
            splitMain.SplitterWidth = 8;
            splitMain.Padding = new System.Windows.Forms.Padding(10, 6, 10, 10);
            splitMain.Panel1.Controls.Add(cardSettings);
            splitMain.Panel2.Controls.Add(splitRight);
            cardSettings.Dock = System.Windows.Forms.DockStyle.Fill;
            cardSettings.Text = "Deney ayarları";
            cardSettings.Controls.Add(settingsPages);
            settingsPages.Dock = System.Windows.Forms.DockStyle.Fill;
            pageParameters.Controls.Add(propertyGrid);
            pageParameters.Controls.Add(btnDefaults);
            propertyGrid.Dock = System.Windows.Forms.DockStyle.Fill;
            btnDefaults.Dock = System.Windows.Forms.DockStyle.Bottom;
            btnDefaults.Height = 34;
            btnDefaults.Text = "Varsayılana dön";
            btnDefaults.Click += btnDefaults_Click;
            splitRight.Dock = System.Windows.Forms.DockStyle.Fill;
            splitRight.Orientation = System.Windows.Forms.Orientation.Horizontal;
            splitRight.Size = new System.Drawing.Size(1000, 800);
            splitRight.SplitterDistance = 540;
            splitRight.SplitterWidth = 8;
            splitRight.Panel1.Controls.Add(splitTop);
            splitRight.Panel2.Controls.Add(cardDetails);
            splitTop.Dock = System.Windows.Forms.DockStyle.Fill;
            splitTop.Size = new System.Drawing.Size(1000, 540);
            splitTop.SplitterDistance = 540;
            splitTop.SplitterWidth = 8;
            splitTop.Panel1.Controls.Add(cardScene);
            splitTop.Panel2.Controls.Add(cardScopes);
            // cardScene: durum etiketi, 3B sahne (çalışma anında eklenir) ve canlı okuma kutuları
            cardScene.Dock = System.Windows.Forms.DockStyle.Fill;
            cardScene.Text = "3B sahne";
            cardScene.Subtitle = "sol tuş: döndür · sağ tuş: kaydır · tekerlek: yakınlaştır";
            cardScene.Controls.Add(view3DHost);
            cardScene.Controls.Add(readoutPanel);
            cardScene.Controls.Add(statusChip);
            statusChip.Dock = System.Windows.Forms.DockStyle.Top;
            readoutPanel.Dock = System.Windows.Forms.DockStyle.Bottom;
            view3DHost.Dock = System.Windows.Forms.DockStyle.Fill;
            cardScopes.Dock = System.Windows.Forms.DockStyle.Fill;
            cardScopes.Text = "Canlı grafikler";
            cardScopes.Subtitle = "fareyle üzerinde gezin: değer okuma";
            cardScopes.Accent = new System.Drawing.Color[] { Theme.AccentB, Theme.Good };
            cardScopes.Controls.Add(scopeHost);
            scopeHost.Dock = System.Windows.Forms.DockStyle.Fill;
            cardDetails.Dock = System.Windows.Forms.DockStyle.Fill;
            cardDetails.Text = "Ayrıntılar";
            cardDetails.Accent = Theme.HotGradient;
            cardDetails.Controls.Add(detailPages);
            detailPages.Dock = System.Windows.Forms.DockStyle.Fill;
            timer.Interval = 30;
            timer.Tick += timer_Tick;
            saveCsvDialog.DefaultExt = "csv";
            saveCsvDialog.FileName = "simulasyon.csv";
            saveCsvDialog.Filter = "CSV dosyası (*.csv)|*.csv";
            //
            // MainForm
            //
            AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            ClientSize = new System.Drawing.Size(1440, 900);
            Controls.Add(splitMain);
            Controls.Add(quickBar);
            Controls.Add(header);
            Name = "MainForm";
            StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            WindowState = System.Windows.Forms.FormWindowState.Maximized;
            Text = "Robot Kol Sanal Laboratuvarı — OpenMANIPULATOR-X";
            FormClosing += MainForm_FormClosing;
            ResumeLayout(false);
        }

        #endregion

        private GradientHeader header;
        private System.Windows.Forms.FlowLayoutPanel headerTools, quickBar;
        private PillButton btnStart, btnPause, btnReset, btnSaveCsv, btnWrite;
        private System.Windows.Forms.Label lblSpeed, lblSimTime, lblQuick, lblStatus;
        private System.Windows.Forms.ComboBox cmbSpeed;
        private System.Windows.Forms.TextBox txtQuick;
        private ToggleSwitch chkGravity;
        private System.Windows.Forms.SplitContainer splitMain, splitRight, splitTop;
        private Card cardSettings, cardScene, cardScopes, cardDetails;
        private PageSwitcher settingsPages, detailPages;
        private System.Windows.Forms.Panel pageParameters, view3DHost, scopeHost;
        private System.Windows.Forms.PropertyGrid propertyGrid;
        private System.Windows.Forms.Button btnDefaults;
        private EnvironmentPanel environmentPanel;
        private SolverPanel solverPanel;
        private InputPanel inputPanel;
        private ControlPanel controlPanel;
        private TaskPanel taskPanel;
        private StatusChip statusChip;
        private ReadoutPanel readoutPanel;
        private AboutPanel aboutPanel;
        private ArmView2D armView2D;
        private System.Windows.Forms.Timer timer;
        private System.Windows.Forms.SaveFileDialog saveCsvDialog;
    }
}
