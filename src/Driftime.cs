// Driftime: marker-style clock. One exe:
//   Driftime.exe      -> settings window (live preview, presets)
//   Driftime.exe /s   -> screensaver (live: seconds + floating numbers)
//   Driftime.exe /w   -> redraw wallpaper once with the current time, then exit
//   Driftime.exe /c   -> settings (screensaver "Settings" button)
//   Driftime.exe /t out.png  -> self-test: contact sheet of every preset/needle/size
//   Driftime.exe /ui out.png -> self-test: drives the settings UI and reports
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

// ---------------------------------------------------------------- config
class Config
{
    // config lives next to the exe so every launch (task, screensaver, settings) sees the same file
    public static readonly string Dir = AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\');
    public static readonly string File_ = Path.Combine(Dir, "config.ini");
    public Dictionary<string, string> V = new Dictionary<string, string>();
    static readonly string[][] Defaults = {
        new[]{"Font","Ink Free"}, new[]{"Bold","1"}, new[]{"NumSize","100"}, new[]{"NumColor","E9EEEE"}, new[]{"NumGlow","1"},
        new[]{"BgColor","071416"}, new[]{"LightColor","224648"}, new[]{"LightSize","110"}, new[]{"LightOn","1"},
        new[]{"FloatSpeed","100"}, new[]{"FloatAmount","100"},
        new[]{"ClockSize","112"}, new[]{"ClockW","125"}, new[]{"ClockH","100"},
        new[]{"HStyle","Bar"},   new[]{"HLen","58"}, new[]{"HWid","36"}, new[]{"HColor","E9EEEE"},
        new[]{"MStyle","Taper"}, new[]{"MLen","80"}, new[]{"MWid","14"}, new[]{"MColor","E9EEEE"},
        new[]{"SOn","1"}, new[]{"SStyle","Line"}, new[]{"SLen","92"}, new[]{"SWid","4"}, new[]{"SColor","E9EEEE"},
        new[]{"Hub","Blob"}, new[]{"Preset","Default"}, new[]{"OrigWall",""}
    };
    public static readonly string[] PresetNames = { "Default", "Midnight", "Warm Stage", "Neon", "Chalkboard", "Paper", "Still", "Pure Black" };
    public Config() { foreach (var d in Defaults) V[d[0]] = d[1]; }

    public static Config FromPreset(string name, string keepWall)
    {
        var c = new Config(); c.Set("OrigWall", keepWall); c.Set("Preset", name);
        Action<string[]> o = kv => { for (int i = 0; i + 1 < kv.Length; i += 2) c.Set(kv[i], kv[i + 1]); };
        switch (name)
        {
            case "Midnight": o(new[]{"BgColor","05070F","LightColor","1B2F5A","NumColor","CFE0FF","HColor","CFE0FF","MColor","CFE0FF","SColor","6EA8FF","HStyle","Spear","MStyle","Spear","HWid","30","MWid","24","Font","Segoe Print","Bold","0"}); break;
            case "Warm Stage": o(new[]{"BgColor","120A05","LightColor","6A3E14","NumColor","FFE2B8","HColor","FFE2B8","MColor","FFE2B8","SColor","FF9A4D","HStyle","Arrow","MStyle","Arrow","HWid","26","MWid","20"}); break;
            case "Neon": o(new[]{"BgColor","06020C","LightColor","3A0F5A","NumColor","5FF6FF","HColor","FF4FD8","MColor","FF4FD8","SColor","5FF6FF","HStyle","Bar","MStyle","Line","MWid","9","SStyle","Line","FloatSpeed","180","FloatAmount","130"}); break;
            case "Chalkboard": o(new[]{"BgColor","0D1F17","LightColor","23553B","NumColor","F3F3E8","HColor","F3F3E8","MColor","F3F3E8","SColor","F3F3E8","Font","Segoe Print","Bold","0","HStyle","Taper","FloatSpeed","40","FloatAmount","60"}); break;
            case "Paper": o(new[]{"BgColor","EFE9DC","LightOn","0","NumColor","1A1A1A","NumGlow","0","HColor","1A1A1A","MColor","1A1A1A","SColor","C0392B","Font","Georgia","Bold","0","HStyle","Taper","MStyle","Taper","Hub","Dot","FloatSpeed","0","FloatAmount","0"}); break;
            case "Still": o(new[]{"FloatSpeed","0","FloatAmount","0"}); break;
            case "Pure Black": o(new[]{"BgColor","000000","LightOn","0"}); break;
        }
        return c;
    }
    public static Config Load()
    {
        var c = new Config();
        try { foreach (var line in File.ReadAllLines(File_)) { int i = line.IndexOf('='); if (i > 0 && c.V.ContainsKey(line.Substring(0, i).Trim())) c.V[line.Substring(0, i).Trim()] = line.Substring(i + 1).Trim(); } } catch { }
        return c;
    }
    public void Save() { var sb = new StringBuilder(); foreach (var kv in V) sb.AppendLine(kv.Key + "=" + kv.Value); File.WriteAllText(File_, sb.ToString()); }
    public string S(string k) { return V[k]; }
    public double D(string k) { double d; return double.TryParse(V[k], NumberStyles.Float, CultureInfo.InvariantCulture, out d) ? d : 0; }
    public bool B(string k) { return V[k] == "1"; }
    public Color C(string k) { try { return ColorTranslator.FromHtml("#" + V[k]); } catch { return Color.White; } }
    public void Set(string k, string v) { V[k] = v; }
    public void SetD(string k, double d) { V[k] = d.ToString(CultureInfo.InvariantCulture); }
    public void SetC(string k, Color c) { V[k] = c.R.ToString("X2") + c.G.ToString("X2") + c.B.ToString("X2"); }
}

// ---------------------------------------------------------------- renderer
class Renderer
{
    static readonly double[,] N = {
        {12, 4,.80,.085, 0},{1, 6,.90,.100, 4},{2,-2,.92,.085,-6},{3, 4,.98,.090, 4},
        {4, 0,.88,.110, 0},{5,-4,.95,.090,-5},{6, 0,.98,.100, 0},{7, 6,.95,.100, 5},
        {8, 0,.78,.170,-3},{9, 2,.86,.140, 0},{10,-4,.88,.110,-5},{11, 2,.92,.100, 3}};
    GraphicsPath[] paths = new GraphicsPath[12];
    string cacheKey = "";

    void EnsurePaths(Config c, float U)
    {
        string key = c.S("Font") + c.S("Bold") + c.S("NumSize") + (int)U;
        if (key == cacheKey) return;
        cacheKey = key;
        string fam = "Segoe Print";
        foreach (var f in FontFamily.Families) if (f.Name == c.S("Font")) { fam = f.Name; break; }
        using (var ff = new FontFamily(fam))
        using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            for (int i = 0; i < 12; i++)
            {
                if (paths[i] != null) paths[i].Dispose();
                float sz = (float)(N[i, 3] * U * c.D("NumSize") / 100.0);
                var gp = new GraphicsPath();
                int style = c.B("Bold") && ff.IsStyleAvailable(FontStyle.Bold) ? (int)FontStyle.Bold : 0;
                gp.AddString(((int)N[i, 0]).ToString(), ff, style, sz, new RectangleF(-sz * 2, -sz * 1.2f, sz * 4, sz * 2.4f), sf);
                paths[i] = gp;
            }
    }

    public void Draw(Graphics g, int w, int h, Config c, double t, DateTime now, bool showSeconds)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias; g.InterpolationMode = InterpolationMode.Bilinear;
        float U = Math.Min(h, w * .72f), cx = w / 2f, cy = h * .47f;
        float R = U * .36f * (float)(c.D("ClockSize") / 100.0);
        g.Clear(c.C("BgColor"));
        if (c.B("LightOn"))
        {
            float rr = R * 2.1f * (float)(c.D("LightSize") / 100.0);
            using (var path = new GraphicsPath())
            {
                path.AddEllipse(cx - rr, cy - rr, rr * 2, rr * 2);
                using (var pg = new PathGradientBrush(path) { CenterPoint = new PointF(cx, cy), CenterColor = c.C("LightColor"), SurroundColors = new[] { c.C("BgColor") } })
                    g.FillPath(pg, path);
            }
        }
        EnsurePaths(c, U);
        g.TranslateTransform(cx, cy);
        g.ScaleTransform((float)(c.D("ClockW") / 100.0), (float)(c.D("ClockH") / 100.0));
        double sp = c.D("FloatSpeed") / 100.0, amt = c.D("FloatAmount") / 100.0;
        Color nc = c.C("NumColor");
        float ns = (float)(c.D("NumSize") / 100.0);
        using (var br = new SolidBrush(nc))
        using (var pen = new Pen(nc, U * .007f * ns) { LineJoin = LineJoin.Round })
        using (var glow = new Pen(Color.FromArgb(40, nc), U * .016f * ns) { LineJoin = LineJoin.Round })
            for (int i = 0; i < 12; i++)
            {
                double n = N[i, 0], a = (n * 30 + N[i, 1]) * Math.PI / 180, r = R * N[i, 2], p = n * 1.7;
                float x = (float)(Math.Sin(a) * r + Math.Sin(t * .55 * sp + p) * .022 * U * amt);
                float y = (float)(-Math.Cos(a) * r + Math.Cos(t * .43 * sp + p * 1.3) * .026 * U * amt);
                float rot = (float)(N[i, 4] + Math.Sin(t * .7 * sp + p) * 5 * amt);
                var st = g.Save(); g.TranslateTransform(x, y); g.RotateTransform(rot);
                if (c.B("NumGlow")) g.DrawPath(glow, paths[i]);
                g.DrawPath(pen, paths[i]); g.FillPath(br, paths[i]);
                g.Restore(st);
            }
        double s = now.Second + now.Millisecond / 1000.0, m = now.Minute + s / 60, hr = (now.Hour % 12) + m / 60;
        if (!showSeconds) { s = 0; m = now.Minute; hr = (now.Hour % 12) + m / 60.0; }
        Needle(g, c.S("HStyle"), hr * 30, R * c.D("HLen") / 100, U * c.D("HWid") / 1000, c.C("HColor"), false);
        Needle(g, c.S("MStyle"), m * 6, R * c.D("MLen") / 100, U * c.D("MWid") / 1000, c.C("MColor"), false);
        if (c.B("SOn") && showSeconds) Needle(g, c.S("SStyle"), s * 6, R * c.D("SLen") / 100, U * c.D("SWid") / 1000, c.C("SColor"), true);
        string hub = c.S("Hub");
        if (hub != "None")
        {
            float hr_ = hub == "Blob" ? U * .034f : U * .012f;
            using (var b = new SolidBrush(c.C("HColor"))) g.FillEllipse(b, -hr_, -hr_, hr_ * 2, hr_ * 2);
        }
        g.ResetTransform();
    }

    static void Needle(Graphics g, string style, double deg, double len, double wid, Color col, bool tail)
    {
        var st = g.Save(); g.RotateTransform((float)deg);
        float L = (float)len, W = (float)wid, T = tail ? L * .2f : 0;
        using (var b = new SolidBrush(col))
        using (var p = new Pen(col, Math.Max(1f, W)) { StartCap = LineCap.Round, EndCap = LineCap.Round })
        {
            switch (style)
            {
                case "Bar": g.FillRectangle(b, -W / 2, -L, W, L + T); break;
                case "Taper": g.FillPolygon(b, new[] { new PointF(-W / 2, T), new PointF(W / 2, T), new PointF(W * .18f, -L), new PointF(-W * .18f, -L) }); break;
                case "Spear":
                    using (var thin = new Pen(col, Math.Max(1f, W * .45f))) g.DrawLine(thin, 0, T, 0, -L * .84f);
                    g.FillPolygon(b, new[] { new PointF(0, -L), new PointF(W * .9f, -L * .88f), new PointF(0, -L * .76f), new PointF(-W * .9f, -L * .88f) }); break;
                case "Arrow":
                    using (var thin = new Pen(col, Math.Max(1f, W * .5f))) g.DrawLine(thin, 0, T, 0, -L * .85f);
                    g.FillPolygon(b, new[] { new PointF(0, -L), new PointF(W * 1.1f, -L * .82f), new PointF(-W * 1.1f, -L * .82f) }); break;
                default: g.DrawLine(p, 0, T, 0, -L); break;
            }
        }
        g.Restore(st);
    }
}

// ---------------------------------------------------------------- native / wallpaper
static class Native
{
    [DllImport("user32")] public static extern bool SetProcessDPIAware();
    [DllImport("user32", CharSet = CharSet.Auto)] static extern int SystemParametersInfo(int a, int b, StringBuilder s, int f);
    [DllImport("user32", CharSet = CharSet.Auto)] static extern int SystemParametersInfo(int a, int b, string s, int f);
    public static void SetWallpaper(string path) { SystemParametersInfo(0x14, 0, path, 3); }
    public static string GetWallpaper() { var sb = new StringBuilder(520); SystemParametersInfo(0x73, 520, sb, 0); return sb.ToString(); }

    public static string ApplyWallpaper(Config c)
    {
        string cur = GetWallpaper();
        string fn = Path.GetFileName(cur); bool ours = fn == "wallA.png" || fn == "wallB.png";
        if (!ours && cur != "" && c.S("OrigWall") == "") { c.Set("OrigWall", cur); c.Save(); }   // remember the user's own wallpaper once
        var b = Screen.PrimaryScreen.Bounds;
        string file = Path.Combine(Config.Dir, DateTime.Now.Minute % 2 == 0 ? "wallA.png" : "wallB.png");   // alternate names so Windows always refreshes
        using (var bmp = new Bitmap(b.Width, b.Height))
        {
            using (var g = Graphics.FromImage(bmp)) new Renderer().Draw(g, b.Width, b.Height, c, 0, DateTime.Now, false);
            bmp.Save(file, System.Drawing.Imaging.ImageFormat.Png);
        }
        SetWallpaper(file);
        return file;
    }
}

// ---------------------------------------------------------------- screensaver
class Saver : Form
{
    Config c = Config.Load(); Renderer r = new Renderer(); Timer t = new Timer { Interval = 40 };
    DateTime start = DateTime.Now; Point? first;
    public Saver()
    {
        FormBorderStyle = FormBorderStyle.None; Bounds = Screen.PrimaryScreen.Bounds; TopMost = true; DoubleBuffered = true; BackColor = Color.Black;
        ShowInTaskbar = false; Cursor.Hide();
        t.Tick += (s, e) => Invalidate(); t.Start();
        KeyDown += (s, e) => Close(); MouseDown += (s, e) => Close();
        MouseMove += (s, e) => { var p = Cursor.Position; if (first == null) first = p; else if (Math.Abs(p.X - first.Value.X) + Math.Abs(p.Y - first.Value.Y) > 12) Close(); };
        FormClosed += (s, e) => Cursor.Show();
    }
    protected override void OnPaintBackground(PaintEventArgs e) { }
    protected override void OnPaint(PaintEventArgs e) { r.Draw(e.Graphics, ClientSize.Width, ClientSize.Height, c, (DateTime.Now - start).TotalSeconds, DateTime.Now, true); }
}

// ---------------------------------------------------------------- settings UI
class Settings : Form
{
    static readonly Color BgC = Color.FromArgb(20, 24, 27), PanelC = Color.FromArgb(28, 33, 37), Fg = Color.FromArgb(230, 234, 234), Dim = Color.FromArgb(140, 150, 152), Accent = Color.FromArgb(95, 179, 179), Field = Color.FromArgb(40, 47, 52);
    static readonly string[] Needles = { "Bar", "Taper", "Spear", "Arrow", "Line" };

    public Config c = Config.Load(); Renderer r = new Renderer(); Panel preview; Timer t = new Timer { Interval = 40 };
    DateTime start = DateTime.Now; bool loading;
    ComboBox presetBox; Label status; List<Action> pullers = new List<Action>();
    List<FlowLayoutPanel> pages = new List<FlowLayoutPanel>(); List<Button> tabBtns = new List<Button>();
    public Dictionary<string, Control> Map = new Dictionary<string, Control>();
    FlowLayoutPanel cur;

    public Settings()
    {
        Text = "Driftime"; ClientSize = new Size(1380, 800); MinimumSize = new Size(1100, 680); StartPosition = FormStartPosition.CenterScreen;
        BackColor = BgC; ForeColor = Fg; Font = new Font("Segoe UI", 9.5f);

        preview = new Panel { Dock = DockStyle.Fill, BackColor = Color.Black };
        typeof(Panel).GetProperty("DoubleBuffered", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(preview, true, null);
        preview.Paint += (s, e) => r.Draw(e.Graphics, preview.Width, preview.Height, c, (DateTime.Now - start).TotalSeconds, DateTime.Now, true);

        var right = new Panel { Dock = DockStyle.Right, Width = 540, BackColor = PanelC, Padding = new Padding(14, 10, 14, 10) };
        var content = new Panel { Dock = DockStyle.Fill };
        var footer = new Panel { Dock = DockStyle.Bottom, Height = 130 };
        var tabs = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 44, Padding = new Padding(0, 6, 0, 0) };
        var header = new Panel { Dock = DockStyle.Top, Height = 92 };
        right.Controls.Add(content); right.Controls.Add(footer); right.Controls.Add(tabs); right.Controls.Add(header);
        Controls.Add(preview); Controls.Add(right);

        // header: title + preset
        header.Controls.Add(new Label { Text = "Driftime", Font = new Font("Segoe UI Semibold", 16f), AutoSize = true, Left = 0, Top = 0, ForeColor = Fg });
        header.Controls.Add(new Label { Text = "Preset", Left = 0, Top = 52, AutoSize = true, ForeColor = Dim });
        presetBox = Combo_(header, 70, 48, 250, new List<string>(Config.PresetNames) { "Custom" }.ToArray());
        presetBox.SelectedIndexChanged += (s, e) => { if (loading || presetBox.Text == "Custom") return; LoadConfig(Config.FromPreset(presetBox.Text, c.S("OrigWall"))); status.Text = "Preset \"" + presetBox.Text + "\" loaded - press Save to keep it."; };

        // pages
        string[] names = { "Numbers", "Light", "Size", "Needles" };
        for (int i = 0; i < names.Length; i++)
        {
            int idx = i;
            var b = new Button { Text = names[i], Width = 118, Height = 32, FlatStyle = FlatStyle.Flat, Margin = new Padding(0, 0, 4, 0) };
            b.FlatAppearance.BorderSize = 0; b.Click += (s, e) => SelectTab(idx); tabs.Controls.Add(b); tabBtns.Add(b);
            var pg = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, Visible = false, Padding = new Padding(0, 8, 0, 0) };
            content.Controls.Add(pg); pages.Add(pg);
        }

        cur = pages[0];
        Pick("Font style", "Font", InstalledFonts()); Toggle("Bold", "Bold"); Toggle("Glow around numbers", "NumGlow");
        Slider("Number size", "NumSize", 40, 220); Colour("Number color", "NumColor");
        Slider("Floating speed (0 = still)", "FloatSpeed", 0, 500); Slider("Floating distance", "FloatAmount", 0, 400);
        cur = pages[1];
        Toggle("Background light on", "LightOn"); Colour("Light color", "LightColor"); Colour("Wall color", "BgColor"); Slider("Light size", "LightSize", 20, 300);
        cur = pages[2];
        Slider("Overall size", "ClockSize", 30, 220); Slider("Width", "ClockW", 30, 250); Slider("Height", "ClockH", 30, 250);
        cur = pages[3];
        Sub("Hour needle"); Pick("Style", "HStyle", Needles); Slider("Length", "HLen", 20, 100); Slider("Width", "HWid", 2, 100); Colour("Color", "HColor");
        Sub("Minute needle"); Pick("Style", "MStyle", Needles); Slider("Length", "MLen", 20, 110); Slider("Width", "MWid", 2, 100); Colour("Color", "MColor");
        Sub("Second needle (screensaver only)"); Toggle("Show seconds", "SOn"); Pick("Style", "SStyle", Needles); Slider("Length", "SLen", 20, 120); Slider("Width", "SWid", 1, 60); Colour("Color", "SColor");
        Sub("Centre"); Pick("Hub", "Hub", new[] { "Blob", "Dot", "None" });

        // footer
        var save = Btn_(footer, "Save", 0, 0, 140, true, () => { c.Save(); status.Text = "Saved. Everything picks this up automatically."; });
        Btn_(footer, "Save + set wallpaper now", 150, 0, 316, false, () => { c.Save(); Native.ApplyWallpaper(c); status.Text = "Saved and wallpaper updated (" + DateTime.Now.ToString("HH:mm") + ")."; });
        Btn_(footer, "Restore my old wallpaper", 0, 42, 233, false, () => { string o = c.S("OrigWall"); if (o != "" && File.Exists(o)) { Native.SetWallpaper(o); status.Text = "Your old wallpaper is back. (The minute updater will replace it again; turn that off in Task Scheduler if needed.)"; } else status.Text = "No old wallpaper recorded yet."; });
        Btn_(footer, "Reset to Default", 233, 42, 233, false, () => { LoadConfig(Config.FromPreset("Default", c.S("OrigWall"))); status.Text = "Reset - press Save to keep it."; });
        status = new Label { Left = 0, Top = 88, Width = 460, Height = 40, ForeColor = Dim };
        footer.Controls.Add(status);

        LoadConfig(c);
        SelectTab(0);
        t.Tick += (s, e) => preview.Invalidate(); t.Start();
        FormClosing += (s, e) => { try { c.Save(); } catch { } };
    }

    public void SelectTab(int i)
    {
        for (int k = 0; k < pages.Count; k++) { pages[k].Visible = k == i; tabBtns[k].BackColor = k == i ? Accent : Field; tabBtns[k].ForeColor = k == i ? Color.Black : Fg; }
    }
    public void LoadConfig(Config nc) { loading = true; c = nc; foreach (var p in pullers) p(); presetBox.Text = Array.IndexOf(Config.PresetNames, c.S("Preset")) >= 0 ? c.S("Preset") : "Custom"; loading = false; }
    void Touch() { if (loading) return; loading = true; presetBox.Text = "Custom"; c.Set("Preset", "Custom"); loading = false; }

    static string[] InstalledFonts() { var l = new List<string>(); foreach (var f in FontFamily.Families) l.Add(f.Name); return l.ToArray(); }

    ComboBox Combo_(Control parent, int x, int y, int w, string[] items)
    {
        var cb = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat, BackColor = Field, ForeColor = Fg, Left = x, Top = y, Width = w, MaxDropDownItems = 14 };
        cb.Items.AddRange(items); parent.Controls.Add(cb); return cb;
    }
    Button Btn_(Control parent, string text, int x, int y, int w, bool primary, Action a)
    {
        var b = new Button { Text = text, Left = x, Top = y, Width = w, Height = 34, FlatStyle = FlatStyle.Flat, BackColor = primary ? Accent : Field, ForeColor = primary ? Color.Black : Fg };
        b.FlatAppearance.BorderSize = 0; b.Click += (s, e) => a(); parent.Controls.Add(b); return b;
    }
    Panel Row(string label) { var p = new Panel { Width = 440, Height = 36, Margin = new Padding(0, 0, 0, 2) }; p.Controls.Add(new Label { Text = label, Left = 0, Top = 9, Width = 160, ForeColor = Fg }); cur.Controls.Add(p); return p; }
    void Sub(string s) { cur.Controls.Add(new Label { Text = s, Font = new Font("Segoe UI Semibold", 10f), ForeColor = Accent, AutoSize = true, Padding = new Padding(0, 12, 0, 2) }); }

    void Pick(string label, string key, string[] items)
    {
        var row = Row(label); var cb = Combo_(row, 165, 5, 270, items); Map[key] = cb;
        cb.SelectedIndexChanged += (s, e) => { if (loading) return; c.Set(key, cb.Text); Touch(); };
        pullers.Add(() => { cb.Text = c.S(key); if (cb.SelectedIndex < 0 && cb.Items.Count > 0) cb.SelectedIndex = 0; });
    }
    void Toggle(string label, string key)
    {
        var row = Row(label); var cb = new CheckBox { Left = 165, Top = 8, Width = 24, Height = 20 }; row.Controls.Add(cb); Map[key] = cb;
        cb.CheckedChanged += (s, e) => { if (loading) return; c.Set(key, cb.Checked ? "1" : "0"); Touch(); };
        pullers.Add(() => cb.Checked = c.B(key));
    }
    void Slider(string label, string key, int min, int max)
    {
        var row = Row(label);
        var tb = new TrackBar { Left = 160, Top = 3, Width = 220, Height = 30, Minimum = min, Maximum = max, TickStyle = TickStyle.None, AutoSize = false, BackColor = PanelC };
        var val = new Label { Left = 384, Top = 9, Width = 52, TextAlign = ContentAlignment.MiddleRight, ForeColor = Dim };
        row.Controls.Add(tb); row.Controls.Add(val); Map[key] = tb;
        tb.ValueChanged += (s, e) => { val.Text = tb.Value.ToString(); if (loading) return; c.SetD(key, tb.Value); Touch(); };
        pullers.Add(() => { int v = (int)Math.Round(c.D(key)); tb.Value = Math.Max(min, Math.Min(max, v)); val.Text = tb.Value.ToString(); });
    }
    void Colour(string label, string key)
    {
        var row = Row(label); var b = new Button { Left = 165, Top = 4, Width = 90, Height = 27, FlatStyle = FlatStyle.Flat }; b.FlatAppearance.BorderColor = Dim;
        var hex = new Label { Left = 262, Top = 9, Width = 90, ForeColor = Dim }; row.Controls.Add(b); row.Controls.Add(hex); Map[key] = b;
        b.Click += (s, e) => { using (var d = new ColorDialog { Color = c.C(key), FullOpen = true }) if (d.ShowDialog() == DialogResult.OK) SetColour(key, d.Color); };
        pullers.Add(() => { b.BackColor = c.C(key); hex.Text = "#" + c.S(key); });
    }
    public void SetColour(string key, Color col) { c.SetC(key, col); var b = (Button)Map[key]; b.BackColor = col; Touch(); foreach (var p in pullers) { } }

    // drives the UI like a user would; used by /ui
    public string SelfTest(string pngPath)
    {
        var sb = new StringBuilder(); Show(); Application.DoEvents();
        presetBox.SelectedItem = "Neon"; Application.DoEvents();
        sb.AppendLine("preset Neon -> NumColor=" + c.S("NumColor") + " HStyle=" + c.S("HStyle") + " MWid=" + c.S("MWid") + " slider MWid=" + ((TrackBar)Map["MWid"]).Value + " presetBox=" + presetBox.Text);
        ((TrackBar)Map["NumSize"]).Value = 150; Application.DoEvents();
        sb.AppendLine("slider NumSize 150 -> config NumSize=" + c.S("NumSize") + " preset label=" + presetBox.Text);
        ((ComboBox)Map["HStyle"]).SelectedItem = "Spear"; ((ComboBox)Map["MStyle"]).SelectedItem = "Arrow"; ((ComboBox)Map["SStyle"]).SelectedItem = "Bar"; Application.DoEvents();
        sb.AppendLine("needles -> H=" + c.S("HStyle") + " M=" + c.S("MStyle") + " S=" + c.S("SStyle"));
        ((CheckBox)Map["NumGlow"]).Checked = false; ((CheckBox)Map["SOn"]).Checked = false; Application.DoEvents();
        sb.AppendLine("toggles -> NumGlow=" + c.S("NumGlow") + " SOn=" + c.S("SOn"));
        SetColour("NumColor", Color.Orange); ((ComboBox)Map["Font"]).SelectedItem = "Georgia"; Application.DoEvents();
        sb.AppendLine("color/font -> NumColor=" + c.S("NumColor") + " Font=" + c.S("Font"));
        presetBox.SelectedItem = "Default"; Application.DoEvents();
        sb.AppendLine("preset Default restores -> NumSize=" + c.S("NumSize") + " NumGlow=" + c.S("NumGlow") + " SOn=" + c.S("SOn") + " Font=" + c.S("Font") + " sliderNumSize=" + ((TrackBar)Map["NumSize"]).Value);
        // screenshots of each tab
        var tiles = new List<Bitmap>();
        for (int i = 0; i < 4; i++) { SelectTab(i); Application.DoEvents(); var bm = new Bitmap(Width, Height); DrawToBitmap(bm, new Rectangle(0, 0, Width, Height)); tiles.Add(bm); }
        tiles[0].Save(pngPath.Replace(".png", "_numbers.png")); tiles[3].Save(pngPath.Replace(".png", "_needles.png"));
        Close(); return sb.ToString();
    }
}

static class Program
{
    [STAThread]
    static void Main(string[] args)
    {
        Native.SetProcessDPIAware();
        string a = args.Length > 0 ? args[0].ToLowerInvariant() : "/c";
        Application.EnableVisualStyles();
        if (a.StartsWith("/w")) { Native.ApplyWallpaper(Config.Load()); return; }
        if (a.StartsWith("/s")) { Application.Run(new Saver()); return; }
        if (a.StartsWith("/p")) return;
        if (a == "/t" && args.Length > 1) { ContactSheet(args[1]); return; }
        if (a == "/ui" && args.Length > 1) { var f = new Settings(); File.WriteAllText(args[1] + ".txt", f.SelfTest(args[1])); return; }
        Application.Run(new Settings());
    }

    // renders every preset + every needle style + size variants to one image, at a fixed time
    static void ContactSheet(string path)
    {
        var tiles = new List<KeyValuePair<string, Config>>();
        foreach (var p in Config.PresetNames) tiles.Add(new KeyValuePair<string, Config>("preset: " + p, Config.FromPreset(p, "")));
        foreach (var n in new[] { "Bar", "Taper", "Spear", "Arrow", "Line" })
        {
            var c = Config.FromPreset("Default", ""); c.Set("HStyle", n); c.Set("MStyle", n); c.Set("SStyle", n); c.Set("HWid", "30"); c.Set("MWid", "20");
            tiles.Add(new KeyValuePair<string, Config>("needles: " + n, c));
        }
        var big = Config.FromPreset("Default", ""); big.Set("ClockSize", "160"); big.Set("ClockW", "100"); big.Set("NumSize", "70"); tiles.Add(new KeyValuePair<string, Config>("size 160 / numbers 70", big));
        var wide = Config.FromPreset("Default", ""); wide.Set("ClockW", "180"); wide.Set("ClockH", "80"); wide.Set("Hub", "Dot"); tiles.Add(new KeyValuePair<string, Config>("wide 180x80 dot hub", wide));
        var fonts = Config.FromPreset("Default", ""); fonts.Set("Font", "Consolas"); fonts.Set("NumColor", "FFD27A"); fonts.Set("LightColor", "553311"); tiles.Add(new KeyValuePair<string, Config>("font Consolas, gold, orange light", fonts));
        var nolight = Config.FromPreset("Default", ""); nolight.Set("LightOn", "0"); nolight.Set("NumGlow", "0"); nolight.Set("Hub", "None"); tiles.Add(new KeyValuePair<string, Config>("no light/glow/hub", nolight));
        int tw = 640, th = 360, cols = 4, rows = (tiles.Count + cols - 1) / cols;
        var now = new DateTime(2026, 1, 1, 10, 10, 30);
        using (var sheet = new Bitmap(tw * cols, th * rows))
        using (var g = Graphics.FromImage(sheet))
        {
            g.Clear(Color.Black);
            for (int i = 0; i < tiles.Count; i++)
            {
                using (var tile = new Bitmap(tw, th))
                {
                    using (var tg = Graphics.FromImage(tile)) { new Renderer().Draw(tg, tw, th, tiles[i].Value, 3.0, now, true); tg.DrawString(tiles[i].Key, new Font("Segoe UI", 10f), Brushes.Yellow, 6, 4); }
                    g.DrawImage(tile, (i % cols) * tw, (i / cols) * th);
                }
            }
            sheet.Save(path);
        }
    }
}
