using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;
using System.Threading.Tasks;

namespace PASPAS
{
    public static class UI
    {
        public class EcoProject
        {
            public string Name { get; set; }
            public string Desc { get; set; }
            public string Url { get; set; }
            public string ColorHex { get; set; }
        }

        public static void BuildAboutPanel(Panel parentPanel)
        {
            parentPanel.Controls.Clear();
            bool isDark = ThemeManager.Current.IsDark;

            LinkLabel titleLabel = new LinkLabel
            {
                Text = Language.Get("About_EcoTitle"),
                Font = new Font("Segoe UI", 16F, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(20, 20),
                Name = "EcoTitleLabel",
                UseMnemonic = false,
                Tag = "About_EcoTitle"
            };
            titleLabel.LinkArea = new LinkArea(0, titleLabel.Text.Length);
            titleLabel.LinkClicked += (s, e) => Process.Start(new ProcessStartInfo("https://github.com/berkaygediz") { UseShellExecute = true });

            FlowLayoutPanel ecoScrollPanel = new FlowLayoutPanel
            {
                Location = new Point(20, 60),
                Size = new Size(parentPanel.Width - 40, 148),
                AutoScroll = true,
                WrapContents = false,
                FlowDirection = FlowDirection.LeftToRight,
                BorderStyle = BorderStyle.FixedSingle,
                Name = "EcoScrollPanel"
            };

            var projects = new List<EcoProject>
            {
                new EcoProject { Name = "Meshranium Connect", Desc = "A local, encrypted bridge that keeps browser extensions, desktop apps and mobile devices connected.", Url = "https://github.com/berkaygediz/meshranium-connect", ColorHex = "#40e0d0" },
                new EcoProject { Name = "SolidWriting", Desc = "A word processor for desktop, mobile and web with DOC, DOCX and ODT support, handling 500,000+ page documents.", Url = "https://github.com/berkaygediz/SolidWriting", ColorHex = "#3f5ebd" },
                new EcoProject { Name = "SolidSheets", Desc = "A spreadsheet app for CSV, SSFS and XLSX files, with formulas, charts and statistics.", Url = "https://github.com/berkaygediz/SolidSheets", ColorHex = "#419c62" },
                new EcoProject { Name = "PASPAS", Desc = "Cleans temporary files and registry leftovers, uninstalls programs and tweaks Windows.", Url = "https://github.com/berkaygediz/PASPAS", ColorHex = "#9e9e24" },
                new EcoProject { Name = "LiveReleaseGet", Desc = "Downloads the latest release of a project from GitHub, Codeberg or Gitea.", Url = "https://github.com/berkaygediz/LiveReleaseGet", ColorHex = "#00707f" },
                new EcoProject { Name = "uKick", Desc = "All-in-one Kick extension to block channels, categories, tags & chat. Sync remote lists. Boost volume, set quality, danmaku & themes.", Url = "https://github.com/berkaygediz/uKick", ColorHex = "#1a7e4c" },
                new EcoProject { Name = "uSozluk", Desc = "All-in-one Ekşi Sözlük extension to block users, topics and entries. Auto-expand content, show linked images, advanced UI settings.", Url = "https://github.com/berkaygediz/uSozluk", ColorHex = "#d4a90a" },
                new EcoProject { Name = "OBLOGARD", Desc = "A social article network with communities, comments, moderation and a privacy system.", Url = "https://github.com/berkaygediz/OBLOGARD", ColorHex = "#5d6d7e" },
                new EcoProject { Name = "Universal Blocklist", Desc = "Ready-to-import blocklists for search, YouTube, Kick, Twitch, Reddit and Ekşi Sözlük.", Url = "https://github.com/berkaygediz/universal-blocklist", ColorHex = "#666666" },
                new EcoProject { Name = "LocalModerationMatrix", Desc = "A moderation toolkit for bulk message, media and sticker cleanup in Matrix rooms.", Url = "https://github.com/berkaygediz/LocalModerationMatrix", ColorHex = "#bbbbbb" },
                new EcoProject { Name = "LocalModerationLemmy", Desc = "A local-first Lemmy workspace with a report queue, keyword rules and modlog history.", Url = "https://github.com/berkaygediz/LocalModerationLemmy", ColorHex = "#999999" }
            };

            foreach (var proj in projects)
            {
                ecoScrollPanel.Controls.Add(CreateEcoCard(proj));
            }

            // Meshranium Connect: durum noktali baslik, sagda anahtar, altta iki urun karti
            ThemePalette palette = ThemeManager.Current;
            Panel meshraniumPanel = new Panel
            {
                Location = new Point(20, 216),
                Size = new Size(parentPanel.Width - 40, 200),
                BackColor = palette.BgCard,
                BorderStyle = BorderStyle.FixedSingle,
                Name = "MeshraniumPanel"
            };

            Label meshraniumTitle = new Label
            {
                Text = "Meshranium",
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                ForeColor = palette.LinkColor,
                Location = new Point(14, 10),
                AutoSize = true,
                Name = "MeshraniumTitle"
            };

            Label meshraniumDot = new Label
            {
                Text = "\u25CF",
                Font = new Font("Segoe UI", 9F),
                ForeColor = palette.BorderCard,
                AutoSize = false,
                Size = new Size(16, 22),
                TextAlign = ContentAlignment.MiddleCenter,
                Location = new Point(14 + TextRenderer.MeasureText("Meshranium", meshraniumTitle.Font).Width + 6, 9),
                Name = "MeshraniumStatusDot"
            };

            Label meshraniumStatusLabel = new Label
            {
                Text = Language.Get(MeshraniumIpc.IsEnabled() ? "About_Meshranium_Checking" : "About_Meshranium_Disabled"),
                Font = new Font("Segoe UI", 9F),
                ForeColor = palette.FgSubtext,
                Location = new Point(14, 34),
                AutoSize = true,
                Name = "MeshraniumStatusLabel"
            };

            int cardGap = 10;
            int cardWidth = (meshraniumPanel.Width - 28 - cardGap) / 2;
            int cardHeight = 100;

            ThemedSelect writingCombo = new ThemedSelect
            {
                Location = new Point(10, 34),
                Size = new Size(cardWidth - 20, 24),
                Name = "MeshraniumWritingAction"
            };
            writingCombo.AddItem("documentize", Language.Get("About_Meshranium_ActionDocumentize"));
            writingCombo.AddItem("summarize_llm", Language.Get("About_Meshranium_ActionSummarize"));

            ThemedSelect sheetsCombo = new ThemedSelect
            {
                Location = new Point(10, 34),
                Size = new Size(cardWidth - 20, 24),
                Name = "MeshraniumSheetsAction"
            };
            sheetsCombo.AddItem("import_table", Language.Get("About_Meshranium_ActionImportTable"));

            Panel writingCard = BuildMeshraniumCard("SolidWriting", "SW", Color.FromArgb(63, 94, 189), writingCombo, cardWidth, cardHeight, "MeshraniumWritingCard");
            Panel sheetsCard = BuildMeshraniumCard("SolidSheets", "SS", Color.FromArgb(65, 156, 98), sheetsCombo, cardWidth, cardHeight, "MeshraniumSheetsCard");

            writingCard.Location = new Point(14, 56);
            sheetsCard.Location = new Point(14 + cardWidth + cardGap, 56);

            Button writingSend = (Button)writingCard.Controls["MeshraniumWritingSend"];
            Button sheetsSend = (Button)sheetsCard.Controls["MeshraniumSheetsSend"];

            Label meshraniumHint = new Label
            {
                Text = Language.Get("About_Meshranium_Hint"),
                Font = new Font("Segoe UI", 8.5F),
                ForeColor = palette.FgSubtext,
                Location = new Point(14, 162),
                Size = new Size(meshraniumPanel.Width - 28, 26),
                Name = "MeshraniumHint"
            };

            ToggleSwitch meshraniumToggle = new ToggleSwitch
            {
                Location = new Point(meshraniumPanel.Width - 14 - 44, 9),
                Checked = MeshraniumIpc.IsEnabled(),
                Name = "MeshraniumToggle"
            };
            meshraniumToggle.ApplyPalette(palette);

            void SetDot(string code)
            {
                meshraniumDot.ForeColor = code switch
                {
                    "ok" => Color.FromArgb(0, 182, 96),
                    "relay_only" => Color.FromArgb(241, 196, 15),
                    _ => palette.BorderCard
                };
            }

            void UpdateSendButtons()
            {
                bool enabled = MeshraniumIpc.IsEnabled();
                writingSend.Enabled = enabled;
                sheetsSend.Enabled = enabled;
            }

            async Task SendAsync(string app, ThemedSelect combo)
            {
                if (!MeshraniumIpc.IsEnabled()) return;
                string action = combo.SelectedAction;
                meshraniumStatusLabel.Text = Language.Get("About_Meshranium_Sending");
                bool ok = await MeshraniumIpc.SendAsync(app, action);
                meshraniumStatusLabel.Text = Language.Get(ok ? "About_Meshranium_Connected" : "About_Meshranium_TestFailed");
                await Task.Delay(2500);
                if (MeshraniumIpc.IsEnabled()) await UpdateMeshraniumStatus(meshraniumStatusLabel, meshraniumDot);
                else
                {
                    meshraniumStatusLabel.Text = Language.Get("About_Meshranium_Disabled");
                    SetDot("off");
                }
            }

            writingSend.Click += async (s, e) => await SendAsync("solidwriting", writingCombo);
            sheetsSend.Click += async (s, e) => await SendAsync("solidsheets", sheetsCombo);

            meshraniumToggle.CheckedChanged += async (s, e) =>
            {
                MeshraniumIpc.SetEnabled(meshraniumToggle.Checked);
                if (meshraniumToggle.Checked) await UpdateMeshraniumStatus(meshraniumStatusLabel, meshraniumDot);
                else
                {
                    meshraniumStatusLabel.Text = Language.Get("About_Meshranium_Disabled");
                    SetDot("off");
                }
                UpdateSendButtons();
            };

            meshraniumPanel.Controls.Add(meshraniumTitle);
            meshraniumPanel.Controls.Add(meshraniumDot);
            meshraniumPanel.Controls.Add(meshraniumStatusLabel);
            meshraniumPanel.Controls.Add(meshraniumToggle);
            meshraniumPanel.Controls.Add(writingCard);
            meshraniumPanel.Controls.Add(sheetsCard);
            meshraniumPanel.Controls.Add(meshraniumHint);

            UpdateSendButtons();

            if (MeshraniumIpc.IsEnabled())
            {
                _ = UpdateMeshraniumStatus(meshraniumStatusLabel, meshraniumDot);
            }
            else
            {
                SetDot("off");
            }

            parentPanel.Controls.Add(titleLabel);
            parentPanel.Controls.Add(ecoScrollPanel);
            parentPanel.Controls.Add(meshraniumPanel);
        }

        private static Panel BuildMeshraniumCard(string product, string mark, Color accent, ThemedSelect combo, int width, int height, string name)
        {
            ThemePalette palette = ThemeManager.Current;
            Panel card = new Panel
            {
                Size = new Size(width, height),
                BackColor = palette.BgInput,
                Name = name
            };

            Label logo = new Label
            {
                Text = mark,
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = accent,
                TextAlign = ContentAlignment.MiddleCenter,
                Location = new Point(10, 7),
                Size = new Size(30, 24),
                Name = "MeshraniumCardLogo"
            };

            Label title = new Label
            {
                Text = product,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                ForeColor = palette.FgText,
                Location = new Point(48, 10),
                AutoSize = true,
                Name = "MeshraniumCardTitle"
            };

            combo.Location = new Point(10, 38);
            combo.Size = new Size(width - 20, 24);
            combo.ApplyPalette(palette);

            Button send = new Button
            {
                Text = Language.Get("About_Meshranium_Send"),
                Location = new Point(10, 68),
                Size = new Size(width - 20, 26),
                FlatStyle = FlatStyle.Flat,
                BackColor = palette.IsDark ? Color.FromArgb(56, 142, 60) : Color.FromArgb(46, 139, 87),
                ForeColor = Color.White,
                Cursor = Cursors.Hand,
                Name = name.Replace("Card", "Send")
            };
            send.FlatAppearance.BorderColor = send.BackColor;
            send.FlatAppearance.MouseOverBackColor = send.BackColor;
            send.FlatAppearance.MouseDownBackColor = send.BackColor;
            send.UseVisualStyleBackColor = false;

            card.Controls.Add(logo);
            card.Controls.Add(title);
            card.Controls.Add(combo);
            card.Controls.Add(send);
            return card;
        }

        private static string MeshraniumStatusText(string code) => code switch
        {
            "ok" => Language.Get("About_Meshranium_BridgeOk"),
            "relay_only" => Language.Get("About_Meshranium_RelayOnly"),
            _ => Language.Get("About_Meshranium_NotRunning")
        };

        private static async Task UpdateMeshraniumStatus(Label statusLabel, Label dot)
        {
            statusLabel.Text = Language.Get("About_Meshranium_Checking");
            var result = await MeshraniumIpc.GetBridgeStatusAsync();
            statusLabel.Text = MeshraniumStatusText(result);
            if (dot != null)
            {
                dot.ForeColor = result switch
                {
                    "ok" => Color.FromArgb(0, 182, 96),
                    "relay_only" => Color.FromArgb(241, 196, 15),
                    _ => ThemeManager.Current.BorderCard
                };
            }
        }

        private static Panel CreateEcoCard(EcoProject proj)
        {
            bool isDark = ThemeManager.Current.IsDark;
            Panel card = new Panel
            {
                Width = 210,
                Height = 106,
                Margin = new Padding(10),
                BackColor = isDark ? ColorTranslator.FromHtml("#262626") : Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                Cursor = Cursors.Hand
            };

            Panel topBorder = new Panel
            {
                Dock = DockStyle.Top,
                Height = 4,
                BackColor = ColorTranslator.FromHtml(proj.ColorHex)
            };

            Label titleLabel = new Label
            {
                Text = proj.Name,
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = ColorTranslator.FromHtml(proj.ColorHex),
                AutoSize = false,
                Width = 190,
                Height = 25,
                Top = 10,
                Left = 10,
                UseMnemonic = false,
                Cursor = Cursors.Hand
            };

            Label descLabel = new Label
            {
                Text = proj.Desc,
                Font = new Font("Segoe UI", 8F),
                ForeColor = isDark ? Color.White : Color.Black,
                AutoSize = false,
                Width = 190,
                Height = 60,
                Top = 35,
                Left = 10,
                UseMnemonic = false,
                Cursor = Cursors.Hand
            };

            card.Controls.Add(topBorder);
            card.Controls.Add(descLabel);
            card.Controls.Add(titleLabel);

            EventHandler openUrl = (s, e) => Process.Start(new ProcessStartInfo(proj.Url) { UseShellExecute = true });
            card.Click += openUrl;
            titleLabel.Click += openUrl;
            descLabel.Click += openUrl;

            return card;
        }

        private static Panel CreateCard(string title, string desc, string titleKey, string descKey, int y, int height, object tag, out Panel inner, out Label titleLabel, out Label descLabel)
        {
            Panel card = new Panel { Location = new Point(20, y), Size = new Size(640, height), Cursor = Cursors.Hand, Tag = tag };
            inner = new Panel { Location = new Point(1, 1), Size = new Size(638, height - 2), Cursor = Cursors.Hand };

            titleLabel = new Label { Text = title, Tag = titleKey, Font = new Font("Segoe UI", 9F, FontStyle.Bold), Location = new Point(15, 4), Size = new Size(510, 16), Cursor = Cursors.Hand, UseMnemonic = false, Name = "titleLabel" };
            descLabel = new Label { Text = desc, Tag = descKey, Font = new Font("Segoe UI", 8F), Location = new Point(15, 21), Size = new Size(608, height - 24), Cursor = Cursors.Hand, UseMnemonic = false, Name = "descLabel" };

            inner.Controls.Add(descLabel);
            inner.Controls.Add(titleLabel);
            card.Controls.Add(inner);

            return card;
        }

        private static void WireCardClick(Panel card, Panel inner, Label titleLabel, Label descLabel, EventHandler action)
        {
            card.Click += action;
            inner.Click += action;
            titleLabel.Click += action;
            descLabel.Click += action;
        }

        public class HomeControls
        {
            public RadioButton Basic_select;
            public RadioButton Advanced_select;
            public RadioButton Special_select;
            public Button Start;
            public Button Analysis;
        }

        public static HomeControls BuildHomePanel(Panel parentPanel)
        {
            HomeControls controls = new HomeControls();
            parentPanel.Controls.Clear();

            void BuildModeCard(string title, string desc, string titleKey, string descKey, int y, string radioName)
            {
                RadioButton radio = new RadioButton { Name = radioName, Visible = false, Location = new Point(0, 0), Size = new Size(0, 0) };
                parentPanel.Controls.Add(radio);

                if (radioName == "Basic_select") controls.Basic_select = radio;
                else if (radioName == "Advanced_select") controls.Advanced_select = radio;
                else if (radioName == "Special_select") controls.Special_select = radio;

                Panel card = CreateCard(title, desc, titleKey, descKey, y, 92, radio, out Panel inner, out Label titleLabel, out Label descLabel);
                titleLabel.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
                titleLabel.Size = new Size(608, 25);
                descLabel.Font = new Font("Segoe UI", 9F);
                descLabel.Size = new Size(608, 53);
                descLabel.Location = new Point(15, 35);

                parentPanel.Controls.Add(card);
                WireCardClick(card, inner, titleLabel, descLabel, (s, e) => radio.Checked = true);

                radio.CheckedChanged += (s, e) => ApplyCardTheme(card, ThemeManager.Current);
            }

            BuildModeCard(Language.Get("Home_Basic_Title"), Language.Get("Home_Basic_Desc"), "Home_Basic_Title", "Home_Basic_Desc", 60, "Basic_select");
            BuildModeCard(Language.Get("Home_Advanced_Title"), Language.Get("Home_Advanced_Desc"), "Home_Advanced_Title", "Home_Advanced_Desc", 162, "Advanced_select");
            BuildModeCard(Language.Get("Home_Custom_Title"), Language.Get("Home_Custom_Desc"), "Home_Custom_Title", "Home_Custom_Desc", 264, "Special_select");

            controls.Start = new Button { Name = "StartBtn", Cursor = Cursors.Hand, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 12F, FontStyle.Bold), Location = new Point(20, 365), Size = new Size(310, 44), Text = Language.Get("Button_Run"), Tag = "Button_Run", FlatAppearance = { BorderSize = 0 } };
            controls.Analysis = new Button { Name = "AnalysisBtn", Cursor = Cursors.Hand, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 12F, FontStyle.Bold), Location = new Point(350, 365), Size = new Size(310, 44), Text = Language.Get("Button_Analyze"), Tag = "Button_Analyze", FlatAppearance = { BorderSize = 1 } };

            parentPanel.Controls.Add(controls.Start);
            parentPanel.Controls.Add(controls.Analysis);

            return controls;
        }

        public class OptionItem
        {
            public string Key { get; set; }
            public string TitleKey { get; set; }
            public string DescKey { get; set; }
            public string Title { get; set; }
            public string Desc { get; set; }
        }

        public class OptionsControls
        {
            public Dictionary<string, CheckBox> OptionCheckBoxes = new Dictionary<string, CheckBox>();
            public Button GuiSizeButton;
            public Button ResetButton;
        }

        public static OptionsControls BuildOptionsPanel(Panel parentPanel)
        {
            OptionsControls controls = new OptionsControls();
            parentPanel.Controls.Clear();

            List<OptionItem> options = new List<OptionItem>
            {
                new OptionItem { Key = "Clipboard", TitleKey = "Options_Clipboard_Title", DescKey = "Options_Clipboard_Desc", Title = Language.Get("Options_Clipboard_Title"), Desc = Language.Get("Options_Clipboard_Desc") },
                new OptionItem { Key = "TemporaryFiles", TitleKey = "Options_TempFiles_Title", DescKey = "Options_TempFiles_Desc", Title = Language.Get("Options_TempFiles_Title"), Desc = Language.Get("Options_TempFiles_Desc") },
                new OptionItem { Key = "DownloadedInstallations", TitleKey = "Options_DownloadedInst_Title", DescKey = "Options_DownloadedInst_Desc", Title = Language.Get("Options_DownloadedInst_Title"), Desc = Language.Get("Options_DownloadedInst_Desc") },
                new OptionItem { Key = "RecentlyUsed", TitleKey = "Options_Recent_Title", DescKey = "Options_Recent_Desc", Title = Language.Get("Options_Recent_Title"), Desc = Language.Get("Options_Recent_Desc") },
                new OptionItem { Key = "PreviewCache", TitleKey = "Options_Preview_Title", DescKey = "Options_Preview_Desc", Title = Language.Get("Options_Preview_Title"), Desc = Language.Get("Options_Preview_Desc") },
                new OptionItem { Key = "DNSCache", TitleKey = "Options_DNS_Title", DescKey = "Options_DNS_Desc", Title = Language.Get("Options_DNS_Title"), Desc = Language.Get("Options_DNS_Desc") },
                new OptionItem { Key = "Logs", TitleKey = "Options_Logs_Title", DescKey = "Options_Logs_Desc", Title = Language.Get("Options_Logs_Title"), Desc = Language.Get("Options_Logs_Desc") },
                new OptionItem { Key = "SystemCache", TitleKey = "Options_SysCache_Title", DescKey = "Options_SysCache_Desc", Title = Language.Get("Options_SysCache_Title"), Desc = Language.Get("Options_SysCache_Desc") },
                new OptionItem { Key = "MemoryDumps", TitleKey = "Options_MemDumps_Title", DescKey = "Options_MemDumps_Desc", Title = Language.Get("Options_MemDumps_Title"), Desc = Language.Get("Options_MemDumps_Desc") },
                new OptionItem { Key = "Prefetch", TitleKey = "Options_Prefetch_Title", DescKey = "Options_Prefetch_Desc", Title = Language.Get("Options_Prefetch_Title"), Desc = Language.Get("Options_Prefetch_Desc") },
                new OptionItem { Key = "FontCache", TitleKey = "Options_FontCache_Title", DescKey = "Options_FontCache_Desc", Title = Language.Get("Options_FontCache_Title"), Desc = Language.Get("Options_FontCache_Desc") },
                new OptionItem { Key = "DownloadCache", TitleKey = "Options_DownCache_Title", DescKey = "Options_DownCache_Desc", Title = Language.Get("Options_DownCache_Title"), Desc = Language.Get("Options_DownCache_Desc") },
                new OptionItem { Key = "OldWindows", TitleKey = "Options_OldWin_Title", DescKey = "Options_OldWin_Desc", Title = Language.Get("Options_OldWin_Title"), Desc = Language.Get("Options_OldWin_Desc") },
                new OptionItem { Key = "SysLogErrorRep", TitleKey = "Options_SysLogErr_Title", DescKey = "Options_SysLogErr_Desc", Title = Language.Get("Options_SysLogErr_Title"), Desc = Language.Get("Options_SysLogErr_Desc") },
                new OptionItem { Key = "ShaderCache", TitleKey = "Options_ShaderCache_Title", DescKey = "Options_ShaderCache_Desc", Title = Language.Get("Options_ShaderCache_Title"), Desc = Language.Get("Options_ShaderCache_Desc") },
                new OptionItem { Key = "DeliveryOptimization", TitleKey = "Options_DelivOpt_Title", DescKey = "Options_DelivOpt_Desc", Title = Language.Get("Options_DelivOpt_Title"), Desc = Language.Get("Options_DelivOpt_Desc") },
                new OptionItem { Key = "LegacyWebCache", TitleKey = "Options_LegacyWeb_Title", DescKey = "Options_LegacyWeb_Desc", Title = Language.Get("Options_LegacyWeb_Title"), Desc = Language.Get("Options_LegacyWeb_Desc") },
                new OptionItem { Key = "CBSLogs", TitleKey = "Options_CBSLogs_Title", DescKey = "Options_CBSLogs_Desc", Title = Language.Get("Options_CBSLogs_Title"), Desc = Language.Get("Options_CBSLogs_Desc") }
            };

            int yPos = 55;
            int cardHeight = 58;
            int gap = 4;

            foreach (var opt in options)
            {
                CheckBox checkBox = new CheckBox { Name = opt.Key + "_checkbox", Visible = false, Location = new Point(0, 0), Size = new Size(0, 0) };
                parentPanel.Controls.Add(checkBox);
                controls.OptionCheckBoxes[opt.Key] = checkBox;

                Panel card = CreateCard(opt.Title, opt.Desc, opt.TitleKey, opt.DescKey, yPos, cardHeight, checkBox, out Panel inner, out Label titleLabel, out Label descLabel);
                parentPanel.Controls.Add(card);

                WireCardClick(card, inner, titleLabel, descLabel, (s, e) => checkBox.Checked = !checkBox.Checked);
                checkBox.CheckedChanged += (s, e) => ApplyCardTheme(card, ThemeManager.Current);
                yPos += cardHeight + gap;
            }

            parentPanel.Controls.Add(new Panel { Location = new Point(0, yPos), Size = new Size(1, 20) });

            controls.GuiSizeButton = new Button { Name = "GuiSizeBtn", Cursor = Cursors.Hand, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 9F, FontStyle.Bold), Location = new Point(435, 7), Size = new Size(130, 34), Text = $"GUI Size: {Properties.Settings.Default.GuiScale}", FlatAppearance = { BorderSize = 1 } };
            controls.ResetButton = new Button { Name = "ResetBtn", Cursor = Cursors.Hand, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 9F, FontStyle.Bold), Location = new Point(570, 7), Size = new Size(86, 34), Text = Language.Get("Button_Reset"), Tag = "Button_Reset", FlatAppearance = { BorderSize = 1 } };

            parentPanel.Controls.Add(controls.GuiSizeButton);
            parentPanel.Controls.Add(controls.ResetButton);

            return controls;
        }

        public class TweaksControls
        {
            public Button SetServicesManual_btn;
            public Button SetServicesManual_revert;
            public Button DisableTelemetry_btn;
            public Button DisableTelemetry_revert;
            public Button DisableActivity_btn;
            public Button DisableActivity_revert;
            public Button ConsumerFeatures_btn;
            public Button ConsumerFeatures_revert;
            public Button Widgets_btn;
            public Button Widgets_revert;
            public Button StoreRecs_btn;
            public Button StoreRecs_revert;
            public Button UTC_btn;
            public Button UTC_revert;
            public Button Location_btn;
            public Button Location_revert;
            public CheckBox RestorePointChk;
        }

        public static TweaksControls BuildTweaksPanel(Panel parentPanel)
        {
            TweaksControls controls = new TweaksControls();
            parentPanel.Controls.Clear();

            Panel disclaimerPanel = new Panel
            {
                BorderStyle = BorderStyle.FixedSingle,
                Location = new Point(20, 20),
                Size = new Size(640, 40),
                Name = "TweaksDisclaimer"
            };

            Label disclaimerLabel = new Label
            {
                Font = new Font("Segoe UI", 8.25F, FontStyle.Bold),
                Location = new Point(15, 0),
                Size = new Size(610, 40),
                Text = Language.Get("Tweaks_Disclaimer"),
                UseMnemonic = false,
                Name = "DisclaimerText",
                Tag = "Tweaks_Disclaimer",
                TextAlign = ContentAlignment.MiddleCenter
            };
            disclaimerPanel.Controls.Add(disclaimerLabel);
            parentPanel.Controls.Add(disclaimerPanel);

            controls.RestorePointChk = new CheckBox
            {
                Text = Language.Get("Tweaks_RestorePoint"),
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                Location = new Point(20, 68),
                Size = new Size(500, 25),
                UseMnemonic = false,
                Name = "RestorePointChk",
                Tag = "Tweaks_RestorePoint"
            };
            parentPanel.Controls.Add(controls.RestorePointChk);

            void BuildTweakCard(string title, string desc, string titleKey, string descKey, int y, string applyName, string revertName, ref Button targetApply, ref Button targetRevert)
            {
                Panel card = new Panel { Location = new Point(20, y), Size = new Size(640, 60), Name = "TweakCard", Tag = null };
                Panel inner = new Panel { Location = new Point(1, 1), Size = new Size(638, 58) };

                Label titleLabel = new Label { Text = title, Tag = titleKey, Font = new Font("Segoe UI", 9F, FontStyle.Bold), Location = new Point(15, 5), Size = new Size(355, 18), UseMnemonic = false, Name = "titleLabel" };
                Label descLabel = new Label { Text = desc, Tag = descKey, Font = new Font("Segoe UI", 8F), Location = new Point(15, 23), Size = new Size(355, 34), UseMnemonic = false, Name = "descLabel" };

                Button applyButton = new Button
                {
                    Name = applyName,
                    Cursor = Cursors.Hand,
                    FlatStyle = FlatStyle.Flat,
                    Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                    Location = new Point(390, 13),
                    Size = new Size(115, 34),
                    Text = Language.Get("Button_Apply"),
                    Tag = "Button_Apply",
                    TextAlign = ContentAlignment.MiddleCenter,
                    FlatAppearance = { BorderSize = 1 }
                };

                Button revertButton = new Button
                {
                    Name = revertName,
                    Cursor = Cursors.Hand,
                    FlatStyle = FlatStyle.Flat,
                    Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                    Location = new Point(512, 13),
                    Size = new Size(115, 34),
                    Text = Language.Get("Button_Revert"),
                    Tag = "Button_Revert",
                    TextAlign = ContentAlignment.MiddleCenter,
                    FlatAppearance = { BorderSize = 1 }
                };

                inner.Controls.Add(descLabel);
                inner.Controls.Add(titleLabel);
                inner.Controls.Add(applyButton);
                inner.Controls.Add(revertButton);
                card.Controls.Add(inner);
                parentPanel.Controls.Add(card);
                targetApply = applyButton;
                targetRevert = revertButton;
            }

            int y = 102;
            BuildTweakCard(Language.Get("Tweaks_Services_Title"), Language.Get("Tweaks_Services_Desc"), "Tweaks_Services_Title", "Tweaks_Services_Desc", y, "SetServicesManual_btn", "SetServicesManual_revert", ref controls.SetServicesManual_btn, ref controls.SetServicesManual_revert);
            BuildTweakCard(Language.Get("Tweaks_Telemetry_Title"), Language.Get("Tweaks_Telemetry_Desc"), "Tweaks_Telemetry_Title", "Tweaks_Telemetry_Desc", y += 68, "DisableTelemetry_btn", "DisableTelemetry_revert", ref controls.DisableTelemetry_btn, ref controls.DisableTelemetry_revert);
            BuildTweakCard(Language.Get("Tweaks_Activity_Title"), Language.Get("Tweaks_Activity_Desc"), "Tweaks_Activity_Title", "Tweaks_Activity_Desc", y += 68, "DisableActivity_btn", "DisableActivity_revert", ref controls.DisableActivity_btn, ref controls.DisableActivity_revert);
            BuildTweakCard(Language.Get("Tweaks_ConsumerFeatures_Title"), Language.Get("Tweaks_ConsumerFeatures_Desc"), "Tweaks_ConsumerFeatures_Title", "Tweaks_ConsumerFeatures_Desc", y += 68, "ConsumerFeatures_btn", "ConsumerFeatures_revert", ref controls.ConsumerFeatures_btn, ref controls.ConsumerFeatures_revert);
            BuildTweakCard(Language.Get("Tweaks_Widgets_Title"), Language.Get("Tweaks_Widgets_Desc"), "Tweaks_Widgets_Title", "Tweaks_Widgets_Desc", y += 68, "Widgets_btn", "Widgets_revert", ref controls.Widgets_btn, ref controls.Widgets_revert);
            BuildTweakCard(Language.Get("Tweaks_StoreRecs_Title"), Language.Get("Tweaks_StoreRecs_Desc"), "Tweaks_StoreRecs_Title", "Tweaks_StoreRecs_Desc", y += 68, "StoreRecs_btn", "StoreRecs_revert", ref controls.StoreRecs_btn, ref controls.StoreRecs_revert);
            BuildTweakCard(Language.Get("Tweaks_UTC_Title"), Language.Get("Tweaks_UTC_Desc"), "Tweaks_UTC_Title", "Tweaks_UTC_Desc", y += 68, "UTC_btn", "UTC_revert", ref controls.UTC_btn, ref controls.UTC_revert);
            BuildTweakCard(Language.Get("Tweaks_Location_Title"), Language.Get("Tweaks_Location_Desc"), "Tweaks_Location_Title", "Tweaks_Location_Desc", y += 68, "Location_btn", "Location_revert", ref controls.Location_btn, ref controls.Location_revert);

            parentPanel.Controls.Add(new Panel { Location = new Point(0, y), Size = new Size(1, 28) });

            return controls;
        }

        public class ProgramsControls
        {
            public TextBox SearchBox;
            public ListView ProgramsListView;
            public Button Uninstall_btn;
            public Button Refresh_btn;
        }

        public class UninstallConfirmControls
        {
            public ListView SelectedList;
            public CheckBox RestorePointChk;
            public CheckBox QuietChk;
            public CheckBox LeftoversChk;
            public Button Continue_btn;
            public Button Back_btn;
        }

        public class UninstallProgressControls
        {
            public ListView StatusList;
            public ListBox UninstallLog_List;
            public Button Cancel_btn;
            public Button Done_btn;
        }

        public class UninstallLeftoverControls
        {
            public Label SummaryLabel;
            public ListView LeftoverList;
            public Button Clean_btn;
            public Button Finish_btn;
        }

        public static ProgramsControls BuildProgramsPanel(Panel parentPanel)
        {
            ProgramsControls controls = new ProgramsControls();
            parentPanel.Controls.Clear();

            Panel riskPanel = new Panel
            {
                BorderStyle = BorderStyle.FixedSingle,
                Location = new Point(20, 20),
                Size = new Size(640, 40),
                Name = "ProgramsRisk"
            };

            Label riskLabel = new Label
            {
                Font = new Font("Segoe UI", 8.25F, FontStyle.Bold),
                Location = new Point(15, 0),
                Size = new Size(610, 40),
                Text = Language.Get("Programs_Risk"),
                UseMnemonic = false,
                Name = "RiskText",
                Tag = "Programs_Risk",
                TextAlign = ContentAlignment.MiddleCenter
            };
            riskPanel.Controls.Add(riskLabel);
            parentPanel.Controls.Add(riskPanel);

            controls.SearchBox = new TextBox
            {
                Name = "ProgramSearch",
                Font = new Font("Segoe UI", 9.75F),
                Location = new Point(20, 70),
                Size = new Size(640, 26),
                PlaceholderText = Language.Get("Button_Search")
            };
            parentPanel.Controls.Add(controls.SearchBox);

            controls.ProgramsListView = new ListView
            {
                Name = "ProgramsList",
                View = View.Details,
                CheckBoxes = true,
                FullRowSelect = true,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Segoe UI", 8.25F),
                Location = new Point(20, 102),
                Size = new Size(640, 256)
            };
            controls.ProgramsListView.Columns.Add(Language.Get("Header_Name"), 185);
            controls.ProgramsListView.Columns.Add(Language.Get("Header_Scope"), 70);
            controls.ProgramsListView.Columns.Add(Language.Get("Header_Publisher"), 115);
            controls.ProgramsListView.Columns.Add(Language.Get("Header_Size"), 85);
            controls.ProgramsListView.Columns.Add(Language.Get("Header_Date"), 100);
            controls.ProgramsListView.Columns.Add(Language.Get("Header_Type"), 75);
            parentPanel.Controls.Add(controls.ProgramsListView);

            controls.Refresh_btn = new Button { Name = "RefreshBtn", Cursor = Cursors.Hand, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 10F, FontStyle.Bold), Location = new Point(20, 366), Size = new Size(150, 44), Text = Language.Get("Button_Refresh"), Tag = "Button_Refresh", FlatAppearance = { BorderSize = 1 } };
            controls.Uninstall_btn = new Button { Name = "UninstallBtn", Cursor = Cursors.Hand, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 10F, FontStyle.Bold), Location = new Point(180, 366), Size = new Size(475, 44), Text = Language.Get("Button_Uninstall"), Tag = "Button_Uninstall", FlatAppearance = { BorderSize = 0 } };

            parentPanel.Controls.Add(controls.Refresh_btn);
            parentPanel.Controls.Add(controls.Uninstall_btn);

            return controls;
        }

        public static UninstallConfirmControls BuildUninstallConfirmPanel(Panel parentPanel)
        {
            UninstallConfirmControls controls = new UninstallConfirmControls();
            parentPanel.Controls.Clear();

            Label titleLabel = new Label
            {
                Text = Language.Get("Uninstall_SettingsTitle"),
                Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                Location = new Point(20, 15),
                Size = new Size(600, 25),
                UseMnemonic = false,
                Name = "ConfirmTitle",
                Tag = "Uninstall_SettingsTitle"
            };
            parentPanel.Controls.Add(titleLabel);

            controls.SelectedList = new ListView
            {
                Name = "ConfirmList",
                View = View.Details,
                CheckBoxes = true,
                FullRowSelect = true,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Segoe UI", 8.25F),
                Location = new Point(20, 50),
                Size = new Size(640, 215)
            };
            controls.SelectedList.Columns.Add(Language.Get("Header_Name"), 200);
            controls.SelectedList.Columns.Add(Language.Get("Header_Scope"), 85);
            controls.SelectedList.Columns.Add(Language.Get("Header_Mode"), 100);
            controls.SelectedList.Columns.Add(Language.Get("Header_Path"), 235);
            parentPanel.Controls.Add(controls.SelectedList);

            controls.RestorePointChk = new CheckBox { Text = Language.Get("Uninstall_RestorePoint"), Font = new Font("Segoe UI", 9.75F), Location = new Point(20, 276), Size = new Size(460, 24), UseMnemonic = false, Name = "UninstallRestorePointChk", Tag = "Uninstall_RestorePoint" };
            controls.QuietChk = new CheckBox { Text = Language.Get("Uninstall_Quiet"), Font = new Font("Segoe UI", 9.75F), Location = new Point(20, 306), Size = new Size(460, 24), UseMnemonic = false, Name = "UninstallQuietChk", Tag = "Uninstall_Quiet" };
            controls.LeftoversChk = new CheckBox { Text = Language.Get("Uninstall_Leftovers"), Font = new Font("Segoe UI", 9.75F), Location = new Point(20, 336), Size = new Size(460, 24), UseMnemonic = false, Name = "UninstallLeftoversChk", Tag = "Uninstall_Leftovers" };
            parentPanel.Controls.Add(controls.RestorePointChk);
            parentPanel.Controls.Add(controls.QuietChk);
            parentPanel.Controls.Add(controls.LeftoversChk);

            controls.Back_btn = new Button { Name = "UninstallBackBtn", Cursor = Cursors.Hand, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 10F, FontStyle.Bold), Location = new Point(20, 370), Size = new Size(310, 44), Text = Language.Get("Button_Back"), Tag = "Button_Back", FlatAppearance = { BorderSize = 1 } };
            controls.Continue_btn = new Button { Name = "UninstallContinueBtn", Cursor = Cursors.Hand, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 10F, FontStyle.Bold), Location = new Point(350, 370), Size = new Size(310, 44), Text = Language.Get("Button_Uninstall"), Tag = "Button_Uninstall", FlatAppearance = { BorderSize = 0 } };

            parentPanel.Controls.Add(controls.Back_btn);
            parentPanel.Controls.Add(controls.Continue_btn);

            return controls;
        }

        public static UninstallProgressControls BuildUninstallProgressPanel(Panel parentPanel)
        {
            UninstallProgressControls controls = new UninstallProgressControls();
            parentPanel.Controls.Clear();

            Label titleLabel = new Label
            {
                Text = Language.Get("Uninstall_ProgressTitle"),
                Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                Location = new Point(20, 15),
                Size = new Size(600, 25),
                UseMnemonic = false,
                Name = "ProgressTitle",
                Tag = "Uninstall_ProgressTitle"
            };
            parentPanel.Controls.Add(titleLabel);

            controls.StatusList = new ListView
            {
                Name = "ProgressList",
                View = View.Details,
                FullRowSelect = true,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Segoe UI", 8.25F),
                Location = new Point(20, 50),
                Size = new Size(640, 175)
            };
            controls.StatusList.Columns.Add(Language.Get("Header_Name"), 300);
            controls.StatusList.Columns.Add(Language.Get("Header_Status"), 320);
            parentPanel.Controls.Add(controls.StatusList);

            controls.UninstallLog_List = new ListBox
            {
                BorderStyle = BorderStyle.FixedSingle,
                FormattingEnabled = true,
                Font = new Font("Segoe UI", 8.25F),
                Location = new Point(20, 235),
                Size = new Size(640, 120)
            };
            parentPanel.Controls.Add(controls.UninstallLog_List);

            controls.Cancel_btn = new Button { Name = "UninstallCancelBtn", Cursor = Cursors.Hand, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 10F, FontStyle.Bold), Location = new Point(20, 365), Size = new Size(200, 44), Text = Language.Get("Uninstall_StopQueue"), Tag = "Uninstall_StopQueue", Visible = false, FlatAppearance = { BorderSize = 1 } };
            controls.Done_btn = new Button { Name = "UninstallDoneBtn", Cursor = Cursors.Hand, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 10F, FontStyle.Bold), Location = new Point(20, 365), Size = new Size(200, 44), Text = Language.Get("Button_Finish"), Tag = "Button_Finish", Visible = false, FlatAppearance = { BorderSize = 0 } };

            parentPanel.Controls.Add(controls.Cancel_btn);
            parentPanel.Controls.Add(controls.Done_btn);

            return controls;
        }

        public static UninstallLeftoverControls BuildUninstallLeftoverPanel(Panel parentPanel)
        {
            UninstallLeftoverControls controls = new UninstallLeftoverControls();
            parentPanel.Controls.Clear();

            Label titleLabel = new Label
            {
                Text = Language.Get("Uninstall_LeftoverTitle"),
                Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                Location = new Point(20, 15),
                Size = new Size(600, 25),
                UseMnemonic = false,
                Name = "LeftoverTitle",
                Tag = "Uninstall_LeftoverTitle"
            };
            parentPanel.Controls.Add(titleLabel);

            controls.SummaryLabel = new Label
            {
                Name = "LeftoverSummary",
                Font = new Font("Segoe UI", 8.5F),
                Location = new Point(20, 42),
                Size = new Size(640, 18),
                UseMnemonic = false
            };
            parentPanel.Controls.Add(controls.SummaryLabel);

            controls.LeftoverList = new ListView
            {
                Name = "LeftoverList",
                View = View.Details,
                CheckBoxes = true,
                FullRowSelect = true,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Segoe UI", 8.25F),
                Location = new Point(20, 64),
                Size = new Size(640, 291)
            };
            controls.LeftoverList.Columns.Add(Language.Get("Header_Status"), 90);
            controls.LeftoverList.Columns.Add(Language.Get("Header_Reason"), 200);
            controls.LeftoverList.Columns.Add(Language.Get("Header_Type"), 90);
            controls.LeftoverList.Columns.Add(Language.Get("Header_Path"), 240);
            parentPanel.Controls.Add(controls.LeftoverList);

            controls.Clean_btn = new Button { Name = "LeftoverCleanBtn", Cursor = Cursors.Hand, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 10F, FontStyle.Bold), Location = new Point(20, 365), Size = new Size(310, 44), Text = Language.Get("Button_CleanSelected"), Tag = "Button_CleanSelected", FlatAppearance = { BorderSize = 0 } };
            controls.Finish_btn = new Button { Name = "LeftoverFinishBtn", Cursor = Cursors.Hand, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 10F, FontStyle.Bold), Location = new Point(350, 365), Size = new Size(310, 44), Text = Language.Get("Button_Finish"), Tag = "Button_Finish", FlatAppearance = { BorderSize = 1 } };

            parentPanel.Controls.Add(controls.Clean_btn);
            parentPanel.Controls.Add(controls.Finish_btn);

            return controls;
        }

        public class ProcessControls
        {
            public Button Finish;
            public Label StatusLabel;
            public Label Process_count;
            public ListBox ProcessBox;
            public Label SpaceLabel;
            public Label TimeLabel;
        }

        public static ProcessControls BuildProcessPanel(Panel parentPanel)
        {
            ProcessControls controls = new ProcessControls();
            parentPanel.Controls.Clear();

            Panel titlePanel = new Panel
            {
                BorderStyle = BorderStyle.FixedSingle,
                Location = new Point(20, 19),
                Size = new Size(640, 90),
                Name = "ProcessTitlePanel"
            };

            controls.StatusLabel = new Label
            {
                Text = Language.Get("Status_Ready"),
                Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleCenter,
                Location = new Point(0, 5),
                Size = new Size(640, 25),
                UseMnemonic = false,
                Name = "StatusLabel"
            };

            controls.Process_count = new Label
            {
                Text = "0 / 0 / 0",
                Font = new Font("Segoe UI", 18F, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleCenter,
                Location = new Point(0, 30),
                Size = new Size(640, 35),
                AutoSize = false,
                Name = "ProcessCount"
            };

            Label subtextLabel = new Label
            {
                Text = Language.Get("Label_StatsSubtext"),
                Font = new Font("Segoe UI", 8.25F, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleCenter,
                Location = new Point(0, 65),
                Size = new Size(640, 20),
                UseMnemonic = false,
                Name = "ProcessSubtext",
                Tag = "Label_StatsSubtext"
            };

            titlePanel.Controls.Add(subtextLabel);
            titlePanel.Controls.Add(controls.Process_count);
            titlePanel.Controls.Add(controls.StatusLabel);

            controls.ProcessBox = new ListBox
            {
                FormattingEnabled = true,
                Location = new Point(20, 115),
                Size = new Size(640, 215),
                BorderStyle = BorderStyle.FixedSingle
            };
            AttachSmoothScroll(controls.ProcessBox);

            Panel summaryStrip = new Panel
            {
                BorderStyle = BorderStyle.FixedSingle,
                Location = new Point(20, 334),
                Size = new Size(640, 26),
                Name = "ProcessSummaryStrip"
            };

            controls.SpaceLabel = new Label
            {
                Text = $"{Language.Get("Label_FreedSpace")}: 0 B",
                Font = new Font("Segoe UI", 9.75F, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleLeft,
                Location = new Point(10, 1),
                Size = new Size(310, 22),
                AutoSize = false,
                UseMnemonic = false,
                Name = "SpaceLabel"
            };

            controls.TimeLabel = new Label
            {
                Text = $"{Language.Get("Label_Duration")}: 0 ms",
                Font = new Font("Segoe UI", 9.75F, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleRight,
                Location = new Point(320, 1),
                Size = new Size(308, 22),
                AutoSize = false,
                UseMnemonic = false,
                Name = "TimeLabel"
            };

            summaryStrip.Controls.Add(controls.SpaceLabel);
            summaryStrip.Controls.Add(controls.TimeLabel);

            controls.Finish = new Button
            {
                Name = "FinishBtn",
                Cursor = Cursors.Hand,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                Location = new Point(20, 365),
                Size = new Size(640, 44),
                Text = Language.Get("Button_Finish"),
                Visible = false,
                Tag = "Button_Finish",
                FlatAppearance = { BorderSize = 0 }
            };

            parentPanel.Controls.Add(controls.Finish);
            parentPanel.Controls.Add(titlePanel);
            parentPanel.Controls.Add(summaryStrip);
            parentPanel.Controls.Add(controls.ProcessBox);

            return controls;
        }

        public class RegistryControls
        {
            public CheckBox SelectAllCategoriesChk;
            public Dictionary<string, CheckBox> SelectCheckBoxes = new();
            public Dictionary<string, Button> DetailButtons = new();
            public Dictionary<string, Label> CountLabels = new();
            public Dictionary<string, Panel> CategoryCards = new();

            public Panel DetailPanel;
            public Button BackBtn;
            public Label DetTitle;
            public Label DetDesc;
            public CheckBox SelectAllChk;
            public CheckedListBox ItemsList;
            public Button DeleteBtn;

            public Button ScanSelectedBtn;
            public Button ScanAllBtn;

            public string CurrentDetailCategory = "";

            public void ShowDetail(string categoryName)
            {
                CurrentDetailCategory = categoryName;
                DetTitle.Text = Globals.RegistryCategories[categoryName].Title;
                DetDesc.Text = Language.Get($"RegistryCat_{categoryName}_Desc");
                SelectAllChk.Checked = false;
                PopulateList(categoryName);
                DetailPanel.Visible = true;
                DetailPanel.BringToFront();
            }

            public void PopulateList(string categoryName)
            {
                ItemsList.BeginUpdate();
                ItemsList.Items.Clear();
                if (Core.RegistryResults.ContainsKey(categoryName))
                {
                    foreach (var item in Core.RegistryResults[categoryName])
                        ItemsList.Items.Add(item, false);
                }
                ItemsList.EndUpdate();
            }
        }

        public static RegistryControls BuildRegistryPanel(Panel parentPanel)
        {
            RegistryControls controls = new RegistryControls();
            parentPanel.Controls.Clear();

            Panel disclaimerPanel = new Panel
            {
                BorderStyle = BorderStyle.FixedSingle,
                Location = new Point(20, 20),
                Size = new Size(640, 40),
                Name = "RegistryDisclaimer"
            };
            Label disclaimerLabel = new Label
            {
                Font = new Font("Segoe UI", 8.25F, FontStyle.Bold),
                Location = new Point(15, 0),
                Size = new Size(610, 40),
                Text = Language.Get("Registry_Disclaimer"),
                ForeColor = Color.Gray,
                UseMnemonic = false,
                Name = "DisclaimerText",
                Tag = "Registry_Disclaimer",
                TextAlign = ContentAlignment.MiddleCenter
            };
            disclaimerPanel.Controls.Add(disclaimerLabel);
            parentPanel.Controls.Add(disclaimerPanel);

            controls.SelectAllCategoriesChk = new CheckBox
            {
                Text = Language.Get("Button_SelectAll"),
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                Location = new Point(20, 65),
                Size = new Size(150, 25),
                Checked = false,
                Tag = "Button_SelectAll"
            };
            parentPanel.Controls.Add(controls.SelectAllCategoriesChk);

            Panel cardsContainer = new Panel
            {
                Location = new Point(20, 95),
                Size = new Size(640, 260),
                AutoScroll = true,
                BorderStyle = BorderStyle.None,
                Name = "RegCardsContainer"
            };
            parentPanel.Controls.Add(cardsContainer);

            int yPos = 0;
            int cardHeight = 50;
            int gap = 4;

            foreach (var kvp in Globals.RegistryCategories)
            {
                string categoryName = kvp.Key;
                var category = kvp.Value;

                Panel card = new Panel { Location = new Point(0, yPos), Size = new Size(620, cardHeight), Name = "RegCard", Tag = null };
                Panel inner = new Panel { Location = new Point(1, 1), Size = new Size(618, cardHeight - 2), Name = "RegCardInner" };

                CheckBox checkBox = new CheckBox { Location = new Point(10, 14), Size = new Size(15, 15), Checked = false };
                controls.SelectCheckBoxes[categoryName] = checkBox;

                Label titleLabel = new Label { Text = category.Title, Font = new Font("Segoe UI", 9F, FontStyle.Bold), Location = new Point(35, 5), Size = new Size(400, 18), Name = "titleLabel" };
                Label descLabel = new Label { Text = Language.Get($"RegistryCat_{categoryName}_Desc"), Tag = $"RegistryCat_{categoryName}_Desc", Font = new Font("Segoe UI", 8F), Location = new Point(35, 23), Size = new Size(400, 24), ForeColor = Color.Gray, Name = "descLabel" };

                Label countLabel = new Label
                {
                    Text = "0",
                    Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                    AutoSize = false,
                    Size = new Size(50, 34),
                    Location = new Point(515, 4),
                    Name = "countLabel",
                    TextAlign = ContentAlignment.MiddleRight
                };
                controls.CountLabels[categoryName] = countLabel;

                Button detailButton = new Button
                {
                    Text = ">",
                    Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                    FlatStyle = FlatStyle.Flat,
                    Size = new Size(34, 34),
                    Location = new Point(572, 4),
                    Cursor = Cursors.Hand,
                    TextAlign = ContentAlignment.MiddleCenter,
                    FlatAppearance = { BorderSize = 0 }
                };
                controls.DetailButtons[categoryName] = detailButton;

                inner.Controls.Add(checkBox);
                inner.Controls.Add(titleLabel);
                inner.Controls.Add(descLabel);
                inner.Controls.Add(countLabel);
                inner.Controls.Add(detailButton);

                card.Controls.Add(inner);
                cardsContainer.Controls.Add(card);
                controls.CategoryCards[categoryName] = card;
                yPos += cardHeight + gap;
            }

            controls.ScanSelectedBtn = new Button { Name = "ScanSelBtn", Text = Language.Get("Button_ScanSelected"), Cursor = Cursors.Hand, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 10F, FontStyle.Bold), Location = new Point(20, 365), Size = new Size(310, 44), Tag = "Button_ScanSelected", FlatAppearance = { BorderSize = 0 } };
            controls.ScanAllBtn = new Button { Name = "ScanAllBtn", Text = Language.Get("Button_ScanAll"), Cursor = Cursors.Hand, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 10F, FontStyle.Bold), Location = new Point(350, 365), Size = new Size(310, 44), Tag = "Button_ScanAll", FlatAppearance = { BorderSize = 1 } };
            parentPanel.Controls.Add(controls.ScanSelectedBtn);
            parentPanel.Controls.Add(controls.ScanAllBtn);

            controls.DetailPanel = new Panel { Location = new Point(20, 20), Size = new Size(640, 432), Visible = false, Name = "RegDetailPanel" };

            Panel detailHeader = new Panel
            {
                BorderStyle = BorderStyle.FixedSingle,
                Location = new Point(0, 0),
                Size = new Size(640, 60),
                Name = "RegDetailHeader"
            };

            controls.BackBtn = new Button { Text = "<", Font = new Font("Segoe UI", 12F, FontStyle.Bold), FlatStyle = FlatStyle.Flat, Size = new Size(34, 34), Location = new Point(10, 13), Cursor = Cursors.Hand, FlatAppearance = { BorderSize = 0 } };

            controls.DetTitle = new Label { Font = new Font("Segoe UI", 11F, FontStyle.Bold), AutoSize = false, Size = new Size(580, 25), Location = new Point(54, 8), TextAlign = ContentAlignment.MiddleLeft, Name = "titleLabel" };
            controls.DetDesc = new Label { Font = new Font("Segoe UI", 8F), AutoSize = false, Size = new Size(580, 20), Location = new Point(54, 30), TextAlign = ContentAlignment.MiddleLeft, ForeColor = Color.Gray, Name = "descLabel" };

            detailHeader.Controls.Add(controls.BackBtn);
            detailHeader.Controls.Add(controls.DetTitle);
            detailHeader.Controls.Add(controls.DetDesc);
            controls.DetailPanel.Controls.Add(detailHeader);

            controls.SelectAllChk = new CheckBox { Text = Language.Get("Button_SelectAll"), Font = new Font("Segoe UI", 9F), Location = new Point(10, 70), Size = new Size(150, 25), Tag = "Button_SelectAll" };

            controls.ItemsList = new CheckedListBox { BorderStyle = BorderStyle.FixedSingle, Font = new Font("Segoe UI", 8.25F), FormattingEnabled = true, Location = new Point(10, 100), Size = new Size(620, 250), CheckOnClick = true };
            AttachSmoothScroll(controls.ItemsList);

            controls.DeleteBtn = new Button { Name = "RegDeleteBtn", Text = Language.Get("Button_Delete"), Cursor = Cursors.Hand, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 10F, FontStyle.Bold), Location = new Point(10, 365), Size = new Size(620, 44), Tag = "Button_Delete", FlatAppearance = { BorderSize = 0 } };

            controls.DetailPanel.Controls.Add(controls.SelectAllChk);
            controls.DetailPanel.Controls.Add(controls.ItemsList);
            controls.DetailPanel.Controls.Add(controls.DeleteBtn);

            parentPanel.Controls.Add(controls.DetailPanel);

            return controls;
        }

        private static void AttachSmoothScroll(ListBox listBox)
        {
            listBox.MouseWheel += (s, e) =>
            {
                ((HandledMouseEventArgs)e).Handled = true;
                int scrollAmount = 3;
                if (e.Delta > 0)
                    listBox.TopIndex = Math.Max(0, listBox.TopIndex - scrollAmount);
                else
                    listBox.TopIndex = Math.Min(listBox.Items.Count - 1, listBox.TopIndex + scrollAmount);
            };
        }

        public static void ApplyTheme(Control parent, ThemePalette palette)
        {
            Color bgPanel = palette.BgPanel;
            Color bgInput = palette.BgInput;
            Color bgButton = palette.BgButton;
            Color fgText = palette.FgText;
            Color borderButton = palette.BorderButton;

            if (parent is Panel mainPanel) mainPanel.BackColor = bgPanel;

            foreach (Control c in parent.Controls)
            {
                if (c is Panel card && (card.Tag is RadioButton || card.Tag is CheckBox || card.Name == "TweakCard" || card.Name == "RegCard"))
                {
                    ApplyCardTheme(card, palette);
                }
                else if (c is Panel detPanel && detPanel.Name == "RegDetailPanel")
                {
                    detPanel.BackColor = bgPanel;
                    foreach (Control detCtrl in detPanel.Controls)
                    {
                        if (detCtrl is Panel detHeader && detHeader.Name == "RegDetailHeader")
                        {
                            detHeader.BackColor = palette.TitlePanelBg;
                            foreach (Control hdrCtrl in detHeader.Controls)
                            {
                                if (hdrCtrl is Label hdrLbl)
                                    hdrLbl.ForeColor = hdrLbl.Name == "descLabel" ? palette.TitlePanelSub : palette.TitlePanelFg;
                                else if (hdrCtrl is Button backBtn)
                                {
                                    backBtn.BackColor = detHeader.BackColor;
                                    backBtn.ForeColor = palette.TitlePanelFg;
                                }
                            }
                        }
                        else if (detCtrl is Label dl) dl.ForeColor = fgText;
                        else if (detCtrl is Button db)
                        {
                            db.BackColor = db.Name == "RegDeleteBtn" ? (palette.IsDark ? Color.FromArgb(146, 43, 33) : Color.FromArgb(192, 57, 43)) : bgButton;
                            db.ForeColor = Color.White;
                            db.FlatAppearance.BorderColor = borderButton;
                        }
                        else if (detCtrl is CheckedListBox clb) { clb.BackColor = bgInput; clb.ForeColor = fgText; }
                        else if (detCtrl is CheckBox chk) chk.ForeColor = fgText;
                    }
                }
                else if (c is Panel banner && (banner.Name == "TweaksDisclaimer" || banner.Name == "ProgramsRisk" || banner.Name == "RegistryDisclaimer"))
                {
                    banner.BackColor = palette.BannerBg;
                    foreach (Control inner in banner.Controls)
                        if (inner is Label lbl) lbl.ForeColor = fgText;
                }
                else if (c is Panel olPanel && olPanel.Name == "MeshraniumPanel")
                {
                    olPanel.BackColor = palette.BgCard;
                    foreach (Control inner in olPanel.Controls)
                    {
                        if (inner is Label lbl)
                        {
                            if (lbl.Name == "MeshraniumTitle") lbl.ForeColor = palette.LinkColor;
                            else if (lbl.Name == "MeshraniumStatusDot" || lbl.Name == "MeshraniumCardLogo") { }
                            else if (lbl.Name == "MeshraniumStatusLabel" || lbl.Name == "MeshraniumHint") lbl.ForeColor = palette.FgSubtext;
                            else if (lbl.Name == "MeshraniumCardTitle") lbl.ForeColor = palette.FgText;
                            else lbl.ForeColor = fgText;
                        }
                        else if (inner is ToggleSwitch toggle) toggle.ApplyPalette(palette);
                        else if (inner is Button btn)
                        {
                            btn.BackColor = bgButton;
                            btn.ForeColor = fgText;
                            btn.FlatAppearance.BorderColor = borderButton;
                        }
                        else if (inner is ThemedSelect select)
                        {
                            select.ApplyPalette(palette);
                        }
                        else if (inner is Panel meshCard)
                        {
                            meshCard.BackColor = palette.BgInput;
                            foreach (Control cardChild in meshCard.Controls)
                            {
                                if (cardChild is Label cl)
                                {
                                    if (cl.Name == "MeshraniumCardTitle") cl.ForeColor = palette.FgText;
                                }
                                else if (cardChild is ThemedSelect cs)
                                {
                                    cs.ApplyPalette(palette);
                                }
                                else if (cardChild is Button cb)
                                {
                                    Color sendGreen = palette.IsDark ? Color.FromArgb(56, 142, 60) : Color.FromArgb(46, 139, 87);
                                    cb.BackColor = sendGreen;
                                    cb.ForeColor = Color.White;
                                    cb.UseVisualStyleBackColor = false;
                                    cb.FlatAppearance.BorderColor = sendGreen;
                                    cb.FlatAppearance.MouseOverBackColor = sendGreen;
                                    cb.FlatAppearance.MouseDownBackColor = sendGreen;
                                }
                            }
                        }
                    }
                }
                else if (c is Panel procPanel && procPanel.Name == "ProcessTitlePanel")
                {
                    procPanel.BackColor = palette.TitlePanelBg;
                    foreach (Control inner in procPanel.Controls)
                        if (inner is Label lbl) lbl.ForeColor = lbl.Name == "ProcessSubtext" ? palette.TitlePanelSub : palette.TitlePanelFg;
                }
                else if (c is Panel summaryStrip && summaryStrip.Name == "ProcessSummaryStrip")
                {
                    summaryStrip.BackColor = palette.TitlePanelBg;
                    foreach (Control inner in summaryStrip.Controls)
                        if (inner is Label lbl) lbl.ForeColor = palette.TitlePanelFg;
                }
                else if (c is FlowLayoutPanel ecoScroll && ecoScroll.Name == "EcoScrollPanel")
                {
                    ecoScroll.BackColor = bgPanel;
                    foreach (Panel ecoCard in ecoScroll.Controls)
                    {
                        ecoCard.BackColor = palette.EcoCardBg;
                        foreach (Control inner in ecoCard.Controls)
                            if (inner is Label lblDesc) lblDesc.ForeColor = fgText;
                    }
                }
                else if (c is Panel p) { ApplyTheme(p, palette); }
                else if (c is Button btn)
                {
                    // color
                    if (btn.Name == "StartBtn" || btn.Name == "ScanSelBtn")
                    {
                        btn.BackColor = Color.FromArgb(252, 199, 55);
                        btn.ForeColor = Color.Black;
                        btn.FlatAppearance.BorderColor = btn.BackColor;
                    }
                    else if (btn.Name == "UninstallContinueBtn" || btn.Name == "RegDeleteBtn" ||
                             (btn.Name == "UninstallBtn" && Equals(btn.Tag, "Button_Uninstall")))
                    {
                        btn.BackColor = palette.IsDark ? Color.FromArgb(146, 43, 33) : Color.FromArgb(192, 57, 43);
                        btn.ForeColor = Color.White;
                        btn.FlatAppearance.BorderColor = btn.BackColor;
                    }
                    else if (btn.Name == "FinishBtn")
                    {
                        btn.BackColor = palette.IsDark ? Color.FromArgb(56, 142, 60) : Color.FromArgb(46, 139, 87);
                        btn.ForeColor = Color.White;
                        btn.FlatAppearance.BorderColor = btn.BackColor;
                    }
                    else if (btn.Name == "StopButton")
                    {
                        btn.BackColor = palette.IsDark ? Color.FromArgb(146, 43, 33) : Color.FromArgb(192, 57, 43);
                        btn.ForeColor = Color.White;
                        btn.FlatAppearance.BorderColor = btn.BackColor;
                    }
                    else
                    {
                        btn.BackColor = bgButton;
                        btn.ForeColor = fgText;
                        btn.FlatAppearance.BorderColor = borderButton;
                    }
                }
                else if (c is ListBox lb) { lb.BackColor = bgInput; lb.ForeColor = fgText; }
                else if (c is CheckedListBox clb) { clb.BackColor = bgInput; clb.ForeColor = fgText; }
                else if (c is TextBox search && search.Name == "ProgramSearch")
                {
                    search.BackColor = bgInput;
                    search.ForeColor = fgText;
                }
                else if (c is CheckBox option && option.Name.StartsWith("Uninstall", StringComparison.Ordinal))
                {
                    option.BackColor = bgPanel;
                    option.ForeColor = fgText;
                }
                else if (c is ListView lv)
                {
                    lv.BackColor = bgInput;
                    lv.ForeColor = fgText;
                    if (lv.Name is "ProgramsList" or "ConfirmList" or "ProgressList" or "LeftoverList")
                    {
                        lv.ClientSizeChanged -= FitProgramColumns;
                        lv.ClientSizeChanged += FitProgramColumns;
                        lv.HandleCreated -= FitProgramColumns;
                        lv.HandleCreated += FitProgramColumns;
                        FitProgramColumns(lv, EventArgs.Empty);
                        lv.DrawColumnHeader -= DrawProgramHeader;
                        lv.DrawItem -= DrawProgramItem;
                        lv.OwnerDraw = palette.IsDark && !SystemInformation.HighContrast;
                        if (lv.OwnerDraw)
                        {
                            lv.DrawColumnHeader += DrawProgramHeader;
                            lv.DrawItem += DrawProgramItem;
                        }
                        lv.Invalidate();
                    }
                }
                else if (c is Label lbl)
                {
                    lbl.ForeColor = fgText;
                    if (lbl is LinkLabel linkLbl)
                    {
                        linkLbl.LinkColor = palette.LinkColor;
                        linkLbl.VisitedLinkColor = linkLbl.LinkColor;
                    }
                }
            }
        }

        private static void FitProgramColumns(object sender, EventArgs e)
        {
            var list = (ListView)sender;
            if (!list.IsHandleCreated || list.Columns.Count == 0 || list.ClientSize.Width <= 0) return;
            int available = list.ClientSize.Width;
            for (int i = 0; i < list.Columns.Count - 1; i++)
                available -= list.Columns[i].Width;
            var last = list.Columns[list.Columns.Count - 1];
            int width = Math.Max(list.LogicalToDeviceUnits(60), available);
            if (last.Width != width) last.Width = width;
        }

        private static void DrawProgramItem(object sender, DrawListViewItemEventArgs e) => e.DrawDefault = true;

        private static void DrawProgramHeader(object sender, DrawListViewColumnHeaderEventArgs e)
        {
            var list = (ListView)sender;
            using var background = new SolidBrush(list.Parent.BackColor);
            e.Graphics.FillRectangle(background, e.Bounds);
            if (e.Bounds.Width < 10) return;
            var textBounds = Rectangle.Inflate(e.Bounds, -4, 0);
            TextRenderer.DrawText(e.Graphics, e.Header.Text, list.Font, textBounds, list.ForeColor,
                TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            using var divider = new Pen(list.BackColor);
            e.Graphics.DrawLine(divider, e.Bounds.Right - 1, e.Bounds.Top, e.Bounds.Right - 1, e.Bounds.Bottom);
        }

        private static void ApplyCardTheme(Panel card, ThemePalette palette)
        {
            bool isChecked = false;
            if (card.Tag is RadioButton radio) isChecked = radio.Checked;
            else if (card.Tag is CheckBox chk) isChecked = chk.Checked;

            Panel inner = card.Controls.Count > 0 ? (Panel)card.Controls[0] : null;
            if (inner == null) return;

            Color borderDefault = palette.BorderCard;
            Color bgDefault = palette.BgCard;
            Color titleColor = palette.FgText;
            Color descColor = palette.FgSubtext;

            if (card.Tag is CheckBox)
            {
                borderDefault = palette.CheckBorderDefault;
                Color borderSelected = palette.CheckSelBorder;
                Color bgSelected = palette.CheckSelBg;

                card.BackColor = isChecked ? borderSelected : borderDefault;
                inner.BackColor = isChecked ? bgSelected : bgDefault;
            }
            else if (card.Tag is RadioButton)
            {
                Color borderSelected = palette.FgText;
                Color bgSelected = palette.RadioSelBg;

                card.BackColor = isChecked ? borderSelected : borderDefault;
                inner.BackColor = isChecked ? bgSelected : bgDefault;
            }
            else
            {
                card.BackColor = borderDefault;
                inner.BackColor = bgDefault;
            }

            foreach (Control c in inner.Controls)
            {
                if (c is Label lbl)
                {
                    if (lbl.Name == "countLabel")
                        lbl.ForeColor = palette.CountAccent;
                    else
                        lbl.ForeColor = (lbl.Name == "titleLabel") ? titleColor : descColor;
                }
                else if (c is Button btn)
                {
                    btn.BackColor = palette.BgCard;
                    btn.ForeColor = palette.FgText;
                    btn.FlatAppearance.BorderColor = palette.BorderButton;
                }
            }
        }
    }
}