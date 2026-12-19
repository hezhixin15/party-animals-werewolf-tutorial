using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using MengshouShared;
using Microsoft.Win32;

namespace MengshouUninstall
{
    /// <summary>
    /// 「猛兽派对 · 狼人杀教学演示」卸载程序（安装目录里的「卸载程序.exe」，WinForms 界面，PerMonitorV2 DPI 感知）。
    /// 普通运行：确认窗口（右上角地球图标 +「语言管理」，10 种语言可切换）→ 复制自身到 %TEMP% 后重启临时副本 →
    ///           临时副本删除安装目录 / 快捷方式 / 卸载登记项 → 显示完成或失败（可重试 / 切换语言）→ 自删临时副本。
    /// 参数：/S 静默卸载（不显示窗口，失败原因写 %TEMP%\MengshouUninstall_error.txt）；
    ///       /run &lt;安装目录&gt; 为临时副本内部模式（带界面；加 /S 则静默）。
    /// 安装形态为「仅当前用户」：程序在 %LOCALAPPDATA%\Programs\猛兽派对狼人杀教学演示，
    /// 卸载登记在 HKCU\Software\Microsoft\Windows\CurrentVersion\Uninstall\MengshouParty-WolfTutorial。
    /// </summary>
    internal static class Program
    {
        internal const string AppKey = "MengshouParty-WolfTutorial";
        internal const string ShortcutName = "猛兽派对 · 狼人杀教学演示.lnk";
        internal const string UninstallerExeName = "卸载程序.exe";

        [STAThread]
        private static int Main(string[] args)
        {
            bool silent = HasArg(args, "/S");
            int runIdx = IndexOfArg(args, "/run");
            InstallerLoc.Init();

            if (runIdx >= 0)
            {
                string dir = runIdx + 1 < args.Length ? args[runIdx + 1] : "";
                if (silent) return UninstallOps.RunSilent(dir);
                Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new UninstallForm(dir, true));
                return 0;
            }

            string installDir = AppContext.BaseDirectory.TrimEnd('\\', '/');
            if (silent)
            {
                string err;
                if (!SpawnTempRunner(installDir, true, out err))
                {
                    UninstallOps.WriteErrorFile(err);
                    return 1;
                }
                return 0;
            }

            Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new UninstallForm(installDir, false));
            return 0;
        }

        /// <summary>把自身复制到 %TEMP%\MengshouUninstall_&lt;guid&gt;\uninstall_runner.exe 并启动（避免删不掉自己所在的目录）。</summary>
        internal static bool SpawnTempRunner(string installDir, bool silent, out string error)
        {
            error = null;
            try
            {
                string tempDir = Path.Combine(Path.GetTempPath(), "MengshouUninstall_" + Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(tempDir);
                string tempExe = Path.Combine(tempDir, "uninstall_runner.exe");
                File.Copy(Environment.ProcessPath, tempExe, true);
                ProcessStartInfo psi = new ProcessStartInfo
                {
                    FileName = tempExe,
                    Arguments = "/run \"" + installDir + "\"" + (silent ? " /S" : ""),
                    UseShellExecute = false,
                    CreateNoWindow = true
                };
                Process.Start(psi);
                return true;
            }
            catch (Exception ex)
            {
                error = InstallerLoc.F("uninst.err_launch", ex.Message);
                return false;
            }
        }

        private static bool HasArg(string[] args, string flag)
        {
            for (int i = 0; i < args.Length; i++)
                if (string.Equals(args[i], flag, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        private static int IndexOfArg(string[] args, string flag)
        {
            for (int i = 0; i < args.Length; i++)
                if (string.Equals(args[i], flag, StringComparison.OrdinalIgnoreCase)) return i;
            return -1;
        }
    }

    internal enum WorkerErrorKind { None, Running, Delete, Generic }

    internal sealed class WorkerResult
    {
        public WorkerErrorKind Kind;
        public string Arg1 = "", Arg2 = "";
    }

    /// <summary>卸载的纯文件操作（不碰界面），静默模式与界面模式共用。</summary>
    internal static class UninstallOps
    {
        public static bool IsGameRunning()
        {
            try
            {
                Process[] ps = Process.GetProcessesByName("Corridor3D");
                foreach (Process p in ps) { try { p.Dispose(); } catch { } }
                return ps.Length > 0;
            }
            catch { return false; }
        }

        public static WorkerResult RunWorker(string installDir)
        {
            try
            {
                Thread.Sleep(500); // 等原进程退出、句柄释放
                installDir = (installDir ?? "").TrimEnd('\\', '/');

                // 游戏还开着就先拦下来，避免删到一半删不动
                if (IsGameRunning())
                {
                    return new WorkerResult { Kind = WorkerErrorKind.Running };
                }

                if (!string.IsNullOrEmpty(installDir) && Directory.Exists(installDir))
                {
                    string failedPath;
                    Exception last;
                    if (!TryDeleteInstallDir(installDir, out failedPath, out last))
                    {
                        return new WorkerResult
                        {
                            Kind = WorkerErrorKind.Delete,
                            Arg1 = failedPath ?? installDir,
                            Arg2 = last != null ? last.Message : ""
                        };
                    }
                }

                CleanShortcutsAndRegistry();
                try
                {
                    string errFile = Path.Combine(Path.GetTempPath(), "MengshouUninstall_error.txt");
                    if (File.Exists(errFile)) File.Delete(errFile);
                }
                catch { }
                return new WorkerResult { Kind = WorkerErrorKind.None };
            }
            catch (Exception ex)
            {
                return new WorkerResult { Kind = WorkerErrorKind.Generic, Arg1 = ex.Message };
            }
        }

        public static string ErrorText(WorkerErrorKind kind, string arg1, string arg2)
        {
            switch (kind)
            {
                case WorkerErrorKind.Running: return InstallerLoc.T("uninst.err_running");
                case WorkerErrorKind.Delete: return InstallerLoc.F("uninst.err_delete", arg1 ?? "", arg2 ?? "");
                default: return InstallerLoc.F("uninst.err_generic", arg1 ?? "");
            }
        }

        /// <summary>静默卸载（/S）：返回 0 成功、1 失败（原因写 %TEMP%\MengshouUninstall_error.txt）。</summary>
        public static int RunSilent(string installDir)
        {
            try
            {
                WorkerResult r = RunWorker(installDir);
                if (r.Kind != WorkerErrorKind.None)
                {
                    WriteErrorFile(ErrorText(r.Kind, r.Arg1, r.Arg2));
                    return 1;
                }
                return 0;
            }
            finally
            {
                ScheduleSelfDelete();
            }
        }

        /// <summary>删快捷方式 + 删 HKCU 卸载登记项（尽力而为）。</summary>
        public static void CleanShortcutsAndRegistry()
        {
            try
            {
                string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                if (!string.IsNullOrEmpty(desktop)) SafeDelete(Path.Combine(desktop, Program.ShortcutName));
                string programs = Environment.GetFolderPath(Environment.SpecialFolder.Programs);
                if (!string.IsNullOrEmpty(programs)) SafeDelete(Path.Combine(programs, Program.ShortcutName));
            }
            catch { }
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Uninstall", true))
                {
                    if (k != null) k.DeleteSubKeyTree(Program.AppKey, false);
                }
            }
            catch { }
        }

        /// <summary>
        /// 删除安装目录：先删「卸载程序.exe」以外的全部文件 → 删空子目录 → 删卸载程序.exe → 删根目录。
        /// 任何一步失败都立即返回 false（此时卸载程序仍在，可重试卸载）。
        /// </summary>
        public static bool TryDeleteInstallDir(string dir, out string failedPath, out Exception lastError)
        {
            failedPath = null;
            lastError = null;
            string uninstPath = Path.Combine(dir, Program.UninstallerExeName);
            string[] files;
            try { files = Directory.GetFiles(dir, "*", SearchOption.AllDirectories); }
            catch (Exception ex) { failedPath = dir; lastError = ex; return false; }

            foreach (string f in files)
            {
                if (string.Equals(f, uninstPath, StringComparison.OrdinalIgnoreCase)) continue;
                if (!DeleteFileWithRetry(f, out lastError)) { failedPath = f; return false; }
            }

            try
            {
                string[] dirs = Directory.GetDirectories(dir, "*", SearchOption.AllDirectories);
                Array.Sort(dirs, delegate(string a, string b) { return b.Length.CompareTo(a.Length); });
                foreach (string d in dirs)
                {
                    if (!Directory.Exists(d)) continue;
                    bool ok = false;
                    for (int i = 0; i < 10; i++)
                    {
                        try { Directory.Delete(d, false); ok = true; break; }
                        catch (Exception ex) { lastError = ex; Thread.Sleep(250); }
                    }
                    if (!ok) { failedPath = d; return false; }
                }
            }
            catch (Exception ex) { failedPath = dir; lastError = ex; return false; }

            if (File.Exists(uninstPath) && !DeleteFileWithRetry(uninstPath, out lastError))
            {
                failedPath = uninstPath;
                return false;
            }
            for (int i = 0; i < 10; i++)
            {
                try
                {
                    if (Directory.Exists(dir)) Directory.Delete(dir, false);
                    return !Directory.Exists(dir);
                }
                catch (Exception ex) { lastError = ex; Thread.Sleep(200); }
            }
            failedPath = dir;
            return !Directory.Exists(dir);
        }

        private static bool DeleteFileWithRetry(string file, out Exception lastError)
        {
            lastError = null;
            if (!File.Exists(file)) return true;
            for (int i = 0; i < 10; i++)
            {
                try
                {
                    File.SetAttributes(file, FileAttributes.Normal);
                    File.Delete(file);
                    if (!File.Exists(file)) return true;
                }
                catch (Exception ex) { lastError = ex; }
                Thread.Sleep(250);
            }
            return !File.Exists(file);
        }

        public static void SafeDelete(string path)
        {
            try { if (File.Exists(path)) File.Delete(path); } catch { }
        }

        public static void WriteErrorFile(string message)
        {
            try
            {
                File.WriteAllText(Path.Combine(Path.GetTempPath(), "MengshouUninstall_error.txt"), message ?? "", Encoding.UTF8);
            }
            catch { }
        }

        /// <summary>用隐藏的 cmd 等本进程退出后删除临时副本及其临时目录。</summary>
        public static void ScheduleSelfDelete()
        {
            try
            {
                string tempExe = Environment.ProcessPath;
                string dir = Path.GetDirectoryName(tempExe);
                if (string.IsNullOrEmpty(dir) || !Path.GetFileName(dir).StartsWith("MengshouUninstall_", StringComparison.OrdinalIgnoreCase)) return;
                string delCmd = "del /f /q \"" + tempExe + "\" > nul 2>&1 & rmdir /s /q \"" + dir + "\" > nul 2>&1";
                ProcessStartInfo psi = new ProcessStartInfo
                {
                    FileName = "cmd.exe",
                    Arguments = "/c ping 127.0.0.1 -n 3 > nul & " + delCmd + " & ping 127.0.0.1 -n 2 > nul & " + delCmd,
                    WorkingDirectory = Path.GetTempPath(),
                    CreateNoWindow = true,
                    UseShellExecute = false,
                    WindowStyle = ProcessWindowStyle.Hidden
                };
                Process.Start(psi);
            }
            catch { }
        }
    }

    /// <summary>卸载窗口：确认 / 正在卸载 / 完成 / 失败，右上角地球图标 +「语言管理」可随时切换语言。</summary>
    internal sealed class UninstallForm : Form
    {
        private enum UiState { Confirm, Working, Done, Error }

        private readonly string _installDir;
        private readonly bool _isWorker;
        private UiState _state;
        private WorkerErrorKind _errKind = WorkerErrorKind.None;
        private string _errArg1 = "", _errArg2 = "";
        private bool _busy;
        private bool _selfDeleteScheduled;

        private HeaderPanel _header;
        private GlobeButton _langBtn;
        private Label _langCap;
        private Label _lblBody;
        private Panel _bottom;
        private Button _btnPrimary;
        private Button _btnSecondary;

        public UninstallForm(string installDir, bool isWorker)
        {
            _installDir = (installDir ?? "").TrimEnd('\\', '/');
            _isWorker = isWorker;
            _state = isWorker ? UiState.Working : UiState.Confirm;
            if (isWorker) _busy = true;

            AutoScaleDimensions = new SizeF(96f, 96f);
            AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(760, 570);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = InstallerTheme.BodyBg;
            ForeColor = InstallerTheme.Ink;
            DoubleBuffered = true;
            try { Icon = Icon.ExtractAssociatedIcon(Environment.ProcessPath); } catch { }

            _header = new HeaderPanel { Location = new Point(0, 0), Size = new Size(760, 118) };
            Controls.Add(_header);

            _langBtn = new GlobeButton { Location = new Point(760 - 30 - 58, 14), Size = new Size(58, 58) };
            _langBtn.Click += OnLanguageClick;
            _header.Controls.Add(_langBtn);

            _langCap = new Label
            {
                Location = new Point(760 - 30 - 190, 78),
                Size = new Size(190, 26),
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleRight,
                ForeColor = InstallerTheme.SoftPink,
                BackColor = Color.Transparent,
                Cursor = Cursors.Hand
            };
            _langCap.Click += OnLanguageClick;
            _header.Controls.Add(_langCap);
            _langBtn.BringToFront();
            _langCap.BringToFront();

            _lblBody = new Label
            {
                Location = new Point(42, 144),
                Size = new Size(676, 300),
                AutoSize = false,
                ForeColor = InstallerTheme.Ink,
                BackColor = InstallerTheme.BodyBg
            };
            Controls.Add(_lblBody);

            _bottom = new Panel { Location = new Point(0, 470), Size = new Size(760, 100), BackColor = Color.FromArgb(239, 236, 231) };
            Controls.Add(_bottom);
            Panel line = new Panel { Location = new Point(0, 0), Size = new Size(760, 1), BackColor = Color.FromArgb(220, 214, 205) };
            _bottom.Controls.Add(line);

            _btnSecondary = MakeButton(false);
            _btnSecondary.Location = new Point(574 - 14 - 112, 29);
            _btnSecondary.Size = new Size(112, 42);
            _btnSecondary.Click += delegate { if (!_busy) Close(); };
            _bottom.Controls.Add(_btnSecondary);

            _btnPrimary = MakeButton(true);
            _btnPrimary.Location = new Point(574, 29);
            _btnPrimary.Size = new Size(150, 42);
            _btnPrimary.Click += OnPrimaryClick;
            _bottom.Controls.Add(_btnPrimary);

            ApplyLanguage();

            if (isWorker)
            {
                Shown += delegate { BeginRun(); };
            }
            FormClosed += delegate
            {
                if (_isWorker && !_selfDeleteScheduled)
                {
                    _selfDeleteScheduled = true;
                    UninstallOps.ScheduleSelfDelete();
                }
            };
        }

        private Button MakeButton(bool accent)
        {
            Button b = new Button
            {
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                UseVisualStyleBackColor = false,
                BackColor = accent ? InstallerTheme.Crimson : Color.FromArgb(250, 249, 247),
                ForeColor = accent ? Color.White : InstallerTheme.Ink
            };
            b.FlatAppearance.BorderSize = accent ? 0 : 1;
            b.FlatAppearance.BorderColor = Color.FromArgb(201, 196, 188);
            b.FlatAppearance.MouseOverBackColor = accent ? InstallerTheme.CrimsonHover : Color.FromArgb(240, 237, 232);
            b.FlatAppearance.MouseDownBackColor = accent ? InstallerTheme.CrimsonDown : Color.FromArgb(229, 225, 218);
            return b;
        }

        private void OnLanguageClick(object sender, EventArgs e)
        {
            if (_busy) return;
            using (LanguagePickerForm picker = new LanguagePickerForm())
            {
                if (picker.ShowDialog(this) == DialogResult.OK && picker.Selected != InstallerLoc.Current)
                {
                    InstallerLoc.SetLanguage(picker.Selected, true);
                    ApplyLanguage();
                }
            }
        }

        private void ApplyLanguage()
        {
            Text = InstallerLoc.T("app.title") + " · " + InstallerLoc.T("common.uninstaller");
            _header.Title = InstallerLoc.T("app.title");
            _header.Subtitle = InstallerLoc.T("common.uninstaller");
            _header.Invalidate();
            _langCap.Text = InstallerLoc.T("common.lang_title");
            _langCap.Font = InstallerTheme.Font(9f);
            _langBtn.Enabled = !_busy;
            _langCap.ForeColor = _busy ? Color.FromArgb(160, 232, 200, 200) : InstallerTheme.SoftPink;
            _lblBody.Font = InstallerTheme.Font(11f);
            _btnPrimary.Font = InstallerTheme.Font(10.5f, FontStyle.Bold);
            _btnSecondary.Font = InstallerTheme.Font(10f);

            switch (_state)
            {
                case UiState.Confirm:
                    _lblBody.Text = InstallerLoc.F("uninst.confirm_body", _installDir);
                    _btnPrimary.Text = InstallerLoc.T("uninst.btn_uninstall");
                    _btnPrimary.Visible = true;
                    _btnPrimary.BackColor = InstallerTheme.Crimson;
                    _btnPrimary.ForeColor = Color.White;
                    _btnSecondary.Text = InstallerLoc.T("uninst.btn_cancel");
                    _btnSecondary.Visible = true;
                    _btnSecondary.Location = new Point(574 - 14 - 112, 29);
                    break;
                case UiState.Working:
                    _lblBody.Text = InstallerLoc.T("uninst.working");
                    _btnPrimary.Visible = false;
                    _btnSecondary.Visible = false;
                    break;
                case UiState.Done:
                    _lblBody.Text = InstallerLoc.T("uninst.done_body");
                    _btnPrimary.Text = InstallerLoc.T("uninst.btn_close");
                    _btnPrimary.Visible = true;
                    _btnPrimary.BackColor = InstallerTheme.Crimson;
                    _btnPrimary.ForeColor = Color.White;
                    _btnSecondary.Visible = false;
                    break;
                case UiState.Error:
                    _lblBody.Text = UninstallOps.ErrorText(_errKind, _errArg1, _errArg2);
                    _btnPrimary.Text = InstallerLoc.T("uninst.btn_retry");
                    _btnPrimary.Visible = _isWorker;
                    _btnPrimary.BackColor = InstallerTheme.Crimson;
                    _btnPrimary.ForeColor = Color.White;
                    _btnSecondary.Text = InstallerLoc.T("uninst.btn_close");
                    _btnSecondary.Visible = true;
                    _btnSecondary.Location = new Point(574 - 14 - 112, 29);
                    break;
            }
        }

        private void OnPrimaryClick(object sender, EventArgs e)
        {
            if (_busy) return;
            if (_state == UiState.Confirm)
            {
                string err;
                if (Program.SpawnTempRunner(_installDir, false, out err))
                {
                    Close();
                }
                else
                {
                    _state = UiState.Error;
                    _errKind = WorkerErrorKind.Generic;
                    _errArg1 = err;
                    ApplyLanguage();
                }
            }
            else if (_state == UiState.Done)
            {
                Close();
            }
            else if (_state == UiState.Error && _isWorker)
            {
                BeginRun();
            }
        }

        private async void BeginRun()
        {
            if (!_isWorker) return;
            _busy = true;
            _state = UiState.Working;
            _errKind = WorkerErrorKind.None;
            ApplyLanguage();
            string dir = _installDir;
            WorkerResult res = await Task.Run(delegate { return UninstallOps.RunWorker(dir); });
            _busy = false;
            if (res.Kind == WorkerErrorKind.None)
            {
                _state = UiState.Done;
            }
            else
            {
                _state = UiState.Error;
                _errKind = res.Kind;
                _errArg1 = res.Arg1;
                _errArg2 = res.Arg2;
            }
            ApplyLanguage();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (_busy)
            {
                e.Cancel = true;
                return;
            }
            base.OnFormClosing(e);
        }

        /// <summary>深红渐变标题栏：应用名 +「卸载程序」副标题。</summary>
        private sealed class HeaderPanel : Panel
        {
            public string Title = "";
            public string Subtitle = "";

            public HeaderPanel()
            {
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            }

            protected override void OnPaintBackground(PaintEventArgs e)
            {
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
                using (LinearGradientBrush lg = new LinearGradientBrush(new Rectangle(-1, -1, r.Width + 2, r.Height + 2),
                    Color.FromArgb(152, 23, 33), Color.FromArgb(56, 10, 16), LinearGradientMode.Horizontal))
                {
                    g.FillRectangle(lg, r);
                }
                using (SolidBrush line = new SolidBrush(Color.FromArgb(233, 185, 73)))
                    g.FillRectangle(line, 0, r.Height - 3, r.Width, 3);
                float s = DeviceDpi / 96f;
                g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
                using (Font tf = InstallerTheme.Font(17f, FontStyle.Bold))
                using (Font sf = InstallerTheme.Font(10.5f))
                using (SolidBrush white = new SolidBrush(Color.White))
                using (SolidBrush gold = new SolidBrush(InstallerTheme.Gold))
                {
                    g.DrawString(Title, tf, white, 36 * s, 24 * s);
                    g.DrawString(Subtitle, sf, gold, 38 * s, 68 * s);
                }
            }
        }
    }
}
