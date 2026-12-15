using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace PASPAS
{
    public partial class Main : Form
    {
        private UI.HomeControls homeControls;
        private UI.OptionsControls optionsControls;
        private UI.TweaksControls tweaksControls;
        private UI.ProgramsControls programsControls;
        private UI.ProcessControls processControls;
        private UI.RegistryControls registryControls;
        private UI.UninstallConfirmControls uninstallConfirmControls;
        private UI.UninstallProgressControls uninstallProgressControls;
        private UI.UninstallLeftoverControls uninstallLeftoverControls;
        private List<Core.ProgramItem> _allPrograms = new List<Core.ProgramItem>();
        private int _programSortColumn = 0;
        private bool _programSortAscending = true;
        private readonly HashSet<string> _checkedProgramKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private bool _populatingPrograms = false;

        private bool isProcessing = false;
        private bool isAnalysisMode = false;

        private long _lastBytes = 0;
        private long _lastElapsedMs = 0;

        private static readonly string[] LanguageCodes = { "en", "tr", "fr", "es", "ja", "az", "zh" };

        private static int LanguageCodeToIndex(string code)
        {
            for (int i = 0; i < LanguageCodes.Length; i++)
                if (string.Equals(LanguageCodes[i], code, StringComparison.OrdinalIgnoreCase)) return i;
            return 0;
        }

        private bool isUpdatingItemList = false;
        private bool isUpdatingCategoryList = false;
        private bool isUpdatingThemeCombo = false;

        private CancellationTokenSource _cancellationTokenSource;
        private Button stopButton;
        private Panel activePanel;

        private bool _isDragging = false;
        private Point _dragStartCursor;
        private Point _dragStartFormLocation;

        public Main()
        {
            InitializeComponent();

            // Panels are built before handle creation so DPI scaling covers dynamically built content too
            Language.Current = string.IsNullOrEmpty(Properties.Settings.Default.Language) ? "en" : Properties.Settings.Default.Language;
            languageSelector.SelectedIndex = LanguageCodeToIndex(Language.Current);

            string themeCode = Properties.Settings.Default.Theme;
            if (string.IsNullOrEmpty(themeCode))
                themeCode = Properties.Settings.Default.DarkMode ? "dark" : "light";
            ThemeManager.CurrentCode = ThemeManager.Palettes.ContainsKey(themeCode) ? themeCode : "light";

            BuildAllPanels();
            SignalUICoreEvents();
            WireUpEvents();
            PopulateThemeSelector();

            Core.SelectedThread = Properties.Settings.Default.SelectedThread;
            if (Core.SelectedThread == 0) Core.SelectedThread = 1;

            if (Core.SelectedThread == 1) homeControls.Basic_select.Checked = true;
            else if (Core.SelectedThread == 2) homeControls.Advanced_select.Checked = true;
            else if (Core.SelectedThread == 3) homeControls.Special_select.Checked = true;

            foreach (var kvp in optionsControls.OptionCheckBoxes)
                kvp.Value.Checked = (bool)Properties.Settings.Default[kvp.Key];

            tweaksControls.RestorePointChk.Checked = Properties.Settings.Default.TweaksRestorePoint;

            uninstallConfirmControls.RestorePointChk.Checked = Properties.Settings.Default.UninstallRestorePoint;
            uninstallConfirmControls.QuietChk.Checked = Properties.Settings.Default.UninstallQuiet;
            uninstallConfirmControls.LeftoversChk.Checked = Properties.Settings.Default.UninstallLeftovers;

            UpdateAdminButton();
            UpdateWindowButtonIcons();
            UpdateUninstallButton();
            NavigateToPanel(homePanel, homeBtn);
        }

        private Dictionary<Control, (Point Location, Size Size, Font Font)> _designBounds;
        private Size _designClientSize;
        private readonly List<Font> _appliedFonts = new List<Font>();

        private static readonly Dictionary<int, float> GuiScaleFactors = new Dictionary<int, float>
        {
            { 1, 0.9f }, { 2, 1.0f }, { 3, 1.15f }, { 4, 1.3f }, { 5, 1.45f }
        };

        // Force WS_MINIMIZEBOX
        protected override CreateParams CreateParams
        {
            get
            {
                var param = base.CreateParams;
                param.Style |= 0x20000;
                return param;
            }
        }

        private void PASPAS_Main_Shown(object sender, EventArgs e)
        {
            CaptureDesignBounds();
            ApplyGuiScale(Properties.Settings.Default.GuiScale);
            ApplyPalette();
            if (Environment.GetCommandLineArgs().Contains("--programs"))
                uninstallMenuBtn_Click(this, EventArgs.Empty);
        }

        private void BuildAllPanels()
        {
            homeBtn.Text = Language.Get("Menu_Home");
            optionsBtn.Text = Language.Get("Menu_Options");
            tweaksBtn.Text = Language.Get("Menu_Tweaks");
            registryBtn.Text = Language.Get("Menu_Registry");
            uninstallMenuBtn.Text = Language.Get("Menu_Uninstall");
            aboutBtn.Text = Language.Get("Menu_About");

            homeControls = UI.BuildHomePanel(homePanel);
            optionsControls = UI.BuildOptionsPanel(optionsPanel);
            tweaksControls = UI.BuildTweaksPanel(tweaksPanel);
            programsControls = UI.BuildProgramsPanel(programsPanel);
            processControls = UI.BuildProcessPanel(processPanel);
            registryControls = UI.BuildRegistryPanel(registryPanel);
            uninstallConfirmControls = UI.BuildUninstallConfirmPanel(uninstallConfirmPanel);
            uninstallProgressControls = UI.BuildUninstallProgressPanel(uninstallProgressPanel);
            uninstallLeftoverControls = UI.BuildUninstallLeftoverPanel(uninstallLeftoverPanel);
            aboutPanel.AutoScroll = true;
            UI.BuildAboutPanel(aboutPanel);

            InitializeStopButton();
        }

        private void InitializeStopButton()
        {
            if (stopButton != null)
            {
                stopButton.Click -= StopButton_Click;
                stopButton.Parent?.Controls.Remove(stopButton);
                stopButton.Dispose();
            }

            bool isDark = ThemeManager.Current.IsDark;
            stopButton = new Button
            {
                Name = "StopButton",
                Text = Language.Get("Button_Stop"),
                Tag = "Button_Stop",
                BackColor = isDark ? Color.FromArgb(146, 43, 33) : Color.FromArgb(192, 57, 43),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Size = processControls.Finish.Size,
                Location = processControls.Finish.Location,
                Font = processControls.Finish.Font,
                Cursor = Cursors.Hand,
                Visible = false
            };
            stopButton.FlatAppearance.BorderSize = 0;
            stopButton.Click += StopButton_Click;
            processControls.Finish.Parent.Controls.Add(stopButton);
            stopButton.BringToFront();
        }

        private void WireUpEvents()
        {
            languageSelector.SelectedIndexChanged += (s, e) =>
            {
                int index = languageSelector.SelectedIndex;
                if (index < 0 || index >= LanguageCodes.Length) return;
                string newLang = LanguageCodes[index];
                if (newLang != Properties.Settings.Default.Language)
                {
                    Properties.Settings.Default.Language = newLang;
                    Properties.Settings.Default.Save();
                    ApplyLanguage();
                }
            };

            homeControls.Basic_select.CheckedChanged += (s, e) => SelectThread(1, homePanel, homeBtn);
            homeControls.Advanced_select.CheckedChanged += (s, e) => SelectThread(2, homePanel, homeBtn);
            homeControls.Special_select.CheckedChanged += (s, e) => SelectThread(3, optionsPanel, optionsBtn);

            homeControls.Start.Click += (s, e) => StartProcess(false);
            homeControls.Analysis.Click += (s, e) => StartProcess(true);

            foreach (var kvp in optionsControls.OptionCheckBoxes)
            {
                string key = kvp.Key;
                kvp.Value.CheckedChanged += (s, e) =>
                {
                    Properties.Settings.Default[key] = kvp.Value.Checked;
                    Properties.Settings.Default.Save();
                };
            }

            optionsControls.GuiSizeButton.Click += GuiSizeButton_Click;
            optionsControls.ResetButton.Click += ResetButton_Click;

            themeSelector.SelectedIndexChanged += (s, e) =>
            {
                if (isUpdatingThemeCombo) return;
                int index = themeSelector.SelectedIndex;
                if (index < 0 || index >= ThemeManager.Themes.Length) return;
                ThemeManager.CurrentCode = ThemeManager.Themes[index].Code;
                Properties.Settings.Default.Theme = ThemeManager.CurrentCode;
                Properties.Settings.Default.Save();
                ApplyPalette();
            };

            languageSelector.DrawItem += ThemeAwareCombo_DrawItem;
            themeSelector.DrawItem += ThemeAwareCombo_DrawItem;

            tweaksControls.SetServicesManual_btn.Click += (s, e) => ExecuteTweak(Core.ApplyServicesManual, Core.RevertServices, "Msg_ServicesSuccess", "Msg_ServicesFail");
            tweaksControls.SetServicesManual_revert.Click += (s, e) => ExecuteRevert(Core.RevertServices);
            tweaksControls.DisableTelemetry_btn.Click += (s, e) => ExecuteTweak(Core.ApplyDisableTelemetry, Core.RevertTelemetry, "Msg_TelemetrySuccess", "Msg_TelemetryFail");
            tweaksControls.DisableTelemetry_revert.Click += (s, e) => ExecuteRevert(Core.RevertTelemetry);
            tweaksControls.DisableActivity_btn.Click += (s, e) => ExecuteTweak(Core.ApplyDisableActivity, Core.RevertActivity, "Msg_ActivitySuccess", "Msg_ActivityFail");
            tweaksControls.DisableActivity_revert.Click += (s, e) => ExecuteRevert(Core.RevertActivity);
            tweaksControls.ConsumerFeatures_btn.Click += (s, e) => ExecuteTweak(Core.ApplyConsumerFeatures, Core.RevertConsumerFeatures, "Msg_TweakSuccess", "Msg_TweakFail");
            tweaksControls.ConsumerFeatures_revert.Click += (s, e) => ExecuteRevert(Core.RevertConsumerFeatures);
            tweaksControls.Widgets_btn.Click += (s, e) => ExecuteTweak(Core.ApplyWidgets, Core.RevertWidgets, "Msg_TweakSuccess", "Msg_TweakFail");
            tweaksControls.Widgets_revert.Click += (s, e) => ExecuteRevert(Core.RevertWidgets);
            tweaksControls.StoreRecs_btn.Click += (s, e) => ExecuteTweak(Core.ApplyStoreRecommendations, Core.RevertStoreRecommendations, "Msg_TweakSuccess", "Msg_TweakFail");
            tweaksControls.StoreRecs_revert.Click += (s, e) => ExecuteRevert(Core.RevertStoreRecommendations);
            tweaksControls.UTC_btn.Click += (s, e) => ExecuteTweak(Core.ApplyUTC, Core.RevertUTC, "Msg_TweakSuccess", "Msg_TweakFail");
            tweaksControls.UTC_revert.Click += (s, e) => ExecuteRevert(Core.RevertUTC);
            tweaksControls.Location_btn.Click += (s, e) => ExecuteTweak(Core.ApplyLocation, Core.RevertLocation, "Msg_TweakSuccess", "Msg_TweakFail");
            tweaksControls.Location_revert.Click += (s, e) => ExecuteRevert(Core.RevertLocation);
            tweaksControls.RestorePointChk.CheckedChanged += (s, e) =>
            {
                Properties.Settings.Default.TweaksRestorePoint = tweaksControls.RestorePointChk.Checked;
                Properties.Settings.Default.Save();
            };

            programsControls.SearchBox.TextChanged += (s, e) => PopulateProgramsListView();
            programsControls.ProgramsListView.ItemChecked += (s, e) =>
            {
                if (!_populatingPrograms && e.Item?.Tag is Core.ProgramItem item)
                {
                    string key = ProgramKey(item);
                    if (e.Item.Checked) _checkedProgramKeys.Add(key);
                    else _checkedProgramKeys.Remove(key);
                }
                UpdateUninstallButton();
            };
            programsControls.ProgramsListView.ColumnClick += (s, e) =>
            {
                if (_programSortColumn == e.Column) _programSortAscending = !_programSortAscending;
                else
                {
                    _programSortColumn = e.Column;
                    _programSortAscending = true;
                }
                PopulateProgramsListView();
            };
            programsControls.Uninstall_btn.Click += (s, e) => OpenUninstallConfirm();
            programsControls.Refresh_btn.Click += (s, e) => RefreshPrograms();
            processControls.Finish.Click += Finish_Click;

            uninstallConfirmControls.Continue_btn.Click += (s, e) => StartUninstallBatch();
            uninstallConfirmControls.Back_btn.Click += (s, e) => NavigateToPanel(programsPanel, uninstallMenuBtn);
            uninstallConfirmControls.SelectedList.ItemChecked += (s, e) =>
                uninstallConfirmControls.Continue_btn.Enabled = !_uninstallRunning && uninstallConfirmControls.SelectedList.CheckedItems.Count > 0;
            uninstallConfirmControls.RestorePointChk.CheckedChanged += (s, e) => { Properties.Settings.Default.UninstallRestorePoint = uninstallConfirmControls.RestorePointChk.Checked; Properties.Settings.Default.Save(); };
            uninstallConfirmControls.QuietChk.CheckedChanged += (s, e) => { Properties.Settings.Default.UninstallQuiet = uninstallConfirmControls.QuietChk.Checked; Properties.Settings.Default.Save(); UpdateConfirmModes(); };
            uninstallConfirmControls.LeftoversChk.CheckedChanged += (s, e) => { Properties.Settings.Default.UninstallLeftovers = uninstallConfirmControls.LeftoversChk.Checked; Properties.Settings.Default.Save(); };

            uninstallProgressControls.Cancel_btn.Click += (s, e) =>
            {
                uninstallProgressControls.Cancel_btn.Enabled = false;
                _uninstallCancellation?.Cancel();
            };
            uninstallProgressControls.Done_btn.Click += (s, e) =>
            {
                NavigateToPanel(programsPanel, uninstallMenuBtn);
                RefreshPrograms();
            };

            uninstallLeftoverControls.Clean_btn.Enabled = false;
            uninstallLeftoverControls.LeftoverList.ItemChecked += (s, e) =>
                uninstallLeftoverControls.Clean_btn.Enabled = uninstallLeftoverControls.LeftoverList.Enabled &&
                    uninstallLeftoverControls.LeftoverList.CheckedItems.Count > 0;
            uninstallLeftoverControls.Clean_btn.Click += (s, e) => CleanLeftovers();
            uninstallLeftoverControls.Finish_btn.Click += (s, e) =>
            {
                NavigateToPanel(programsPanel, uninstallMenuBtn);
                RefreshPrograms();
            };

            registryControls.ScanSelectedBtn.Click += (s, e) => StartRegistryScan(false);
            registryControls.ScanAllBtn.Click += (s, e) => StartRegistryScan(true);

            registryControls.SelectAllCategoriesChk.CheckedChanged += (s, e) =>
            {
                if (isUpdatingCategoryList) return;
                isUpdatingCategoryList = true;
                foreach (var kvp in registryControls.SelectCheckBoxes)
                    kvp.Value.Checked = registryControls.SelectAllCategoriesChk.Checked;
                isUpdatingCategoryList = false;
            };

            foreach (var kvp in registryControls.SelectCheckBoxes)
            {
                kvp.Value.CheckedChanged += (s, e) =>
                {
                    if (isUpdatingCategoryList) return;
                    isUpdatingCategoryList = true;

                    bool allChecked = true;
                    foreach (var pair in registryControls.SelectCheckBoxes)
                    {
                        if (!pair.Value.Checked)
                        {
                            allChecked = false;
                            break;
                        }
                    }
                    registryControls.SelectAllCategoriesChk.Checked = allChecked;

                    isUpdatingCategoryList = false;
                };
            }

            foreach (var kvp in registryControls.DetailButtons)
            {
                string categoryName = kvp.Key;
                kvp.Value.Click += (s, e) => registryControls.ShowDetail(categoryName);
            }

            registryControls.BackBtn.Click += (s, e) => registryControls.DetailPanel.Visible = false;

            registryControls.SelectAllChk.CheckedChanged += (s, e) =>
            {
                if (isUpdatingItemList) return;
                isUpdatingItemList = true;
                for (int i = 0; i < registryControls.ItemsList.Items.Count; i++)
                    registryControls.ItemsList.SetItemChecked(i, registryControls.SelectAllChk.Checked);
                isUpdatingItemList = false;
            };

            registryControls.ItemsList.ItemCheck += (s, e) =>
            {
                if (isUpdatingItemList) return;

                if (e.NewValue != CheckState.Checked)
                {
                    isUpdatingItemList = true;
                    registryControls.SelectAllChk.Checked = false;
                    isUpdatingItemList = false;
                }
                else
                {
                    int checkedCount = 0;
                    for (int i = 0; i < registryControls.ItemsList.Items.Count; i++)
                    {
                        if (i == e.Index) checkedCount++;
                        else if (registryControls.ItemsList.GetItemChecked(i)) checkedCount++;
                    }
                    if (checkedCount == registryControls.ItemsList.Items.Count)
                    {
                        isUpdatingItemList = true;
                        registryControls.SelectAllChk.Checked = true;
                        isUpdatingItemList = false;
                    }
                }
            };

            registryControls.DeleteBtn.Click += RegistryDeleteBtn_Click;
        }

        private async void RegistryDeleteBtn_Click(object sender, EventArgs e)
        {
            string categoryName = registryControls.CurrentDetailCategory;
            if (string.IsNullOrEmpty(categoryName)) return;

            List<RegistryItem> itemsToDelete = new List<RegistryItem>();
            foreach (var item in registryControls.ItemsList.CheckedItems)
                if (item is RegistryItem regItem) itemsToDelete.Add(regItem);

            if (itemsToDelete.Count == 0) return;

            registryControls.DeleteBtn.Enabled = false;
            registryControls.BackBtn.Enabled = false;

            await Task.Run(() => Core.CleanRegistryItems(categoryName, itemsToDelete));

            registryControls.DeleteBtn.Enabled = true;
            registryControls.BackBtn.Enabled = true;
            registryControls.PopulateList(categoryName);
        }

        private async void StartRegistryScan(bool scanAll)
        {
            List<string> categoriesToScan = new List<string>();
            foreach (var kvp in registryControls.SelectCheckBoxes)
            {
                if (scanAll || kvp.Value.Checked)
                {
                    categoriesToScan.Add(kvp.Key);
                }
            }

            if (categoriesToScan.Count == 0) return;

            registryControls.ScanSelectedBtn.Enabled = false;
            registryControls.ScanAllBtn.Enabled = false;
            Cursor.Current = Cursors.WaitCursor;

            await Task.Run(() => Core.ScanRegistry(categoriesToScan));

            registryControls.ScanSelectedBtn.Enabled = true;
            registryControls.ScanAllBtn.Enabled = true;
            Cursor.Current = Cursors.Default;
        }

        private void ApplyLanguage()
        {
            Language.Current = Properties.Settings.Default.Language;

            homeBtn.Text = Language.Get("Menu_Home");
            optionsBtn.Text = Language.Get("Menu_Options");
            tweaksBtn.Text = Language.Get("Menu_Tweaks");
            registryBtn.Text = Language.Get("Menu_Registry");
            uninstallMenuBtn.Text = Language.Get("Menu_Uninstall");
            aboutBtn.Text = Language.Get("Menu_About");

            UpdateTexts(homePanel);
            UpdateTexts(optionsPanel);
            UpdateTexts(tweaksPanel);
            UpdateTexts(programsPanel);
            UpdateTexts(processPanel);
            UpdateTexts(registryPanel);
            UpdateTexts(aboutPanel);

            UpdateSummaryLabels(_lastBytes, _lastElapsedMs);
            PopulateThemeSelector();
            UpdateListHeaders();

            UpdateTexts(uninstallConfirmPanel);
            UpdateTexts(uninstallProgressPanel);
            UpdateTexts(uninstallLeftoverPanel);
            programsControls.SearchBox.PlaceholderText = Language.Get("Button_Search");
            UpdateUninstallButton();

            if (registryControls.DetailPanel.Visible && !string.IsNullOrEmpty(registryControls.CurrentDetailCategory))
            {
                registryControls.DetTitle.Text = Globals.RegistryCategories[registryControls.CurrentDetailCategory].Title;
                registryControls.DetDesc.Text = Language.Get($"RegistryCat_{registryControls.CurrentDetailCategory}_Desc");
            }

            if (isProcessing)
            {
                processControls.StatusLabel.Text = isAnalysisMode ? Language.Get("Status_Analyzing") : Language.Get("Status_Cleaning");
            }
            else
            {
                processControls.StatusLabel.Text = Language.Get("Status_Ready");
            }

            ApplyPalette();
            activePanel.BringToFront();
        }

        private void UpdateTexts(Control parent)
        {
            if (parent == null) return;
            foreach (Control c in parent.Controls)
            {
                if (c.Tag is string key)
                {
                    c.Text = Language.Get(key);
                    if (c is LinkLabel linkLabel)
                        linkLabel.LinkArea = new LinkArea(0, linkLabel.Text.Length);
                }
                if (c.HasChildren)
                {
                    UpdateTexts(c);
                }
            }
        }

        private void SignalUICoreEvents()
        {
            Core.OnLogUpdate = (logs) => BeginInvoke((MethodInvoker)delegate
            {
                processControls.ProcessBox.BeginUpdate();
                processControls.ProcessBox.Items.AddRange(logs);

                if (processControls.ProcessBox.Items.Count > 5000)
                {
                    int removeCount = processControls.ProcessBox.Items.Count - 5000;
                    while (removeCount > 0)
                    {
                        processControls.ProcessBox.Items.RemoveAt(0);
                        removeCount--;
                    }
                }

                processControls.ProcessBox.TopIndex = processControls.ProcessBox.Items.Count - 1;
                processControls.ProcessBox.EndUpdate();
            });

            Core.OnStatsUpdate = (fileCount, rejectCount, accessError, cleanedBytes, elapsedMs) => BeginInvoke((MethodInvoker)delegate
            {
                processControls.Process_count.Text = $"{fileCount} / {rejectCount} / {accessError}";
                UpdateSummaryLabels(cleanedBytes, elapsedMs);
            });

            Core.OnProcessFinished = (isFinished) => BeginInvoke((MethodInvoker)delegate
            {
                if (isFinished && isProcessing)
                {
                    isProcessing = false;
                    processControls.StatusLabel.Text = Language.Get("Status_Completed");
                    processControls.Finish.Visible = true;
                    homeControls.Start.Enabled = true;
                    homeControls.Analysis.Enabled = true;
                    stopButton.Visible = false;

                    string spaceWord = Language.Get(isAnalysisMode ? "Label_FoundSpace" : "Label_FreedSpace");
                    processControls.ProcessBox.Items.Add($"=== {spaceWord}: {FormatBytes(_lastBytes)} | {Language.Get("Label_Duration")}: {FormatDuration(_lastElapsedMs)} ===");
                    processControls.ProcessBox.TopIndex = processControls.ProcessBox.Items.Count - 1;
                }
            });

            Core.OnUninstallLog = (log) => BeginInvoke((MethodInvoker)delegate
            {
                uninstallProgressControls.UninstallLog_List.Items.Add(log);
                uninstallProgressControls.UninstallLog_List.TopIndex = uninstallProgressControls.UninstallLog_List.Items.Count - 1;
            });

            Core.OnProgramsLoaded = (programs) => BeginInvoke((MethodInvoker)delegate
            {
                _allPrograms = programs;
                PopulateProgramsListView();
                programsControls.Refresh_btn.Text = Language.Get("Button_Refresh");
                programsControls.Refresh_btn.Enabled = !_uninstallRunning;
                UpdateUninstallButton();
            });

            Core.OnUninstallJobStatus = (item, status) => BeginInvoke((MethodInvoker)delegate
            {
                foreach (ListViewItem row in uninstallProgressControls.StatusList.Items)
                {
                    if (row.Tag is Core.ProgramItem tagged && tagged == item)
                    {
                        row.SubItems[1].Text = StatusText(status);
                        row.SubItems[1].Tag = status;
                        break;
                    }
                }
            });

            Core.OnUninstallBatchFinished = () => BeginInvoke((MethodInvoker)delegate
            {
                _uninstallCancellation?.Dispose();
                _uninstallCancellation = null;
                uninstallConfirmControls.Continue_btn.Enabled = true;
                uninstallProgressControls.Cancel_btn.Visible = false;
                programsControls.Refresh_btn.Enabled = true;
                UpdateUninstallButton();

                bool anyUninstalled = uninstallProgressControls.StatusList.Items
                    .Cast<ListViewItem>()
                    .Any(r => Equals(r.SubItems[1].Tag, Core.UninstallerJobStatus.Uninstalled));

                if (uninstallConfirmControls.LeftoversChk.Checked && anyUninstalled)
                    ShowLeftovers();
                else
                    uninstallProgressControls.Done_btn.Visible = true;
            });

            Core.OnRegistryCountUpdated = (categoryName, count) => BeginInvoke((MethodInvoker)delegate
            {
                if (registryControls.CountLabels.ContainsKey(categoryName))
                    registryControls.CountLabels[categoryName].Text = count.ToString();
            });
        }

        private void exitBtn_Click(object sender, EventArgs e) => Application.Exit();
        private void minimizeBtn_Click(object sender, EventArgs e) => WindowState = FormWindowState.Minimized;

        private void GuiSizeButton_Click(object sender, EventArgs e)
        {
            int scale = Properties.Settings.Default.GuiScale;
            scale = scale >= 5 ? 1 : scale + 1;
            Properties.Settings.Default.GuiScale = scale;
            Properties.Settings.Default.Save();
            optionsControls.GuiSizeButton.Text = $"GUI Size: {scale}";
            ApplyGuiScale(scale);
        }

        private void CaptureDesignBounds()
        {
            if (_designBounds != null) return;
            _designClientSize = ClientSize;
            _designBounds = new Dictionary<Control, (Point, Size, Font)>();
            CaptureDesignBounds(this);
        }

        private void CaptureDesignBounds(Control parent)
        {
            foreach (Control c in parent.Controls)
            {
                _designBounds[c] = (c.Location, c.Size, c.Font);
                CaptureDesignBounds(c);
            }
        }

        private void ApplyGuiScale(int scale)
        {
            if (_designBounds == null || _designClientSize.Width == 0 || _designClientSize.Height == 0) return;
            if (!GuiScaleFactors.TryGetValue(scale, out float factor)) factor = 1.0f;

            Rectangle workArea = Screen.FromControl(this).WorkingArea;
            float maxFactor = Math.Min((workArea.Width - 40) / (float)_designClientSize.Width, (workArea.Height - 40) / (float)_designClientSize.Height);
            if (factor > maxFactor) factor = maxFactor;

            List<Font> previousFonts = new List<Font>(_appliedFonts);
            _appliedFonts.Clear();

            SuspendLayout();
            foreach (var kvp in _designBounds)
            {
                Control c = kvp.Key;
                if (c.IsDisposed) continue;

                (Point location, Size size, Font font) = kvp.Value;
                // Font must be assigned BEFORE bounds: bounds setters (e.g. ComboBox height) measure the current font
                Font scaledFont = new Font(font.FontFamily, font.Size * factor, font.Style, font.Unit, font.GdiCharSet);
                _appliedFonts.Add(scaledFont);
                c.Font = scaledFont;
                c.Location = new Point((int)Math.Round(location.X * factor), (int)Math.Round(location.Y * factor));
                c.Size = new Size((int)Math.Round(size.Width * factor), (int)Math.Round(size.Height * factor));
            }
            ResumeLayout(true);

            foreach (Font appliedFont in previousFonts) appliedFont.Dispose();

            ClientSize = new Size((int)Math.Round(_designClientSize.Width * factor), (int)Math.Round(_designClientSize.Height * factor));
            int comboItemHeight = Math.Max(12, (int)Math.Round(34 * factor));
            languageSelector.ItemHeight = comboItemHeight;
            themeSelector.ItemHeight = comboItemHeight;
            UpdateAdminIcon();
            UpdateWindowButtonIcons();

            Rectangle area = Screen.FromControl(this).WorkingArea;
            Location = new Point(area.Left + Math.Max(0, (area.Width - Width) / 2), area.Top + Math.Max(0, (area.Height - Height) / 2));
        }

        private static bool IsElevated() => Core.IsElevated();

        private void UpdateAdminButton()
        {
            bool elevated = IsElevated();
            adminBtn.Enabled = !elevated;
            UpdateAdminIcon();
        }

        private void UpdateAdminIcon()
        {
            int size = Math.Max(10, (int)(adminBtn.ClientSize.Height * 0.55f));
            bool elevated = IsElevated();

            adminBtn.Image?.Dispose();
            adminBtn.Image = null;

            Bitmap icon = new Bitmap(size, size);
            using (Graphics g = Graphics.FromImage(icon))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;

                float w = size;
                float h = size;
                using GraphicsPath shield = new GraphicsPath();
                shield.StartFigure();
                shield.AddLines(new[] { new PointF(0.12f * w, 0.10f * h), new PointF(0.88f * w, 0.10f * h) });
                shield.AddBezier(new PointF(0.88f * w, 0.10f * h), new PointF(0.88f * w, 0.50f * h), new PointF(0.72f * w, 0.80f * h), new PointF(0.50f * w, 0.96f * h));
                shield.AddBezier(new PointF(0.50f * w, 0.96f * h), new PointF(0.28f * w, 0.80f * h), new PointF(0.12f * w, 0.50f * h), new PointF(0.12f * w, 0.10f * h));
                shield.CloseFigure();

                Color shieldColor = Color.White;
                Color checkColor = elevated ? Color.FromArgb(20, 90, 60) : Color.FromArgb(30, 30, 32);

                using SolidBrush fill = new SolidBrush(shieldColor);
                g.FillPath(fill, shield);

                using Pen check = new Pen(checkColor, Math.Max(1.5f, size * 0.13f));
                check.StartCap = LineCap.Round;
                check.EndCap = LineCap.Round;
                check.LineJoin = LineJoin.Round;
                g.DrawLines(check, new[] { new PointF(0.32f * w, 0.50f * h), new PointF(0.45f * w, 0.64f * h), new PointF(0.70f * w, 0.32f * h) });
            }

            adminBtn.Image = icon;
            adminBtn.ImageAlign = ContentAlignment.MiddleCenter;
        }

        private void UpdateChromeColors()
        {
            ThemePalette palette = ThemeManager.Current;

            minimizeBtn.BackColor = Color.Gold;
            themeSelector.BackColor = palette.ChromeTheme;
            themeSelector.ForeColor = palette.FgText;
            adminBtn.BackColor = IsElevated() ? Color.FromArgb(46, 139, 87) : palette.ChromeAdmin;
            languageSelector.BackColor = palette.ChromeLangBg;
            languageSelector.ForeColor = palette.ChromeLangFg;

            UpdateAdminIcon();
            UpdateWindowButtonIcons();
        }

        private static Bitmap RenderWindowGlyph(int size, PointF[][] strokes, Color color, float widthRatio)
        {
            Bitmap glyph = new Bitmap(size, size);
            using (Graphics g = Graphics.FromImage(glyph))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using Pen pen = new Pen(color, Math.Max(1.5f, size * widthRatio));
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                foreach (PointF[] stroke in strokes)
                {
                    PointF[] scaled = new PointF[stroke.Length];
                    for (int i = 0; i < stroke.Length; i++)
                        scaled[i] = new PointF(stroke[i].X * size, stroke[i].Y * size);
                    g.DrawLines(pen, scaled);
                }
            }
            return glyph;
        }

        private void UpdateWindowButtonIcons()
        {
            int size = Math.Max(8, (int)(exitBtn.ClientSize.Height * 0.36f));

            exitBtn.Image?.Dispose();
            exitBtn.Image = RenderWindowGlyph(size,
                new[]
                {
                    new[] { new PointF(0.24f, 0.24f), new PointF(0.76f, 0.76f) },
                    new[] { new PointF(0.76f, 0.24f), new PointF(0.24f, 0.76f) }
                },
                Color.White, 0.16f);
            exitBtn.ImageAlign = ContentAlignment.MiddleCenter;

            int dashSize = Math.Max(8, (int)(minimizeBtn.ClientSize.Height * 0.36f));
            minimizeBtn.Image?.Dispose();
            minimizeBtn.Image = RenderWindowGlyph(dashSize,
                new[] { new[] { new PointF(0.20f, 0.50f), new PointF(0.80f, 0.50f) } },
                Color.FromArgb(45, 45, 48), 0.16f);
            minimizeBtn.ImageAlign = ContentAlignment.MiddleCenter;
        }

        private void adminBtn_Click(object sender, EventArgs e) => RelaunchAsAdmin();

        private void UpdateSummaryLabels(long cleanedBytes, long elapsedMs)
        {
            _lastBytes = cleanedBytes;
            _lastElapsedMs = elapsedMs;

            string spaceWord = Language.Get(isAnalysisMode ? "Label_FoundSpace" : "Label_FreedSpace");
            processControls.SpaceLabel.Text = $"{spaceWord}: {FormatBytes(cleanedBytes)}";
            processControls.TimeLabel.Text = $"{Language.Get("Label_Duration")}: {FormatDuration(elapsedMs)}";
        }

        private static string FormatBytes(long bytes)
        {
            string[] units = { "Unit_B", "Unit_KB", "Unit_MB", "Unit_GB", "Unit_TB" };
            double value = bytes;
            int unit = 0;
            while (value >= 1024 && unit < units.Length - 1)
            {
                value /= 1024;
                unit++;
            }
            return $"{value.ToString(unit == 0 ? "0" : "0.##")} {Language.Get(units[unit])}";
        }

        private static string FormatDuration(long milliseconds)
        {
            if (milliseconds < 1000) return $"{milliseconds} {Language.Get("Unit_ms")}";
            TimeSpan time = TimeSpan.FromMilliseconds(milliseconds);
            if (time.TotalMinutes < 1) return $"{time.TotalSeconds:0.#} {Language.Get("Unit_s")}";
            return $"{(int)time.TotalMinutes}:{time.Seconds:00}";
        }

        private void controlPanel_MouseDown(object sender, MouseEventArgs e)
        {
            _isDragging = true;
            _dragStartCursor = Cursor.Position;
            _dragStartFormLocation = Location;
        }

        private void controlPanel_MouseMove(object sender, MouseEventArgs e)
        {
            if (!_isDragging) return;
            Point difference = Point.Subtract(Cursor.Position, new Size(_dragStartCursor));
            Location = Point.Add(_dragStartFormLocation, new Size(difference));
        }

        private void controlPanel_MouseUp(object sender, MouseEventArgs e) => _isDragging = false;

        private void homeBtn_Click(object sender, EventArgs e)
        {
            if (isProcessing) NavigateToPanel(processPanel, homeBtn);
            else NavigateToPanel(homePanel, homeBtn);
        }
        private void optionsBtn_Click(object sender, EventArgs e) => NavigateToPanel(optionsPanel, optionsBtn);
        private void tweaksBtn_Click(object sender, EventArgs e) => NavigateToPanel(tweaksPanel, tweaksBtn);
        private void registryBtn_Click(object sender, EventArgs e) => NavigateToPanel(registryPanel, registryBtn);
        private void uninstallMenuBtn_Click(object sender, EventArgs e)
        {
            NavigateToPanel(_uninstallRunning ? uninstallProgressPanel : programsPanel, uninstallMenuBtn);
            if (!_uninstallRunning && programsControls.Refresh_btn.Enabled && _allPrograms.Count == 0)
                RefreshPrograms();
        }
        private void aboutBtn_Click(object sender, EventArgs e) => NavigateToPanel(aboutPanel, aboutBtn);

        private void NavigateToPanel(Panel targetPanel, Button navButton)
        {
            activePanel = targetPanel;
            sidePanel.Top = navButton.Top;
            sidePanel.Height = navButton.Height;
            targetPanel.BringToFront();
        }

        private void SelectThread(int threadId, Panel targetPanel, Button navButton)
        {
            Core.SelectedThread = threadId;
            Properties.Settings.Default.SelectedThread = threadId;
            Properties.Settings.Default.Save();
            NavigateToPanel(targetPanel, navButton);
        }

        private async void StartProcess(bool isAnalysis)
        {
            this.isAnalysisMode = isAnalysis;
            processControls.ProcessBox.Items.Clear();
            processControls.Process_count.Text = "0 / 0 / 0";
            UpdateSummaryLabels(0, 0);
            processControls.StatusLabel.Text = isAnalysis ? Language.Get("Status_Analyzing") : Language.Get("Status_Cleaning");
            processPanel.BringToFront();
            activePanel = processPanel;
            processControls.Finish.Visible = false;
            homeControls.Start.Enabled = false;
            homeControls.Analysis.Enabled = false;

            isProcessing = true;
            stopButton.Visible = true;
            stopButton.Enabled = true;
            stopButton.BringToFront();

            await Task.Delay(100);

            _cancellationTokenSource = new CancellationTokenSource();
            var token = _cancellationTokenSource.Token;

            await Task.Run(() =>
            {
                if (isAnalysis) Core.StartAnalysis(token);
                else Core.StartCleaning(token);
            });
        }

        private void StopButton_Click(object sender, EventArgs e)
        {
            if (_cancellationTokenSource != null)
            {
                _cancellationTokenSource.Cancel();
                isProcessing = false;
                processControls.StatusLabel.Text = Language.Get("Status_Stopped");
                processControls.Finish.Visible = true;
                homeControls.Start.Enabled = true;
                homeControls.Analysis.Enabled = true;
                stopButton.Visible = false;
            }
        }

        private void Finish_Click(object sender, EventArgs e)
        {
            processControls.ProcessBox.Items.Clear();
            processControls.Process_count.Text = "0 / 0 / 0";
            UpdateSummaryLabels(0, 0);
            processControls.StatusLabel.Text = Language.Get("Status_Ready");
            homePanel.BringToFront();
            activePanel = homePanel;
        }

        private void ThemeAwareCombo_DrawItem(object sender, DrawItemEventArgs e)
        {
            if (sender is not ComboBox combo || e.Index < 0 || e.Index >= combo.Items.Count) return;

            e.DrawBackground();
            using SolidBrush background = new SolidBrush(combo.BackColor);
            e.Graphics.FillRectangle(background, e.Bounds);
            TextRenderer.DrawText(e.Graphics, combo.Items[e.Index].ToString(), combo.Font, e.Bounds, combo.ForeColor, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }

        private void UpdateListHeaders()
        {
            var programCols = programsControls.ProgramsListView.Columns;
            string[] programKeys = { "Header_Name", "Header_Scope", "Header_Publisher", "Header_Size", "Header_Date", "Header_Type" };
            for (int i = 0; i < programKeys.Length && i < programCols.Count; i++)
                programCols[i].Text = Language.Get(programKeys[i]);

            var confirmCols = uninstallConfirmControls.SelectedList.Columns;
            string[] confirmKeys = { "Header_Name", "Header_Scope", "Header_Mode", "Header_Path" };
            for (int i = 0; i < confirmKeys.Length && i < confirmCols.Count; i++)
                confirmCols[i].Text = Language.Get(confirmKeys[i]);

            var progressCols = uninstallProgressControls.StatusList.Columns;
            string[] progressKeys = { "Header_Name", "Header_Status" };
            for (int i = 0; i < progressKeys.Length && i < progressCols.Count; i++)
                progressCols[i].Text = Language.Get(progressKeys[i]);

            var leftoverCols = uninstallLeftoverControls.LeftoverList.Columns;
            string[] leftoverKeys = { "Header_Status", "Header_Reason", "Header_Type", "Header_Path" };
            for (int i = 0; i < leftoverKeys.Length && i < leftoverCols.Count; i++)
                leftoverCols[i].Text = Language.Get(leftoverKeys[i]);
        }

        private void PopulateThemeSelector()
        {
            isUpdatingThemeCombo = true;
            themeSelector.Items.Clear();
            foreach ((string code, string _) in ThemeManager.Themes)
                themeSelector.Items.Add(ThemeManager.DisplayName(code));
            int index = Array.FindIndex(ThemeManager.Themes, t => t.Code == ThemeManager.CurrentCode);
            themeSelector.SelectedIndex = Math.Max(0, index);
            isUpdatingThemeCombo = false;
        }

        private void ApplyPalette()
        {
            ThemePalette palette = ThemeManager.Current;

            this.BackColor = palette.BgPanel;
            UpdateChromeColors();
            PopulateThemeSelector();
            foreach (Control c in Controls)
            {
                if (c is Panel && c.Name != "controlPanel" && c.Name != "sidePanel" && c.Name != "logoPanel")
                {
                    c.BackColor = palette.BgPanel;
                    c.ForeColor = palette.FgText;
                }
            }

            UI.ApplyTheme(homePanel, palette);
            UI.ApplyTheme(optionsPanel, palette);
            UI.ApplyTheme(tweaksPanel, palette);
            UI.ApplyTheme(programsPanel, palette);
            UI.ApplyTheme(processPanel, palette);
            UI.ApplyTheme(registryPanel, palette);
            UI.ApplyTheme(uninstallConfirmPanel, palette);
            UI.ApplyTheme(uninstallProgressPanel, palette);
            UI.ApplyTheme(uninstallLeftoverPanel, palette);
            UI.ApplyTheme(aboutPanel, palette);
        }

        private void ResetButton_Click(object sender, EventArgs e)
        {
            Properties.Settings.Default.Reset();
            Properties.Settings.Default.Save();
            int scale = Properties.Settings.Default.GuiScale;
            optionsControls.GuiSizeButton.Text = $"GUI Size: {scale}";
            ApplyGuiScale(scale);
            ThemeManager.CurrentCode = Properties.Settings.Default.Theme;
            ApplyPalette();
        }

        private void ExecuteTweak(Func<bool> tweakAction, Func<bool> revertAction, string successKey, string failKey)
        {
            if (tweaksControls.RestorePointChk.Checked)
                Core.CreateRestorePoint();

            try
            {
                MessageBox.Show(tweakAction() ? Language.Get(successKey) : Language.Get(failKey));
            }
            catch (Exception ex)
            {
                MessageBox.Show(Language.Get("Msg_Error") + ex.Message);
            }
        }

        private void ExecuteRevert(Func<bool> revertAction)
        {
            try
            {
                MessageBox.Show(revertAction() ? Language.Get("Msg_RevertSuccess") : Language.Get("Msg_RevertFail"));
            }
            catch (Exception ex)
            {
                MessageBox.Show(Language.Get("Msg_Error") + ex.Message);
            }
        }

        private void RefreshPrograms()
        {
            if (_uninstallRunning) return;
            programsControls.Uninstall_btn.Enabled = false;
            programsControls.Refresh_btn.Enabled = false;
            programsControls.Refresh_btn.Text = Language.Get("Status_Loading");

            Task.Run(() => Core.LoadPrograms());
        }

        private static string ProgramKey(Core.ProgramItem program) => $"{program.RegistryPath}|{program.IsMachineScope}";

        private IEnumerable<Core.ProgramItem> SortPrograms(IEnumerable<Core.ProgramItem> items)
        {
            Func<Core.ProgramItem, object> selector = _programSortColumn switch
            {
                1 => p => ScopeText(p.IsMachineScope),
                2 => p => p.Publisher ?? "",
                3 => p => p.EstimatedSizeKB,
                4 => p => p.Date,
                5 => p => p.IsOrphaned ? Language.Get("Program_Orphaned") : KindText(p.Kind),
                _ => p => p.Name ?? ""
            };
            return _programSortAscending
                ? items.OrderBy(selector).ThenBy(p => p.Name, StringComparer.OrdinalIgnoreCase)
                : items.OrderByDescending(selector).ThenBy(p => p.Name, StringComparer.OrdinalIgnoreCase);
        }

        private void PopulateProgramsListView()
        {
            var validKeys = new HashSet<string>(_allPrograms.Select(ProgramKey), StringComparer.OrdinalIgnoreCase);
            _checkedProgramKeys.IntersectWith(validKeys);

            _populatingPrograms = true;
            programsControls.ProgramsListView.BeginUpdate();
            programsControls.ProgramsListView.Items.Clear();

            string filter = programsControls.SearchBox.Text?.Trim() ?? "";
            foreach (Core.ProgramItem program in SortPrograms(_allPrograms))
            {
                if (filter.Length > 0 &&
                    program.Name.IndexOf(filter, StringComparison.OrdinalIgnoreCase) < 0 &&
                    program.Publisher.IndexOf(filter, StringComparison.OrdinalIgnoreCase) < 0) continue;

                ListViewItem row = new ListViewItem(program.Name) { Tag = program };
                row.SubItems.Add(ScopeText(program.IsMachineScope));
                row.SubItems.Add(program.Publisher);
                row.SubItems.Add(program.EstimatedSizeKB > 0 ? FormatBytes(program.EstimatedSizeKB * 1024) : "");
                row.SubItems.Add(program.Date == DateTime.MinValue ? "" : program.Date.ToString("yyyy-MM-dd"));
                row.SubItems.Add(program.IsOrphaned ? Language.Get("Program_Orphaned") : KindText(program.Kind));
                if (_checkedProgramKeys.Contains(ProgramKey(program)))
                    row.Checked = true;
                programsControls.ProgramsListView.Items.Add(row);
            }
            programsControls.ProgramsListView.EndUpdate();
            _populatingPrograms = false;
            UpdateUninstallButton();
        }

        private void UpdateUninstallButton()
        {
            if (programsControls?.Uninstall_btn == null) return;

            bool elevated = IsElevated();
            programsControls.Uninstall_btn.Enabled = !_uninstallRunning && programsControls.Refresh_btn.Enabled &&
                (!elevated || programsControls.ProgramsListView.CheckedItems.Count > 0);
            programsControls.Uninstall_btn.Tag = elevated ? "Button_Uninstall" : "Uninstall_AdminRequired";
            programsControls.Uninstall_btn.Text = Language.Get((string)programsControls.Uninstall_btn.Tag);
        }

        private string ScopeText(bool machineScope) => machineScope ? Language.Get("Scope_Machine") : Language.Get("Scope_User");

        private string KindText(Core.UninstallerKind kind) => kind switch
        {
            Core.UninstallerKind.Msi => Language.Get("Kind_Msi"),
            Core.UninstallerKind.Inno => Language.Get("Kind_Inno"),
            Core.UninstallerKind.Nsis => Language.Get("Kind_Nsis"),
            _ => Language.Get("Kind_Unknown")
        };

        private string StatusText(int status) => status switch
        {
            Core.UninstallerJobStatus.Pending => Language.Get("Status_Pending"),
            Core.UninstallerJobStatus.Running => Language.Get("Status_Running"),
            Core.UninstallerJobStatus.Validating => Language.Get("Status_Validating"),
            Core.UninstallerJobStatus.Uninstalled => Language.Get("Status_Uninstalled"),
            Core.UninstallerJobStatus.Failed => Language.Get("Status_Failed"),
            _ => Language.Get("Status_Cancelled")
        };

        private string LevelText(int level) => level == 2 ? Language.Get("Leftover_Certain") : level == 1 ? Language.Get("Leftover_Likely") : Language.Get("Leftover_Uncertain");

        private string ReasonText(string matchKind) => matchKind switch
        {
            "exact" => Language.Get("Leftover_ReasonExact"),
            "publisher" => Language.Get("Leftover_ReasonPublisher"),
            "shortcut" => Language.Get("Leftover_ReasonShortcut"),
            "registry" => Language.Get("Leftover_ReasonRegistry"),
            "remnant" => Language.Get("Leftover_ReasonRemnant"),
            _ => Language.Get("Leftover_ReasonTokens")
        };

        private string TypeText(string type) => type switch
        {
            "folder" => Language.Get("Leftover_TypeFolder"),
            "registry" => Language.Get("Leftover_TypeRegistry"),
            _ => Language.Get("Leftover_TypeShortcut")
        };

        private void OpenUninstallConfirm()
        {
            if (_uninstallRunning) return;
            if (!IsElevated())
            {
                RelaunchAsAdmin(true);
                return;
            }
            List<Core.ProgramItem> selected = new List<Core.ProgramItem>();
            foreach (ListViewItem row in programsControls.ProgramsListView.CheckedItems)
                if (row.Tag is Core.ProgramItem item) selected.Add(item);

            if (selected.Count == 0) return;

            uninstallConfirmControls.SelectedList.BeginUpdate();
            uninstallConfirmControls.SelectedList.Items.Clear();
            foreach (Core.ProgramItem item in selected)
            {
                ListViewItem row = new ListViewItem(item.Name) { Tag = item, Checked = true };
                row.SubItems.Add(ScopeText(item.IsMachineScope));
                row.SubItems.Add(ModeText(item));
                row.SubItems.Add(string.IsNullOrEmpty(item.InstallLocation) ? item.RegistryKeyName : item.InstallLocation);
                uninstallConfirmControls.SelectedList.Items.Add(row);
            }
            uninstallConfirmControls.SelectedList.EndUpdate();

            uninstallConfirmControls.Continue_btn.Enabled = true;
            NavigateToPanel(uninstallConfirmPanel, uninstallMenuBtn);
        }

        private CancellationTokenSource _uninstallCancellation;
        private bool _uninstallRunning => _uninstallCancellation != null;

        private string ModeText(Core.ProgramItem item)
        {
            bool quietPossible = uninstallConfirmControls.QuietChk.Checked && Core.BuildUninstallCommand(item, true, out _, out _);
            return quietPossible ? Language.Get("Mode_Quiet") : Language.Get("Mode_Interactive");
        }

        private void UpdateConfirmModes()
        {
            if (uninstallConfirmControls?.SelectedList == null) return;
            foreach (ListViewItem row in uninstallConfirmControls.SelectedList.Items)
                if (row.Tag is Core.ProgramItem item) row.SubItems[2].Text = ModeText(item);
        }

        private void RelaunchAsAdmin(bool openPrograms = false)
        {
            if (_uninstallRunning || IsElevated()) return;
            try
            {
                using Process elevated = Process.Start(new ProcessStartInfo
                {
                    FileName = Application.ExecutablePath,
                    Arguments = openPrograms ? "--programs" : "",
                    UseShellExecute = true,
                    Verb = "runas"
                });
                if (elevated != null) Application.Exit();
            }
            catch (System.ComponentModel.Win32Exception ex)
            {
                Debug.WriteLine(ex);
                if (ex.NativeErrorCode != 1223)
                    MessageBox.Show(this, Language.Get("Uninstall_AdminHint"), "PASPAS", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void StartUninstallBatch()
        {
            if (_uninstallRunning || !IsElevated()) return;
            List<Core.ProgramItem> included = new List<Core.ProgramItem>();
            foreach (ListViewItem row in uninstallConfirmControls.SelectedList.Items)
                if (row.Checked && row.Tag is Core.ProgramItem item) included.Add(item);

            if (included.Count == 0) return;

            bool quiet = uninstallConfirmControls.QuietChk.Checked;
            bool restorePoint = uninstallConfirmControls.RestorePointChk.Checked;

            NavigateToPanel(uninstallProgressPanel, uninstallMenuBtn);
            uninstallProgressControls.StatusList.BeginUpdate();
            uninstallProgressControls.StatusList.Items.Clear();
            uninstallProgressControls.UninstallLog_List.Items.Clear();
            foreach (Core.ProgramItem item in included)
            {
                ListViewItem row = new ListViewItem(item.Name) { Tag = item };
                row.SubItems.Add(StatusText(Core.UninstallerJobStatus.Pending));
                uninstallProgressControls.StatusList.Items.Add(row);
            }
            uninstallProgressControls.StatusList.EndUpdate();

            _uninstallCancellation = new CancellationTokenSource();
            CancellationToken token = _uninstallCancellation.Token;
            uninstallConfirmControls.Continue_btn.Enabled = false;
            uninstallProgressControls.Cancel_btn.Enabled = true;
            uninstallProgressControls.Cancel_btn.Visible = true;
            uninstallProgressControls.Done_btn.Visible = false;
            programsControls.Uninstall_btn.Enabled = false;
            programsControls.Refresh_btn.Enabled = false;

            Task.Run(() =>
            {
                Core.RunUninstallBatch(included, quiet, false,
                    (item, status) => Core.OnUninstallJobStatus?.Invoke(item, status),
                    log => Core.OnUninstallLog?.Invoke(log), token, restorePoint);
            });
        }

        private void UpdateLeftoverSummary()
        {
            int folders = 0, registries = 0, shortcuts = 0;
            foreach (ListViewItem row in uninstallLeftoverControls.LeftoverList.Items)
            {
                if (row.Tag is not Core.LeftoverItem leftover) continue;
                if (leftover.Type == "folder") folders++;
                else if (leftover.Type == "registry") registries++;
                else shortcuts++;
            }
            uninstallLeftoverControls.SummaryLabel.Text =
                $"{Language.Get("Leftover_TypeFolder")}: {folders} | {Language.Get("Leftover_TypeRegistry")}: {registries} | {Language.Get("Leftover_TypeShortcut")}: {shortcuts}";
        }

        private async void ShowLeftovers()
        {
            var uninstalledItems = new List<Core.ProgramItem>();
            foreach (ListViewItem row in uninstallProgressControls.StatusList.Items)
                if (row.Tag is Core.ProgramItem item && Equals(row.SubItems[1].Tag, Core.UninstallerJobStatus.Uninstalled))
                    uninstalledItems.Add(item);

            if (uninstalledItems.Count == 0)
            {
                uninstallProgressControls.Done_btn.Visible = true;
                return;
            }

            List<Core.LeftoverItem> leftovers;
            try
            {
                leftovers = await Task.Run(() => uninstalledItems
                    .SelectMany(Core.FindLeftovers)
                    .DistinctBy(item => item.Path, StringComparer.OrdinalIgnoreCase)
                    .ToList());
            }
            catch
            {
                if (!IsDisposed) uninstallProgressControls.Done_btn.Visible = true;
                return;
            }

            if (IsDisposed) return;

            var list = uninstallLeftoverControls.LeftoverList;
            list.BeginUpdate();
            list.Items.Clear();
            uninstallLeftoverControls.Clean_btn.Enabled = false;
            foreach (Core.LeftoverItem leftover in leftovers)
            {
                ListViewItem row = new ListViewItem(LevelText(leftover.Level)) { Tag = leftover, Checked = false };
                row.SubItems.Add(ReasonText(leftover.MatchKind));
                row.SubItems.Add(TypeText(leftover.Type));
                row.SubItems.Add(leftover.Path);
                list.Items.Add(row);
            }
            list.EndUpdate();
            UpdateLeftoverSummary();
            if (list.Items.Count == 0)
                uninstallProgressControls.Done_btn.Visible = true;
            else
                NavigateToPanel(uninstallLeftoverPanel, uninstallMenuBtn);
        }

        private async void CleanLeftovers()
        {
            var controls = uninstallLeftoverControls;
            var list = controls.LeftoverList;
            if (!IsElevated() || _uninstallRunning || !list.Enabled) return;
            var rows = list.CheckedItems.Cast<ListViewItem>().ToArray();
            if (rows.Length == 0) return;
            var selected = rows.Select(row => (Core.LeftoverItem)row.Tag).ToList();
            controls.Clean_btn.Enabled = false;
            controls.Finish_btn.Enabled = false;
            list.Enabled = false;
            try
            {
                var cleaned = await Task.Run(() => Core.DeleteLeftovers(selected, Core.OnUninstallLog));
                if (IsDisposed) return;
                foreach (var row in rows)
                {
                    if (cleaned.Contains((Core.LeftoverItem)row.Tag)) row.Remove();
                    else row.Text = Language.Get("Status_Failed");
                }
                UpdateLeftoverSummary();
                if (list.Items.Count == 0)
                {
                    NavigateToPanel(programsPanel, uninstallMenuBtn);
                    RefreshPrograms();
                }
            }
            finally
            {
                if (!IsDisposed)
                {
                    controls.Finish_btn.Enabled = true;
                    list.Enabled = true;
                    controls.Clean_btn.Enabled = list.CheckedItems.Count > 0;
                }
            }
        }
    }
}