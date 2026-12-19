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

namespace MengshouSetup
{
    /// <summary>
    /// 安装程序主窗口：顶部深红横幅 + 安装位置 + 选项 + 底部进度与按钮。
    /// 不使用设计器（全部代码布局），AutoScaleMode.Dpi 适配 100% / 125% / 150% / 200% 缩放。
    /// </summary>
    internal sealed class MainForm : Form
    {
        private static readonly Color Crimson = Color.FromArgb(163, 25, 34);
        private static readonly Color CrimsonHover = Color.FromArgb(183, 35, 46);
        private static readonly Color CrimsonDown = Color.FromArgb(138, 19, 27);
        private static readonly Color BodyBg = Color.FromArgb(250, 249, 247);
        private static readonly Color Ink = Color.FromArgb(31, 35, 41);
        private static readonly Color Muted = Color.FromArgb(91, 100, 112);

        private readonly Font _fontNormal = new Font("Microsoft YaHei UI", 10f);
        private readonly Font _fontSmall = new Font("Microsoft YaHei UI", 9f);
        private readonly Font _fontBold = new Font("Microsoft YaHei UI", 10.5f, FontStyle.Bold);

        private TextBox _txtDir;
        private Button _btnBrowse;
        private Button _btnMain;
        private Button _btnCancel;
        private CheckBox _chkDesktop;
        private CheckBox _chkStartMenu;
        private CheckBox _chkRun;
        private Label _lblExisting;
        private Label _lblStatus;
        private AccentBar _progress;

        private bool _installing;
        private bool _installed;
        private bool _runAfter;
        private bool _closeConfirmed;
        private string _installedDir;

        public MainForm(string initialDir, bool noDesktop, bool noStartMenu)
        {
            SuspendLayout();
            AutoScaleDimensions = new SizeF(96f, 96f);
            AutoScaleMode = AutoScaleMode.Dpi;
            Text = "猛兽派对 · 狼人杀教学演示 安装程序";
            ClientSize = new Size(780, 560);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = BodyBg;
            ForeColor = Ink;
            Font = _fontNormal;
            DoubleBuffered = true;
            Icon = LoadAppIcon();

            // ── 顶部横幅 ────────────────────────────────────────────
            BannerPanel banner = new BannerPanel
            {
                Location = new Point(0, 0),
                Size = new Size(780, 158),
                IconBitmap = LoadAppBitmap()
            };
            Controls.Add(banner);

            // ── 安装位置（以下 body 区域的 y 坐标都相对窗体，需加上横幅高度 BodyTop） ──
        const int BodyTop = 158;
            Label lblPath = new Label
            {
                Text = "安装位置",
                Location = new Point(40, BodyTop + 18),
                AutoSize = true,
                Font = _fontBold,
                ForeColor = Ink,
                BackColor = BodyBg
            };
            Controls.Add(lblPath);

            BorderPanel pathBox = new BorderPanel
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
                ForeColor = Ink,
                Text = string.IsNullOrWhiteSpace(initialDir) ? AppInfo.DefaultInstallDir : initialDir
            };
            _txtDir.TextChanged += delegate { UpdateExistingHint(); };
            pathBox.Controls.Add(_txtDir);
            Controls.Add(pathBox);

            _btnBrowse = new Button
            {
                Text = "浏览…",
                Location = new Point(646, BodyTop + 44),
                Size = new Size(94, 36),
                Font = _fontNormal,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(242, 239, 234),
                ForeColor = Ink,
                Cursor = Cursors.Hand,
                UseVisualStyleBackColor = false
            };
            _btnBrowse.FlatAppearance.BorderSize = 1;
            _btnBrowse.FlatAppearance.BorderColor = Color.FromArgb(201, 196, 188);
            _btnBrowse.FlatAppearance.MouseOverBackColor = Color.FromArgb(232, 228, 222);
            _btnBrowse.FlatAppearance.MouseDownBackColor = Color.FromArgb(222, 217, 210);
            _btnBrowse.Click += OnBrowseClick;
            Controls.Add(_btnBrowse);

            Label lblHint = new Label
            {
                Text = "程序、数据、使用说明和「卸载程序.exe」都会放进这个文件夹。",
                Location = new Point(40, BodyTop + 88),
                AutoSize = true,
                Font = _fontSmall,
                ForeColor = Muted,
                BackColor = BodyBg
            };
            Controls.Add(lblHint);

            _lblExisting = new Label
            {
                Location = new Point(40, BodyTop + 108),
                AutoSize = true,
                Font = _fontSmall,
                ForeColor = Color.FromArgb(161, 92, 7),
                BackColor = BodyBg,
                Visible = false
            };
            Controls.Add(_lblExisting);

            // ── 安装选项 ────────────────────────────────────────────
            BorderPanel options = new BorderPanel
            {
                Location = new Point(40, BodyTop + 136),
                Size = new Size(700, 172),
                BackColor = Color.FromArgb(244, 241, 236),
                BorderColor = Color.FromArgb(230, 225, 217)
            };
            Controls.Add(options);

            Label lblOpt = new Label
            {
                Text = "安装选项",
                Location = new Point(18, 14),
                AutoSize = true,
                Font = new Font("Microsoft YaHei UI", 9.5f, FontStyle.Bold),
                ForeColor = Crimson,
                BackColor = Color.FromArgb(244, 241, 236)
            };
            options.Controls.Add(lblOpt);

            _chkDesktop = NewCheckBox("创建桌面快捷方式", 18, 44, !noDesktop);
            _chkStartMenu = NewCheckBox("创建开始菜单快捷方式", 18, 76, !noStartMenu);
            _chkRun = NewCheckBox("安装完成后立即运行游戏", 18, 108, false);
            options.Controls.Add(_chkDesktop);
            options.Controls.Add(_chkStartMenu);
            options.Controls.Add(_chkRun);

            Panel divider = new Panel
            {
                Location = new Point(344, 18),
                Size = new Size(1, 136),
                BackColor = Color.FromArgb(224, 218, 208)
            };
            options.Controls.Add(divider);

            Label lblUnTitle = new Label
            {
                Text = "安装后如何卸载",
                Location = new Point(364, 14),
                AutoSize = true,
                Font = new Font("Microsoft YaHei UI", 9.5f, FontStyle.Bold),
                ForeColor = Crimson,
                BackColor = Color.FromArgb(244, 241, 236)
            };
            options.Controls.Add(lblUnTitle);

            Label lblUnBody = new Label
            {
                Text = "· 设置 → 应用 → 找到本游戏 → 卸载\r\n· 控制面板 → 程序和功能 → 卸载\r\n· 运行安装目录里的「卸载程序.exe」\r\n\r\n卸载会删除程序文件夹、快捷方式和卸载登记项。",
                Location = new Point(364, 46),
                Size = new Size(318, 112),
                Font = new Font("Microsoft YaHei UI", 8.5f),
                ForeColor = Color.FromArgb(75, 85, 99),
                BackColor = Color.FromArgb(244, 241, 236)
            };
            options.Controls.Add(lblUnBody);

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
                Text = "准备就绪 · 点击「开始安装」",
                Location = new Point(40, 36),
                Size = new Size(452, 24),
                AutoEllipsis = true,
                Font = _fontSmall,
                ForeColor = Muted,
                BackColor = Color.Transparent
            };
            bottom.Controls.Add(_lblStatus);

            _btnCancel = new Button
            {
                Text = "取消",
                Location = new Point(510, 21),
                Size = new Size(84, 40),
                Font = _fontNormal,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(250, 249, 247),
                ForeColor = Ink,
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
                Text = "开始安装",
                Location = new Point(606, 21),
                Size = new Size(138, 40),
                Font = _fontBold,
                FlatStyle = FlatStyle.Flat,
                BackColor = Crimson,
                ForeColor = Color.White,
                Cursor = Cursors.Hand,
                UseVisualStyleBackColor = false
            };
            _btnMain.FlatAppearance.BorderSize = 0;
            _btnMain.FlatAppearance.MouseOverBackColor = CrimsonHover;
            _btnMain.FlatAppearance.MouseDownBackColor = CrimsonDown;
            _btnMain.Click += OnMainClick;
            bottom.Controls.Add(_btnMain);

            AcceptButton = _btnMain;
            ResumeLayout(false);
            PerformLayout();

            UpdateExistingHint();
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            // 默认不选中路径文字（避免一打开就是蓝底全选 + 中文输入法候选条挡在界面上）
            _txtDir.Select(_txtDir.Text.Length, 0);
            ActiveControl = _btnMain;
        }

        private CheckBox NewCheckBox(string text, int x, int y, bool isChecked)
        {
            return new CheckBox
            {
                Text = text,
                Location = new Point(x, y),
                AutoSize = true,
                Checked = isChecked,
                Font = _fontNormal,
                ForeColor = Ink,
                BackColor = Color.FromArgb(244, 241, 236),
                Cursor = Cursors.Hand
            };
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
                _lblExisting.Text = "检测到该位置已有安装，将覆盖更新（快捷方式与卸载登记会同步刷新）。";
                _lblExisting.Visible = true;
            }
            else if (elsewhere)
            {
                _lblExisting.Text = "检测到本机已安装过；换目录安装成功后会自动清理旧目录并更新卸载登记。";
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
                dlg.Description = "选择安装文件夹";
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
                MessageBox.Show(this,
                    "请填写有效的安装文件夹路径（不能直接装到磁盘根目录，也不能包含非法字符）。",
                    AppInfo.DisplayName, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (Directory.Exists(dir))
            {
                bool empty = true;
                try { empty = Directory.GetFileSystemEntries(dir).Length == 0; } catch { empty = false; }
                if (!empty && !Installer.IsOurInstallDir(dir))
                {
                    MessageBox.Show(this,
                        "目标文件夹不是空文件夹：\n" + dir + "\n\n请选择空文件夹或新建文件夹，避免误删你的文件。",
                        AppInfo.DisplayName, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
            }
            if (Installer.IsGameRunning())
            {
                MessageBox.Show(this,
                    "游戏正在运行（Corridor3D.exe）。\n请先关闭游戏窗口，再点击「开始安装」。",
                    AppInfo.DisplayName, MessageBoxButtons.OK, MessageBoxIcon.Warning);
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

            _lblStatus.ForeColor = Muted;
            _lblStatus.Text = "正在准备安装…";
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
                _lblStatus.Text = "安装完成！已安装到：" + dir;
                _btnMain.Text = "完成";
                _btnMain.Enabled = true;
                _btnMain.BackColor = Crimson;
                _btnMain.FlatAppearance.MouseOverBackColor = CrimsonHover;
                _btnMain.FlatAppearance.MouseDownBackColor = CrimsonDown;
                _btnMain.Cursor = Cursors.Hand;
                _btnCancel.Visible = false;
                if (outcome.Warnings != null && outcome.Warnings.Count > 0)
                {
                    MessageBox.Show(this,
                        "安装已完成，但有以下提示：\n\n· " + string.Join("\n· ", outcome.Warnings.ToArray()),
                        AppInfo.DisplayName, MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            else
            {
                SetInstallingUi(false);
                _progress.Value = 0;
                _lblStatus.ForeColor = Color.FromArgb(178, 34, 34);
                _lblStatus.Text = "安装失败，请查看提示后重试。";
                MessageBox.Show(this,
                    "安装失败：\n\n" + (outcome.Error ?? "未知错误"),
                    AppInfo.DisplayName, MessageBoxButtons.OK, MessageBoxIcon.Error);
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
            UseWaitCursor = installing;
            if (installing)
            {
                _btnMain.Text = "正在安装…";
                _btnMain.BackColor = Color.FromArgb(170, 160, 155);
                _btnMain.FlatAppearance.MouseOverBackColor = Color.FromArgb(170, 160, 155);
                _btnMain.FlatAppearance.MouseDownBackColor = Color.FromArgb(170, 160, 155);
                _btnMain.Cursor = Cursors.Default;
            }
            else
            {
                _btnMain.Text = "开始安装";
                _btnMain.BackColor = Crimson;
                _btnMain.FlatAppearance.MouseOverBackColor = CrimsonHover;
                _btnMain.FlatAppearance.MouseDownBackColor = CrimsonDown;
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
            if (MessageBox.Show(this, "确定要取消安装吗？", AppInfo.DisplayName,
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
                DialogResult r = MessageBox.Show(this, "确定要退出安装程序吗？", AppInfo.DisplayName,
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
                    "启动游戏失败：" + ex.Message + "\n\n可手动运行：\n" + Path.Combine(_installedDir, AppInfo.GameExe),
                    AppInfo.DisplayName, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private sealed class InstallOutcome
        {
            public bool Ok;
            public string Error;
            public List<string> Warnings;
        }

        /// <summary>顶部深红渐变横幅（自绘：标题、副标题、图标、淡金爪印底纹）。</summary>
        private sealed class BannerPanel : Panel
        {
            public Bitmap IconBitmap;
            private readonly Font _titleFont = new Font("Microsoft YaHei UI", 21f, FontStyle.Bold);
            private readonly Font _subFont = new Font("Microsoft YaHei UI", 10.5f, FontStyle.Regular);
            private readonly Font _miniFont = new Font("Microsoft YaHei UI", 9f, FontStyle.Regular);

            public BannerPanel()
            {
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint
                    | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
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
                    // 右侧半透明大爪印底纹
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
                using (SolidBrush white = new SolidBrush(Color.White))
                    g.DrawString("猛兽派对 · 狼人杀教学演示", _titleFont, white, tx, 28 * s);
                using (SolidBrush gold = new SolidBrush(Color.FromArgb(245, 214, 152)))
                    g.DrawString("安装程序  ·  3D 走廊互动教学  ·  24 个角色全部开放", _subFont, gold, tx, 77 * s);
                using (SolidBrush soft = new SolidBrush(Color.FromArgb(232, 200, 200)))
                    g.DrawString("安装到当前用户目录，无需管理员权限  ·  自带卸载程序，可在「设置 → 应用」或控制面板卸载", _miniFont, soft, tx, 105 * s);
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
