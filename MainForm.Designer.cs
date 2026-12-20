#nullable enable

namespace W0ltDriverInstaller;

partial class MainForm
{
    private System.ComponentModel.IContainer? components = null;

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
        System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(MainForm));
        _headerPanel = new Panel();
        _headerTitle = new Label();
        _bottomPanel = new Panel();
        _statusLabel = new Label();
        _progressLabel = new Label();
        _progressBar = new ProgressBar();
        _startButton = new Button();
        _cancelButton = new Button();
        _showLogButton = new Button();
        _logPanel = new Panel();
        _logBox = new RichTextBox();
        _settingsPage = new TabPage();
        _languageTitle = new Label();
        _language = new ComboBox();
        _settingsPathTitle = new Label();
        _settingsPath = new TextBox();
        _settingsBrowseButton = new Button();
        _settingsLogsTitle = new Label();
        _saveLogs = new CheckBox();
        _settingsSaveButton = new Button();
        _historyPage = new TabPage();
        _historyList = new ListBox();
        _refreshButton = new Button();
        _historyRestoreButton = new Button();
        _historyOpenButton = new Button();
        _restorePage = new TabPage();
        _restoreTitle = new Label();
        _restoreSourcePanel = new Panel();
        _restoreSource = new TextBox();
        _restoreBrowseButton = new Button();
        _restoreLoadButton = new Button();
        _restoreSummaryPanel = new Panel();
        _restoreSummaryTitle = new Label();
        _restoreSummary = new Label();
        _restoreOptionsPanel = new Panel();
        _restoreDrivers = new CheckBox();
        _restoreNetwork = new CheckBox();
        _restoreUserData = new CheckBox();
        _restoreSystem = new CheckBox();
        _conflictTitle = new Label();
        _conflictPolicy = new ComboBox();
        _backupPage = new TabPage();
        _backupTitle = new Label();
        _estimatedSizeCard = new Panel();
        _estimatedTitle = new Label();
        _estimateValue = new Label();
        _estimateFilesValue = new Label();
        _freeSpaceCard = new Panel();
        _freeSpaceTitle = new Label();
        _freeValue = new Label();
        _selectedModulesCard = new Panel();
        _selectedModulesTitle = new Label();
        _selectedValue = new Label();
        _destinationPanel = new Panel();
        _destinationTitle = new Label();
        _destination = new TextBox();
        _destinationBrowseButton = new Button();
        _folderMode = new RadioButton();
        _archiveMode = new RadioButton();
        _modulesPanel = new Panel();
        _drivers = new CheckBox();
        _network = new CheckBox();
        _userData = new CheckBox();
        _system = new CheckBox();
        _userFoldersPanel = new Panel();
        _folderList = new ListBox();
        _addFolderButton = new Button();
        _removeFolderButton = new Button();
        _skipLarge = new CheckBox();
        _excludeTemp = new CheckBox();
        _tabs = new TabControl();
        _driverSearchPage = new TabPage();
        _dsTitle = new Label();
        _dsHint = new Label();
        _dsOemInfoLabel = new Label();
        _dsScanWuButton = new Button();
        _dsScanDevicesButton = new Button();
        _dsSearchButton = new Button();
        _dsQuery = new TextBox();
        _dsOemFindButton = new Button();
        _dsOemSiteButton = new Button();
        _dsHwidWebButton = new Button();
        _dsUrlButton = new Button();
        _dsList = new DropListView();
        _dsColSource = new ColumnHeader();
        _dsColTitle = new ColumnHeader();
        _dsColProvider = new ColumnHeader();
        _dsColClass = new ColumnHeader();
        _dsColModel = new ColumnHeader();
        _dsColDate = new ColumnHeader();
        _dsColSize = new ColumnHeader();
        _dsOpenFolderButton = new Button();
        _dsAddButton = new Button();
        _dsRemoveButton = new Button();
        _dsDownloadButton = new Button();
        _dsInstallButton = new Button();
        _headerPanel.SuspendLayout();
        _bottomPanel.SuspendLayout();
        _logPanel.SuspendLayout();
        _settingsPage.SuspendLayout();
        _historyPage.SuspendLayout();
        _restorePage.SuspendLayout();
        _restoreSourcePanel.SuspendLayout();
        _restoreSummaryPanel.SuspendLayout();
        _restoreOptionsPanel.SuspendLayout();
        _backupPage.SuspendLayout();
        _estimatedSizeCard.SuspendLayout();
        _freeSpaceCard.SuspendLayout();
        _selectedModulesCard.SuspendLayout();
        _destinationPanel.SuspendLayout();
        _modulesPanel.SuspendLayout();
        _userFoldersPanel.SuspendLayout();
        _tabs.SuspendLayout();
        _driverSearchPage.SuspendLayout();
        SuspendLayout();
        // 
        // _headerPanel
        // 
        _headerPanel.BackColor = Color.FromArgb(22, 25, 32);
        _headerPanel.Controls.Add(_headerTitle);
        _headerPanel.Dock = DockStyle.Top;
        _headerPanel.Location = new Point(18, 18);
        _headerPanel.Name = "_headerPanel";
        _headerPanel.Size = new Size(1068, 48);
        _headerPanel.TabIndex = 0;
        // 
        // _headerTitle
        // 
        _headerTitle.AutoSize = true;
        _headerTitle.Font = new Font("Segoe UI Semibold", 15F);
        _headerTitle.ForeColor = Color.FromArgb(245, 197, 24);
        _headerTitle.Location = new Point(14, 10);
        _headerTitle.Name = "_headerTitle";
        _headerTitle.Size = new Size(186, 28);
        _headerTitle.TabIndex = 0;
        _headerTitle.Text = "W0ltDriver Installer";
        _headerTitle.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // _bottomPanel
        // 
        _bottomPanel.BackColor = Color.FromArgb(22, 25, 32);
        _bottomPanel.Controls.Add(_statusLabel);
        _bottomPanel.Controls.Add(_progressLabel);
        _bottomPanel.Controls.Add(_progressBar);
        _bottomPanel.Controls.Add(_startButton);
        _bottomPanel.Controls.Add(_cancelButton);
        _bottomPanel.Controls.Add(_showLogButton);
        _bottomPanel.Controls.Add(_logPanel);
        _bottomPanel.Dock = DockStyle.Bottom;
        _bottomPanel.Location = new Point(18, 663);
        _bottomPanel.Name = "_bottomPanel";
        _bottomPanel.Size = new Size(1068, 80);
        _bottomPanel.TabIndex = 2;
        // 
        // _statusLabel
        // 
        _statusLabel.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        _statusLabel.ForeColor = Color.FromArgb(156, 163, 175);
        _statusLabel.Location = new Point(10, 9);
        _statusLabel.Name = "_statusLabel";
        _statusLabel.Size = new Size(575, 28);
        _statusLabel.TabIndex = 0;
        _statusLabel.Text = "Ready";
        _statusLabel.TextAlign = ContentAlignment.MiddleCenter;
        // 
        // _progressLabel
        // 
        _progressLabel.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _progressLabel.ForeColor = Color.FromArgb(245, 197, 24);
        _progressLabel.Location = new Point(593, 9);
        _progressLabel.Name = "_progressLabel";
        _progressLabel.Size = new Size(72, 28);
        _progressLabel.TabIndex = 1;
        _progressLabel.Text = "0%";
        _progressLabel.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // _progressBar
        // 
        _progressBar.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _progressBar.Location = new Point(671, 12);
        _progressBar.Name = "_progressBar";
        _progressBar.Size = new Size(125, 22);
        _progressBar.Style = ProgressBarStyle.Continuous;
        _progressBar.TabIndex = 2;
        // 
        // _startButton
        // 
        _startButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _startButton.BackColor = Color.FromArgb(245, 197, 24);
        _startButton.Cursor = Cursors.Hand;
        _startButton.FlatAppearance.BorderColor = Color.FromArgb(245, 197, 24);
        _startButton.FlatAppearance.MouseOverBackColor = Color.FromArgb(255, 214, 51);
        _startButton.FlatStyle = FlatStyle.Flat;
        _startButton.Font = new Font("Segoe UI Semibold", 9F);
        _startButton.ForeColor = Color.FromArgb(15, 17, 21);
        _startButton.Location = new Point(806, 8);
        _startButton.Name = "_startButton";
        _startButton.Size = new Size(120, 30);
        _startButton.TabIndex = 3;
        _startButton.Text = "Start";
        _startButton.UseVisualStyleBackColor = false;
        // 
        // _cancelButton
        // 
        _cancelButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _cancelButton.BackColor = Color.FromArgb(29, 33, 42);
        _cancelButton.Cursor = Cursors.Hand;
        _cancelButton.Enabled = false;
        _cancelButton.FlatAppearance.BorderColor = Color.FromArgb(43, 49, 62);
        _cancelButton.FlatAppearance.MouseOverBackColor = Color.FromArgb(43, 49, 62);
        _cancelButton.FlatStyle = FlatStyle.Flat;
        _cancelButton.Font = new Font("Segoe UI Semibold", 9F);
        _cancelButton.ForeColor = Color.FromArgb(243, 244, 246);
        _cancelButton.Location = new Point(934, 8);
        _cancelButton.Name = "_cancelButton";
        _cancelButton.Size = new Size(124, 30);
        _cancelButton.TabIndex = 4;
        _cancelButton.Text = "Cancel";
        _cancelButton.UseVisualStyleBackColor = false;
        // 
        // _showLogButton
        // 
        _showLogButton.BackColor = Color.FromArgb(29, 33, 42);
        _showLogButton.Cursor = Cursors.Hand;
        _showLogButton.FlatAppearance.BorderColor = Color.FromArgb(43, 49, 62);
        _showLogButton.FlatAppearance.MouseOverBackColor = Color.FromArgb(43, 49, 62);
        _showLogButton.FlatStyle = FlatStyle.Flat;
        _showLogButton.Font = new Font("Segoe UI Semibold", 9F);
        _showLogButton.ForeColor = Color.FromArgb(243, 244, 246);
        _showLogButton.Location = new Point(10, 44);
        _showLogButton.Name = "_showLogButton";
        _showLogButton.Size = new Size(175, 28);
        _showLogButton.TabIndex = 5;
        _showLogButton.Text = "Show / Hide Log";
        _showLogButton.UseVisualStyleBackColor = false;
        // 
        // _logPanel
        // 
        _logPanel.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        _logPanel.Controls.Add(_logBox);
        _logPanel.Location = new Point(10, 74);
        _logPanel.Name = "_logPanel";
        _logPanel.Size = new Size(1048, 1);
        _logPanel.TabIndex = 6;
        _logPanel.Visible = false;
        // 
        // _logBox
        // 
        _logBox.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        _logBox.BackColor = Color.FromArgb(12, 14, 18);
        _logBox.BorderStyle = BorderStyle.FixedSingle;
        _logBox.Font = new Font("Consolas", 9F);
        _logBox.ForeColor = Color.FromArgb(156, 163, 175);
        _logBox.Location = new Point(0, 0);
        _logBox.Name = "_logBox";
        _logBox.ReadOnly = true;
        _logBox.Size = new Size(1048, 1);
        _logBox.TabIndex = 0;
        _logBox.Text = "";
        // 
        // _settingsPage
        // 
        _settingsPage.BackColor = Color.FromArgb(15, 17, 21);
        _settingsPage.Controls.Add(_languageTitle);
        _settingsPage.Controls.Add(_language);
        _settingsPage.Controls.Add(_settingsPathTitle);
        _settingsPage.Controls.Add(_settingsPath);
        _settingsPage.Controls.Add(_settingsBrowseButton);
        _settingsPage.Controls.Add(_settingsLogsTitle);
        _settingsPage.Controls.Add(_saveLogs);
        _settingsPage.Controls.Add(_settingsSaveButton);
        _settingsPage.Location = new Point(4, 36);
        _settingsPage.Name = "_settingsPage";
        _settingsPage.Size = new Size(1060, 557);
        _settingsPage.TabIndex = 3;
        _settingsPage.Text = "Settings";
        // 
        // _languageTitle
        // 
        _languageTitle.AutoSize = true;
        _languageTitle.ForeColor = Color.FromArgb(156, 163, 175);
        _languageTitle.Location = new Point(22, 28);
        _languageTitle.Name = "_languageTitle";
        _languageTitle.Size = new Size(59, 15);
        _languageTitle.TabIndex = 0;
        _languageTitle.Text = "Language";
        // 
        // _language
        // 
        _language.BackColor = Color.FromArgb(29, 33, 42);
        _language.DropDownStyle = ComboBoxStyle.DropDownList;
        _language.FlatStyle = FlatStyle.Flat;
        _language.ForeColor = Color.FromArgb(243, 244, 246);
        _language.FormattingEnabled = true;
        _language.Items.AddRange(new object[] { "EN", "TR" });
        _language.Location = new Point(230, 24);
        _language.Name = "_language";
        _language.Size = new Size(160, 23);
        _language.TabIndex = 1;
        // 
        // _settingsPathTitle
        // 
        _settingsPathTitle.AutoSize = true;
        _settingsPathTitle.ForeColor = Color.FromArgb(156, 163, 175);
        _settingsPathTitle.Location = new Point(22, 78);
        _settingsPathTitle.Name = "_settingsPathTitle";
        _settingsPathTitle.Size = new Size(114, 15);
        _settingsPathTitle.TabIndex = 2;
        _settingsPathTitle.Text = "Default backup path";
        // 
        // _settingsPath
        // 
        _settingsPath.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        _settingsPath.BackColor = Color.FromArgb(29, 33, 42);
        _settingsPath.BorderStyle = BorderStyle.FixedSingle;
        _settingsPath.ForeColor = Color.FromArgb(243, 244, 246);
        _settingsPath.Location = new Point(230, 75);
        _settingsPath.Name = "_settingsPath";
        _settingsPath.Size = new Size(680, 23);
        _settingsPath.TabIndex = 3;
        // 
        // _settingsBrowseButton
        // 
        _settingsBrowseButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _settingsBrowseButton.BackColor = Color.FromArgb(29, 33, 42);
        _settingsBrowseButton.Cursor = Cursors.Hand;
        _settingsBrowseButton.FlatAppearance.BorderColor = Color.FromArgb(43, 49, 62);
        _settingsBrowseButton.FlatAppearance.MouseOverBackColor = Color.FromArgb(43, 49, 62);
        _settingsBrowseButton.FlatStyle = FlatStyle.Flat;
        _settingsBrowseButton.Font = new Font("Segoe UI Semibold", 9F);
        _settingsBrowseButton.ForeColor = Color.FromArgb(243, 244, 246);
        _settingsBrowseButton.Location = new Point(918, 72);
        _settingsBrowseButton.Name = "_settingsBrowseButton";
        _settingsBrowseButton.Size = new Size(110, 30);
        _settingsBrowseButton.TabIndex = 4;
        _settingsBrowseButton.Text = "Browse";
        _settingsBrowseButton.UseVisualStyleBackColor = false;
        // 
        // _settingsLogsTitle
        // 
        _settingsLogsTitle.AutoSize = true;
        _settingsLogsTitle.ForeColor = Color.FromArgb(156, 163, 175);
        _settingsLogsTitle.Location = new Point(22, 128);
        _settingsLogsTitle.Name = "_settingsLogsTitle";
        _settingsLogsTitle.Size = new Size(89, 15);
        _settingsLogsTitle.TabIndex = 5;
        _settingsLogsTitle.Text = "Save logs to file";
        // 
        // _saveLogs
        // 
        _saveLogs.AutoSize = true;
        _saveLogs.ForeColor = Color.FromArgb(243, 244, 246);
        _saveLogs.Location = new Point(230, 128);
        _saveLogs.Name = "_saveLogs";
        _saveLogs.Size = new Size(108, 19);
        _saveLogs.TabIndex = 6;
        _saveLogs.Text = "Save logs to file";
        _saveLogs.UseVisualStyleBackColor = true;
        // 
        // _settingsSaveButton
        // 
        _settingsSaveButton.BackColor = Color.FromArgb(245, 197, 24);
        _settingsSaveButton.Cursor = Cursors.Hand;
        _settingsSaveButton.FlatAppearance.BorderColor = Color.FromArgb(245, 197, 24);
        _settingsSaveButton.FlatAppearance.MouseOverBackColor = Color.FromArgb(255, 214, 51);
        _settingsSaveButton.FlatStyle = FlatStyle.Flat;
        _settingsSaveButton.Font = new Font("Segoe UI Semibold", 9F);
        _settingsSaveButton.ForeColor = Color.FromArgb(15, 17, 21);
        _settingsSaveButton.Location = new Point(230, 174);
        _settingsSaveButton.Name = "_settingsSaveButton";
        _settingsSaveButton.Size = new Size(130, 32);
        _settingsSaveButton.TabIndex = 7;
        _settingsSaveButton.Text = "Save";
        _settingsSaveButton.UseVisualStyleBackColor = false;
        // 
        // _historyPage
        // 
        _historyPage.BackColor = Color.FromArgb(15, 17, 21);
        _historyPage.Controls.Add(_historyList);
        _historyPage.Controls.Add(_refreshButton);
        _historyPage.Controls.Add(_historyRestoreButton);
        _historyPage.Controls.Add(_historyOpenButton);
        _historyPage.Location = new Point(4, 36);
        _historyPage.Name = "_historyPage";
        _historyPage.Size = new Size(1060, 557);
        _historyPage.TabIndex = 2;
        _historyPage.Text = "History";
        // 
        // _historyList
        // 
        _historyList.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        _historyList.BackColor = Color.FromArgb(29, 33, 42);
        _historyList.BorderStyle = BorderStyle.FixedSingle;
        _historyList.Font = new Font("Segoe UI", 12F, FontStyle.Regular, GraphicsUnit.Point, 162);
        _historyList.ForeColor = Color.Transparent;
        _historyList.FormattingEnabled = true;
        _historyList.ItemHeight = 21;
        _historyList.Location = new Point(14, 14);
        _historyList.Name = "_historyList";
        _historyList.Size = new Size(1032, 443);
        _historyList.TabIndex = 0;
        // 
        // _refreshButton
        // 
        _refreshButton.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
        _refreshButton.BackColor = Color.FromArgb(29, 33, 42);
        _refreshButton.Cursor = Cursors.Hand;
        _refreshButton.FlatAppearance.BorderColor = Color.FromArgb(43, 49, 62);
        _refreshButton.FlatAppearance.MouseOverBackColor = Color.FromArgb(43, 49, 62);
        _refreshButton.FlatStyle = FlatStyle.Flat;
        _refreshButton.Font = new Font("Segoe UI Semibold", 9F);
        _refreshButton.ForeColor = Color.FromArgb(243, 244, 246);
        _refreshButton.Location = new Point(530, 512);
        _refreshButton.Name = "_refreshButton";
        _refreshButton.Size = new Size(110, 32);
        _refreshButton.TabIndex = 1;
        _refreshButton.Text = "Refresh";
        _refreshButton.UseVisualStyleBackColor = false;
        // 
        // _historyRestoreButton
        // 
        _historyRestoreButton.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
        _historyRestoreButton.BackColor = Color.FromArgb(29, 33, 42);
        _historyRestoreButton.Cursor = Cursors.Hand;
        _historyRestoreButton.FlatAppearance.BorderColor = Color.FromArgb(43, 49, 62);
        _historyRestoreButton.FlatAppearance.MouseOverBackColor = Color.FromArgb(43, 49, 62);
        _historyRestoreButton.FlatStyle = FlatStyle.Flat;
        _historyRestoreButton.Font = new Font("Segoe UI Semibold", 9F);
        _historyRestoreButton.ForeColor = Color.FromArgb(243, 244, 246);
        _historyRestoreButton.Location = new Point(648, 512);
        _historyRestoreButton.Name = "_historyRestoreButton";
        _historyRestoreButton.Size = new Size(195, 32);
        _historyRestoreButton.TabIndex = 2;
        _historyRestoreButton.Text = "Load into Restore";
        _historyRestoreButton.UseVisualStyleBackColor = false;
        // 
        // _historyOpenButton
        // 
        _historyOpenButton.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
        _historyOpenButton.BackColor = Color.FromArgb(29, 33, 42);
        _historyOpenButton.Cursor = Cursors.Hand;
        _historyOpenButton.FlatAppearance.BorderColor = Color.FromArgb(43, 49, 62);
        _historyOpenButton.FlatAppearance.MouseOverBackColor = Color.FromArgb(43, 49, 62);
        _historyOpenButton.FlatStyle = FlatStyle.Flat;
        _historyOpenButton.Font = new Font("Segoe UI Semibold", 9F);
        _historyOpenButton.ForeColor = Color.FromArgb(243, 244, 246);
        _historyOpenButton.Location = new Point(851, 512);
        _historyOpenButton.Name = "_historyOpenButton";
        _historyOpenButton.Size = new Size(195, 32);
        _historyOpenButton.TabIndex = 3;
        _historyOpenButton.Text = "Open location";
        _historyOpenButton.UseVisualStyleBackColor = false;
        // 
        // _restorePage
        // 
        _restorePage.BackColor = Color.FromArgb(15, 17, 21);
        _restorePage.Controls.Add(_restoreTitle);
        _restorePage.Controls.Add(_restoreSourcePanel);
        _restorePage.Controls.Add(_restoreSummaryPanel);
        _restorePage.Controls.Add(_restoreOptionsPanel);
        _restorePage.Location = new Point(4, 36);
        _restorePage.Name = "_restorePage";
        _restorePage.Size = new Size(1060, 557);
        _restorePage.TabIndex = 1;
        _restorePage.Text = "Restore";
        // 
        // _restoreTitle
        // 
        _restoreTitle.AutoSize = true;
        _restoreTitle.Font = new Font("Segoe UI Semibold", 16F);
        _restoreTitle.ForeColor = Color.FromArgb(243, 244, 246);
        _restoreTitle.Location = new Point(14, 14);
        _restoreTitle.Name = "_restoreTitle";
        _restoreTitle.Size = new Size(220, 30);
        _restoreTitle.TabIndex = 0;
        _restoreTitle.Text = "Restore from backup";
        // 
        // _restoreSourcePanel
        // 
        _restoreSourcePanel.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        _restoreSourcePanel.BackColor = Color.FromArgb(29, 33, 42);
        _restoreSourcePanel.Controls.Add(_restoreSource);
        _restoreSourcePanel.Controls.Add(_restoreBrowseButton);
        _restoreSourcePanel.Controls.Add(_restoreLoadButton);
        _restoreSourcePanel.Location = new Point(14, 50);
        _restoreSourcePanel.Name = "_restoreSourcePanel";
        _restoreSourcePanel.Size = new Size(1032, 52);
        _restoreSourcePanel.TabIndex = 1;
        // 
        // _restoreSource
        // 
        _restoreSource.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        _restoreSource.BackColor = Color.FromArgb(29, 33, 42);
        _restoreSource.BorderStyle = BorderStyle.FixedSingle;
        _restoreSource.ForeColor = Color.FromArgb(243, 244, 246);
        _restoreSource.Location = new Point(12, 15);
        _restoreSource.Name = "_restoreSource";
        _restoreSource.Size = new Size(808, 23);
        _restoreSource.TabIndex = 0;
        // 
        // _restoreBrowseButton
        // 
        _restoreBrowseButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _restoreBrowseButton.BackColor = Color.FromArgb(29, 33, 42);
        _restoreBrowseButton.Cursor = Cursors.Hand;
        _restoreBrowseButton.FlatAppearance.BorderColor = Color.FromArgb(43, 49, 62);
        _restoreBrowseButton.FlatAppearance.MouseOverBackColor = Color.FromArgb(43, 49, 62);
        _restoreBrowseButton.FlatStyle = FlatStyle.Flat;
        _restoreBrowseButton.Font = new Font("Segoe UI Semibold", 9F);
        _restoreBrowseButton.ForeColor = Color.FromArgb(243, 244, 246);
        _restoreBrowseButton.Location = new Point(828, 11);
        _restoreBrowseButton.Name = "_restoreBrowseButton";
        _restoreBrowseButton.Size = new Size(92, 30);
        _restoreBrowseButton.TabIndex = 1;
        _restoreBrowseButton.Text = "Browse";
        _restoreBrowseButton.UseVisualStyleBackColor = false;
        // 
        // _restoreLoadButton
        // 
        _restoreLoadButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _restoreLoadButton.BackColor = Color.FromArgb(29, 33, 42);
        _restoreLoadButton.Cursor = Cursors.Hand;
        _restoreLoadButton.FlatAppearance.BorderColor = Color.FromArgb(43, 49, 62);
        _restoreLoadButton.FlatAppearance.MouseOverBackColor = Color.FromArgb(43, 49, 62);
        _restoreLoadButton.FlatStyle = FlatStyle.Flat;
        _restoreLoadButton.Font = new Font("Segoe UI Semibold", 9F);
        _restoreLoadButton.ForeColor = Color.FromArgb(243, 244, 246);
        _restoreLoadButton.Location = new Point(928, 11);
        _restoreLoadButton.Name = "_restoreLoadButton";
        _restoreLoadButton.Size = new Size(92, 30);
        _restoreLoadButton.TabIndex = 2;
        _restoreLoadButton.Text = "Load";
        _restoreLoadButton.UseVisualStyleBackColor = false;
        // 
        // _restoreSummaryPanel
        // 
        _restoreSummaryPanel.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        _restoreSummaryPanel.BackColor = Color.FromArgb(29, 33, 42);
        _restoreSummaryPanel.Controls.Add(_restoreSummaryTitle);
        _restoreSummaryPanel.Controls.Add(_restoreSummary);
        _restoreSummaryPanel.Location = new Point(14, 110);
        _restoreSummaryPanel.Name = "_restoreSummaryPanel";
        _restoreSummaryPanel.Size = new Size(1032, 104);
        _restoreSummaryPanel.TabIndex = 2;
        // 
        // _restoreSummaryTitle
        // 
        _restoreSummaryTitle.AutoSize = true;
        _restoreSummaryTitle.ForeColor = Color.FromArgb(156, 163, 175);
        _restoreSummaryTitle.Location = new Point(14, 12);
        _restoreSummaryTitle.Name = "_restoreSummaryTitle";
        _restoreSummaryTitle.Size = new Size(99, 15);
        _restoreSummaryTitle.TabIndex = 0;
        _restoreSummaryTitle.Text = "Backup summary";
        // 
        // _restoreSummary
        // 
        _restoreSummary.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        _restoreSummary.AutoEllipsis = true;
        _restoreSummary.ForeColor = Color.FromArgb(156, 163, 175);
        _restoreSummary.Location = new Point(14, 36);
        _restoreSummary.Name = "_restoreSummary";
        _restoreSummary.Size = new Size(1004, 56);
        _restoreSummary.TabIndex = 1;
        _restoreSummary.Text = "Select a valid path.";
        // 
        // _restoreOptionsPanel
        // 
        _restoreOptionsPanel.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        _restoreOptionsPanel.BackColor = Color.FromArgb(29, 33, 42);
        _restoreOptionsPanel.Controls.Add(_restoreDrivers);
        _restoreOptionsPanel.Controls.Add(_restoreNetwork);
        _restoreOptionsPanel.Controls.Add(_restoreUserData);
        _restoreOptionsPanel.Controls.Add(_restoreSystem);
        _restoreOptionsPanel.Controls.Add(_conflictTitle);
        _restoreOptionsPanel.Controls.Add(_conflictPolicy);
        _restoreOptionsPanel.Location = new Point(14, 222);
        _restoreOptionsPanel.Name = "_restoreOptionsPanel";
        _restoreOptionsPanel.Size = new Size(1032, 321);
        _restoreOptionsPanel.TabIndex = 3;
        // 
        // _restoreDrivers
        // 
        _restoreDrivers.AutoSize = true;
        _restoreDrivers.Enabled = false;
        _restoreDrivers.ForeColor = Color.White;
        _restoreDrivers.Location = new Point(16, 14);
        _restoreDrivers.Name = "_restoreDrivers";
        _restoreDrivers.Size = new Size(124, 19);
        _restoreDrivers.TabIndex = 0;
        _restoreDrivers.Text = "Third-party drivers";
        _restoreDrivers.UseVisualStyleBackColor = true;
        // 
        // _restoreNetwork
        // 
        _restoreNetwork.AutoSize = true;
        _restoreNetwork.Enabled = false;
        _restoreNetwork.ForeColor = Color.White;
        _restoreNetwork.Location = new Point(16, 42);
        _restoreNetwork.Name = "_restoreNetwork";
        _restoreNetwork.Size = new Size(147, 19);
        _restoreNetwork.TabIndex = 1;
        _restoreNetwork.Text = "Network & Wi-Fi profiles";
        _restoreNetwork.UseVisualStyleBackColor = true;
        // 
        // _restoreUserData
        // 
        _restoreUserData.AutoSize = true;
        _restoreUserData.Enabled = false;
        _restoreUserData.ForeColor = Color.White;
        _restoreUserData.Location = new Point(16, 70);
        _restoreUserData.Name = "_restoreUserData";
        _restoreUserData.Size = new Size(88, 19);
        _restoreUserData.TabIndex = 2;
        _restoreUserData.Text = "User folders";
        _restoreUserData.UseVisualStyleBackColor = true;
        // 
        // _restoreSystem
        // 
        _restoreSystem.AutoSize = true;
        _restoreSystem.Enabled = false;
        _restoreSystem.ForeColor = Color.White;
        _restoreSystem.Location = new Point(16, 98);
        _restoreSystem.Name = "_restoreSystem";
        _restoreSystem.Size = new Size(101, 19);
        _restoreSystem.TabIndex = 3;
        _restoreSystem.Text = "System profile";
        _restoreSystem.UseVisualStyleBackColor = true;
        // 
        // _conflictTitle
        // 
        _conflictTitle.AutoSize = true;
        _conflictTitle.ForeColor = Color.FromArgb(156, 163, 175);
        _conflictTitle.Location = new Point(16, 128);
        _conflictTitle.Name = "_conflictTitle";
        _conflictTitle.Size = new Size(103, 15);
        _conflictTitle.TabIndex = 4;
        _conflictTitle.Text = "File conflict policy";
        // 
        // _conflictPolicy
        // 
        _conflictPolicy.BackColor = Color.FromArgb(29, 33, 42);
        _conflictPolicy.DropDownStyle = ComboBoxStyle.DropDownList;
        _conflictPolicy.FlatStyle = FlatStyle.Flat;
        _conflictPolicy.ForeColor = Color.FromArgb(243, 244, 246);
        _conflictPolicy.FormattingEnabled = true;
        _conflictPolicy.Items.AddRange(new object[] { "Skip existing", "Overwrite", "Keep both (Rename)" });
        _conflictPolicy.Location = new Point(16, 152);
        _conflictPolicy.Name = "_conflictPolicy";
        _conflictPolicy.Size = new Size(280, 23);
        _conflictPolicy.TabIndex = 5;
        // 
        // _backupPage
        // 
        _backupPage.BackColor = Color.FromArgb(15, 17, 21);
        _backupPage.Controls.Add(_backupTitle);
        _backupPage.Controls.Add(_estimatedSizeCard);
        _backupPage.Controls.Add(_freeSpaceCard);
        _backupPage.Controls.Add(_selectedModulesCard);
        _backupPage.Controls.Add(_destinationPanel);
        _backupPage.Controls.Add(_modulesPanel);
        _backupPage.Controls.Add(_userFoldersPanel);
        _backupPage.Location = new Point(4, 36);
        _backupPage.Name = "_backupPage";
        _backupPage.Size = new Size(1060, 557);
        _backupPage.TabIndex = 0;
        _backupPage.Text = "Backup";
        // 
        // _backupTitle
        // 
        _backupTitle.AutoSize = true;
        _backupTitle.Font = new Font("Segoe UI Semibold", 16F);
        _backupTitle.ForeColor = Color.FromArgb(243, 244, 246);
        _backupTitle.Location = new Point(14, 14);
        _backupTitle.Name = "_backupTitle";
        _backupTitle.Size = new Size(247, 30);
        _backupTitle.TabIndex = 0;
        _backupTitle.Text = "Create a system backup";
        // 
        // _estimatedSizeCard
        // 
        _estimatedSizeCard.BackColor = Color.FromArgb(29, 33, 42);
        _estimatedSizeCard.Controls.Add(_estimatedTitle);
        _estimatedSizeCard.Controls.Add(_estimateValue);
        _estimatedSizeCard.Controls.Add(_estimateFilesValue);
        _estimatedSizeCard.Location = new Point(14, 54);
        _estimatedSizeCard.Name = "_estimatedSizeCard";
        _estimatedSizeCard.Size = new Size(336, 100);
        _estimatedSizeCard.TabIndex = 1;
        // 
        // _estimatedTitle
        // 
        _estimatedTitle.AutoSize = true;
        _estimatedTitle.ForeColor = Color.FromArgb(156, 163, 175);
        _estimatedTitle.Location = new Point(14, 12);
        _estimatedTitle.Name = "_estimatedTitle";
        _estimatedTitle.Size = new Size(81, 15);
        _estimatedTitle.TabIndex = 0;
        _estimatedTitle.Text = "Estimated size";
        // 
        // _estimateValue
        // 
        _estimateValue.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        _estimateValue.Font = new Font("Segoe UI Semibold", 14F);
        _estimateValue.ForeColor = Color.FromArgb(245, 197, 24);
        _estimateValue.Location = new Point(14, 38);
        _estimateValue.Name = "_estimateValue";
        _estimateValue.Size = new Size(308, 30);
        _estimateValue.TabIndex = 1;
        _estimateValue.Text = "—";
        _estimateValue.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // _estimateFilesValue
        // 
        _estimateFilesValue.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        _estimateFilesValue.Font = new Font("Segoe UI", 8.5F);
        _estimateFilesValue.ForeColor = Color.FromArgb(156, 163, 175);
        _estimateFilesValue.Location = new Point(14, 72);
        _estimateFilesValue.Name = "_estimateFilesValue";
        _estimateFilesValue.Size = new Size(308, 18);
        _estimateFilesValue.TabIndex = 2;
        _estimateFilesValue.Text = "—";
        _estimateFilesValue.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // _freeSpaceCard
        // 
        _freeSpaceCard.BackColor = Color.FromArgb(29, 33, 42);
        _freeSpaceCard.Controls.Add(_freeSpaceTitle);
        _freeSpaceCard.Controls.Add(_freeValue);
        _freeSpaceCard.Location = new Point(362, 54);
        _freeSpaceCard.Name = "_freeSpaceCard";
        _freeSpaceCard.Size = new Size(336, 100);
        _freeSpaceCard.TabIndex = 2;
        // 
        // _freeSpaceTitle
        // 
        _freeSpaceTitle.AutoSize = true;
        _freeSpaceTitle.ForeColor = Color.FromArgb(156, 163, 175);
        _freeSpaceTitle.Location = new Point(14, 12);
        _freeSpaceTitle.Name = "_freeSpaceTitle";
        _freeSpaceTitle.Size = new Size(86, 15);
        _freeSpaceTitle.TabIndex = 0;
        _freeSpaceTitle.Text = "Free disk space";
        // 
        // _freeValue
        // 
        _freeValue.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        _freeValue.Font = new Font("Segoe UI Semibold", 14F);
        _freeValue.ForeColor = Color.FromArgb(245, 197, 24);
        _freeValue.Location = new Point(14, 38);
        _freeValue.Name = "_freeValue";
        _freeValue.Size = new Size(308, 30);
        _freeValue.TabIndex = 1;
        _freeValue.Text = "—";
        _freeValue.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // _selectedModulesCard
        // 
        _selectedModulesCard.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        _selectedModulesCard.BackColor = Color.FromArgb(29, 33, 42);
        _selectedModulesCard.Controls.Add(_selectedModulesTitle);
        _selectedModulesCard.Controls.Add(_selectedValue);
        _selectedModulesCard.Location = new Point(710, 54);
        _selectedModulesCard.Name = "_selectedModulesCard";
        _selectedModulesCard.Size = new Size(336, 100);
        _selectedModulesCard.TabIndex = 3;
        // 
        // _selectedModulesTitle
        // 
        _selectedModulesTitle.AutoSize = true;
        _selectedModulesTitle.ForeColor = Color.FromArgb(156, 163, 175);
        _selectedModulesTitle.Location = new Point(14, 12);
        _selectedModulesTitle.Name = "_selectedModulesTitle";
        _selectedModulesTitle.Size = new Size(100, 15);
        _selectedModulesTitle.TabIndex = 0;
        _selectedModulesTitle.Text = "Selected modules";
        // 
        // _selectedValue
        // 
        _selectedValue.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        _selectedValue.Font = new Font("Segoe UI Semibold", 14F);
        _selectedValue.ForeColor = Color.FromArgb(245, 197, 24);
        _selectedValue.Location = new Point(14, 38);
        _selectedValue.Name = "_selectedValue";
        _selectedValue.Size = new Size(308, 30);
        _selectedValue.TabIndex = 1;
        _selectedValue.Text = "0";
        _selectedValue.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // _destinationPanel
        // 
        _destinationPanel.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        _destinationPanel.BackColor = Color.FromArgb(29, 33, 42);
        _destinationPanel.Controls.Add(_destinationTitle);
        _destinationPanel.Controls.Add(_destination);
        _destinationPanel.Controls.Add(_destinationBrowseButton);
        _destinationPanel.Controls.Add(_folderMode);
        _destinationPanel.Controls.Add(_archiveMode);
        _destinationPanel.Location = new Point(14, 166);
        _destinationPanel.Name = "_destinationPanel";
        _destinationPanel.Size = new Size(1032, 54);
        _destinationPanel.TabIndex = 4;
        // 
        // _destinationTitle
        // 
        _destinationTitle.AutoSize = true;
        _destinationTitle.ForeColor = Color.FromArgb(156, 163, 175);
        _destinationTitle.Location = new Point(12, 18);
        _destinationTitle.Name = "_destinationTitle";
        _destinationTitle.Size = new Size(108, 15);
        _destinationTitle.TabIndex = 0;
        _destinationTitle.Text = "Backup destination";
        // 
        // _destination
        // 
        _destination.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        _destination.BackColor = Color.FromArgb(29, 33, 42);
        _destination.BorderStyle = BorderStyle.FixedSingle;
        _destination.ForeColor = Color.FromArgb(243, 244, 246);
        _destination.Location = new Point(165, 16);
        _destination.Name = "_destination";
        _destination.Size = new Size(475, 23);
        _destination.TabIndex = 1;
        // 
        // _destinationBrowseButton
        // 
        _destinationBrowseButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _destinationBrowseButton.BackColor = Color.FromArgb(29, 33, 42);
        _destinationBrowseButton.Cursor = Cursors.Hand;
        _destinationBrowseButton.FlatAppearance.BorderColor = Color.FromArgb(43, 49, 62);
        _destinationBrowseButton.FlatAppearance.MouseOverBackColor = Color.FromArgb(43, 49, 62);
        _destinationBrowseButton.FlatStyle = FlatStyle.Flat;
        _destinationBrowseButton.Font = new Font("Segoe UI Semibold", 9F);
        _destinationBrowseButton.ForeColor = Color.FromArgb(243, 244, 246);
        _destinationBrowseButton.Location = new Point(650, 12);
        _destinationBrowseButton.Name = "_destinationBrowseButton";
        _destinationBrowseButton.Size = new Size(92, 30);
        _destinationBrowseButton.TabIndex = 2;
        _destinationBrowseButton.Text = "Browse";
        _destinationBrowseButton.UseVisualStyleBackColor = false;
        // 
        // _folderMode
        // 
        _folderMode.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _folderMode.AutoSize = true;
        _folderMode.Checked = true;
        _folderMode.ForeColor = Color.FromArgb(243, 244, 246);
        _folderMode.Location = new Point(756, 17);
        _folderMode.Name = "_folderMode";
        _folderMode.Size = new Size(58, 19);
        _folderMode.TabIndex = 3;
        _folderMode.TabStop = true;
        _folderMode.Text = "Folder";
        _folderMode.UseVisualStyleBackColor = true;
        // 
        // _archiveMode
        // 
        _archiveMode.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _archiveMode.AutoSize = true;
        _archiveMode.ForeColor = Color.FromArgb(243, 244, 246);
        _archiveMode.Location = new Point(848, 17);
        _archiveMode.Name = "_archiveMode";
        _archiveMode.Size = new Size(118, 19);
        _archiveMode.TabIndex = 4;
        _archiveMode.Text = "Single ZIP archive";
        _archiveMode.UseVisualStyleBackColor = true;
        // 
        // _modulesPanel
        // 
        _modulesPanel.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left;
        _modulesPanel.BackColor = Color.FromArgb(29, 33, 42);
        _modulesPanel.Controls.Add(_drivers);
        _modulesPanel.Controls.Add(_network);
        _modulesPanel.Controls.Add(_userData);
        _modulesPanel.Controls.Add(_system);
        _modulesPanel.Location = new Point(14, 232);
        _modulesPanel.Name = "_modulesPanel";
        _modulesPanel.Size = new Size(430, 311);
        _modulesPanel.TabIndex = 5;
        // 
        // _drivers
        // 
        _drivers.AutoSize = true;
        _drivers.ForeColor = Color.White;
        _drivers.Location = new Point(16, 18);
        _drivers.Name = "_drivers";
        _drivers.Size = new Size(124, 19);
        _drivers.TabIndex = 0;
        _drivers.Text = "Third-party drivers";
        _drivers.UseVisualStyleBackColor = true;
        // 
        // _network
        // 
        _network.AutoSize = true;
        _network.ForeColor = Color.White;
        _network.Location = new Point(16, 50);
        _network.Name = "_network";
        _network.Size = new Size(147, 19);
        _network.TabIndex = 1;
        _network.Text = "Network & Wi-Fi profiles";
        _network.UseVisualStyleBackColor = true;
        // 
        // _userData
        // 
        _userData.AutoSize = true;
        _userData.ForeColor = Color.White;
        _userData.Location = new Point(16, 82);
        _userData.Name = "_userData";
        _userData.Size = new Size(88, 19);
        _userData.TabIndex = 2;
        _userData.Text = "User folders";
        _userData.UseVisualStyleBackColor = true;
        // 
        // _system
        // 
        _system.AutoSize = true;
        _system.ForeColor = Color.White;
        _system.Location = new Point(16, 114);
        _system.Name = "_system";
        _system.Size = new Size(101, 19);
        _system.TabIndex = 3;
        _system.Text = "System profile";
        _system.UseVisualStyleBackColor = true;
        // 
        // _userFoldersPanel
        // 
        _userFoldersPanel.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        _userFoldersPanel.BackColor = Color.FromArgb(29, 33, 42);
        _userFoldersPanel.Controls.Add(_folderList);
        _userFoldersPanel.Controls.Add(_addFolderButton);
        _userFoldersPanel.Controls.Add(_removeFolderButton);
        _userFoldersPanel.Controls.Add(_skipLarge);
        _userFoldersPanel.Controls.Add(_excludeTemp);
        _userFoldersPanel.Location = new Point(456, 232);
        _userFoldersPanel.Name = "_userFoldersPanel";
        _userFoldersPanel.Size = new Size(590, 311);
        _userFoldersPanel.TabIndex = 6;
        // 
        // _folderList
        // 
        _folderList.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        _folderList.BackColor = Color.FromArgb(29, 33, 42);
        _folderList.BorderStyle = BorderStyle.FixedSingle;
        _folderList.ForeColor = Color.FromArgb(243, 244, 246);
        _folderList.FormattingEnabled = true;
        _folderList.ItemHeight = 15;
        _folderList.Location = new Point(12, 12);
        _folderList.Name = "_folderList";
        _folderList.Size = new Size(566, 197);
        _folderList.TabIndex = 0;
        // 
        // _addFolderButton
        // 
        _addFolderButton.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
        _addFolderButton.BackColor = Color.FromArgb(29, 33, 42);
        _addFolderButton.Cursor = Cursors.Hand;
        _addFolderButton.FlatAppearance.BorderColor = Color.FromArgb(43, 49, 62);
        _addFolderButton.FlatAppearance.MouseOverBackColor = Color.FromArgb(43, 49, 62);
        _addFolderButton.FlatStyle = FlatStyle.Flat;
        _addFolderButton.Font = new Font("Segoe UI Semibold", 9F);
        _addFolderButton.ForeColor = Color.FromArgb(243, 244, 246);
        _addFolderButton.Location = new Point(12, 220);
        _addFolderButton.Name = "_addFolderButton";
        _addFolderButton.Size = new Size(155, 30);
        _addFolderButton.TabIndex = 1;
        _addFolderButton.Text = "Add custom folder";
        _addFolderButton.UseVisualStyleBackColor = false;
        // 
        // _removeFolderButton
        // 
        _removeFolderButton.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
        _removeFolderButton.BackColor = Color.FromArgb(29, 33, 42);
        _removeFolderButton.Cursor = Cursors.Hand;
        _removeFolderButton.FlatAppearance.BorderColor = Color.FromArgb(43, 49, 62);
        _removeFolderButton.FlatAppearance.MouseOverBackColor = Color.FromArgb(43, 49, 62);
        _removeFolderButton.FlatStyle = FlatStyle.Flat;
        _removeFolderButton.Font = new Font("Segoe UI Semibold", 9F);
        _removeFolderButton.ForeColor = Color.FromArgb(243, 244, 246);
        _removeFolderButton.Location = new Point(175, 220);
        _removeFolderButton.Name = "_removeFolderButton";
        _removeFolderButton.Size = new Size(155, 30);
        _removeFolderButton.TabIndex = 2;
        _removeFolderButton.Text = "Remove selected";
        _removeFolderButton.UseVisualStyleBackColor = false;
        // 
        // _skipLarge
        // 
        _skipLarge.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
        _skipLarge.AutoSize = true;
        _skipLarge.ForeColor = Color.FromArgb(243, 244, 246);
        _skipLarge.Location = new Point(12, 258);
        _skipLarge.Name = "_skipLarge";
        _skipLarge.Size = new Size(174, 19);
        _skipLarge.TabIndex = 3;
        _skipLarge.Text = "Skip files larger than 100 MB";
        _skipLarge.UseVisualStyleBackColor = true;
        // 
        // _excludeTemp
        // 
        _excludeTemp.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
        _excludeTemp.AutoSize = true;
        _excludeTemp.ForeColor = Color.FromArgb(243, 244, 246);
        _excludeTemp.Location = new Point(12, 282);
        _excludeTemp.Name = "_excludeTemp";
        _excludeTemp.Size = new Size(184, 19);
        _excludeTemp.TabIndex = 4;
        _excludeTemp.Text = "Exclude temporary/cache files";
        _excludeTemp.UseVisualStyleBackColor = true;
        // 
        // _tabs
        // 
        _tabs.Controls.Add(_backupPage);
        _tabs.Controls.Add(_restorePage);
        _tabs.Controls.Add(_driverSearchPage);
        _tabs.Controls.Add(_historyPage);
        _tabs.Controls.Add(_settingsPage);
        _tabs.Dock = DockStyle.Fill;
        _tabs.ItemSize = new Size(130, 32);
        _tabs.Location = new Point(18, 66);
        _tabs.Name = "_tabs";
        _tabs.SelectedIndex = 0;
        _tabs.ShowToolTips = true;
        _tabs.Size = new Size(1068, 597);
        _tabs.SizeMode = TabSizeMode.Fixed;
        _tabs.TabIndex = 1;
        // 
        // _driverSearchPage
        // 
        _driverSearchPage.BackColor = Color.FromArgb(15, 17, 21);
        _driverSearchPage.Controls.Add(_dsTitle);
        _driverSearchPage.Controls.Add(_dsHint);
        _driverSearchPage.Controls.Add(_dsOemInfoLabel);
        _driverSearchPage.Controls.Add(_dsScanWuButton);
        _driverSearchPage.Controls.Add(_dsScanDevicesButton);
        _driverSearchPage.Controls.Add(_dsSearchButton);
        _driverSearchPage.Controls.Add(_dsQuery);
        _driverSearchPage.Controls.Add(_dsOemFindButton);
        _driverSearchPage.Controls.Add(_dsOemSiteButton);
        _driverSearchPage.Controls.Add(_dsHwidWebButton);
        _driverSearchPage.Controls.Add(_dsUrlButton);
        _driverSearchPage.Controls.Add(_dsList);
        _driverSearchPage.Controls.Add(_dsOpenFolderButton);
        _driverSearchPage.Controls.Add(_dsAddButton);
        _driverSearchPage.Controls.Add(_dsRemoveButton);
        _driverSearchPage.Controls.Add(_dsDownloadButton);
        _driverSearchPage.Controls.Add(_dsInstallButton);
        _driverSearchPage.Location = new Point(4, 36);
        _driverSearchPage.Name = "_driverSearchPage";
        _driverSearchPage.Size = new Size(1060, 557);
        _driverSearchPage.TabIndex = 4;
        _driverSearchPage.Text = "Find drivers";
        // 
        // _dsTitle
        // 
        _dsTitle.AutoSize = true;
        _dsTitle.BackColor = Color.Transparent;
        _dsTitle.Font = new Font("Segoe UI Semibold", 13F);
        _dsTitle.ForeColor = Color.FromArgb(243, 244, 246);
        _dsTitle.Location = new Point(14, 10);
        _dsTitle.Name = "_dsTitle";
        _dsTitle.Size = new Size(0, 25);
        _dsTitle.TabIndex = 0;
        // 
        // _dsHint
        // 
        _dsHint.AutoSize = true;
        _dsHint.BackColor = Color.Transparent;
        _dsHint.Font = new Font("Segoe UI", 9F);
        _dsHint.ForeColor = Color.FromArgb(156, 163, 175);
        _dsHint.Location = new Point(15, 40);
        _dsHint.Name = "_dsHint";
        _dsHint.Size = new Size(0, 15);
        _dsHint.TabIndex = 1;
        // 
        // _dsOemInfoLabel
        // 
        _dsOemInfoLabel.AutoSize = true;
        _dsOemInfoLabel.BackColor = Color.Transparent;
        _dsOemInfoLabel.Font = new Font("Segoe UI", 9.5F);
        _dsOemInfoLabel.ForeColor = Color.FromArgb(156, 163, 175);
        _dsOemInfoLabel.Location = new Point(440, 17);
        _dsOemInfoLabel.Name = "_dsOemInfoLabel";
        _dsOemInfoLabel.Size = new Size(0, 17);
        _dsOemInfoLabel.TabIndex = 2;
        // 
        // _dsScanWuButton
        // 
        _dsScanWuButton.BackColor = Color.FromArgb(245, 197, 24);
        _dsScanWuButton.Cursor = Cursors.Hand;
        _dsScanWuButton.FlatAppearance.BorderColor = Color.FromArgb(245, 197, 24);
        _dsScanWuButton.FlatAppearance.MouseOverBackColor = Color.FromArgb(255, 214, 51);
        _dsScanWuButton.FlatStyle = FlatStyle.Flat;
        _dsScanWuButton.Font = new Font("Segoe UI Semibold", 9F);
        _dsScanWuButton.ForeColor = Color.FromArgb(15, 17, 21);
        _dsScanWuButton.Location = new Point(14, 70);
        _dsScanWuButton.Name = "_dsScanWuButton";
        _dsScanWuButton.Size = new Size(190, 32);
        _dsScanWuButton.TabIndex = 11;
        _dsScanWuButton.UseVisualStyleBackColor = false;
        // 
        // _dsScanDevicesButton
        // 
        _dsScanDevicesButton.BackColor = Color.FromArgb(29, 33, 42);
        _dsScanDevicesButton.Cursor = Cursors.Hand;
        _dsScanDevicesButton.FlatAppearance.BorderColor = Color.FromArgb(43, 49, 62);
        _dsScanDevicesButton.FlatAppearance.MouseOverBackColor = Color.FromArgb(43, 49, 62);
        _dsScanDevicesButton.FlatStyle = FlatStyle.Flat;
        _dsScanDevicesButton.Font = new Font("Segoe UI Semibold", 9F);
        _dsScanDevicesButton.ForeColor = Color.FromArgb(243, 244, 246);
        _dsScanDevicesButton.Location = new Point(212, 70);
        _dsScanDevicesButton.Name = "_dsScanDevicesButton";
        _dsScanDevicesButton.Size = new Size(190, 32);
        _dsScanDevicesButton.TabIndex = 12;
        _dsScanDevicesButton.UseVisualStyleBackColor = false;
        // 
        // _dsSearchButton
        // 
        _dsSearchButton.BackColor = Color.FromArgb(29, 33, 42);
        _dsSearchButton.Cursor = Cursors.Hand;
        _dsSearchButton.FlatAppearance.BorderColor = Color.FromArgb(43, 49, 62);
        _dsSearchButton.FlatAppearance.MouseOverBackColor = Color.FromArgb(43, 49, 62);
        _dsSearchButton.FlatStyle = FlatStyle.Flat;
        _dsSearchButton.Font = new Font("Segoe UI Semibold", 9F);
        _dsSearchButton.ForeColor = Color.FromArgb(243, 244, 246);
        _dsSearchButton.Location = new Point(758, 70);
        _dsSearchButton.Name = "_dsSearchButton";
        _dsSearchButton.Size = new Size(150, 32);
        _dsSearchButton.TabIndex = 13;
        _dsSearchButton.UseVisualStyleBackColor = false;
        // 
        // _dsQuery
        // 
        _dsQuery.BackColor = Color.FromArgb(29, 33, 42);
        _dsQuery.BorderStyle = BorderStyle.FixedSingle;
        _dsQuery.Font = new Font("Segoe UI", 10F);
        _dsQuery.ForeColor = Color.FromArgb(243, 244, 246);
        _dsQuery.Location = new Point(420, 73);
        _dsQuery.Name = "_dsQuery";
        _dsQuery.Size = new Size(330, 25);
        _dsQuery.TabIndex = 4;
        // 
        // _dsOemFindButton
        // 
        _dsOemFindButton.BackColor = Color.FromArgb(245, 197, 24);
        _dsOemFindButton.Cursor = Cursors.Hand;
        _dsOemFindButton.FlatAppearance.BorderColor = Color.FromArgb(245, 197, 24);
        _dsOemFindButton.FlatAppearance.MouseOverBackColor = Color.FromArgb(255, 214, 51);
        _dsOemFindButton.FlatStyle = FlatStyle.Flat;
        _dsOemFindButton.Font = new Font("Segoe UI Semibold", 9F);
        _dsOemFindButton.ForeColor = Color.FromArgb(15, 17, 21);
        _dsOemFindButton.Location = new Point(14, 108);
        _dsOemFindButton.Name = "_dsOemFindButton";
        _dsOemFindButton.Size = new Size(190, 32);
        _dsOemFindButton.TabIndex = 14;
        _dsOemFindButton.UseVisualStyleBackColor = false;
        // 
        // _dsOemSiteButton
        // 
        _dsOemSiteButton.BackColor = Color.FromArgb(29, 33, 42);
        _dsOemSiteButton.Cursor = Cursors.Hand;
        _dsOemSiteButton.FlatAppearance.BorderColor = Color.FromArgb(43, 49, 62);
        _dsOemSiteButton.FlatAppearance.MouseOverBackColor = Color.FromArgb(43, 49, 62);
        _dsOemSiteButton.FlatStyle = FlatStyle.Flat;
        _dsOemSiteButton.Font = new Font("Segoe UI Semibold", 9F);
        _dsOemSiteButton.ForeColor = Color.FromArgb(243, 244, 246);
        _dsOemSiteButton.Location = new Point(212, 108);
        _dsOemSiteButton.Name = "_dsOemSiteButton";
        _dsOemSiteButton.Size = new Size(190, 32);
        _dsOemSiteButton.TabIndex = 15;
        _dsOemSiteButton.UseVisualStyleBackColor = false;
        // 
        // _dsHwidWebButton
        // 
        _dsHwidWebButton.BackColor = Color.FromArgb(29, 33, 42);
        _dsHwidWebButton.Cursor = Cursors.Hand;
        _dsHwidWebButton.FlatAppearance.BorderColor = Color.FromArgb(43, 49, 62);
        _dsHwidWebButton.FlatAppearance.MouseOverBackColor = Color.FromArgb(43, 49, 62);
        _dsHwidWebButton.FlatStyle = FlatStyle.Flat;
        _dsHwidWebButton.Font = new Font("Segoe UI Semibold", 9F);
        _dsHwidWebButton.ForeColor = Color.FromArgb(243, 244, 246);
        _dsHwidWebButton.Location = new Point(410, 108);
        _dsHwidWebButton.Name = "_dsHwidWebButton";
        _dsHwidWebButton.Size = new Size(230, 32);
        _dsHwidWebButton.TabIndex = 16;
        _dsHwidWebButton.UseVisualStyleBackColor = false;
        // 
        // _dsUrlButton
        // 
        _dsUrlButton.BackColor = Color.FromArgb(29, 33, 42);
        _dsUrlButton.Cursor = Cursors.Hand;
        _dsUrlButton.FlatAppearance.BorderColor = Color.FromArgb(43, 49, 62);
        _dsUrlButton.FlatAppearance.MouseOverBackColor = Color.FromArgb(43, 49, 62);
        _dsUrlButton.FlatStyle = FlatStyle.Flat;
        _dsUrlButton.Font = new Font("Segoe UI Semibold", 9F);
        _dsUrlButton.ForeColor = Color.FromArgb(243, 244, 246);
        _dsUrlButton.Location = new Point(648, 108);
        _dsUrlButton.Name = "_dsUrlButton";
        _dsUrlButton.Size = new Size(170, 32);
        _dsUrlButton.TabIndex = 17;
        _dsUrlButton.UseVisualStyleBackColor = false;
        // 
        // _dsList
        // 
        _dsList.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        _dsList.BackColor = Color.FromArgb(29, 33, 42);
        _dsList.BorderStyle = BorderStyle.FixedSingle;
        _dsList.CheckBoxes = true;
        _dsList.Columns.AddRange(new ColumnHeader[] { _dsColSource, _dsColTitle, _dsColProvider, _dsColClass, _dsColModel, _dsColDate, _dsColSize });
        _dsList.Font = new Font("Segoe UI", 9.5F);
        _dsList.ForeColor = Color.FromArgb(243, 244, 246);
        _dsList.FullRowSelect = true;
        _dsList.Location = new Point(14, 152);
        _dsList.Name = "_dsList";
        _dsList.Size = new Size(1032, 348);
        _dsList.TabIndex = 20;
        _dsList.UseCompatibleStateImageBehavior = false;
        _dsList.View = View.Details;
        // 
        // _dsColSource
        // 
        _dsColSource.Width = 110;
        // 
        // _dsColTitle
        // 
        _dsColTitle.Width = 380;
        // 
        // _dsColProvider
        // 
        _dsColProvider.Width = 170;
        // 
        // _dsColClass
        // 
        _dsColClass.Width = 90;
        // 
        // _dsColModel
        // 
        _dsColModel.Width = 130;
        // 
        // _dsColDate
        // 
        _dsColDate.Width = 90;
        // 
        // _dsColSize
        // 
        _dsColSize.Width = 70;
        // 
        // _dsOpenFolderButton
        // 
        _dsOpenFolderButton.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
        _dsOpenFolderButton.BackColor = Color.FromArgb(29, 33, 42);
        _dsOpenFolderButton.Cursor = Cursors.Hand;
        _dsOpenFolderButton.FlatAppearance.BorderColor = Color.FromArgb(43, 49, 62);
        _dsOpenFolderButton.FlatAppearance.MouseOverBackColor = Color.FromArgb(43, 49, 62);
        _dsOpenFolderButton.FlatStyle = FlatStyle.Flat;
        _dsOpenFolderButton.Font = new Font("Segoe UI Semibold", 9F);
        _dsOpenFolderButton.ForeColor = Color.FromArgb(243, 244, 246);
        _dsOpenFolderButton.Location = new Point(14, 515);
        _dsOpenFolderButton.Name = "_dsOpenFolderButton";
        _dsOpenFolderButton.Size = new Size(160, 32);
        _dsOpenFolderButton.TabIndex = 18;
        _dsOpenFolderButton.UseVisualStyleBackColor = false;
        // 
        // _dsAddButton
        // 
        _dsAddButton.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
        _dsAddButton.BackColor = Color.FromArgb(29, 33, 42);
        _dsAddButton.Cursor = Cursors.Hand;
        _dsAddButton.FlatAppearance.BorderColor = Color.FromArgb(43, 49, 62);
        _dsAddButton.FlatAppearance.MouseOverBackColor = Color.FromArgb(43, 49, 62);
        _dsAddButton.FlatStyle = FlatStyle.Flat;
        _dsAddButton.Font = new Font("Segoe UI Semibold", 9F);
        _dsAddButton.ForeColor = Color.FromArgb(243, 244, 246);
        _dsAddButton.Location = new Point(182, 515);
        _dsAddButton.Name = "_dsAddButton";
        _dsAddButton.Size = new Size(150, 32);
        _dsAddButton.TabIndex = 19;
        _dsAddButton.UseVisualStyleBackColor = false;
        // 
        // _dsRemoveButton
        // 
        _dsRemoveButton.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
        _dsRemoveButton.BackColor = Color.FromArgb(29, 33, 42);
        _dsRemoveButton.Cursor = Cursors.Hand;
        _dsRemoveButton.FlatAppearance.BorderColor = Color.FromArgb(43, 49, 62);
        _dsRemoveButton.FlatAppearance.MouseOverBackColor = Color.FromArgb(43, 49, 62);
        _dsRemoveButton.FlatStyle = FlatStyle.Flat;
        _dsRemoveButton.Font = new Font("Segoe UI Semibold", 9F);
        _dsRemoveButton.ForeColor = Color.FromArgb(243, 244, 246);
        _dsRemoveButton.Location = new Point(340, 515);
        _dsRemoveButton.Name = "_dsRemoveButton";
        _dsRemoveButton.Size = new Size(150, 32);
        _dsRemoveButton.TabIndex = 20;
        _dsRemoveButton.UseVisualStyleBackColor = false;
        // 
        // _dsDownloadButton
        // 
        _dsDownloadButton.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
        _dsDownloadButton.BackColor = Color.FromArgb(29, 33, 42);
        _dsDownloadButton.Cursor = Cursors.Hand;
        _dsDownloadButton.FlatAppearance.BorderColor = Color.FromArgb(43, 49, 62);
        _dsDownloadButton.FlatAppearance.MouseOverBackColor = Color.FromArgb(43, 49, 62);
        _dsDownloadButton.FlatStyle = FlatStyle.Flat;
        _dsDownloadButton.Font = new Font("Segoe UI Semibold", 9F);
        _dsDownloadButton.ForeColor = Color.FromArgb(243, 244, 246);
        _dsDownloadButton.Location = new Point(700, 515);
        _dsDownloadButton.Name = "_dsDownloadButton";
        _dsDownloadButton.Size = new Size(160, 32);
        _dsDownloadButton.TabIndex = 21;
        _dsDownloadButton.UseVisualStyleBackColor = false;
        // 
        // _dsInstallButton
        // 
        _dsInstallButton.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
        _dsInstallButton.BackColor = Color.FromArgb(245, 197, 24);
        _dsInstallButton.Cursor = Cursors.Hand;
        _dsInstallButton.FlatAppearance.BorderColor = Color.FromArgb(245, 197, 24);
        _dsInstallButton.FlatAppearance.MouseOverBackColor = Color.FromArgb(255, 214, 51);
        _dsInstallButton.FlatStyle = FlatStyle.Flat;
        _dsInstallButton.Font = new Font("Segoe UI Semibold", 9F);
        _dsInstallButton.ForeColor = Color.FromArgb(15, 17, 21);
        _dsInstallButton.Location = new Point(870, 515);
        _dsInstallButton.Name = "_dsInstallButton";
        _dsInstallButton.Size = new Size(176, 32);
        _dsInstallButton.TabIndex = 22;
        _dsInstallButton.UseVisualStyleBackColor = false;
        // 
        // MainForm
        // 
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        BackColor = Color.FromArgb(15, 17, 21);
        ClientSize = new Size(1104, 761);
        Controls.Add(_tabs);
        Controls.Add(_bottomPanel);
        Controls.Add(_headerPanel);
        Font = new Font("Segoe UI", 9F);
        ForeColor = Color.White;
        Icon = (Icon)resources.GetObject("$this.Icon");
        MinimumSize = new Size(920, 680);
        Name = "MainForm";
        Padding = new Padding(18);
        StartPosition = FormStartPosition.CenterScreen;
        Text = "W0ltDriver Installer";
        _headerPanel.ResumeLayout(false);
        _headerPanel.PerformLayout();
        _bottomPanel.ResumeLayout(false);
        _logPanel.ResumeLayout(false);
        _settingsPage.ResumeLayout(false);
        _settingsPage.PerformLayout();
        _historyPage.ResumeLayout(false);
        _restorePage.ResumeLayout(false);
        _restorePage.PerformLayout();
        _restoreSourcePanel.ResumeLayout(false);
        _restoreSourcePanel.PerformLayout();
        _restoreSummaryPanel.ResumeLayout(false);
        _restoreSummaryPanel.PerformLayout();
        _restoreOptionsPanel.ResumeLayout(false);
        _restoreOptionsPanel.PerformLayout();
        _backupPage.ResumeLayout(false);
        _backupPage.PerformLayout();
        _estimatedSizeCard.ResumeLayout(false);
        _estimatedSizeCard.PerformLayout();
        _freeSpaceCard.ResumeLayout(false);
        _freeSpaceCard.PerformLayout();
        _selectedModulesCard.ResumeLayout(false);
        _selectedModulesCard.PerformLayout();
        _destinationPanel.ResumeLayout(false);
        _destinationPanel.PerformLayout();
        _modulesPanel.ResumeLayout(false);
        _modulesPanel.PerformLayout();
        _userFoldersPanel.ResumeLayout(false);
        _userFoldersPanel.PerformLayout();
        _tabs.ResumeLayout(false);
        _driverSearchPage.ResumeLayout(false);
        _driverSearchPage.PerformLayout();
        ResumeLayout(false);
    }

    #endregion

    private Panel _headerPanel = null!;
    private Label _headerTitle = null!;
    private Panel _bottomPanel = null!;
    private Label _statusLabel = null!;
    private Label _progressLabel = null!;
    private ProgressBar _progressBar = null!;
    private Button _startButton = null!;
    private Button _cancelButton = null!;
    private Button _showLogButton = null!;
    private Panel _logPanel = null!;
    private RichTextBox _logBox = null!;
    private TabPage _settingsPage;
    private Label _languageTitle;
    private ComboBox _language;
    private Label _settingsPathTitle;
    private TextBox _settingsPath;
    private Button _settingsBrowseButton;
    private Label _settingsLogsTitle;
    private CheckBox _saveLogs;
    private Button _settingsSaveButton;
    private TabPage _historyPage;
    private ListBox _historyList;
    private Button _refreshButton;
    private Button _historyRestoreButton;
    private Button _historyOpenButton;
    private TabPage _restorePage;
    private Label _restoreTitle;
    private Panel _restoreSourcePanel;
    private TextBox _restoreSource;
    private Button _restoreBrowseButton;
    private Button _restoreLoadButton;
    private Panel _restoreSummaryPanel;
    private Label _restoreSummaryTitle;
    private Label _restoreSummary;
    private Panel _restoreOptionsPanel;
    private CheckBox _restoreDrivers;
    private CheckBox _restoreNetwork;
    private CheckBox _restoreUserData;
    private CheckBox _restoreSystem;
    private Label _conflictTitle;
    private ComboBox _conflictPolicy;
    private TabPage _backupPage;
    private TabPage _driverSearchPage;
    private Label _dsTitle;
    private Label _dsHint;
    private Label _dsOemInfoLabel;
    private TextBox _dsQuery;
    private DropListView _dsList;
    private ColumnHeader _dsColSource;
    private ColumnHeader _dsColTitle;
    private ColumnHeader _dsColProvider;
    private ColumnHeader _dsColClass;
    private ColumnHeader _dsColModel;
    private ColumnHeader _dsColDate;
    private ColumnHeader _dsColSize;
    private Button _dsScanWuButton;
    private Button _dsScanDevicesButton;
    private Button _dsSearchButton;
    private Button _dsOemFindButton;
    private Button _dsOemSiteButton;
    private Button _dsHwidWebButton;
    private Button _dsUrlButton;
    private Button _dsOpenFolderButton;
    private Button _dsAddButton;
    private Button _dsRemoveButton;
    private Button _dsDownloadButton;
    private Button _dsInstallButton;
    private Label _backupTitle;
    private Panel _estimatedSizeCard;
    private Label _estimatedTitle;
    private Label _estimateValue;
    private Label _estimateFilesValue;
    private Panel _freeSpaceCard;
    private Label _freeSpaceTitle;
    private Label _freeValue;
    private Panel _selectedModulesCard;
    private Label _selectedModulesTitle;
    private Label _selectedValue;
    private Panel _destinationPanel;
    private Label _destinationTitle;
    private TextBox _destination;
    private Button _destinationBrowseButton;
    private RadioButton _folderMode;
    private RadioButton _archiveMode;
    private Panel _modulesPanel;
    private CheckBox _drivers;
    private CheckBox _network;
    private CheckBox _userData;
    private CheckBox _system;
    private Panel _userFoldersPanel;
    private ListBox _folderList;
    private Button _addFolderButton;
    private Button _removeFolderButton;
    private CheckBox _skipLarge;
    private CheckBox _excludeTemp;
    private TabControl _tabs;
}
