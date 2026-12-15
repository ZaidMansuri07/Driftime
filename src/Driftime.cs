// Driftime: a hand-drawn, marker-style analog clock screensaver for Windows.
//
//   Driftime.exe              settings window (live preview, presets)
//   Driftime.exe /s           run the screensaver (what Windows launches when you're idle)
//   Driftime.exe /c           settings (the screensaver "Settings" button)
//   Driftime.exe /install [m] install for this user (screensaver after m minutes idle, Start menu shortcut)
//   Driftime.exe /uninstall   remove it again
//   Driftime.exe /t out.png   self-test: contact sheet of presets, needles, sizes, colour modes
//   Driftime.exe /ui out.png  self-test: drives the settings window like a user
//   Driftime.exe /st out.txt  self-test: runs the screensaver briefly, checks fade in/out
//
// Written for the C# 5 compiler that ships with Windows (no NuGet, no SDK).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Media;
using System.Reflection;
using System.Text;
using System.Windows.Forms;
using Microsoft.Win32;

static class App { public const string Version = "1.2.1"; }

// ---------------------------------------------------------------- registry helpers
static class Sys
{
    const string Desk = @"Control Panel\Desktop";
    [System.Runtime.InteropServices.DllImport("user32", SetLastError = true)] static extern bool SystemParametersInfo(uint a, uint b, IntPtr c, uint d);
    // Windows only re-reads screensaver settings written to the registry after a sign-out, unless it is told. This is what the Control Panel does.
    public static void Notify()
    {
        try
        {
            string act = null; using (var k = Registry.CurrentUser.OpenSubKey(Desk)) act = k == null ? null : k.GetValue("ScreenSaveActive") as string;
            SystemParametersInfo(0x000F, (uint)(GetIdleMinutes() * 60), IntPtr.Zero, 3);   // SPI_SETSCREENSAVETIMEOUT
            SystemParametersInfo(0x0011, act == "1" ? 1u : 0u, IntPtr.Zero, 3);             // SPI_SETSCREENSAVEACTIVE
        }
        catch { }
    }
    public static int GetIdleMinutes()
    {
        try
        {
            using (var k = Registry.CurrentUser.OpenSubKey(Desk))
            {
                string v = k == null ? null : k.GetValue("ScreenSaveTimeOut") as string; int s;
                if (v != null && int.TryParse(v, out s) && s > 0) return Math.Max(1, s / 60);
            }
        }
        catch { }
        return 5;
    }
    public static void SetIdleMinutes(int m)
    {
        using (var k = Registry.CurrentUser.OpenSubKey(Desk, true))
        {
            k.SetValue("ScreenSaveTimeOut", (Math.Max(1, m) * 60).ToString(), RegistryValueKind.String);
        }
        Notify();
    }
    public static bool UseSaver()
    {
        try { using (var k = Registry.CurrentUser.OpenSubKey(Desk)) { string e = k.GetValue("SCRNSAVE.EXE") as string, a = k.GetValue("ScreenSaveActive") as string; return e != null && e.IndexOf("Driftime", StringComparison.OrdinalIgnoreCase) >= 0 && a == "1"; } } catch { return false; }
    }
    public static void SetUseSaver(bool on)
    {
        try
        {
            using (var k = Registry.CurrentUser.OpenSubKey(Desk, true))
            {
                if (on) { string scr = Path.Combine(Installer.Dir, "Driftime.scr"); if (!File.Exists(scr)) return; k.SetValue("SCRNSAVE.EXE", scr, RegistryValueKind.String); k.SetValue("ScreenSaveActive", "1", RegistryValueKind.String); }
                else { string e = k.GetValue("SCRNSAVE.EXE") as string; if (e != null && e.IndexOf("Driftime", StringComparison.OrdinalIgnoreCase) >= 0) k.SetValue("ScreenSaveActive", "0", RegistryValueKind.String); }
            }
            Notify();
        }
        catch { }
    }
    public static Color Accent()
    {
        try
        {
            using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\DWM"))
            {
                object o = k == null ? null : k.GetValue("AccentColor");
                if (o is int) { int v = (int)o; return Color.FromArgb(v & 0xFF, (v >> 8) & 0xFF, (v >> 16) & 0xFF); }
            }
        }
        catch { }
        return Color.FromArgb(0, 120, 215);
    }
}

// ---------------------------------------------------------------- config + presets
class Config
{
    // settings live next to the exe, so the screensaver and the settings window always agree
    public static readonly string Dir = AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\');
    public static readonly string File_ = Path.Combine(Dir, "config.ini");
    public Dictionary<string, string> V = new Dictionary<string, string>();

    // not part of a "look": presets never overwrite these
    public static readonly string[] SystemKeys = { "Preset", "SoundOn", "SoundVol", "Fade", "IdleMin", "UseSaver", "SaverMode", "Online", "LOffset", "WidgetOn", "WidgetStart", "WidgetAuto", "WidgetSize", "WidgetOpacity", "WidgetX", "WidgetY", "WidgetLock" };
    static readonly string[][] Defaults = {
        new[]{"Font","Ink Free"}, new[]{"Bold","1"}, new[]{"NumSize","100"}, new[]{"NumColor","E9EEEE"}, new[]{"NumGlow","1"},
        new[]{"BgColor","071416"}, new[]{"LightColor","224648"}, new[]{"LightSize","110"}, new[]{"LightOn","1"}, new[]{"LightMode","Fixed"},
        new[]{"FloatSpeed","100"}, new[]{"FloatAmount","100"},
        new[]{"ClockSize","112"}, new[]{"ClockW","125"}, new[]{"ClockH","100"},
        new[]{"HStyle","Bar"},   new[]{"HLen","58"}, new[]{"HWid","36"}, new[]{"HColor","E9EEEE"},
        new[]{"MStyle","Taper"}, new[]{"MLen","80"}, new[]{"MWid","14"}, new[]{"MColor","E9EEEE"},
        new[]{"SOn","1"}, new[]{"SStyle","Line"}, new[]{"SLen","92"}, new[]{"SWid","4"}, new[]{"SColor","E9EEEE"},
        new[]{"Hub","Blob"},
        new[]{"ShowDate","Off"}, new[]{"DateSize","100"}, new[]{"DateColor","E9EEEE"},
        new[]{"SoundOn","0"}, new[]{"SoundVol","30"}, new[]{"Fade","1"}, new[]{"IdleMin","5"}, new[]{"Preset","Default"},
        new[]{"UseSaver","1"}, new[]{"SaverMode","Lyrics view"}, new[]{"Online","1"}, new[]{"LOffset","0"},
        new[]{"LShowLyrics","1"}, new[]{"LShowCover","1"}, new[]{"LShowTitle","1"}, new[]{"LShowWriter","1"}, new[]{"LShowOther","1"}, new[]{"LShowBar","1"},
        new[]{"LSide","Left"}, new[]{"LSize","46"}, new[]{"Motif","Auto"}, new[]{"LColors","Cover"}, new[]{"LAccent","FF9A5A"},
        new[]{"WidgetOn","0"}, new[]{"WidgetStart","0"}, new[]{"WidgetAuto","1"}, new[]{"WidgetSize","Medium"}, new[]{"WidgetOpacity","92"}, new[]{"WidgetX","-1"}, new[]{"WidgetY","-1"}, new[]{"WidgetLock","0"}
    };
    public static readonly string[] PresetNames = { "Default", "Midnight", "Warm Stage", "Neon", "Chalkboard", "Paper", "Still", "Pure Black" };
    public Config() { foreach (var d in Defaults) V[d[0]] = d[1]; }

    public static bool IsBuiltin(string n) { return Array.IndexOf(PresetNames, n) >= 0; }

    public static Config FromPreset(string name, Config keep)
    {
        var c = new Config();
        if (keep != null) foreach (var k in SystemKeys) if (keep.V.ContainsKey(k)) c.V[k] = keep.V[k];
        c.Set("Preset", name);
        Action<string[]> o = kv => { for (int i = 0; i + 1 < kv.Length; i += 2) c.Set(kv[i], kv[i + 1]); };
        switch (name)
        {
            case "Midnight": o(new[]{"BgColor","05070F","LightColor","1B2F5A","NumColor","CFE0FF","HColor","CFE0FF","MColor","CFE0FF","SColor","6EA8FF","DateColor","CFE0FF","HStyle","Spear","MStyle","Spear","HWid","30","MWid","24","Font","Segoe Print","Bold","0"}); break;
            case "Warm Stage": o(new[]{"BgColor","120A05","LightColor","6A3E14","NumColor","FFE2B8","HColor","FFE2B8","MColor","FFE2B8","SColor","FF9A4D","DateColor","FFE2B8","HStyle","Arrow","MStyle","Arrow","HWid","26","MWid","20"}); break;
            case "Neon": o(new[]{"BgColor","06020C","LightColor","3A0F5A","NumColor","5FF6FF","HColor","FF4FD8","MColor","FF4FD8","SColor","5FF6FF","DateColor","5FF6FF","HStyle","Bar","MStyle","Line","MWid","9","SStyle","Line","FloatSpeed","180","FloatAmount","130"}); break;
            case "Chalkboard": o(new[]{"BgColor","0D1F17","LightColor","23553B","NumColor","F3F3E8","HColor","F3F3E8","MColor","F3F3E8","SColor","F3F3E8","DateColor","F3F3E8","Font","Segoe Print","Bold","0","HStyle","Taper","FloatSpeed","40","FloatAmount","60"}); break;
            case "Paper": o(new[]{"BgColor","EFE9DC","LightOn","0","NumColor","1A1A1A","NumGlow","0","HColor","1A1A1A","MColor","1A1A1A","SColor","C0392B","DateColor","1A1A1A","Font","Georgia","Bold","0","HStyle","Taper","MStyle","Taper","Hub","Dot","FloatSpeed","0","FloatAmount","0"}); break;
            case "Still": o(new[]{"FloatSpeed","0","FloatAmount","0"}); break;
            case "Pure Black": o(new[]{"BgColor","000000","LightOn","0"}); break;
            default:
                var d = UserPresets.Get(name);
                if (d != null) foreach (var kv in d) if (Array.IndexOf(SystemKeys, kv.Key) < 0 && c.V.ContainsKey(kv.Key)) c.V[kv.Key] = kv.Value;
                break;
        }
        return c;
    }
    public static Config Load()
    {
        var c = new Config();
        try { foreach (var line in File.ReadAllLines(File_)) { int i = line.IndexOf('='); if (i > 0) { string k = line.Substring(0, i).Trim(); if (c.V.ContainsKey(k)) c.V[k] = line.Substring(i + 1).Trim(); } } } catch { }
        c.V["IdleMin"] = Sys.GetIdleMinutes().ToString();      // Windows is the source of truth for the idle time
        c.V["UseSaver"] = Sys.UseSaver() ? "1" : "0";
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

// user-saved presets: presets.ini next to the exe, [name] sections of key=value
static class UserPresets
{
    static string PathF { get { return Path.Combine(Config.Dir, "presets.ini"); } }
    static List<KeyValuePair<string, Dictionary<string, string>>> Read()
    {
        var l = new List<KeyValuePair<string, Dictionary<string, string>>>();
        try
        {
            Dictionary<string, string> cur = null;
            foreach (var raw in File.ReadAllLines(PathF))
            {
                string line = raw.Trim();
                if (line.StartsWith("[") && line.EndsWith("]")) { cur = new Dictionary<string, string>(); l.Add(new KeyValuePair<string, Dictionary<string, string>>(line.Substring(1, line.Length - 2), cur)); }
                else { int i = line.IndexOf('='); if (cur != null && i > 0) cur[line.Substring(0, i).Trim()] = line.Substring(i + 1).Trim(); }
            }
        }
        catch { }
        return l;
    }
    static void Write(List<KeyValuePair<string, Dictionary<string, string>>> l)
    {
        var sb = new StringBuilder();
        foreach (var p in l) { sb.AppendLine("[" + p.Key + "]"); foreach (var kv in p.Value) sb.AppendLine(kv.Key + "=" + kv.Value); sb.AppendLine(); }
        File.WriteAllText(PathF, sb.ToString());
    }
    public static List<string> Names() { var n = new List<string>(); foreach (var p in Read()) n.Add(p.Key); return n; }
    public static Dictionary<string, string> Get(string name) { foreach (var p in Read()) if (p.Key == name) return p.Value; return null; }
    public static string Clean(string name)
    {
        var sb = new StringBuilder();
        foreach (char ch in (name ?? "").Trim()) if ("[]=\r\n".IndexOf(ch) < 0) sb.Append(ch);
        string s = sb.ToString().Trim(); return s.Length > 30 ? s.Substring(0, 30).Trim() : s;
    }
    public static void Save(string name, Config c)
    {
        var l = Read(); l.RemoveAll(p => p.Key == name);
        var d = new Dictionary<string, string>();
        foreach (var kv in c.V) if (Array.IndexOf(Config.SystemKeys, kv.Key) < 0) d[kv.Key] = kv.Value;
        l.Add(new KeyValuePair<string, Dictionary<string, string>>(name, d)); Write(l);
    }
    public static void Delete(string name) { var l = Read(); l.RemoveAll(p => p.Key == name); Write(l); }
}

// ---------------------------------------------------------------- colour modes for the background light
static class Looks
{
    static readonly double[] H = { 0, 5, 7, 10, 14, 17.5, 19, 21, 24 };
    static readonly Color[] K = {
        Color.FromArgb(0x1B,0x2F,0x5A), Color.FromArgb(0x1B,0x2F,0x5A), Color.FromArgb(0x6A,0x3E,0x14), Color.FromArgb(0x22,0x46,0x48),
        Color.FromArgb(0x1F,0x4A,0x5A), Color.FromArgb(0x6A,0x3E,0x14), Color.FromArgb(0x6A,0x2A,0x18), Color.FromArgb(0x3A,0x1F,0x5A), Color.FromArgb(0x1B,0x2F,0x5A) };
    public static readonly string[] Modes = { "Fixed", "Windows accent", "Time of day" };

    public static Color Lerp(Color a, Color b, double t)
    {
        t = Math.Max(0, Math.Min(1, t));
        return Color.FromArgb((int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));
    }
    public static Color Light(Config c, DateTime now)
    {
        switch (c.S("LightMode"))
        {
            case "Windows accent": return Lerp(c.C("BgColor"), Sys.Accent(), 0.38);
            case "Time of day":
                double h = now.Hour + now.Minute / 60.0;
                for (int i = 0; i < H.Length - 1; i++) if (h <= H[i + 1]) return Lerp(K[i], K[i + 1], (h - H[i]) / (H[i + 1] - H[i]));
                return K[K.Length - 1];
        }
        return c.C("LightColor");
    }
}

// ---------------------------------------------------------------- soft tick sound
static class Tick
{
    public static byte[] Wav(int vol)
    {
        int sr = 22050, n = sr * 25 / 1000, dataLen = n * 2;
        var ms = new MemoryStream(); var bw = new BinaryWriter(ms);
        bw.Write(Encoding.ASCII.GetBytes("RIFF")); bw.Write(36 + dataLen); bw.Write(Encoding.ASCII.GetBytes("WAVE"));
        bw.Write(Encoding.ASCII.GetBytes("fmt ")); bw.Write(16); bw.Write((short)1); bw.Write((short)1); bw.Write(sr); bw.Write(sr * 2); bw.Write((short)2); bw.Write((short)16);
        bw.Write(Encoding.ASCII.GetBytes("data")); bw.Write(dataLen);
        var rnd = new Random(3); double amp = Math.Max(0, Math.Min(100, vol)) / 100.0 * 0.30 * 32767;
        for (int i = 0; i < n; i++)
        {
            double t = i / (double)sr, env = Math.Exp(-t * 180);
            double s = (Math.Sin(2 * Math.PI * 1500 * t) * 0.7 + (rnd.NextDouble() * 2 - 1) * 0.3) * env;
            bw.Write((short)(s * amp));
        }
        bw.Flush(); return ms.ToArray();
    }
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

    public static string FamName(Config c)
    {
        foreach (var f in FontFamily.Families) if (f.Name == c.S("Font")) return f.Name;
        return "Segoe Print";
    }
    void EnsurePaths(Config c, float U)
    {
        string key = c.S("Font") + c.S("Bold") + c.S("NumSize") + (int)U;
        if (key == cacheKey) return;
        cacheKey = key;
        using (var ff = new FontFamily(FamName(c)))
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

    void DrawDate(Graphics g, int w, int h, float U, Config c, DateTime now)
    {
        string pos = c.S("ShowDate"); if (pos == "Off") return;
        float sz = U * .075f * (float)(c.D("DateSize") / 100.0), mx = U * .06f, top = h * .05f, bottom = h * .06f;
        using (var ff = new FontFamily(FamName(c)))
        using (var gp = new GraphicsPath())
        using (var sf = new StringFormat { Alignment = pos.EndsWith("left") ? StringAlignment.Near : StringAlignment.Far, LineAlignment = pos.StartsWith("Top") ? StringAlignment.Near : StringAlignment.Far })
        {
            int style = c.B("Bold") && ff.IsStyleAvailable(FontStyle.Bold) ? (int)FontStyle.Bold : 0;
            gp.AddString(now.ToString("ddd d", CultureInfo.InvariantCulture), ff, style, sz, new RectangleF(mx, top, w - 2 * mx, h - top - bottom), sf);
            Color col = c.C("DateColor");
            using (var br = new SolidBrush(col))
            using (var pen = new Pen(col, sz * .06f) { LineJoin = LineJoin.Round })
            using (var glow = new Pen(Color.FromArgb(40, col), sz * .14f) { LineJoin = LineJoin.Round })
            {
                if (c.B("NumGlow")) g.DrawPath(glow, gp);
                g.DrawPath(pen, gp); g.FillPath(br, gp);
            }
        }
    }

    public void Draw(Graphics g, int w, int h, Config c, double t, DateTime now, bool showSeconds)
    {
        var st0 = g.Save();
        g.SmoothingMode = SmoothingMode.AntiAlias; g.InterpolationMode = InterpolationMode.Bilinear;
        float U = Math.Min(h, w * .72f), cx = w / 2f, cy = h * .47f;
        float R = U * .36f * (float)(c.D("ClockSize") / 100.0);
        using (var bgb = new SolidBrush(c.C("BgColor"))) g.FillRectangle(bgb, 0, 0, w, h);
        if (c.B("LightOn"))
        {
            float rr = R * 2.1f * (float)(c.D("LightSize") / 100.0);
            using (var path = new GraphicsPath())
            {
                path.AddEllipse(cx - rr, cy - rr, rr * 2, rr * 2);
                using (var pg = new PathGradientBrush(path) { CenterPoint = new PointF(cx, cy), CenterColor = Looks.Light(c, now), SurroundColors = new[] { c.C("BgColor") } })
                    g.FillPath(pg, path);
            }
        }
        DrawDate(g, w, h, U, c, now);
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
        g.Restore(st0);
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

// ---------------------------------------------------------------- screensaver (one form per monitor, fade in/out, optional tick)
class Saver : Form
{
    public static bool Quitting, IgnoreInput; static DateTime quitAt; static int lastSec = -1;
    Config c; Renderer r = new Renderer(); Timer t = new Timer { Interval = 40 };
    DateTime start; Point? first; bool primary; SoundPlayer snd; bool done, autoMode; LyricsRenderer lr = new LyricsRenderer(); Stopwatch sw = Stopwatch.StartNew(); double lastT;
    bool LyricsNow() { if (!autoMode) return false; var s = Hub.Current; return s != null && s.T.Playing; }

    public static void RequestQuit() { if (!Quitting) { Quitting = true; quitAt = DateTime.Now; } }

    public Saver(Screen s, bool primary, Config cfg, DateTime start)
    {
        this.c = cfg; this.primary = primary; this.start = start; autoMode = cfg.S("SaverMode") != "Clock";
        FormBorderStyle = FormBorderStyle.None; StartPosition = FormStartPosition.Manual; Bounds = s.Bounds; TopMost = true;
        DoubleBuffered = true; BackColor = Color.Black; ShowInTaskbar = false;
        if (c.B("Fade")) Opacity = 0;
        if (primary && c.B("SoundOn")) { try { snd = new SoundPlayer(new MemoryStream(Tick.Wav((int)c.D("SoundVol")))); snd.Load(); } catch { snd = null; } }
        Cursor.Hide();
        t.Tick += (o, e) => OnTick(); t.Start();
        KeyDown += (o, e) => { if (!IgnoreInput) RequestQuit(); }; MouseDown += (o, e) => { if (!IgnoreInput) RequestQuit(); };
        MouseMove += (o, e) => { if (IgnoreInput) return; var p = Cursor.Position; if (first == null) first = p; else if (Math.Abs(p.X - first.Value.X) + Math.Abs(p.Y - first.Value.Y) > 12) RequestQuit(); };
        FormClosed += (o, e) => { t.Stop(); Cursor.Show(); };
    }
    void OnTick()
    {
        if (done) return;
        if (c.B("Fade"))
        {
            double o = Math.Min(1.0, (DateTime.Now - start).TotalMilliseconds / 900.0);
            if (Quitting) o = Math.Min(o, 1.0 - (DateTime.Now - quitAt).TotalMilliseconds / 450.0);
            if (o <= 0 && Quitting) { done = true; Close(); return; }
            Opacity = Math.Max(0.0, Math.Min(1.0, o));
        }
        else if (Quitting) { done = true; Close(); return; }
        if (snd != null && !Quitting && !LyricsNow()) { int sec = DateTime.Now.Second; if (sec != lastSec) { lastSec = sec; try { snd.Play(); } catch { } } }
        Invalidate();
    }
    protected override void OnPaintBackground(PaintEventArgs e) { }
    protected override void OnPaint(PaintEventArgs e)
    {
        double now = sw.Elapsed.TotalSeconds, dt = Math.Min(.2, now - lastT); lastT = now;
        if (LyricsNow()) lr.Draw(e.Graphics, ClientSize.Width, ClientSize.Height, c, Hub.Current, dt);
        else r.Draw(e.Graphics, ClientSize.Width, ClientSize.Height, c, (DateTime.Now - start).TotalSeconds, DateTime.Now, true);
    }

    public static List<Saver> CreateAll()
    {
        Quitting = false; lastSec = -1;
        var c = Config.Load(); var start = DateTime.Now; var l = new List<Saver>();
        if (c.S("SaverMode") != "Clock") { try { Hub.PollOnce(); } catch { } Hub.Start(); }
        foreach (var s in Screen.AllScreens) l.Add(new Saver(s, s.Primary, c, start));
        return l;
    }
}
class MultiContext : ApplicationContext
{
    int n;
    public MultiContext(List<Saver> forms) { n = forms.Count; foreach (var f in forms) { f.FormClosed += (o, e) => { if (--n == 0) ExitThread(); }; f.Show(); } }
}

// ---------------------------------------------------------------- start / stop the widget process
static class WidgetCtl
{
    public static void Apply(Config c)
    {
        bool on = c.B("WidgetOn"), running = Widget.IsRunning();
        if (on && !running) { try { Process.Start(Application.ExecutablePath, "/widget"); } catch { } }
        else if (on) Widget.Signal(Widget.ReloadEvent);
        else if (running) Widget.Signal(Widget.QuitEvent);
        SetStartup(c.B("WidgetStart"), Application.ExecutablePath);
    }
    public static void SetStartup(bool on, string exe)
    {
        try
        {
            using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", true))
            { if (on) k.SetValue("Driftime Widget", "\"" + exe + "\" /widget"); else k.DeleteValue("Driftime Widget", false); }
        }
        catch { }
    }
}

// ---------------------------------------------------------------- install / uninstall (the exe installs itself)
static class Installer
{
    public static string Dir { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Driftime"); } }
    static string Lnk { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "Driftime.lnk"); } }
    const string Desk = @"Control Panel\Desktop";

    static void KillOthers()
    {
        int me = Process.GetCurrentProcess().Id;
        foreach (var p in Process.GetProcessesByName("Driftime")) if (p.Id != me) { try { p.Kill(); p.WaitForExit(3000); } catch { } }
    }
    static void RemoveLegacyTask()   // v1.0 had a wallpaper task; make sure it is gone
    {
        try { var p = Process.Start(new ProcessStartInfo("schtasks.exe", "/Delete /TN \"Driftime Wallpaper\" /F") { CreateNoWindow = true, UseShellExecute = false }); p.WaitForExit(5000); } catch { }
    }
    static void PatchIni(string path, params string[] kv)
    {
        var d = new Dictionary<string, string>(); var order = new List<string>();
        try { foreach (var ln in File.ReadAllLines(path)) { int i = ln.IndexOf('='); if (i > 0) { string k = ln.Substring(0, i).Trim(); if (!d.ContainsKey(k)) order.Add(k); d[k] = ln.Substring(i + 1).Trim(); } } } catch { }
        for (int i = 0; i + 1 < kv.Length; i += 2) { if (!d.ContainsKey(kv[i])) order.Add(kv[i]); d[kv[i]] = kv[i + 1]; }
        var sb = new StringBuilder(); foreach (var k in order) sb.AppendLine(k + "=" + d[k]); File.WriteAllText(path, sb.ToString());
    }
    public static int Install(int idleMinutes, bool saver, bool widget)
    {
        string exe = Application.ExecutablePath, dir = Dir, target = Path.Combine(dir, "Driftime.exe"), scr = Path.Combine(dir, "Driftime.scr");
        Directory.CreateDirectory(dir); KillOthers(); RemoveLegacyTask();
        if (!string.Equals(Path.GetFullPath(exe), Path.GetFullPath(target), StringComparison.OrdinalIgnoreCase)) File.Copy(exe, target, true);
        File.Copy(target, scr, true);                       // screensavers must use the .scr extension
        if (saver) using (var k = Registry.CurrentUser.OpenSubKey(Desk, true))
        {
            k.SetValue("SCRNSAVE.EXE", scr, RegistryValueKind.String);
            k.SetValue("ScreenSaveActive", "1", RegistryValueKind.String);
            if (idleMinutes > 0) k.SetValue("ScreenSaveTimeOut", (idleMinutes * 60).ToString(), RegistryValueKind.String);
            else if (!(k.GetValue("ScreenSaveTimeOut") is string)) k.SetValue("ScreenSaveTimeOut", "300", RegistryValueKind.String);
        }
        if (saver) Sys.Notify();
        try
        {
            var t = Type.GetTypeFromProgID("WScript.Shell"); object sh = Activator.CreateInstance(t);
            object l = t.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, sh, new object[] { Lnk });
            Type lt = l.GetType();
            lt.InvokeMember("TargetPath", BindingFlags.SetProperty, null, l, new object[] { target });
            lt.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, l, new object[] { dir });
            lt.InvokeMember("Description", BindingFlags.SetProperty, null, l, new object[] { "Driftime settings" });
            lt.InvokeMember("Save", BindingFlags.InvokeMethod, null, l, null);
        }
        catch { }
        string ini = Path.Combine(dir, "config.ini");
        if (widget) { try { PatchIni(ini, "WidgetOn", "1", "WidgetStart", "1"); } catch { } }
        if (!saver) { try { PatchIni(ini, "UseSaver", "0"); } catch { } }
        bool wOn = false; try { foreach (var ln in File.ReadAllLines(ini)) if (ln.Trim() == "WidgetOn=1") wOn = true; } catch { }
        if (wOn) { WidgetCtl.SetStartup(true, target); try { Process.Start(target, "/widget"); } catch { } }
        Console_("Installed to " + dir + (saver ? " - screensaver after " + Sys.GetIdleMinutes() + " min idle." : ".") + (wOn ? " Widget started." : ""));
        return 0;
    }
    public static int Uninstall(bool keepFiles)
    {
        Widget.Signal(Widget.QuitEvent); KillOthers(); RemoveLegacyTask(); WidgetCtl.SetStartup(false, null);
        try { using (var k = Registry.CurrentUser.OpenSubKey(Desk, true)) { string cur = k.GetValue("SCRNSAVE.EXE") as string; if (cur != null && cur.StartsWith(Dir, StringComparison.OrdinalIgnoreCase)) k.DeleteValue("SCRNSAVE.EXE", false); } } catch { }
        Sys.Notify(); try { File.Delete(Lnk); } catch { }
        if (!keepFiles && Directory.Exists(Dir))
        {
            try { Directory.Delete(Dir, true); }
            catch   // we are probably running from inside it: delete once we have exited
            { try { Process.Start(new ProcessStartInfo("cmd.exe", "/c timeout /t 3 /nobreak >nul & rmdir /s /q \"" + Dir + "\"") { CreateNoWindow = true, UseShellExecute = false }); } catch { } }
        }
        Console_("Driftime uninstalled.");
        return 0;
    }
    public static bool Quiet;
    static void Console_(string s) { if (Quiet) return; try { MessageBox.Show(s, "Driftime"); } catch { } }
}

// ---------------------------------------------------------------- settings UI
class Settings : Form
{
    static readonly Color BgC = Color.FromArgb(20, 24, 27), PanelC = Color.FromArgb(28, 33, 37), Fg = Color.FromArgb(230, 234, 234), Dim = Color.FromArgb(140, 150, 152), Accent = Color.FromArgb(95, 179, 179), Field = Color.FromArgb(40, 47, 52);
    static readonly string[] Needles = { "Bar", "Taper", "Spear", "Arrow", "Line" };
    static readonly string[] Corners = { "Off", "Top left", "Top right", "Bottom left", "Bottom right" };

    public Config c = Config.Load(); Renderer r = new Renderer(); Panel preview; Timer t = new Timer { Interval = 40 };
    DateTime start = DateTime.Now, lastPaint = DateTime.Now; bool loading; int previewMode; LyricsRenderer lrP = new LyricsRenderer(), lrW = new LyricsRenderer(); Song demo = Hub.Demo();
    ComboBox presetBox; Button delBtn; Label status; List<Action> pullers = new List<Action>();
    List<FlowLayoutPanel> pages = new List<FlowLayoutPanel>(); List<Button> tabBtns = new List<Button>();
    public Dictionary<string, Control> Map = new Dictionary<string, Control>();
    FlowLayoutPanel cur;

    public Settings()
    {
        Text = "Driftime " + App.Version; ClientSize = new Size(1380, 800); MinimumSize = new Size(1100, 680); StartPosition = FormStartPosition.CenterScreen;
        BackColor = BgC; ForeColor = Fg; Font = new Font("Segoe UI", 9.5f);

        preview = new Panel { Dock = DockStyle.Fill, BackColor = Color.Black };
        typeof(Panel).GetProperty("DoubleBuffered", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(preview, true, null);
        preview.Paint += (s, e) =>
        {
            double dt = Math.Min(.2, (DateTime.Now - lastPaint).TotalSeconds); lastPaint = DateTime.Now;
            if (previewMode == 0) { r.Draw(e.Graphics, preview.Width, preview.Height, c, (DateTime.Now - start).TotalSeconds, DateTime.Now, true); return; }
            Song sg = Environment.GetEnvironmentVariable("DRIFTIME_DEMO") == "1" ? null : Hub.Current; bool real = sg != null; if (!real) sg = demo;
            if (previewMode == 1) lrP.Draw(e.Graphics, preview.Width, preview.Height, c, sg, dt);
            else
            {
                var g = e.Graphics; using (var b = new System.Drawing.Drawing2D.LinearGradientBrush(preview.ClientRectangle, Color.FromArgb(96, 112, 140), Color.FromArgb(200, 210, 226), 45f)) g.FillRectangle(b, preview.ClientRectangle);
                Size ws = Widget.SizeFor(c.S("WidgetSize")); var st = g.Save(); g.TranslateTransform((preview.Width - ws.Width) / 2, (preview.Height - ws.Height) / 2);
                lrW.DrawWidget(g, ws.Width, ws.Height, c, sg, dt); g.Restore(st);
            }
            if (!real) using (var f = new Font("Segoe UI", 10f)) using (var b = new SolidBrush(Color.FromArgb(190, 255, 255, 255))) e.Graphics.DrawString("Preview with a demo song (nothing is playing). Real songs show here when music plays.", f, b, 12, preview.Height - 28);
        };

        var right = new Panel { Dock = DockStyle.Right, Width = 600, BackColor = PanelC, Padding = new Padding(14, 10, 14, 10) };
        var content = new Panel { Dock = DockStyle.Fill };
        var footer = new Panel { Dock = DockStyle.Bottom, Height = 120 };
        var tabs = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 44, Padding = new Padding(0, 6, 0, 0) };
        var header = new Panel { Dock = DockStyle.Top, Height = 92 };
        right.Controls.Add(content); right.Controls.Add(footer); right.Controls.Add(tabs); right.Controls.Add(header);
        Controls.Add(preview); Controls.Add(right);

        header.Controls.Add(new Label { Text = "Driftime", Font = new Font("Segoe UI Semibold", 16f), AutoSize = true, Left = 0, Top = 0, ForeColor = Fg });
        header.Controls.Add(new Label { Text = "Preset", Left = 0, Top = 54, AutoSize = true, ForeColor = Dim });
        presetBox = Combo_(header, 62, 50, 215, new string[0]);
        presetBox.SelectedIndexChanged += (s, e) => { if (loading || presetBox.Text == "Custom") return; LoadConfig(Config.FromPreset(presetBox.Text, c)); status.Text = "Preset \"" + presetBox.Text + "\" loaded - press Save to keep it."; };
        Btn_(header, "Save as...", 285, 49, 100, false, () => SavePresetDialog());
        delBtn = Btn_(header, "Delete", 391, 49, 80, false, () => DeletePreset());

        string[] names = { "Numbers", "Light", "Size", "Needles", "Extras", "Lyrics", "Widget", "System" };
        for (int i = 0; i < names.Length; i++)
        {
            int idx = i;
            var b = new Button { Text = names[i], Width = 68, Height = 32, FlatStyle = FlatStyle.Flat, Margin = new Padding(0, 0, 2, 0), Font = new Font("Segoe UI", 8.75f) };
            b.FlatAppearance.BorderSize = 0; b.Click += (s, e) => SelectTab(idx); tabs.Controls.Add(b); tabBtns.Add(b);
            var pg = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, Visible = false, Padding = new Padding(0, 8, 0, 0) };
            content.Controls.Add(pg); pages.Add(pg);
        }

        cur = pages[0];
        Pick("Font style", "Font", InstalledFonts()); Toggle("Bold", "Bold"); Toggle("Glow around numbers", "NumGlow");
        Slider("Number size", "NumSize", 40, 220); Colour("Number color", "NumColor");
        Slider("Floating speed (0 = still)", "FloatSpeed", 0, 500); Slider("Floating distance", "FloatAmount", 0, 400);
        cur = pages[1];
        Toggle("Background light on", "LightOn"); Pick("Light color from", "LightMode", Looks.Modes);
        Note("Fixed uses the colour below. Windows accent follows your Windows colour. Time of day drifts warm at dawn and dusk, cool at midday and night.");
        Colour("Light color (Fixed)", "LightColor"); Colour("Wall color", "BgColor"); Slider("Light size", "LightSize", 20, 300);
        cur = pages[2];
        Slider("Overall size", "ClockSize", 30, 220); Slider("Width", "ClockW", 30, 250); Slider("Height", "ClockH", 30, 250);
        cur = pages[3];
        Sub("Hour needle"); Pick("Style", "HStyle", Needles); Slider("Length", "HLen", 20, 100); Slider("Width", "HWid", 2, 100); Colour("Color", "HColor");
        Sub("Minute needle"); Pick("Style", "MStyle", Needles); Slider("Length", "MLen", 20, 110); Slider("Width", "MWid", 2, 100); Colour("Color", "MColor");
        Sub("Second needle"); Toggle("Show seconds", "SOn"); Pick("Style", "SStyle", Needles); Slider("Length", "SLen", 20, 120); Slider("Width", "SWid", 1, 60); Colour("Color", "SColor");
        Sub("Centre"); Pick("Hub", "Hub", new[] { "Blob", "Dot", "None" });
        cur = pages[4];
        Sub("Date"); Pick("Show date in a corner", "ShowDate", Corners); Slider("Date size", "DateSize", 40, 250); Colour("Date color", "DateColor");
        Sub("Sound"); Toggle("Soft tick every second", "SoundOn"); Slider("Tick volume", "SoundVol", 5, 100);
        Sub("Fade"); Toggle("Fade in and out", "Fade");
        cur = pages[5];
        Pick("When music plays, show", "SaverMode", new[] { "Lyrics view", "Clock" });
        Note("Screensaver only. With no music playing you always get the clock. The same lyrics view feeds the widget.");
        Sub("Show"); Toggle("Lyrics", "LShowLyrics"); Toggle("Album cover", "LShowCover"); Toggle("Title and artist", "LShowTitle"); Toggle("Written by", "LShowWriter"); Toggle("Producer and year", "LShowOther"); Toggle("Progress bar", "LShowBar");
        Sub("Layout"); Pick("Lyrics side", "LSide", new[] { "Left", "Right", "Center" }); Slider("Lyrics size", "LSize", 20, 80); Slider("Timing (ms, + = later)", "LOffset", -3000, 3000);
        Sub("Theme"); Pick("Motif", "Motif", new[] { "Auto", "petals", "rain", "stars", "embers", "snow", "dust", "none" }); Pick("Colors from", "LColors", new[] { "Cover", "Own" }); Colour("Own color", "LAccent");
        Note("Auto picks falling petals, rain, stars, embers or snow from the song title and lyrics, and colours from the album cover.");
        Sub("Online lookups"); Toggle("Look up lyrics and credits", "Online");
        Note("Sends only the artist, title and length to lrclib.net (lyrics) and musicbrainz.org (credits), both free with no account. Results are cached next to the exe. Turn off to use cached lyrics only.");
        cur = pages[6];
        Toggle("Show the widget", "WidgetOn"); Toggle("Start with Windows", "WidgetStart"); Toggle("Hide when nothing plays", "WidgetAuto");
        Pick("Size", "WidgetSize", new[] { "Small", "Medium", "Large" }); Slider("Opacity", "WidgetOpacity", 30, 100); Toggle("Lock position", "WidgetLock");
        Note("A small always-on-top card with the cover, song and current lyric line. Drag it to move it; right-click for options. It uses the Show settings on the Lyrics tab. It is its own process (about 40 MB while it runs) and works without the screensaver.");
        cur = pages[7];
        Sub("Screensaver"); Toggle("Use Driftime as my screensaver", "UseSaver"); Slider("Minutes with no keyboard or mouse", "IdleMin", 1, 30);
        Note("This is Windows' own screensaver wait time. It is applied when you press Save. Keep your display-off and sleep timers (Settings > System > Power) longer than this, or the screen turns off first.");

        Btn_(footer, "Save", 0, 0, 120, true, () => { SaveAll(); status.Text = "Saved. The screensaver uses this the next time it starts."; });
        Btn_(footer, "Preview screensaver", 128, 0, 190, false, () => { SaveAll(); try { Process.Start(Application.ExecutablePath, "/s"); } catch { } status.Text = "Saved and started. Click or move the mouse to come back."; });
        Btn_(footer, "Reset to Default", 326, 0, 140, false, () => { LoadConfig(Config.FromPreset("Default", c)); status.Text = "Reset - press Save to keep it."; });
        status = new Label { Left = 0, Top = 46, Width = 480, Height = 60, ForeColor = Dim };
        footer.Controls.Add(status);

        LoadConfig(c);
        SelectTab(0);
        t.Tick += (s, e) => preview.Invalidate(); t.Start();
        FormClosing += (s, e) => { try { SaveAll(); } catch { } };
    }

    public void SaveAll() { c.Save(); Sys.SetIdleMinutes((int)c.D("IdleMin")); Sys.SetUseSaver(c.B("UseSaver")); WidgetCtl.Apply(c); }
    public void SelectTab(int i) { previewMode = i == 5 ? 1 : i == 6 ? 2 : 0; if (previewMode != 0) { try { Hub.Start(); } catch { } } for (int k = 0; k < pages.Count; k++) { pages[k].Visible = k == i; tabBtns[k].BackColor = k == i ? Accent : Field; tabBtns[k].ForeColor = k == i ? Color.Black : Fg; } }

    void RefreshPresetBox()
    {
        presetBox.Items.Clear(); presetBox.Items.AddRange(Config.PresetNames);
        foreach (var n in UserPresets.Names()) if (!Config.IsBuiltin(n)) presetBox.Items.Add(n);
        presetBox.Items.Add("Custom");
        presetBox.SelectedItem = presetBox.Items.Contains(c.S("Preset")) ? c.S("Preset") : "Custom";
        delBtn.Enabled = !Config.IsBuiltin(presetBox.Text) && presetBox.Text != "Custom";
    }
    public void LoadConfig(Config nc) { loading = true; c = nc; foreach (var p in pullers) p(); RefreshPresetBox(); loading = false; }
    void Changed(string key)
    {
        if (loading || Array.IndexOf(Config.SystemKeys, key) >= 0) return;
        loading = true; c.Set("Preset", "Custom"); presetBox.SelectedItem = "Custom"; delBtn.Enabled = false; loading = false;
    }

    public void SavePreset(string raw)
    {
        string name = UserPresets.Clean(raw);
        if (name == "") { status.Text = "Type a name first."; return; }
        if (Config.IsBuiltin(name) || name == "Custom") { status.Text = "\"" + name + "\" is a built-in name. Pick another."; return; }
        UserPresets.Save(name, c); c.Set("Preset", name); loading = true; RefreshPresetBox(); loading = false;
        status.Text = "Preset \"" + name + "\" saved. It now shows in the Preset list.";
    }
    public void DeletePreset()
    {
        string n = presetBox.Text; if (Config.IsBuiltin(n) || n == "Custom") return;
        UserPresets.Delete(n); c.Set("Preset", "Custom"); loading = true; RefreshPresetBox(); loading = false; status.Text = "Preset \"" + n + "\" deleted (your current look is unchanged).";
    }
    void SavePresetDialog()
    {
        using (var f = new Form { Text = "Save preset", ClientSize = new Size(340, 120), StartPosition = FormStartPosition.CenterParent, FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false, BackColor = PanelC, ForeColor = Fg })
        {
            var tb = new TextBox { Left = 16, Top = 40, Width = 306, BackColor = Field, ForeColor = Fg, BorderStyle = BorderStyle.FixedSingle };
            var ok = new Button { Text = "Save", Left = 166, Top = 76, Width = 76, DialogResult = DialogResult.OK, FlatStyle = FlatStyle.Flat, BackColor = Accent, ForeColor = Color.Black };
            var cancel = new Button { Text = "Cancel", Left = 248, Top = 76, Width = 76, DialogResult = DialogResult.Cancel, FlatStyle = FlatStyle.Flat, BackColor = Field, ForeColor = Fg };
            f.Controls.Add(new Label { Text = "Name for your look:", Left = 16, Top = 14, AutoSize = true }); f.Controls.Add(tb); f.Controls.Add(ok); f.Controls.Add(cancel);
            f.AcceptButton = ok; f.CancelButton = cancel;
            if (f.ShowDialog(this) == DialogResult.OK) SavePreset(tb.Text);
        }
    }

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
    Panel Row(string label) { var p = new Panel { Width = 460, Height = 36, Margin = new Padding(0, 0, 0, 2) }; p.Controls.Add(new Label { Text = label, Left = 0, Top = 9, Width = 160, Height = 20, ForeColor = Fg }); cur.Controls.Add(p); return p; }
    void Sub(string s) { cur.Controls.Add(new Label { Text = s, Font = new Font("Segoe UI Semibold", 10f), ForeColor = Accent, AutoSize = true, Padding = new Padding(0, 12, 0, 2) }); }
    void Note(string s) { cur.Controls.Add(new Label { Text = s, ForeColor = Dim, Width = 440, Height = 62, Margin = new Padding(0, 2, 0, 6) }); }

    void Pick(string label, string key, string[] items)
    {
        var row = Row(label); var cb = Combo_(row, 165, 5, 270, items); Map[key] = cb;
        cb.SelectedIndexChanged += (s, e) => { if (loading) return; c.Set(key, cb.Text); Changed(key); };
        pullers.Add(() => { cb.Text = c.S(key); if (cb.SelectedIndex < 0 && cb.Items.Count > 0) cb.SelectedIndex = 0; });
    }
    void Toggle(string label, string key)
    {
        var row = Row(label); var cb = new CheckBox { Left = 165, Top = 8, Width = 24, Height = 20 }; row.Controls.Add(cb); Map[key] = cb;
        cb.CheckedChanged += (s, e) => { if (loading) return; c.Set(key, cb.Checked ? "1" : "0"); Changed(key); };
        pullers.Add(() => cb.Checked = c.B(key));
    }
    void Slider(string label, string key, int min, int max)
    {
        var row = Row(label);
        var tb = new TrackBar { Left = 160, Top = 3, Width = 240, Height = 30, Minimum = min, Maximum = max, TickStyle = TickStyle.None, AutoSize = false, BackColor = PanelC };
        var val = new Label { Left = 404, Top = 9, Width = 50, TextAlign = ContentAlignment.MiddleRight, ForeColor = Dim };
        row.Controls.Add(tb); row.Controls.Add(val); Map[key] = tb;
        tb.ValueChanged += (s, e) => { val.Text = tb.Value.ToString(); if (loading) return; c.SetD(key, tb.Value); Changed(key); };
        pullers.Add(() => { int v = (int)Math.Round(c.D(key)); tb.Value = Math.Max(min, Math.Min(max, v)); val.Text = tb.Value.ToString(); });
    }
    void Colour(string label, string key)
    {
        var row = Row(label); var b = new Button { Left = 165, Top = 4, Width = 90, Height = 27, FlatStyle = FlatStyle.Flat }; b.FlatAppearance.BorderColor = Dim;
        var hex = new Label { Left = 262, Top = 9, Width = 90, ForeColor = Dim }; row.Controls.Add(b); row.Controls.Add(hex); Map[key] = b;
        b.Click += (s, e) => { using (var d = new ColorDialog { Color = c.C(key), FullOpen = true }) if (d.ShowDialog() == DialogResult.OK) SetColour(key, d.Color); };
        pullers.Add(() => { b.BackColor = c.C(key); hex.Text = "#" + c.S(key); });
    }
    public void SetColour(string key, Color col) { c.SetC(key, col); ((Button)Map[key]).BackColor = col; Changed(key); }

    // drives the UI like a user would; used by /ui
    void ToggleCheck(string key, bool v) { ((CheckBox)Map[key]).Checked = v; Application.DoEvents(); }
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
        // date, colour mode
        ((ComboBox)Map["ShowDate"]).SelectedItem = "Top right"; ((ComboBox)Map["LightMode"]).SelectedItem = "Time of day"; Application.DoEvents();
        sb.AppendLine("date/light -> ShowDate=" + c.S("ShowDate") + " LightMode=" + c.S("LightMode"));
        // user preset: save, reload elsewhere, delete
        SavePreset("ZZ Self Test"); Application.DoEvents();
        sb.AppendLine("user preset saved -> in list=" + presetBox.Items.Contains("ZZ Self Test") + " label=" + presetBox.Text + " deleteEnabled=" + delBtn.Enabled);
        presetBox.SelectedItem = "Default"; Application.DoEvents();
        sb.AppendLine("preset Default -> ShowDate=" + c.S("ShowDate") + " LightMode=" + c.S("LightMode") + " Font=" + c.S("Font") + " NumSize=" + c.S("NumSize"));
        presetBox.SelectedItem = "ZZ Self Test"; Application.DoEvents();
        sb.AppendLine("user preset reloaded -> ShowDate=" + c.S("ShowDate") + " LightMode=" + c.S("LightMode") + " Font=" + c.S("Font") + " NumSize=" + c.S("NumSize") + " SOn=" + c.S("SOn"));
        DeletePreset(); Application.DoEvents();
        sb.AppendLine("user preset deleted -> in list=" + presetBox.Items.Contains("ZZ Self Test") + " label=" + presetBox.Text);
        // system settings must survive preset changes
        ((CheckBox)Map["SoundOn"]).Checked = true; ((TrackBar)Map["SoundVol"]).Value = 55; ((TrackBar)Map["IdleMin"]).Value = 7; presetBox.SelectedItem = "Midnight"; Application.DoEvents();
        sb.AppendLine("system keys survive a preset -> SoundOn=" + c.S("SoundOn") + " SoundVol=" + c.S("SoundVol") + " IdleMin=" + c.S("IdleMin") + " (preset=" + c.S("Preset") + ")");
        presetBox.SelectedItem = "Default"; Application.DoEvents();
        sb.AppendLine("preset Default restores -> NumSize=" + c.S("NumSize") + " NumGlow=" + c.S("NumGlow") + " SOn=" + c.S("SOn") + " Font=" + c.S("Font") + " sliderNumSize=" + ((TrackBar)Map["NumSize"]).Value);
        ToggleCheck("LShowCover", false); ToggleCheck("WidgetOn", true); ((ComboBox)Map["WidgetSize"]).SelectedItem = "Large"; Application.DoEvents();
        sb.AppendLine("lyrics keys -> LShowCover=" + c.S("LShowCover") + " LSide=" + c.S("LSide") + " Motif=" + c.S("Motif") + " SaverMode=" + c.S("SaverMode") + " Online=" + c.S("Online") + " (preset=" + c.S("Preset") + ")");
        presetBox.SelectedItem = "Neon"; Application.DoEvents();
        sb.AppendLine("widget/system keys survive a preset -> WidgetOn=" + c.S("WidgetOn") + " WidgetSize=" + c.S("WidgetSize") + " SaverMode=" + c.S("SaverMode") + " LShowCover=" + c.S("LShowCover"));
        for (int i = 0; i < pages.Count; i++) { SelectTab(i); Application.DoEvents(); using (var bm = new Bitmap(Width, Height)) { DrawToBitmap(bm, new Rectangle(0, 0, Width, Height)); bm.Save(pngPath.Replace(".png", "_tab" + i + ".png")); } }
        FormClosing -= null; try { File.Delete(Path.Combine(Config.Dir, "presets.ini")); } catch { }
        Hide(); return sb.ToString();
    }
}

// ---------------------------------------------------------------- entry point + self-tests
static class Program
{
    [STAThread]
    static int Main(string[] args)
    {
        try { NativeDpi(); } catch { }
        Application.EnableVisualStyles();
        string a = args.Length > 0 ? args[0].ToLowerInvariant() : "/c";
        Installer.Quiet = Array.IndexOf(args, "/quiet") >= 0;
        if (a == "/install")
        {
            int m = 0; bool saver = true, widget = false;
            for (int i = 1; i < args.Length; i++) { string x = args[i].ToLowerInvariant(); int v; if (int.TryParse(x, out v)) m = v; else if (x == "/nosaver") saver = false; else if (x == "/widget") widget = true; }
            return Installer.Install(m, saver, widget);
        }
        if (a == "/widget") { bool created; var mx = new System.Threading.Mutex(true, Widget.MutexName, out created); if (!created) return 0; Application.Run(new Widget()); GC.KeepAlive(mx); return 0; }
        if (a == "/lt" && args.Length > 1) { LyricsSheet(args[1]); return 0; }
        if (a == "/ls" && args.Length > 1) { LiveShot(args[1]); return 0; }
        if (a == "/uninstall") return Installer.Uninstall(args.Length > 1 && args[1].ToLowerInvariant() == "keep");
        if (a == "/t" && args.Length > 1) { ContactSheet(args[1]); return 0; }
        if (a == "/ui" && args.Length > 1) { var f = new Settings(); File.WriteAllText(args[1] + ".txt", f.SelfTest(args[1])); return 0; }
        if (a == "/st" && args.Length > 1) { SaverTest(args[1]); return 0; }
        string key = a.Length >= 2 ? a.Substring(0, 2) : a;
        if (key == "/s") { Application.Run(new MultiContext(Saver.CreateAll())); return 0; }
        if (key == "/p") return 0;                       // tiny preview pane in the screensaver dialog: left blank
        Application.Run(new Settings());                 // no argument, /c
        return 0;
    }
    [System.Runtime.InteropServices.DllImport("user32")] static extern bool SetProcessDPIAware();
    static void NativeDpi() { SetProcessDPIAware(); }

    // runs the real screensaver (as Windows would) and checks it fades in, then fades out and exits after RequestQuit
    static void SaverTest(string outPath)
    {
        var sb = new StringBuilder(); Saver.IgnoreInput = true; var forms = Saver.CreateAll(); int closed = 0;
        var ctx = new MultiContext(forms);
        foreach (var f in forms) f.FormClosed += (o, e) => closed++;
        sb.AppendLine("monitors=" + forms.Count);
        var sw = Stopwatch.StartNew(); double mid = -1, full = -1, early = -1; long quitAt = -1; bool quit = false;
        var drv = new Timer { Interval = 25 };
        drv.Tick += (o, e) =>
        {
            long ms = sw.ElapsedMilliseconds;
            if (!quit)
            {
                if (mid < 0 && ms > 400) mid = forms[0].Opacity;
                if (ms > 1600) { full = forms[0].Opacity; quit = true; quitAt = ms; Saver.RequestQuit(); }
            }
            else
            {
                if (early < 0 && ms - quitAt > 150 && closed < forms.Count) early = forms[0].Opacity;
                if (closed >= forms.Count || ms - quitAt > 4000) { drv.Stop(); ctx.ExitThread(); }
            }
        };
        drv.Start();
        Application.Run(ctx);
        long took = sw.ElapsedMilliseconds - quitAt;
        sb.AppendLine("fade-in: opacity at 0.4s=" + mid.ToString("0.00") + ", at 1.6s=" + full.ToString("0.00"));
        sb.AppendLine("fade-out: opacity at 0.15s after quit=" + early.ToString("0.00") + ", all " + forms.Count + " window(s) closed " + took + " ms after quit (closed=" + closed + ")");
        var wav = Tick.Wav(30);
        sb.AppendLine("tick sound: " + wav.Length + " bytes, header=" + Encoding.ASCII.GetString(wav, 0, 4) + "/" + Encoding.ASCII.GetString(wav, 8, 4));
        File.WriteAllText(outPath, sb.ToString());
    }
    static Config LC(params string[] kv) { var c = Config.FromPreset("Default", null); for (int i = 0; i + 1 < kv.Length; i += 2) c.Set(kv[i], kv[i + 1]); return c; }
    static Song DS(string motif, Color a, Color b, Color cc, double pos) { var s = Hub.Demo(); s.Motif = motif; s.A = a; s.B = b; s.C = cc; s.T.Stamp = DateTime.UtcNow.AddSeconds(-pos); return s; }

    // contact sheet of the lyrics view and widget, plus checks of the parsing/theme logic (no network, no player needed)
    static void LyricsSheet(string path)
    {
        var rep = new StringBuilder();
        var lines = Lookup.ParseLrc("[00:01.50] hello there\n[00:03.00][00:10.25] again and again\n[01:02.5]  \n[bad] nope");
        rep.AppendLine("lrc parse -> " + lines.Count + " lines; first=" + lines[0].T.ToString(CultureInfo.InvariantCulture) + " '" + lines[0].Text + "'; last=" + lines[2].T.ToString(CultureInfo.InvariantCulture));
        var ms = Hub.Demo(); rep.AppendLine("motif demo (petals/garden lyrics) -> " + Lookup.MotifFor(ms));
        var rain = new Song(); rain.T.Title = "Rain Rain"; rain.Lines = new List<Line> { new Line { T = 1, Text = "the storm and the rain and tears" } }; rep.AppendLine("motif rain lyrics -> " + Lookup.MotifFor(rain));
        var plain = new Song(); plain.T.Title = "Hello"; plain.Lines = new List<Line> { new Line { T = 1, Text = "just words" } }; rep.AppendLine("motif plain -> " + Lookup.MotifFor(plain));
        using (var bm = new Bitmap(60, 60)) { using (var g = Graphics.FromImage(bm)) g.Clear(Color.FromArgb(220, 40, 120)); var ps = new Song { Cover = bm }; Hub.Palette(ps); rep.AppendLine("palette from a pink cover -> A=#" + ps.A.R.ToString("X2") + ps.A.G.ToString("X2") + ps.A.B.ToString("X2") + " hue=" + ((int)ps.A.GetHue()) + " dark=#" + ps.C.R.ToString("X2") + ps.C.G.ToString("X2") + ps.C.B.ToString("X2")); }
        var wp = new Song { Cover = null }; wp.T.Title = "x"; wp.T.Artist = "y"; Hub.Palette(wp); rep.AppendLine("palette without a cover -> ok");

        var tiles = new List<KeyValuePair<string, Action<Graphics, int, int, LyricsRenderer>>>();
        Func<string, Config, Song, bool, KeyValuePair<string, Action<Graphics, int, int, LyricsRenderer>>> T = (label, cfg, song, widget) =>
            new KeyValuePair<string, Action<Graphics, int, int, LyricsRenderer>>(label, (g, w, h, r) => { for (int i = 0; i < 40; i++) { if (widget) r.DrawWidget(g, w, h, cfg, song, .1); else r.Draw(g, w, h, cfg, song, .1); } });
        var pink = Color.FromArgb(232, 180, 200); var green = Color.FromArgb(138, 154, 106);
        tiles.Add(T("petals, cover colours (demo)", LC(), DS("petals", pink, green, Color.FromArgb(42, 40, 34), 9), false));
        tiles.Add(T("rain, blue", LC(), DS("rain", Color.FromArgb(95, 246, 255), Color.FromArgb(43, 89, 255), Color.FromArgb(10, 10, 46), 13), false));
        tiles.Add(T("embers, warm, lyrics centre", LC("LSide", "Center"), DS("embers", Color.FromArgb(255, 154, 90), Color.FromArgb(194, 24, 92), Color.FromArgb(58, 15, 61), 18), false));
        tiles.Add(T("stars, lyrics right, big text", LC("LSide", "Right", "LSize", "62"), DS("stars", Color.FromArgb(150, 170, 255), Color.FromArgb(90, 60, 200), Color.FromArgb(14, 12, 40), 5), false));
        tiles.Add(T("only lyrics (everything else hidden)", LC("LShowCover", "0", "LShowTitle", "0", "LShowWriter", "0", "LShowOther", "0", "LShowBar", "0"), DS("snow", Color.FromArgb(200, 225, 255), Color.FromArgb(120, 150, 200), Color.FromArgb(20, 28, 40), 9), false));
        tiles.Add(T("no lyrics (cover and credits only)", LC("LShowLyrics", "0"), DS("dust", pink, green, Color.FromArgb(42, 40, 34), 9), false));
        tiles.Add(T("own colour", LC("LColors", "Own", "LAccent", "5FF6FF", "Motif", "stars"), DS("petals", pink, green, Color.FromArgb(42, 40, 34), 9), false));
        var nol = DS("dust", pink, green, Color.FromArgb(42, 40, 34), 9); nol.Lines = null; nol.LyricsDone = true; tiles.Add(T("song without timed lyrics", LC(), nol, false));
        tiles.Add(T("widget medium", LC(), DS("petals", pink, green, Color.FromArgb(42, 40, 34), 9), true));
        tiles.Add(T("widget small, no cover", LC("LShowCover", "0"), DS("rain", Color.FromArgb(95, 246, 255), Color.FromArgb(43, 89, 255), Color.FromArgb(10, 10, 46), 13), true));
        var paused = DS("embers", Color.FromArgb(255, 154, 90), Color.FromArgb(194, 24, 92), Color.FromArgb(58, 15, 61), 18); paused.T.Playing = false; paused.T.Pos = 18; paused.Loop = 0;
        tiles.Add(T("widget, paused", LC(), paused, true));
        tiles.Add(T("widget, nothing playing", LC(), null, true));
        int tw = 640, th = 360, cols = 4, rows = (tiles.Count + cols - 1) / cols;
        using (var sheet = new Bitmap(tw * cols, th * rows)) using (var g = Graphics.FromImage(sheet))
        {
            g.Clear(Color.FromArgb(60, 70, 90));
            for (int i = 0; i < tiles.Count; i++)
            {
                bool widget = tiles[i].Key.StartsWith("widget"); int w = widget ? (tiles[i].Key.Contains("small") ? 330 : 420) : tw, h = widget ? (tiles[i].Key.Contains("small") ? 104 : 132) : th;
                using (var tile = new Bitmap(w, h)) using (var tg = Graphics.FromImage(tile))
                {
                    tg.Clear(widget ? Color.FromArgb(96, 112, 140) : Color.Black); tiles[i].Value(tg, w, h, new LyricsRenderer());
                    g.DrawImage(tile, (i % cols) * tw + (tw - w) / 2, (i / cols) * th + (widget ? (th - h) / 2 : 0));
                }
                g.DrawString(tiles[i].Key, new Font("Segoe UI", 9f), Brushes.Yellow, (i % cols) * tw + 6, (i / cols) * th + 4);
            }
            sheet.Save(path);
        }
        rep.AppendLine("tiles=" + tiles.Count); File.WriteAllText(path + ".txt", rep.ToString());
    }

    // renders what is playing right now (needs a player; used by hand, not in CI)
    static void LiveShot(string path)
    {
        var rep = new StringBuilder(); Hub.PollOnce(); var s = Hub.Current;
        if (s == null) { File.WriteAllText(path + ".txt", "nothing is playing\n"); return; }
        var sw = Stopwatch.StartNew(); while (sw.ElapsedMilliseconds < 20000 && !(s.LyricsDone && s.CreditsDone)) { System.Threading.Thread.Sleep(200); Hub.PollOnce(); s = Hub.Current ?? s; }
        rep.AppendLine("playing=" + s.T.Playing + " title='" + s.T.Title + "' artist='" + s.T.Artist + "' album='" + s.T.Album + "' dur=" + s.T.Dur.ToString("0") + "s pos=" + s.PosNow().ToString("0.0") + "s");
        rep.AppendLine("cover=" + (s.Cover != null) + " lyricsLines=" + (s.Lines == null ? 0 : s.Lines.Count) + " motif=" + s.Motif + " writers='" + s.Writers + "' producers='" + s.Producers + "' year='" + s.Year + "'");
        var c = Config.Load(); int w = 1280, h = 720;
        using (var bm = new Bitmap(w, h)) using (var g = Graphics.FromImage(bm)) { var r = new LyricsRenderer(); for (int i = 0; i < 40; i++) r.Draw(g, w, h, c, s, .1); bm.Save(path); }
        using (var bm = new Bitmap(420, 132)) using (var g = Graphics.FromImage(bm)) { g.Clear(Color.FromArgb(96, 112, 140)); var r = new LyricsRenderer(); for (int i = 0; i < 40; i++) r.DrawWidget(g, 420, 132, c, s, .1); bm.Save(path.Replace(".png", "_widget.png")); }
        File.WriteAllText(path + ".txt", rep.ToString());
    }

    class Tile { public string L; public Config C; public DateTime N; public Tile(string l, Config c, DateTime n) { L = l; C = c; N = n; } }
    static void ContactSheet(string path)
    {
        var def = DateTime.Today.AddHours(10).AddMinutes(10).AddSeconds(30);
        var tiles = new List<Tile>();
        foreach (var p in Config.PresetNames) tiles.Add(new Tile("preset: " + p, Config.FromPreset(p, null), def));
        foreach (var n in new[] { "Bar", "Taper", "Spear", "Arrow", "Line" })
        {
            var c = Config.FromPreset("Default", null); c.Set("HStyle", n); c.Set("MStyle", n); c.Set("SStyle", n); c.Set("HWid", "30"); c.Set("MWid", "20");
            tiles.Add(new Tile("needles: " + n, c, def));
        }
        var big = Config.FromPreset("Default", null); big.Set("ClockSize", "160"); big.Set("ClockW", "100"); big.Set("NumSize", "70"); tiles.Add(new Tile("size 160 / numbers 70", big, def));
        var wide = Config.FromPreset("Default", null); wide.Set("ClockW", "180"); wide.Set("ClockH", "80"); wide.Set("Hub", "Dot"); tiles.Add(new Tile("wide 180x80 dot hub", wide, def));
        var d1 = Config.FromPreset("Default", null); d1.Set("ShowDate", "Top right"); tiles.Add(new Tile("date: top right", d1, def));
        var d2 = Config.FromPreset("Neon", null); d2.Set("ShowDate", "Bottom left"); d2.Set("DateSize", "150"); tiles.Add(new Tile("date: bottom left, 150%, Neon", d2, def));
        var d3 = Config.FromPreset("Paper", null); d3.Set("ShowDate", "Bottom right"); tiles.Add(new Tile("date: bottom right, Paper", d3, def));
        foreach (int hh in new[] { 3, 7, 13, 19, 22 })
        {
            var c = Config.FromPreset("Default", null); c.Set("LightMode", "Time of day"); c.Set("LightSize", "160");
            tiles.Add(new Tile("light: time of day " + hh + ":00", c, DateTime.Today.AddHours(hh).AddMinutes(0).AddSeconds(30)));
        }
        var acc = Config.FromPreset("Default", null); acc.Set("LightMode", "Windows accent"); acc.Set("LightSize", "160"); tiles.Add(new Tile("light: Windows accent", acc, def));
        int tw = 512, th = 288, cols = 6, rows = (tiles.Count + cols - 1) / cols;
        using (var sheet = new Bitmap(tw * cols, th * rows))
        using (var g = Graphics.FromImage(sheet))
        {
            g.Clear(Color.Black);
            for (int i = 0; i < tiles.Count; i++)
                using (var tile = new Bitmap(tw, th))
                {
                    using (var tg = Graphics.FromImage(tile)) { new Renderer().Draw(tg, tw, th, tiles[i].C, 3.0, tiles[i].N, true); tg.DrawString(tiles[i].L, new Font("Segoe UI", 9f), Brushes.Yellow, 6, 4); }
                    g.DrawImage(tile, (i % cols) * tw, (i / cols) * th);
                }
            sheet.Save(path);
        }
        var sb = new StringBuilder(); sb.AppendLine("tiles=" + tiles.Count);
        var tod = Config.FromPreset("Default", null); tod.Set("LightMode", "Time of day");
        foreach (int hh in new[] { 0, 6, 7, 12, 19, 22, 24 }) { var col = Looks.Light(tod, DateTime.Today.AddHours(hh == 24 ? 23.99 : hh)); sb.AppendLine("time-of-day " + hh + ":00 -> #" + col.R.ToString("X2") + col.G.ToString("X2") + col.B.ToString("X2")); }
        var ac = Sys.Accent(); sb.AppendLine("windows accent = #" + ac.R.ToString("X2") + ac.G.ToString("X2") + ac.B.ToString("X2"));
        File.WriteAllText(path + ".txt", sb.ToString());
    }
}
