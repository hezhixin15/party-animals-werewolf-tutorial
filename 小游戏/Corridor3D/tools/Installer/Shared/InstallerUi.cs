using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace MengshouShared
{
    /// <summary>安装程序 / 卸载程序共用的配色、字体与地球图标绘制。</summary>
    public static class InstallerTheme
    {
        public static readonly Color Crimson = Color.FromArgb(163, 25, 34);
        public static readonly Color CrimsonHover = Color.FromArgb(183, 35, 46);
        public static readonly Color CrimsonDown = Color.FromArgb(138, 19, 27);
        public static readonly Color BodyBg = Color.FromArgb(250, 249, 247);
        public static readonly Color Ink = Color.FromArgb(31, 35, 41);
        public static readonly Color Muted = Color.FromArgb(91, 100, 112);
        public static readonly Color Gold = Color.FromArgb(245, 214, 152);
        public static readonly Color SoftPink = Color.FromArgb(232, 200, 200);

        private static HashSet<string> installedFamilies;
        private static string cachedFamily;
        private static AppLanguage cachedLang = (AppLanguage)(-1);

        private static HashSet<string> Families()
        {
            if (installedFamilies != null) return installedFamilies;
            installedFamilies = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                foreach (FontFamily ff in FontFamily.Families) installedFamilies.Add(ff.Name);
            }
            catch { }
            return installedFamilies;
        }

        private static string Pick(params string[] candidates)
        {
            HashSet<string> fams = Families();
            foreach (string c in candidates)
            {
                if (fams.Count == 0 || fams.Contains(c)) return c;
            }
            return SystemFonts.MessageBoxFont.FontFamily.Name;
        }

        /// <summary>当前界面语言最合适的界面字体（保证中日韩泰字符在本系统上有字形）。</summary>
        public static string UiFontFamily
        {
            get
            {
                AppLanguage lang = InstallerLoc.Current;
                if (cachedFamily != null && cachedLang == lang) return cachedFamily;
                cachedLang = lang;
                switch (lang)
                {
                    case AppLanguage.ZhCN: cachedFamily = Pick("Microsoft YaHei UI", "Microsoft YaHei", "SimSun", "Segoe UI"); break;
                    case AppLanguage.ZhTW: cachedFamily = Pick("Microsoft JhengHei UI", "Microsoft JhengHei", "Microsoft YaHei UI", "Microsoft YaHei", "Segoe UI"); break;
                    case AppLanguage.Ja: cachedFamily = Pick("Yu Gothic UI", "Meiryo UI", "Meiryo", "MS UI Gothic", "Microsoft YaHei UI", "Segoe UI"); break;
                    case AppLanguage.Ko: cachedFamily = Pick("Malgun Gothic", "Segoe UI"); break;
                    case AppLanguage.Th: cachedFamily = Pick("Leelawadee UI", "Leelawadee", "Tahoma", "Segoe UI"); break;
                    default: cachedFamily = Pick("Segoe UI", "Tahoma"); break;
                }
                return cachedFamily;
            }
        }

        /// <summary>按当前界面语言创建字体。</summary>
        public static Font Font(float size, FontStyle style = FontStyle.Regular)
        {
            try { return new Font(UiFontFamily, size, style); }
            catch { return new Font(SystemFonts.MessageBoxFont.FontFamily, size, style); }
        }

        /// <summary>按指定语言的原生字体创建字体（用于语言选择列表里各语言的原生名称）。</summary>
        public static Font NativeFont(AppLanguage lang, float size, FontStyle style = FontStyle.Regular)
        {
            string fam;
            switch (lang)
            {
                case AppLanguage.ZhCN: case AppLanguage.ZhTW: fam = Pick("Microsoft YaHei UI", "Microsoft YaHei", "Microsoft JhengHei UI", "Segoe UI"); break;
                case AppLanguage.Ja: fam = Pick("Yu Gothic UI", "Meiryo UI", "Meiryo", "MS UI Gothic", "Microsoft YaHei UI", "Segoe UI"); break;
                case AppLanguage.Ko: fam = Pick("Malgun Gothic", "Segoe UI"); break;
                case AppLanguage.Th: fam = Pick("Leelawadee UI", "Leelawadee", "Tahoma", "Segoe UI"); break;
                default: fam = Pick("Segoe UI", "Tahoma"); break;
            }
            try { return new Font(fam, size, style); }
            catch { return Font(size, style); }
        }

        /// <summary>绘制地球图标（外圆 + 两条经线椭圆 + 两条纬线椭圆 + 赤道）。</summary>
        public static void DrawGlobe(Graphics g, RectangleF r, Color color, float stroke)
        {
            SmoothingMode old = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float cx = r.X + r.Width * 0.5f, cy = r.Y + r.Height * 0.5f;
            float rad = Math.Min(r.Width, r.Height) * 0.5f - stroke;
            using (Pen pen = new Pen(color, stroke))
            {
                pen.LineJoin = LineJoin.Round;
                g.DrawEllipse(pen, cx - rad, cy - rad, rad * 2f, rad * 2f);
                g.DrawEllipse(pen, cx - rad * 0.42f, cy - rad, rad * 0.84f, rad * 2f);
                g.DrawEllipse(pen, cx - rad, cy - rad * 0.40f, rad * 2f, rad * 0.80f);
                g.DrawLine(pen, cx - rad, cy, cx + rad, cy);
            }
            g.SmoothingMode = old;
        }

        public static GraphicsPath RoundedRect(Rectangle r, int radius)
        {
            GraphicsPath p = new GraphicsPath();
            int d = radius * 2;
            if (d <= 0) { p.AddRectangle(r); return p; }
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }
    }

    /// <summary>圆形地球图标按钮（安装器横幅 / 卸载器标题栏右上角）。</summary>
    public sealed class GlobeButton : Control
    {
        private bool hover;

        public GlobeButton()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw | ControlStyles.StandardClick | ControlStyles.Selectable, true);
            SetStyle(ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Size = new Size(58, 58);
            Cursor = Cursors.Hand;
            TabStop = true;
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Color bg = hover && Enabled ? Color.FromArgb(52, 255, 255, 255) : Color.FromArgb(26, 255, 255, 255);
            using (GraphicsPath path = InstallerTheme.RoundedRect(new Rectangle(0, 0, Width - 1, Height - 1), 9))
            using (SolidBrush b = new SolidBrush(bg))
            {
                g.FillPath(b, path);
            }
            float pad = Width * 0.22f;
            Color icon = Enabled ? Color.White : Color.FromArgb(190, 255, 255, 255);
            InstallerTheme.DrawGlobe(g, new RectangleF(pad, pad, Width - pad * 2f, Height - pad * 2f), icon, Math.Max(2f, Width / 24f));
        }
    }

    /// <summary>语言选择对话框：10 种语言的原生名称，点击即选中并关闭。</summary>
    public sealed class LanguagePickerForm : Form
    {
        public AppLanguage Selected { get; private set; }

        public LanguagePickerForm()
        {
            InstallerLoc.Init();
            Selected = InstallerLoc.Current;
            AutoScaleDimensions = new SizeF(96f, 96f);
            AutoScaleMode = AutoScaleMode.Dpi;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(540, 520);
            BackColor = InstallerTheme.BodyBg;
            ForeColor = InstallerTheme.Ink;
            Text = InstallerLoc.T("common.lang_title");
            Font = InstallerTheme.Font(10f);

            Label title = new Label
            {
                Text = InstallerLoc.T("common.lang_title"),
                Location = new Point(28, 18),
                AutoSize = true,
                Font = InstallerTheme.Font(14f, FontStyle.Bold),
                ForeColor = InstallerTheme.Crimson,
                BackColor = InstallerTheme.BodyBg
            };
            Controls.Add(title);

            AppLanguage[] order = InstallerLoc.MenuOrder;
            int colW = 236, rowH = 68, gapX = 12, gapY = 8, startX = 28, startY = 62;
            for (int i = 0; i < order.Length; i++)
            {
                AppLanguage lang = order[i];
                int col = i % 2, row = i / 2;
                bool sel = lang == InstallerLoc.Current;
                Button b = new Button
                {
                    Text = (sel ? "√ " : "") + InstallerLoc.NativeName(lang),
                    Location = new Point(startX + col * (colW + gapX), startY + row * (rowH + gapY)),
                    Size = new Size(colW, rowH),
                    FlatStyle = FlatStyle.Flat,
                    BackColor = sel ? InstallerTheme.Crimson : Color.FromArgb(242, 239, 234),
                    ForeColor = sel ? Color.White : InstallerTheme.Ink,
                    Font = InstallerTheme.NativeFont(lang, 10.5f, sel ? FontStyle.Bold : FontStyle.Regular),
                    Cursor = Cursors.Hand,
                    UseVisualStyleBackColor = false,
                    TextAlign = ContentAlignment.MiddleCenter
                };
                b.FlatAppearance.BorderSize = 1;
                b.FlatAppearance.BorderColor = sel ? InstallerTheme.Crimson : Color.FromArgb(201, 196, 188);
                b.FlatAppearance.MouseOverBackColor = sel ? InstallerTheme.CrimsonHover : Color.FromArgb(232, 228, 222);
                b.FlatAppearance.MouseDownBackColor = sel ? InstallerTheme.CrimsonDown : Color.FromArgb(222, 217, 210);
                b.Click += delegate
                {
                    Selected = lang;
                    DialogResult = DialogResult.OK;
                    Close();
                };
                Controls.Add(b);
            }

            Button close = new Button
            {
                Text = InstallerLoc.T("common.close"),
                Location = new Point(540 - 28 - 120, 520 - 26 - 42),
                Size = new Size(120, 42),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(250, 249, 247),
                ForeColor = InstallerTheme.Ink,
                Font = InstallerTheme.Font(10f),
                Cursor = Cursors.Hand,
                UseVisualStyleBackColor = false,
                DialogResult = DialogResult.Cancel
            };
            close.FlatAppearance.BorderSize = 1;
            close.FlatAppearance.BorderColor = Color.FromArgb(201, 196, 188);
            close.FlatAppearance.MouseOverBackColor = Color.FromArgb(240, 237, 232);
            Controls.Add(close);
            CancelButton = close;
        }
    }
}
