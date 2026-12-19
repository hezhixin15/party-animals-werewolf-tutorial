using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;
using MengshouShared;

namespace MengshouSetup
{
    /// <summary>
    /// 安装程序主窗口：顶部深红横幅（右侧地球图标 +「语言管理」）+ 安装位置 + 选项 + 底部进度与按钮。
    /// 10 种界面语言，首次按系统语言自动选择（不支持时英语），右上角地球图标可随时切换并记住选择。
    /// </summary>
    internal sealed class MainForm : Form
    {
        private readonly Font _fontNormal = InstallerTheme.Font(10f);
        private Font _fontSmall = InstallerTheme.Font(9f);
        private Font _fontBold = InstallerTheme.Font(10.5f, FontStyle.Bold);
        private Font _fontOptTitle = InstallerTheme.Font(9.5f, FontStyle.Bold);
        private Font _fontHowto = InstallerTheme.Font(8.5f);

        private BannerPanel _banner;
        private GlobeButton _langBtn;
        private Label _langCap;
        private Label _lblPath;
        private TextBox _txtDir;
        private BorderPanel _pathBox;
        private Button _btnBrowse;
        private Label _lblHint;
        private Label _lblExisting;
        private BorderPanel _options;
        private Label _lblOptTitle;
        private Label _lblUnTitle;
        private Label _lblUnBody;
        private CheckBox _chkDesktop;
        private CheckBox _chkStartMenu;
        private CheckBox _chkRun;
        private Button _btnMain;
        private Button _btnCancel;
        private Label _lblStatus;
        private AccentBar _progress;

        private bool _installing;
        private bool _installed;
        private bool _runAfter;
        private bool _closeConfirmed;
        private string _installedDir;

        public MainForm(string initialDir, bool noDesktop, bool noStartMenu)
        {
            InstallerLoc.Init();
            SuspendLayout();
            AutoScaleDimensions = new SizeF(96f, 96f);
            AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(780, 560);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = InstallerTheme.BodyBg;
            ForeColor = InstallerTheme.Ink;
            DoubleBuffered = true;
            try { Icon = LoadAppIcon(); } catch { }

            // ── 顶部横幅 ────────────────────────────────────────────
            _banner = new BannerPanel
            {
                Location = new Point(0, 0),
                Size = new Size(780, 158),
                IconBitmap = LoadAppBitmap()
            };
            Controls.Add(_banner);

            _langBtn = new GlobeButton { Location = new Point(780 - 28 - 58, 14), Size = new Size(58, 58) };
            _langBtn.Click += OnLanguageClick;
            _banner.Controls.Add(_langBtn);

            _langCap = new Label
            {
                Location = new Point(780 - 28 - 190, 78),
                Size = new Size(190, 26),
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleRight,
                ForeColor = InstallerTheme.SoftPink,
                BackColor = Color.Transparent,
                Cursor = Cursors.Hand
            };
            _langCap.Click += OnLanguageClick;
            _banner.Controls.Add(_langCap);
            _langBtn.BringToFront();
            _langCap.BringToFront();

            // ── 安装位置（以下 body 区域的 y 坐标都相对窗体，需加上横幅高度 BodyTop） ──
            const int BodyTop = 158;
            _lblPath = new Label
            {
                Location = new Point(40, BodyTop + 18),
                AutoSize = true,
                Font = _fontBold,
                ForeColor = InstallerTheme.Ink,
                BackColor = InstallerTheme.BodyBg
            };
            Controls.Add(_lblPath);

            _pathBox = new BorderPanel
            {
                Location = new Point(40, BodyTop + 44),
                Size = new Size(596, 36),
                BackColor = Color.White,
                BorderColor = Color.FromArgb(201, 196, 188)
            };
            _txtDir = new TextBox
            {
                BorderStyle = BorderStyle.None,
                Location = new Point(10, 8),
                Size = new Size(574, 22),
                Font = _fontNormal,
                BackColor = Color.White,
                ForeColor = InstallerTheme.Ink,
                Text = string.IsNullOrWhiteSpace(initialDir) ? AppInfo.DefaultInstallDir : initialDir
            };
            _txtDir.TextChanged += delegate { UpdateExistingHint(); };
            _pathBox.Controls.Add(_txtDir);
            Controls.Add(_pathBox);

            _btnBrowse = new Button
            {
                Location = new Point(646, BodyTop + 44),
                Size = new Size(94, 36),
                Font = _fontNormal,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(242, 239, 234),
                ForeColor = InstallerTheme.Ink,
                Cursor = Cursors.Hand,
                UseVisualStyleBackColor = false
            };
            _btnBrowse.FlatAppearance.BorderSize = 1;
            _btnBrowse.FlatAppearance.BorderColor = Color.FromArgb(201, 196, 188);
            _btnBrowse.FlatAppearance.MouseOverBackColor = Color.FromArgb(232, 228, 222);
            _btnBrowse.FlatAppearance.MouseDownBackColor = Color.FromArgb(222, 217, 210);
            _btnBrowse.Click += OnBrowseClick;
            Controls.Add(_btnBrowse);

            _lblHint = new Label
            {
                Location = new Point(40, BodyTop + 88),
                Size = new Size(700, 20),
                AutoSize = false,
                AutoEllipsis = true,
                Font = _fontSmall,
                ForeColor = InstallerTheme.Muted,
                BackColor = InstallerTheme.BodyBg
            };
            Controls.Add(_lblHint);

            _lblExisting = new Label
            {
                Location = new Point(40, BodyTop + 108),
                Size = new Size(700, 22),
                AutoSize = false,
                AutoEllipsis = true,
                Font = _fontSmall,
                ForeColor = Color.FromArgb(161, 92, 7),
                BackColor = InstallerTheme.BodyBg,
                Visible = false
            };
            Controls.Add(_lblExisting);

            // ── 安装选项 ────────────────────────────────────────────
            _options = new BorderPanel
            {
                Location = new Point(40, BodyTop + 136),
                Size = new Size(700, 176),
                BackColor = Color.FromArgb(244, 241, 236),
                BorderColor = Color.FromArgb(230, 225, 217)
            };
            Controls.Add(_options);

            _lblOptTitle = new Label
            {
                Location = new Point(18, 14),
                AutoSize = true,
                Font = _fontOptTitle,
                ForeColor = InstallerTheme.Crimson,
                BackColor = Color.FromArgb(244, 241, 236)
            };
            _options.Controls.Add(_lblOptTitle);

            _chkDesktop = NewCheckBox(18, 46, !noDesktop);
            _chkStartMenu = NewCheckBox(18, 78, !noStartMenu);
            _chkRun = NewCheckBox(18, 110, false);
            _options.Controls.Add(_chkDesktop);
            _options.Controls.Add(_chkStartMenu);
            _options.Controls.Add(_chkRun);

            Panel divider = new Panel
            {
                Location = new Point(330, 18),
                Size = new Size(1, 140),
                BackColor = Color.FromArgb(224, 218, 208)
            };
            _options.Controls.Add(divider);

            _lblUnTitle = new Label
            {
                Location = new Point(350, 14),
                AutoSize = true,
                Font = _fontOptTitle,
                ForeColor = InstallerTheme.Crimson,
                BackColor = Color.FromArgb(244, 241, 236)
            };
            _options.Controls.Add(_lblUnTitle);

            _lblUnBody = new Label
            {
                Location = new Point(350, 44),
                Size = new Size(334, 122),
                AutoSize = false,
                Font = _fontHowto,
                ForeColor = Color.FromArgb(75, 85, 99),
                BackColor = Color.FromArgb(244, 241, 236)
            };
            _options.Controls.Add(_lblUnBody);

            // ── 底部操作栏 ──────────────────────────────────────────
            Panel bottom = new Panel
            {
                Location = new Point(0, 478),
                Size = new Size(780, 82),
                BackColor = Color.FromArgb(239, 236, 231)
            };
            Controls.Add(bottom);

            Panel bottomLine = new Panel
            {
                Location = new Point(0, 0),
                Size = new Size(780, 1),
                BackColor = Color.FromArgb(220, 214, 205)
            };
            bottom.Controls.Add(bottomLine);

            _progress = new AccentBar
            {
                Location = new Point(40, 16),
                Size = new Size(448, 10)
            };
            bottom.Controls.Add(_progress);

            _lblStatus = new Label
            {
                Location = new Point(40, 36),
                Size = new Size(444, 24),
                AutoEllipsis = true,
                Font = _fontSmall,
                ForeColor = InstallerTheme.Muted,
                BackColor = Color.Transparent
            };
            bottom.Controls.Add(_lblStatus);

            _btnCancel = new Button
            {
                Location = new Point(496, 21),
                Size = new Size(100, 40),
                Font = _fontNormal,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(250, 249, 247),
                ForeColor = InstallerTheme.Ink,
                Cursor = Cursors.Hand,
                UseVisualStyleBackColor = false
            };
            _btnCancel.FlatAppearance.BorderSize = 1;
            _btnCancel.FlatAppearance.BorderColor = Color.FromArgb(201, 196, 188);
            _btnCancel.FlatAppearance.MouseOverBackColor = Color.FromArgb(240, 237, 232);
            _btnCancel.FlatAppearance.MouseDownBackColor = Color.FromArgb(229, 225, 218);
            _btnCancel.Click += OnCancelClick;
            bottom.Controls.Add(_btnCancel);

            _btnMain = new Button
            {
                Location = new Point(606, 21),
                Size = new Size(138, 40),
                Font = _fontBold,
                FlatStyle = FlatStyle.Flat,
                BackColor = InstallerTheme.Crimson,
                ForeColor = Color.White,
                Cursor = Cursors.Hand,
                UseVisualStyleBackColor = false
            };
            _btnMain.FlatAppearance.BorderSize = 0;
            _btnMain.FlatAppearance.MouseOverBackColor = InstallerTheme.CrimsonHover;
            _btnMain.FlatAppearance.MouseDownBackColor = InstallerTheme.CrimsonDown;
            _btnMain.Click += OnMainClick;
            bottom.Controls.Add(_btnMain);

            AcceptButton = _btnMain;
            ResumeLayout(false);
            PerformLayout();

            ApplyLanguage();
        }

        private CheckBox NewCheckBox(int x, int y, bool isChecked)
        {
            return new CheckBox
            {
                Location = new Point(x, y),
                Size = new Size(300, 24),
                AutoSize = false,
                AutoEllipsis = true,
                Checked = isChecked,
                Font = _fontNormal,
                ForeColor = InstallerTheme.Ink,
                BackColor = Color.FromArgb(244, 241, 236),
                Cursor = Cursors.Hand
            };
        }

        private void OnLanguageClick(object sender, EventArgs e)
        {
            if (_installing) return;
            using (LanguagePickerForm picker = new LanguagePickerForm())
            {
                if (picker.ShowDialog(this) == DialogResult.OK && picker.Selected != InstallerLoc.Current)
                {
                    InstallerLoc.SetLanguage(picker.Selected, true);
                    ApplyLanguage();
                }
            }
        }

        /// <summary>按当前语言刷新所有界面文字与字体（支持韩语 / 泰语字体切换）。</summary>
        private void ApplyLanguage()
        {
            _fontSmall = InstallerTheme.Font(9f);
            _fontBold = InstallerTheme.Font(10.5f, FontStyle.Bold);
            _fontOptTitle = InstallerTheme.Font(9.5f, FontStyle.Bold);
            _fontHowto = InstallerTheme.Font(8.5f);

            Text = InstallerLoc.T("app.title") + " · " + InstallerLoc.T("common.installer");
            _banner.Title = InstallerLoc.T("app.title");
            _banner.Subtitle = InstallerLoc.T("app.subtitle");
            _banner.Note = InstallerLoc.T("app.banner_note");
            _banner.Invalidate();
            _langCap.Text = InstallerLoc.T("common.lang_title");
            _langCap.Font = InstallerTheme.Font(9f);

            _lblPath.Text = InstallerLoc.T("setup.path_label");
            _lblPath.Font = _fontBold;
            _txtDir.Font = InstallerTheme.Font(10f);
            _btnBrowse.Text = InstallerLoc.T("setup.browse");
            _btnBrowse.Font = InstallerTheme.Font(10f);
            _lblHint.Text = InstallerLoc.T("setup.path_hint");
            _lblHint.Font = _fontSmall;
            _lblExisting.Font = _fontSmall;

            _lblOptTitle.Text = InstallerLoc.T("setup.options_title");
            _lblOptTitle.Font = _fontOptTitle;
            _chkDesktop.Text = InstallerLoc.T("setup.chk_desktop");
            _chkStartMenu.Text = InstallerLoc.T("setup.chk_startmenu");
            _chkRun.Text = InstallerLoc.T("setup.chk_run");
            Font cf = InstallerTheme.Font(10f);
            _chkDesktop.Font = cf;
            _chkStartMenu.Font = cf;
            _chkRun.Font = cf;

            _lblUnTitle.Text = InstallerLoc.T("setup.howto_title");
            _lblUnTitle.Font = _fontOptTitle;
            _lblUnBody.Text = InstallerLoc.T("setup.howto_body");
            _lblUnBody.Font = _fontHowto;

            _btnCancel.Text = InstallerLoc.T("setup.btn_cancel");
            _btnCancel.Font = InstallerTheme.Font(10f);
            _btnMain.Font = _fontBold;
            _lblStatus.Font = _fontSmall;

            if (!_installing)
            {
                _btnMain.Text = _installed ? InstallerLoc.T("setup.btn_done") : InstallerLoc.T("setup.btn_install");
                if (_installed)
                {
                    _lblStatus.ForeColor = Color.FromArgb(22, 101, 52);
                    _lblStatus.Text = InstallerLoc.F("setup.success", _installedDir ?? "");
                }
                else
                {
                    _lblStatus.ForeColor = InstallerTheme.Muted;
                    _lblStatus.Text = InstallerLoc.T("setup.ready");
                }
            }
            UpdateExistingHint();
        }

        private static Icon LoadAppIcon()
        {
            try
            {
                using (Stream s = typeof(MainForm).Assembly.GetManifestResourceStream("app.ico"))
                {
                    if (s == null) return null;
                    using (Icon ico = new Icon(s))
                        return (Icon)ico.Clone();
                }
            }
            catch { return null; }
        }

        private static Bitmap LoadAppBitmap()
        {
            try
            {
                using (Stream s = typeof(MainForm).Assembly.GetManifestResourceStream("app.ico"))
                {
                    if (s == null) return null;
                    using (Icon ico = new Icon(s, new Size(128, 128)))
                        return ico.ToBitmap();
                }
            }
            catch { return null; }
        }

        private void UpdateExistingHint()
        {
            string dir = Installer.NormalizeInstallDir(_txtDir.Text);
            bool here = false;
            bool elsewhere = false;
            try
            {
                if (dir != null && Directory.Exists(dir) && Installer.IsOurInstallDir(dir)) here = true;
                string reg = Installer.GetRegisteredInstallDir();
                if (!string.IsNullOrEmpty(reg))
                {
                    if (dir != null && string.Equals(reg, dir, StringComparison.OrdinalIgnoreCase)) here = true;
                    else elsewhere = true;
                }
            }
            catch { }

            if (here)
            {
                _lblExisting.Text = InstallerLoc.T("setup.existing_same");
                _lblExisting.Visible = true;
            }
            else if (elsewhere)
            {
                _lblExisting.Text = InstallerLoc.T("setup.existing_other");
                _lblExisting.Visible = true;
            }
            else
            {
                _lblExisting.Visible = false;
            }
        }

        private void OnBrowseClick(object sender, EventArgs e)
        {
            if (_installing) return;
            using (FolderBrowserDialog dlg = new FolderBrowserDialog())
            {
                dlg.Description = InstallerLoc.T("setup.path_label");
                dlg.UseDescriptionForTitle = true;
                dlg.ShowNewFolderButton = true;
                string cur = _txtDir.Text.Trim();
                try
                {
                    if (Directory.Exists(cur)) dlg.SelectedPath = cur;
                    else
                    {
                        string parent = Path.GetDirectoryName(cur);
                        if (!string.IsNullOrEmpty(parent) && Directory.Exists(parent)) dlg.SelectedPath = parent;
                    }
                }
                catch { }
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    _txtDir.Text = dlg.SelectedPath;
                }
            }
        }

        private async void OnMainClick(object sender, EventArgs e)
        {
            if (_installing) return;
            if (_installed)
            {
                if (_runAfter) LaunchGame();
                _closeConfirmed = true;
                Close();
                return;
            }

            string dir = Installer.NormalizeInstallDir(_txtDir.Text);
            if (dir == null)
            {
                MessageBox.Show(this, InstallerLoc.T("setup.err_path_invalid"), InstallerLoc.T("app.title"),
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (Directory.Exists(dir))
            {
                bool empty = true;
                try { empty = Directory.GetFileSystemEntries(dir).Length == 0; } catch { empty = false; }
                if (!empty && !Installer.IsOurInstallDir(dir))
                {
                    MessageBox.Show(this, InstallerLoc.F("setup.err_not_empty", dir), InstallerLoc.T("app.title"),
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
            }
            if (Installer.IsGameRunning())
            {
                MessageBox.Show(this, InstallerLoc.T("setup.err_running"), InstallerLoc.T("app.title"),
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            _txtDir.Text = dir;
            _runAfter = _chkRun.Checked;
            InstallOptions opt = new InstallOptions
            {
                Dir = dir,
                DesktopShortcut = _chkDesktop.Checked,
                StartMenuShortcut = _chkStartMenu.Checked
            };

            _lblStatus.ForeColor = InstallerTheme.Muted;
            _lblStatus.Text = InstallerLoc.T("setup.preparing");
            _progress.Value = 0;
            SetInstallingUi(true);

            InstallOutcome outcome = await Task.Run(delegate
            {
                string err;
                List<string> warns;
                bool ok = Installer.Install(opt, ReportProgress, out err, out warns);
                return new InstallOutcome { Ok = ok, Error = err, Warnings = warns };
            });

            _installing = false;
            if (outcome.Ok)
            {
                _installed = true;
                _installedDir = dir;
                UseWaitCursor = false;
                _progress.Value = 100;
                _lblStatus.ForeColor = Color.FromArgb(22, 101, 52);
                _lblStatus.Text = InstallerLoc.F("setup.success", dir);
                _btnMain.Text = InstallerLoc.T("setup.btn_done");
                _btnMain.Enabled = true;
                _btnMain.BackColor = InstallerTheme.Crimson;
                _btnMain.FlatAppearance.MouseOverBackColor = InstallerTheme.CrimsonHover;
                _btnMain.FlatAppearance.MouseDownBackColor = InstallerTheme.CrimsonDown;
                _btnMain.Cursor = Cursors.Hand;
                _btnCancel.Visible = false;
                _langBtn.Enabled = true;
                _langCap.ForeColor = InstallerTheme.SoftPink;
                if (outcome.Warnings != null && outcome.Warnings.Count > 0)
                {
                    MessageBox.Show(this,
                        InstallerLoc.T("setup.warn_title") + "\n\n· " + string.Join("\n· ", outcome.Warnings.ToArray()),
                        InstallerLoc.T("app.title"), MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            else
            {
                SetInstallingUi(false);
                _progress.Value = 0;
                _lblStatus.ForeColor = Color.FromArgb(178, 34, 34);
                _lblStatus.Text = InstallerLoc.T("setup.failed_status");
                MessageBox.Show(this,
                    InstallerLoc.F("setup.fail_title", outcome.Error ?? InstallerLoc.T("setup.unknown_error")),
                    InstallerLoc.T("app.title"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ReportProgress(int percent, string status)
        {
            try
            {
                if (IsDisposed || !IsHandleCreated) return;
                BeginInvoke(new Action(delegate
                {
                    if (IsDisposed) return;
                    _progress.Value = percent;
                    _lblStatus.Text = status;
                }));
            }
            catch { }
        }

        private void SetInstallingUi(bool installing)
        {
            _installing = installing;
            _txtDir.Enabled = !installing;
            _btnBrowse.Enabled = !installing;
            _chkDesktop.Enabled = !installing;
            _chkStartMenu.Enabled = !installing;
            _chkRun.Enabled = !installing;
            _btnCancel.Enabled = !installing;
            _btnMain.Enabled = !installing;
            _langBtn.Enabled = !installing;
            _langCap.ForeColor = installing ? Color.FromArgb(160, 232, 200, 200) : InstallerTheme.SoftPink;
            UseWaitCursor = installing;
            if (installing)
            {
                _btnMain.Text = InstallerLoc.T("setup.btn_installing");
                _btnMain.BackColor = Color.FromArgb(170, 160, 155);
                _btnMain.FlatAppearance.MouseOverBackColor = Color.FromArgb(170, 160, 155);
                _btnMain.FlatAppearance.MouseDownBackColor = Color.FromArgb(170, 160, 155);
                _btnMain.Cursor = Cursors.Default;
            }
            else
            {
                _btnMain.Text = InstallerLoc.T("setup.btn_install");
                _btnMain.BackColor = InstallerTheme.Crimson;
                _btnMain.FlatAppearance.MouseOverBackColor = InstallerTheme.CrimsonHover;
                _btnMain.FlatAppearance.MouseDownBackColor = InstallerTheme.CrimsonDown;
                _btnMain.Cursor = Cursors.Hand;
            }
        }

        private void OnCancelClick(object sender, EventArgs e)
        {
            if (_installing) return;
            if (_installed)
            {
                _closeConfirmed = true;
                Close();
                return;
            }
            if (MessageBox.Show(this, InstallerLoc.T("setup.confirm_cancel"), InstallerLoc.T("app.title"),
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                _closeConfirmed = true;
                Close();
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (_installing)
            {
                e.Cancel = true;
                return;
            }
            if (!_installed && !_closeConfirmed)
            {
                DialogResult r = MessageBox.Show(this, InstallerLoc.T("setup.confirm_exit"), InstallerLoc.T("app.title"),
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (r != DialogResult.Yes)
                {
                    e.Cancel = true;
                    return;
                }
                _closeConfirmed = true;
            }
            base.OnFormClosing(e);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            _txtDir.Select(_txtDir.Text.Length, 0);
            ActiveControl = _btnMain;
        }

        private void LaunchGame()
        {
            try
            {
                string exe = Path.Combine(_installedDir, AppInfo.GameExe);
                Process.Start(new ProcessStartInfo
                {
                    FileName = exe,
                    WorkingDirectory = _installedDir,
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show(this,
                    InstallerLoc.F("setup.launch_failed", ex.Message, Path.Combine(_installedDir, AppInfo.GameExe)),
                    InstallerLoc.T("app.title"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private sealed class InstallOutcome
        {
            public bool Ok;
            public string Error;
            public List<string> Warnings;
        }

        /// <summary>顶部深红渐变横幅（自绘：标题、副标题、小字、图标、淡金爪印底纹）。</summary>
        private sealed class BannerPanel : Panel
        {
            public Bitmap IconBitmap;
            public string Title = "";
            public string Subtitle = "";
            public string Note = "";

            public BannerPanel()
            {
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint
                    | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            }

            private void DrawFitted(Graphics g, string text, float x, float y, float maxWidth, float basePx, FontStyle style, Brush brush)
            {
                if (string.IsNullOrEmpty(text)) return;
                using (StringFormat sf = new StringFormat(StringFormatFlags.NoWrap))
                {
                    sf.Trimming = StringTrimming.EllipsisCharacter;
                    for (float px = basePx; px >= 8f; px -= 0.75f)
                    {
                        using (Font f = InstallerTheme.Font(px * 0.75f, style))
                        {
                            SizeF sz = g.MeasureString(text, f, 10000, sf);
                            if (sz.Width <= maxWidth || px <= 8f)
                            {
                                g.DrawString(text, f, brush, new RectangleF(x, y, maxWidth, sz.Height + 4f), sf);
                                return;
                            }
                        }
                    }
                }
            }

            protected override void OnPaintBackground(PaintEventArgs e)
            {
                // 先画渐变背景：透明子控件（地球按钮 / 语言说明）通过父背景绘制才能透出渐变
                Rectangle r = ClientRectangle;
                using (LinearGradientBrush lg = new LinearGradientBrush(
                    new Rectangle(-1, -1, r.Width + 2, r.Height + 2),
                    Color.FromArgb(152, 23, 33), Color.FromArgb(56, 10, 16), LinearGradientMode.Horizontal))
                {
                    e.Graphics.FillRectangle(lg, r);
                }
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                Rectangle r = ClientRectangle;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

                using (LinearGradientBrush lg = new LinearGradientBrush(
                    new Rectangle(-1, -1, r.Width + 2, r.Height + 2),
                    Color.FromArgb(152, 23, 33), Color.FromArgb(56, 10, 16), LinearGradientMode.Horizontal))
                {
                    g.FillRectangle(lg, r);
                }

                float s = DeviceDpi / 96f;

                if (IconBitmap != null)
                {
                    ColorMatrix cm = new ColorMatrix();
                    cm.Matrix33 = 0.10f;
                    using (ImageAttributes ia = new ImageAttributes())
                    {
                        ia.SetColorMatrix(cm);
                        int ws = (int)(320 * s);
                        g.DrawImage(IconBitmap,
                            new Rectangle(r.Width - ws + (int)(70 * s), (r.Height - ws) / 2, ws, ws),
                            0, 0, IconBitmap.Width, IconBitmap.Height, GraphicsUnit.Pixel, ia);
                    }

                    int sz = (int)(78 * s);
                    int ix = (int)(34 * s);
                    int iy = (r.Height - 3 - sz) / 2;
                    g.DrawImage(IconBitmap, new Rectangle(ix, iy, sz, sz));
                }

                using (SolidBrush goldLine = new SolidBrush(Color.FromArgb(233, 185, 73)))
                    g.FillRectangle(goldLine, 0, r.Height - 3, r.Width, 3);

                float tx = 134 * s;
                float maxW = r.Width - tx - (int)(200 * s);
                using (SolidBrush white = new SolidBrush(Color.White))
                    DrawFitted(g, Title, tx, 28 * s, maxW, 30 * s, FontStyle.Bold, white);
                using (SolidBrush gold = new SolidBrush(InstallerTheme.Gold))
                    DrawFitted(g, Subtitle, tx, 78 * s, maxW, 15 * s, FontStyle.Regular, gold);
                using (SolidBrush soft = new SolidBrush(InstallerTheme.SoftPink))
                    DrawFitted(g, Note, tx, 106 * s, maxW, 12.5f * s, FontStyle.Regular, soft);
            }
        }

        /// <summary>带 1px 边框的面板（用于输入框外框与选项卡片）。</summary>
        private sealed class BorderPanel : Panel
        {
            public Color BorderColor = Color.FromArgb(210, 205, 196);

            public BorderPanel()
            {
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint
                    | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                base.OnPaint(e);
                using (Pen pen = new Pen(BorderColor, 1f))
                {
                    e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
                }
            }
        }

        /// <summary>圆角进度条（自绘渐变填充）。</summary>
        private sealed class AccentBar : Control
        {
            private int _value;

            public AccentBar()
            {
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint
                    | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            }

            public int Value
            {
                get { return _value; }
                set
                {
                    int v = Math.Max(0, Math.Min(100, value));
                    if (v != _value)
                    {
                        _value = v;
                        Invalidate();
                    }
                }
            }

            private static GraphicsPath Pill(RectangleF r)
            {
                GraphicsPath p = new GraphicsPath();
                float d = Math.Min(r.Height, r.Width);
                if (d <= 0.5f)
                {
                    p.AddRectangle(r);
                    return p;
                }
                p.AddArc(r.X, r.Y, d, d, 90, 180);
                p.AddArc(r.Right - d, r.Y, d, d, 270, 180);
                p.CloseFigure();
                return p;
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                RectangleF r = new RectangleF(0, 0, Width, Height);
                using (GraphicsPath track = Pill(r))
                using (SolidBrush tb = new SolidBrush(Color.FromArgb(226, 220, 212)))
                {
                    g.FillPath(tb, track);
                }
                if (_value <= 0) return;
                float w = (float)(Width * _value / 100.0);
                if (_value >= 100) w = Width;
                if (w < Height) w = Math.Min(Width, Height);
                RectangleF fr = new RectangleF(0, 0, w, Height);
                using (GraphicsPath fill = Pill(fr))
                using (LinearGradientBrush lg = new LinearGradientBrush(
                    new RectangleF(0, 0, Math.Max(1f, Width), Math.Max(1f, Height)),
                    Color.FromArgb(163, 25, 34), Color.FromArgb(224, 92, 74), LinearGradientMode.Horizontal))
                {
                    g.FillPath(lg, fill);
                }
            }
        }
    }
}
