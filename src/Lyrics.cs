// Driftime lyrics: reads what is playing (any player Windows knows about, e.g. Spotify), looks up
// time-synced lyrics and credits (free public services, optional), derives a theme from the cover,
// and draws a lyrics view used by the screensaver and by the floating widget.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Net;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Win32;

class Line { public double T; public string Text; }

class Track
{
    public string Title = "", Artist = "", Album = ""; public bool Playing; public double Pos, Dur; public DateTime Stamp = DateTime.UtcNow; public byte[] Cover;
    public string Key { get { return Artist + "|" + Title; } }
}

class Song
{
    public Track T = new Track(); public List<Line> Lines; public string Writers = "", Producers = "", Year = "";
    public Bitmap Cover; public Color A = Color.FromArgb(232, 180, 200), B = Color.FromArgb(138, 154, 106), C = Color.FromArgb(40, 40, 34);
    public string Motif = "dust"; public bool LyricsDone, CreditsDone; public double Loop;   // Loop > 0: demo song that repeats
    public string Key { get { return T.Key; } }
    public double PosNow()
    {
        double dt = (DateTime.UtcNow - T.Stamp).TotalSeconds;
        if (Loop > 0) return dt % Loop;
        double p = T.Playing ? T.Pos + dt : T.Pos;
        if (T.Dur > 0 && p > T.Dur) p = T.Dur;
        return Math.Max(0, p);
    }
}

// ---------------------------------------------------------------- Windows "now playing" (WinRT through reflection: needs no SDK)
static class Wr
{
    static object mgr; static Type tm, sType; static string coverKey = ""; static byte[] coverBytes;

    static object Await(object op, Type opType)
    {
        Type arg = opType.GetGenericArguments()[0]; MethodInfo asTask = null;
        foreach (var m in typeof(WindowsRuntimeSystemExtensions).GetMethods())
        {
            if (m.Name != "AsTask" || !m.IsGenericMethod || m.GetGenericArguments().Length != 1) continue;
            var ps = m.GetParameters();
            if (ps.Length == 1 && ps[0].ParameterType.IsGenericType && ps[0].ParameterType.GetGenericTypeDefinition().Name == "IAsyncOperation`1") asTask = m;
        }
        var t = (Task)asTask.MakeGenericMethod(arg).Invoke(null, new object[] { op });
        if (!t.Wait(6000)) return null;
        return t.GetType().GetProperty("Result").GetValue(t, null);
    }
    static object Prop(object o, Type t, string n) { return t.GetProperty(n).GetValue(o, null); }

    // The track that is playing (or paused), or null. The cover is read once per song.
    public static Track Read()
    {
        try
        {
            if (tm == null) tm = Type.GetType("Windows.Media.Control.GlobalSystemMediaTransportControlsSessionManager, Windows.Media.Control, ContentType=WindowsRuntime");
            if (tm == null) return null;
            if (mgr == null) { MethodInfo req = tm.GetMethod("RequestAsync"); mgr = Await(req.Invoke(null, null), req.ReturnType); }
            if (mgr == null) return null;
            MethodInfo gs = tm.GetMethod("GetSessions"); sType = gs.ReturnType.GetGenericArguments()[0];
            object best = null; int bestStatus = 0;
            foreach (object s in (IEnumerable)gs.Invoke(mgr, null))
            {
                MethodInfo gp = sType.GetMethod("GetPlaybackInfo"); object pb = gp.Invoke(s, null);
                int status = (int)Prop(pb, gp.ReturnType, "PlaybackStatus");
                if (status == 4) { best = s; bestStatus = 4; break; }
                if (status == 5 && best == null) { best = s; bestStatus = 5; }
            }
            if (best == null) return null;
            MethodInfo tp = sType.GetMethod("TryGetMediaPropertiesAsync"); object info = Await(tp.Invoke(best, null), tp.ReturnType);
            if (info == null) return null;
            Type iT = tp.ReturnType.GetGenericArguments()[0];
            var t = new Track { Title = (Prop(info, iT, "Title") as string) ?? "", Artist = (Prop(info, iT, "Artist") as string) ?? "", Album = (Prop(info, iT, "AlbumTitle") as string) ?? "", Playing = bestStatus == 4 };
            if (t.Title == "") return null;
            MethodInfo gt = sType.GetMethod("GetTimelineProperties"); object tl = gt.Invoke(best, null);
            TimeSpan pos = (TimeSpan)Prop(tl, gt.ReturnType, "Position"), end = (TimeSpan)Prop(tl, gt.ReturnType, "EndTime");
            DateTimeOffset upd = (DateTimeOffset)Prop(tl, gt.ReturnType, "LastUpdatedTime");
            t.Dur = end.TotalSeconds; t.Pos = pos.TotalSeconds;
            if (t.Playing) { double ago = (DateTimeOffset.UtcNow - upd).TotalSeconds; if (ago > 0 && ago < 3600) t.Pos += ago; }
            t.Stamp = DateTime.UtcNow;
            if (t.Key != coverKey)
            {
                coverKey = t.Key; coverBytes = null;
                try
                {
                    Type thT = iT.GetProperty("Thumbnail").PropertyType; object th = Prop(info, iT, "Thumbnail");
                    if (th != null)
                    {
                        MethodInfo oa = thT.GetMethod("OpenReadAsync"); object st = Await(oa.Invoke(th, null), oa.ReturnType);
                        MethodInfo asr = null; foreach (var m in typeof(WindowsRuntimeStreamExtensions).GetMethods()) if (m.Name == "AsStreamForRead" && m.GetParameters().Length == 1) asr = m;
                        using (Stream rs = (Stream)asr.Invoke(null, new object[] { st })) { var ms = new MemoryStream(); rs.CopyTo(ms); coverBytes = ms.ToArray(); }
                    }
                }
                catch { coverBytes = null; }
            }
            t.Cover = coverBytes;
            return t;
        }
        catch { mgr = null; return null; }
    }
}

// ---------------------------------------------------------------- lyrics and credits lookup (free: LRCLIB, MusicBrainz)
static class Net
{
    static Net() { try { ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072; } catch { } }
    public static string Get(string url, out int status)
    {
        status = 0;
        try
        {
            var rq = (HttpWebRequest)WebRequest.Create(url); rq.UserAgent = "Driftime/" + App.Version + " (https://github.com/ZaidMansuri07/Driftime)"; rq.Timeout = 9000; rq.ReadWriteTimeout = 9000;
            using (var rs = (HttpWebResponse)rq.GetResponse()) using (var sr = new StreamReader(rs.GetResponseStream(), Encoding.UTF8)) { status = (int)rs.StatusCode; return sr.ReadToEnd(); }
        }
        catch (WebException e) { var r = e.Response as HttpWebResponse; if (r != null) status = (int)r.StatusCode; return null; }
        catch { return null; }
    }
    public static Dictionary<string, object> Json(string s)
    {
        try { return new JavaScriptSerializer { MaxJsonLength = 8000000 }.Deserialize<Dictionary<string, object>>(s); } catch { return null; }
    }
    public static string Str(Dictionary<string, object> d, string k) { object o; return d != null && d.TryGetValue(k, out o) && o != null ? o.ToString() : ""; }
}

static class Lookup
{
    static string CacheDir { get { string d = Path.Combine(Config.Dir, "cache"); try { Directory.CreateDirectory(d); } catch { } return d; } }
    static string Safe(string s) { var sb = new StringBuilder(); foreach (char ch in s) sb.Append(Path.GetInvalidFileNameChars().Length > 0 && Array.IndexOf(Path.GetInvalidFileNameChars(), ch) >= 0 ? '_' : ch); string r = sb.ToString(); return r.Length > 100 ? r.Substring(0, 100) : r; }

    public static List<Line> ParseLrc(string lrc)
    {
        var l = new List<Line>(); if (string.IsNullOrEmpty(lrc)) return l;
        var tag = new Regex(@"\[(\d+):(\d+(?:[.,]\d+)?)\]");
        foreach (string raw in lrc.Replace("\r", "").Split('\n'))
        {
            var ms = tag.Matches(raw); if (ms.Count == 0) continue;
            string text = tag.Replace(raw, "").Trim(); if (text.Length == 0) continue;
            foreach (Match m in ms)
                l.Add(new Line { T = int.Parse(m.Groups[1].Value) * 60 + double.Parse(m.Groups[2].Value.Replace(',', '.'), CultureInfo.InvariantCulture), Text = text });
        }
        l.Sort((a, b) => a.T.CompareTo(b.T)); return l;
    }

    static string FetchLrc(Track t)
    {
        int st;
        string url = "https://lrclib.net/api/get?artist_name=" + Uri.EscapeDataString(t.Artist) + "&track_name=" + Uri.EscapeDataString(t.Title) +
                     (t.Album != "" ? "&album_name=" + Uri.EscapeDataString(t.Album) : "") + (t.Dur > 0 ? "&duration=" + (int)Math.Round(t.Dur) : "");
        string j = Net.Get(url, out st); var d = Net.Json(j); string s = Net.Str(d, "syncedLyrics"); if (s != "") return s;
        j = Net.Get("https://lrclib.net/api/get?artist_name=" + Uri.EscapeDataString(t.Artist) + "&track_name=" + Uri.EscapeDataString(t.Title), out st); d = Net.Json(j); s = Net.Str(d, "syncedLyrics"); if (s != "") return s;
        try
        {
            j = Net.Get("https://lrclib.net/api/search?track_name=" + Uri.EscapeDataString(t.Title) + "&artist_name=" + Uri.EscapeDataString(t.Artist), out st);
            if (j != null) { var arr = new JavaScriptSerializer { MaxJsonLength = 8000000 }.Deserialize<object[]>(j); foreach (object o in arr) { s = Net.Str(o as Dictionary<string, object>, "syncedLyrics"); if (s != "") return s; } }
        }
        catch { }
        return "";
    }

    static string Names(List<string> l) { var u = new List<string>(); foreach (var n in l) if (n != "" && !u.Contains(n)) u.Add(n); if (u.Count > 4) u = u.GetRange(0, 4); return string.Join(", ", u.ToArray()); }
    static string JsonCall(string url) { for (int i = 0; i < 3; i++) { int st; string j = Net.Get(url, out st); if (j != null) return j; if (st != 503 && st != 429 && st != 0) return null; Thread.Sleep(1600); } return null; }

    static void FetchCredits(Track t, Song s)
    {
        string q = Uri.EscapeDataString("recording:\"" + t.Title.Replace("\"", "") + "\" AND artist:\"" + t.Artist.Replace("\"", "") + "\"");
        string j = JsonCall("https://musicbrainz.org/ws/2/recording?query=" + q + "&fmt=json&limit=1"); var d = Net.Json(j); if (d == null) return;
        var recs = d.ContainsKey("recordings") ? d["recordings"] as ArrayList : null; if (recs == null || recs.Count == 0) return;
        var rec = recs[0] as Dictionary<string, object>; string fr = Net.Str(rec, "first-release-date"); if (fr.Length >= 4) s.Year = fr.Substring(0, 4);
        string id = Net.Str(rec, "id"); if (id == "") return;
        Thread.Sleep(1200);
        j = JsonCall("https://musicbrainz.org/ws/2/recording/" + id + "?inc=work-rels+artist-rels+work-level-rels&fmt=json"); d = Net.Json(j); if (d == null) return;
        var writers = new List<string>(); var prods = new List<string>();
        var rels = d.ContainsKey("relations") ? d["relations"] as ArrayList : null; if (rels == null) return;
        foreach (object o in rels)
        {
            var r = o as Dictionary<string, object>; string type = Net.Str(r, "type");
            if (type == "producer" && r.ContainsKey("artist")) prods.Add(Net.Str(r["artist"] as Dictionary<string, object>, "name"));
            if (type == "performance" && r.ContainsKey("work"))
            {
                var w = r["work"] as Dictionary<string, object>; var wr = w != null && w.ContainsKey("relations") ? w["relations"] as ArrayList : null; if (wr == null) continue;
                foreach (object o2 in wr)
                {
                    var r2 = o2 as Dictionary<string, object>; string t2 = Net.Str(r2, "type");
                    if ((t2 == "writer" || t2 == "composer" || t2 == "lyricist") && r2.ContainsKey("artist")) writers.Add(Net.Str(r2["artist"] as Dictionary<string, object>, "name"));
                }
            }
        }
        s.Writers = Names(writers); s.Producers = Names(prods);
    }

    // Runs on a background thread. Always sets LyricsDone / CreditsDone.
    public static void Fill(Song s, bool online)
    {
        try
        {
            string name = Safe(s.T.Artist + " - " + s.T.Title), lrcP = Path.Combine(CacheDir, name + ".lrc"), crP = Path.Combine(CacheDir, name + ".credits");
            string lrc = null;
            if (File.Exists(lrcP) && (new FileInfo(lrcP).Length > 0 || (DateTime.Now - File.GetLastWriteTime(lrcP)).TotalDays < 1)) lrc = File.ReadAllText(lrcP);
            else if (online) { lrc = FetchLrc(s.T); try { File.WriteAllText(lrcP, lrc ?? ""); } catch { } }
            var lines = ParseLrc(lrc); s.Lines = lines.Count > 0 ? lines : null; s.LyricsDone = true;
            s.Motif = MotifFor(s);
            if (File.Exists(crP))
            {
                foreach (string ln in File.ReadAllLines(crP)) { int i = ln.IndexOf('='); if (i < 0) continue; string k = ln.Substring(0, i), v = ln.Substring(i + 1); if (k == "w") s.Writers = v; else if (k == "p") s.Producers = v; else if (k == "y") s.Year = v; }
            }
            else if (online)
            {
                try { FetchCredits(s.T, s); } catch { }
                if (s.Writers != "" || s.Producers != "" || s.Year != "") try { File.WriteAllText(crP, "w=" + s.Writers + "\np=" + s.Producers + "\ny=" + s.Year + "\n"); } catch { }
            }
        }
        catch { }
        s.LyricsDone = true; s.CreditsDone = true;
    }

    static readonly string[][] Words = {
        new[]{"petals","flower","rose","garden","bloom","petal","daisy","wild","spring","meadow","tulip","lily"},
        new[]{"rain","storm","tears","cry","wet","drown","thunder","umbrella","flood"},
        new[]{"star","night","moon","midnight","dream","galaxy","sky","sleep","stars","dark"},
        new[]{"fire","burn","flame","heat","ash","hell","smoke","devil","blaze","spark"},
        new[]{"snow","winter","cold","ice","frozen","freeze","frost","december"} };
    static readonly string[] Names_ = { "petals", "rain", "stars", "embers", "snow" };
    public static string MotifFor(Song s)
    {
        var text = new StringBuilder(s.T.Title.ToLowerInvariant() + " " + s.T.Title.ToLowerInvariant() + " " + s.T.Title.ToLowerInvariant() + " ");
        if (s.Lines != null) foreach (var l in s.Lines) text.Append(l.Text.ToLowerInvariant()).Append(' ');
        var toks = new List<string>(); foreach (Match mm in Regex.Matches(text.ToString(), @"[a-z']+")) toks.Add(mm.Value); int best = -1, bestN = 0;
        for (int i = 0; i < Words.Length; i++)
        {
            int n = 0; foreach (string tok in toks) foreach (string w in Words[i]) if (tok == w || (w.Length >= 5 && tok.StartsWith(w, StringComparison.Ordinal))) n++;
            if (n > bestN) { bestN = n; best = i; }
        }
        return best >= 0 && bestN >= 2 ? Names_[best] : "dust";
    }
}

// ---------------------------------------------------------------- the hub: polls Windows once a second, keeps the current song
static class Hub
{
    static Thread th; static volatile bool run; static volatile Song cur; 
    public static Song Current { get { return cur; } }

    public static Color FromHsv(double h, double s, double v)
    {
        h = ((h % 360) + 360) % 360; double c = v * s, x = c * (1 - Math.Abs((h / 60) % 2 - 1)), m = v - c, r, g, b;
        if (h < 60) { r = c; g = x; b = 0; } else if (h < 120) { r = x; g = c; b = 0; } else if (h < 180) { r = 0; g = c; b = x; } else if (h < 240) { r = 0; g = x; b = c; } else if (h < 300) { r = x; g = 0; b = c; } else { r = c; g = 0; b = x; }
        return Color.FromArgb((int)((r + m) * 255), (int)((g + m) * 255), (int)((b + m) * 255));
    }
    public static void Palette(Song s)
    {
        double[] wgt = new double[12], hs = new double[12];
        double sumR = 0, sumG = 0, sumB = 0, n = 0;
        if (s.Cover != null)
            using (var sm = new Bitmap(s.Cover, 24, 24))
                for (int y = 0; y < 24; y++) for (int x = 0; x < 24; x++)
                {
                    Color p = sm.GetPixel(x, y); sumR += p.R; sumG += p.G; sumB += p.B; n++;
                    double mx = Math.Max(p.R, Math.Max(p.G, p.B)) / 255.0, mn = Math.Min(p.R, Math.Min(p.G, p.B)) / 255.0, sat = mx <= 0 ? 0 : (mx - mn) / mx;
                    if (sat < .22 || mx < .25) continue;
                    int bk = (int)(p.GetHue() / 30) % 12; double w = sat * mx; wgt[bk] += w; hs[bk] += w * p.GetHue();
                }
        else { double hh = Math.Abs(s.T.Key.GetHashCode()) % 360; wgt[(int)(hh / 30) % 12] = 1; hs[(int)(hh / 30) % 12] = hh; }
        int top = 0, sec = -1; for (int i = 1; i < 12; i++) if (wgt[i] > wgt[top]) top = i;
        for (int i = 0; i < 12; i++) { int dd = Math.Min((i - top + 12) % 12, (top - i + 12) % 12); if (dd >= 2 && wgt[i] > 0 && (sec < 0 || wgt[i] > wgt[sec])) sec = i; }
        if (wgt[top] <= 0.5)   // greyish cover
        {
            double g = n > 0 ? sumR / n : 120; s.A = Color.FromArgb(215, 220, 230); s.B = Color.FromArgb(120, 135, 160); s.C = Color.FromArgb(24, 26, 32); return;
        }
        double ha = hs[top] / wgt[top], hb = sec >= 0 && wgt[sec] > wgt[top] * .15 ? hs[sec] / wgt[sec] : ha + 35;
        s.A = FromHsv(ha, .55, .95); s.B = FromHsv(hb, .7, .8); s.C = FromHsv(ha, .6, .17);
    }

    public static void PollOnce()
    {
        Track t = Wr.Read();
        if (t == null) { cur = null; return; }
        Song c = cur;
        if (c == null || c.Key != t.Key)
        {
            var s = new Song { T = t };
            if (t.Cover != null) try { using (var ms = new MemoryStream(t.Cover)) s.Cover = new Bitmap(ms); } catch { s.Cover = null; }
            Palette(s); s.Motif = Lookup.MotifFor(s); cur = s;
            bool online = Config.Load().B("Online");
            var th2 = new Thread(() => Lookup.Fill(s, online)) { IsBackground = true }; th2.Start();
        }
        else { c.T = t; t.Cover = null; }
    }
    public static void Start() { if (th != null) return; run = true; th = new Thread(() => { while (run) { try { PollOnce(); } catch { } Thread.Sleep(900); } }) { IsBackground = true }; th.Start(); }
    public static void Stop() { run = false; th = null; }

    // a made-up song for previews: nothing from this is real lyrics
    public static Song Demo()
    {
        var s = new Song { Loop = 26, LyricsDone = true, CreditsDone = true, Writers = "A. Example, B. Sample", Producers = "C. Placeholder", Year = "2025" };
        s.T.Title = "Paper Garden"; s.T.Artist = "Demo Artist"; s.T.Album = "Soft Hours"; s.T.Playing = true; s.T.Dur = 26;
        s.Lines = new List<Line> {
            new Line{T=0,Text="Petals on the kitchen floor"}, new Line{T=4,Text="you left the window open once more"}, new Line{T=8,Text="I keep your garden in my sleeve"},
            new Line{T=12,Text="a little wild, a little yours"}, new Line{T=17,Text="grow, grow, grow"}, new Line{T=21,Text="the quiet knows my name"} };
        s.A = Color.FromArgb(232, 180, 200); s.B = Color.FromArgb(138, 154, 106); s.C = Color.FromArgb(42, 40, 34); s.Motif = "petals"; return s;
    }
}

// ---------------------------------------------------------------- falling things that match the song
class Motifs
{
    class P { public float x, y, vx, vy, s, a, va, al, ph; }
    List<P> ps = new List<P>(); string cur = ""; Random r = new Random(7);
    float Rf() { return (float)r.NextDouble(); }
    static int Count(string m) { switch (m) { case "petals": return 45; case "rain": return 100; case "stars": return 90; case "embers": return 50; case "snow": return 70; case "dust": return 60; } return 0; }
    P Spawn(string m, int w, int h, bool init, float k)
    {
        var p = new P { x = Rf() * w, y = init ? Rf() * h : -20 * k, al = .6f, s = 2 * k };
        switch (m)
        {
            case "petals": p.vx = (20 + Rf() * 30) * k; p.vy = (25 + Rf() * 35) * k; p.s = (6 + Rf() * 9) * k; p.a = Rf() * 6; p.va = (Rf() - .5f) * 2; p.al = .5f + Rf() * .4f; break;
            case "rain": p.vx = -30 * k; p.vy = (600 + Rf() * 300) * k; p.s = (14 + Rf() * 16) * k; p.al = .35f; break;
            case "stars": p.y = Rf() * h; p.s = (1 + Rf() * 2.2f) * k; p.ph = Rf() * 6; break;
            case "embers": p.y = init ? Rf() * h : h + 10; p.vx = (Rf() - .5f) * 30 * k; p.vy = (-30 - Rf() * 60) * k; p.s = (2 + Rf() * 3) * k; p.al = .9f; break;
            case "snow": p.vx = (Rf() - .5f) * 20 * k; p.vy = (30 + Rf() * 40) * k; p.s = (2 + Rf() * 3.5f) * k; p.al = .8f; break;
            case "dust": p.y = Rf() * h; p.vx = (Rf() - .5f) * 8 * k; p.vy = (-4 - Rf() * 8) * k; p.s = (1 + Rf() * 1.6f) * k; p.al = .25f + Rf() * .25f; p.ph = Rf() * 6; break;
        }
        return p;
    }
    public void Draw(Graphics g, int w, int h, string m, Color acc, double dt)
    {
        if (m == "none" || Count(m) == 0) { ps.Clear(); cur = m; return; }
        float k = h / 1080f; if (k < .3f) k = .3f;
        if (m != cur) { ps.Clear(); cur = m; for (int i = 0; i < Count(m); i++) ps.Add(Spawn(m, w, h, true, k)); }
        if (m != "stars" && m != "dust" && ps.Count < Count(m) && r.NextDouble() < .5) ps.Add(Spawn(m, w, h, false, k));
        float d = (float)dt;
        for (int i = ps.Count - 1; i >= 0; i--)
        {
            var p = ps[i]; p.x += p.vx * d; p.y += p.vy * d;
            int al;
            if (m == "stars") { p.ph += d * 1.5f; al = (int)(255 * (.25f + .6f * Math.Abs((float)Math.Sin(p.ph)))); using (var b = new SolidBrush(Color.FromArgb(al, 255, 255, 255))) g.FillEllipse(b, p.x - p.s, p.y - p.s, p.s * 2, p.s * 2); continue; }
            if (m == "dust") { p.ph += d; if (p.y < -5) p.y = h + 5; if (p.x < -5) p.x = w + 5; if (p.x > w + 5) p.x = -5; al = (int)(255 * p.al * (.6f + .4f * Math.Sin(p.ph))); using (var b = new SolidBrush(Color.FromArgb(Math.Max(0, Math.Min(255, al)), acc))) g.FillEllipse(b, p.x - p.s, p.y - p.s, p.s * 2, p.s * 2); continue; }
            if (m == "petals")
            {
                p.a += p.va * d; p.x += (float)Math.Sin(p.a * 2) * 20 * k * d;
                var st = g.Save(); g.TranslateTransform(p.x, p.y); g.RotateTransform(p.a * 57.3f);
                using (var b = new SolidBrush(Color.FromArgb((int)(255 * p.al), acc))) g.FillEllipse(b, -p.s, -p.s * .5f, p.s * 2, p.s); g.Restore(st);
            }
            else if (m == "rain") { using (var pen = new Pen(Color.FromArgb((int)(255 * p.al), acc), Math.Max(1f, 1.2f * k))) g.DrawLine(pen, p.x, p.y, p.x + p.vx * .03f, p.y - p.s); }
            else if (m == "embers")
            {
                p.al -= d * .18f; if (p.al <= 0) { ps.RemoveAt(i); continue; }
                using (var glow = new SolidBrush(Color.FromArgb((int)(60 * p.al), acc))) g.FillEllipse(glow, p.x - p.s * 2.5f, p.y - p.s * 2.5f, p.s * 5, p.s * 5);
                using (var b = new SolidBrush(Color.FromArgb((int)(255 * p.al), acc))) g.FillEllipse(b, p.x - p.s, p.y - p.s, p.s * 2, p.s * 2);
            }
            else using (var b = new SolidBrush(Color.FromArgb((int)(255 * p.al), 255, 255, 255))) g.FillEllipse(b, p.x - p.s, p.y - p.s, p.s * 2, p.s * 2);
            if (p.y > h + 40 * k || p.y < -60 * k || p.x > w + 60 || p.x < -60) ps.RemoveAt(i);
        }
    }
}

// ---------------------------------------------------------------- lyrics view + widget card
class LyricsRenderer
{
    Motifs mo = new Motifs(); Color ca = Color.Gray, cb = Color.Gray, cc = Color.Black; bool init; double tt; int lastIdx = -2; float slide;
    Dictionary<int, float> al = new Dictionary<int, float>(), sc = new Dictionary<int, float>(); string lastKey = "";

    class LL { public List<string> words = new List<string>(); public List<float> xs = new List<float>(), ys = new List<float>(), ws = new List<float>(); public float h; }

    static GraphicsPath Rounded(float x, float y, float w, float h, float r)
    {
        var p = new GraphicsPath(); r = Math.Min(r, Math.Min(w, h) / 2); if (r < 1) { p.AddRectangle(new RectangleF(x, y, w, h)); return p; }
        p.AddArc(x, y, r * 2, r * 2, 180, 90); p.AddArc(x + w - r * 2, y, r * 2, r * 2, 270, 90); p.AddArc(x + w - r * 2, y + h - r * 2, r * 2, r * 2, 0, 90); p.AddArc(x, y + h - r * 2, r * 2, r * 2, 90, 90); p.CloseFigure(); return p;
    }
    static Color Al(Color c, float a) { return Color.FromArgb(Math.Max(0, Math.Min(255, (int)a)), c); }
    static float Ease(float cur, float target, double dt, float speed) { return cur + (target - cur) * (1 - (float)Math.Exp(-dt * speed)); }

    LL Layout(Graphics g, string text, Font f, float maxW, bool center, StringFormat sf)
    {
        var L = new LL(); float x = 0, y = 0, lh = f.GetHeight(g) * 1.02f, space = f.Size * .3f; var rowStart = new List<int>();
        foreach (string w in text.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
        {
            float ww = g.MeasureString(w, f, 100000, sf).Width;
            if (x > 0 && x + ww > maxW) { x = 0; y += lh; }
            L.words.Add(w); L.xs.Add(x); L.ys.Add(y); L.ws.Add(ww); x += ww + space;
        }
        L.h = y + lh;
        if (center)
        {
            int i = 0; while (i < L.words.Count)
            {
                int j = i; while (j + 1 < L.words.Count && L.ys[j + 1] == L.ys[i]) j++;
                float rw = L.xs[j] + L.ws[j] - L.xs[i], off = (maxW - rw) / 2 - L.xs[i]; for (int k = i; k <= j; k++) L.xs[k] += off; i = j + 1;
            }
        }
        return L;
    }

    void Blob(Graphics g, float cx, float cy, float r, Color col, int a)
    {
        using (var p = new GraphicsPath())
        {
            p.AddEllipse(cx - r, cy - r, r * 2, r * 2);
            using (var pg = new PathGradientBrush(p) { CenterColor = Color.FromArgb(a, col), SurroundColors = new[] { Color.FromArgb(0, col) } }) g.FillPath(pg, p);
        }
    }

    void Animate(Config c, Song s, double dt)
    {
        Color ta, tb, tcol;
        if (c.S("LColors") == "Own") { ta = c.C("LAccent"); tb = ta; tcol = Looks.Lerp(Color.Black, ta, .16); }
        else if (s != null) { ta = s.A; tb = s.B; tcol = s.C; } else { ta = Color.FromArgb(120, 150, 160); tb = Color.FromArgb(60, 90, 110); tcol = Color.FromArgb(12, 20, 24); }
        if (!init) { ca = ta; cb = tb; cc = tcol; init = true; }
        double k = 1 - Math.Exp(-dt * 2.2); ca = Looks.Lerp(ca, ta, k); cb = Looks.Lerp(cb, tb, k); cc = Looks.Lerp(cc, tcol, k);
        tt += dt;
    }

    void Cover(Graphics g, Song s, float x, float y, float sz)
    {
        using (var sh = Rounded(x + sz * .02f, y + sz * .05f, sz, sz, sz * .06f)) using (var b = new SolidBrush(Color.FromArgb(70, 0, 0, 0))) g.FillPath(b, sh);
        using (var p = Rounded(x, y, sz, sz, sz * .06f))
        {
            if (s != null && s.Cover != null) { var st = g.Save(); g.SetClip(p); g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.DrawImage(s.Cover, x, y, sz, sz); g.Restore(st); }
            else
            {
                using (var b = new LinearGradientBrush(new RectangleF(x, y, sz, sz), ca, cb, 45f)) g.FillPath(b, p);
                using (var gl = new LinearGradientBrush(new RectangleF(x, y, sz, sz), Color.FromArgb(70, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), 60f)) g.FillPath(gl, p);
            }
        }
    }

    // full-screen lyrics view
    public void Draw(Graphics g, int w, int h, Config c, Song s, double dt)
    {
        var st0 = g.Save(); g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.AntiAlias;
        Animate(c, s, dt);
        using (var br = new LinearGradientBrush(new Rectangle(0, 0, w, h), cc, Color.Black, 45f)) g.FillRectangle(br, 0, 0, w, h);
        Blob(g, (float)(w * (.12 + .12 * Math.Sin(tt * .11))), (float)(h * (.1 + .1 * Math.Cos(tt * .09))), w * .55f, ca, 110);
        Blob(g, (float)(w * (.9 - .1 * Math.Sin(tt * .08))), (float)(h * (.95 - .1 * Math.Cos(tt * .1))), w * .45f, cb, 90);
        string mot = c.S("Motif"); if (mot == "Auto") mot = s != null ? s.Motif : "dust";
        mo.Draw(g, w, h, mot, ca, dt);

        bool showCover = c.B("LShowCover"), showTitle = c.B("LShowTitle"), showWr = c.B("LShowWriter"), showOt = c.B("LShowOther"), showBar = c.B("LShowBar"), showLy = c.B("LShowLyrics");
        var credits = new List<string[]>();
        if (s != null) { if (showWr && s.Writers != "") credits.Add(new[] { "Written by", s.Writers }); if (showOt) { if (s.Producers != "") credits.Add(new[] { "Produced by", s.Producers }); if (s.Year != "") credits.Add(new[] { "Year", s.Year }); } }
        bool anyPanel = s != null && (showCover || showTitle || credits.Count > 0 || showBar);
        string side = c.S("LSide"); float margin = w * .055f, panelW = side == "Center" ? w * .16f : w * .25f;
        float panelX = side == "Right" ? margin : w - margin - panelW;
        string fam = Renderer.FamName(c); int style = c.B("Bold") ? (int)FontStyle.Bold : 0;
        var sf = new StringFormat(StringFormat.GenericTypographic) { FormatFlags = StringFormatFlags.NoWrap | StringFormatFlags.MeasureTrailingSpaces };
        if (anyPanel)
        {
            float cs = showCover ? Math.Min(panelW, h * .4f) : 0, fT = Math.Max(13f, panelW * .075f), fA = fT * .68f, fC = fT * .52f;
            float total = (showCover ? cs + fT * .8f : 0) + (showTitle ? fT * 1.5f + fA * 1.6f : 0) + (credits.Count > 0 ? fT * .6f + credits.Count * fC * 1.7f : 0) + (showBar ? fT * 1.2f : 0);
            float y = Math.Max(h * .04f, (h - total) / 2), px = panelX + (panelW - (showCover ? cs : panelW)) / 2;
            if (showCover) { Cover(g, s, panelX + (panelW - cs) / 2, y, cs); y += cs + fT * .8f; }
            using (var ft = new Font(fam, fT, (FontStyle)style, GraphicsUnit.Pixel)) using (var fa = new Font(fam, fA, FontStyle.Regular, GraphicsUnit.Pixel)) using (var fc = new Font("Segoe UI", fC, FontStyle.Regular, GraphicsUnit.Pixel))
            {
                var rect = new RectangleF(panelX, 0, panelW, 100);
                var tf = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };
                if (showTitle)
                {
                    using (var b = new SolidBrush(Color.White)) g.DrawString(s.T.Title, ft, b, new RectangleF(panelX, y, panelW, fT * 1.5f), tf); y += fT * 1.5f;
                    using (var b = new SolidBrush(Color.FromArgb(185, 255, 255, 255))) g.DrawString(s.T.Artist + (s.T.Album != "" ? " · " + s.T.Album : ""), fa, b, new RectangleF(panelX, y, panelW, fA * 1.6f), tf); y += fA * 1.6f;
                }
                if (credits.Count > 0)
                {
                    y += fT * .3f; using (var pen = new Pen(Color.FromArgb(60, 255, 255, 255), 1)) g.DrawLine(pen, panelX, y, panelX + panelW, y); y += fT * .3f;
                    foreach (var cr in credits)
                    {
                        using (var b = new SolidBrush(Color.FromArgb(130, 255, 255, 255))) g.DrawString(cr[0], fc, b, new RectangleF(panelX, y, panelW * .34f, fC * 1.7f), tf);
                        using (var b = new SolidBrush(Color.FromArgb(215, 255, 255, 255))) g.DrawString(cr[1], fc, b, new RectangleF(panelX + panelW * .34f, y, panelW * .66f, fC * 1.7f), tf); y += fC * 1.7f;
                    }
                }
                if (showBar && s.T.Dur > 0)
                {
                    y += fT * .5f; double pos = s.PosNow(); float bw = panelW, f2 = (float)Math.Min(1, pos / s.T.Dur);
                    using (var b = new SolidBrush(Color.FromArgb(55, 255, 255, 255))) g.FillRectangle(b, panelX, y, bw, 4);
                    using (var b = new SolidBrush(Color.White)) g.FillRectangle(b, panelX, y, bw * f2, 4);
                }
            }
        }
        if (showLy)
        {
            float x0, x1; bool center = side == "Center";
            if (center) { x0 = margin * 1.5f; x1 = w - margin * 1.5f; } else if (side == "Right") { x0 = anyPanel ? panelX + panelW + margin : margin; x1 = w - margin; } else { x0 = margin; x1 = anyPanel ? panelX - margin : w - margin; }
            float maxW = x1 - x0, fs = Math.Max(16f, Math.Min(h * .15f, w * (float)(c.D("LSize") / 1000.0)));
            if (s == null || s.Lines == null)
            {
                string msg = s == null ? "Nothing is playing" : (!s.LyricsDone ? "Looking for lyrics…" : (c.B("Online") ? "No timed lyrics found for this song" : "Online lookups are off (Lyrics tab)"));
                using (var f = new Font(fam, fs * .45f, (FontStyle)style, GraphicsUnit.Pixel)) using (var b = new SolidBrush(Color.FromArgb(150, 255, 255, 255)))
                { var sz = g.MeasureString(msg, f, 100000, sf); g.DrawString(msg, f, b, x0 + (center ? (maxW - sz.Width) / 2 : 0), h / 2f - sz.Height / 2, sf); }
            }
            else DrawLines(g, w, h, c, s, dt, x0, maxW, fs, fam, style, center, sf);
        }
        g.Restore(st0);
    }

    void DrawLines(Graphics g, int w, int h, Config c, Song s, double dt, float x0, float maxW, float fs, string fam, int style, bool center, StringFormat sf)
    {
        double pos = s.PosNow() + c.D("LOffset") / 1000.0; int idx = -1; var lines = s.Lines;
        for (int i = 0; i < lines.Count; i++) if (lines[i].T <= pos) idx = i; else break;
        if (s.Key != lastKey) { lastKey = s.Key; al.Clear(); sc.Clear(); lastIdx = -2; slide = 0; }
        var fonts = new Dictionary<int, Font>(); var lay = new Dictionary<int, LL>(); var order = new List<int>();
        for (int k = idx - 2; k <= idx + 3; k++) if (k >= 0 && k < lines.Count) order.Add(k);
        foreach (int k in order)
        {
            float ta = k == idx ? 255 : k == idx + 1 ? 105 : k == idx - 1 ? 55 : 28, ts = k == idx ? 1f : .82f;
            float ca_; if (!al.TryGetValue(k, out ca_)) ca_ = ta * .3f; al[k] = Ease(ca_, ta, dt, 6f);
            float cs_; if (!sc.TryGetValue(k, out cs_)) cs_ = ts; sc[k] = Ease(cs_, ts, dt, 6f);
            fonts[k] = new Font(fam, fs * sc[k], (FontStyle)style, GraphicsUnit.Pixel); lay[k] = Layout(g, lines[k].Text, fonts[k], maxW, center, sf);
        }
        float gap = fs * .32f, ref_ = idx >= 0 && lay.ContainsKey(idx) ? lay[idx].h : fs, rel;
        if (idx != lastIdx)
        {
            if (lastIdx >= -1 && idx == lastIdx + 1 && lay.ContainsKey(idx - 1)) slide += lay[idx - 1].h / 2 + gap + ref_ / 2; else if (idx != lastIdx) slide = 0;
            lastIdx = idx;
        }
        slide = Ease(slide, 0, dt, 7f);
        float curTop = h / 2f - ref_ / 2 + slide;
        foreach (int k in order)
        {
            float top;
            if (idx < 0) { top = curTop + (k - idx - 1) * (fs + gap) + (fs - 0); top = h / 2f + (k) * (fs * 1.3f + gap); }
            else if (k == idx) top = curTop;
            else if (k > idx) { top = curTop + ref_ + gap; for (int j = idx + 1; j < k; j++) top += lay[j].h + gap; }
            else { top = curTop - gap - lay[k].h; for (int j = idx - 1; j > k; j--) top -= lay[j].h + gap; }
            var L = lay[k]; Color white = Color.White;
            double p = 0; if (k == idx) { double nextT = k + 1 < lines.Count ? lines[k + 1].T : lines[k].T + 4; p = (pos - lines[k].T) / Math.Max(.3, Math.Min(nextT - lines[k].T, 7) * .85); }
            int tot = 0; foreach (string wd in L.words) tot += wd.Length + 1; int acc = 0;
            for (int i = 0; i < L.words.Count; i++)
            {
                bool lit = k == idx && (double)acc / Math.Max(1, tot) <= p; acc += L.words[i].Length + 1;
                float a = al[k] * (k == idx ? (lit ? 1f : .4f) : 1f);
                float x = x0 + L.xs[i], y = top + L.ys[i];
                if (lit && c.B("NumGlow")) using (var gb = new SolidBrush(Al(ca, 60))) for (int d = 0; d < 4; d++) g.DrawString(L.words[i], fonts[k], gb, x + (d % 2 == 0 ? -2 : 2), y + (d < 2 ? -2 : 2), sf);
                using (var b = new SolidBrush(Al(white, a))) g.DrawString(L.words[i], fonts[k], b, x, y, sf);
            }
        }
        foreach (var f in fonts.Values) f.Dispose();
    }

    // small floating card
    public void DrawWidget(Graphics g, int w, int h, Config c, Song s, double dt)
    {
        var st0 = g.Save(); g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.AntiAlias;
        Animate(c, s, dt);
        using (var card = Rounded(0, 0, w - 1, h - 1, h * .16f))
        {
            using (var br = new LinearGradientBrush(new Rectangle(0, 0, w, h), Looks.Lerp(cc, ca, .22), Looks.Lerp(Color.Black, cc, .6), 40f)) g.FillPath(br, card);
            using (var pen = new Pen(Color.FromArgb(45, 255, 255, 255), 1)) g.DrawPath(pen, card);
        }
        string fam = Renderer.FamName(c); int style = c.B("Bold") ? (int)FontStyle.Bold : 0; float pad = h * .1f, x = pad;
        var sf = new StringFormat(StringFormat.GenericTypographic) { FormatFlags = StringFormatFlags.NoWrap | StringFormatFlags.MeasureTrailingSpaces };
        if (s == null)
        {
            using (var f = new Font(fam, h * .14f, (FontStyle)style, GraphicsUnit.Pixel)) using (var b = new SolidBrush(Color.FromArgb(150, 255, 255, 255))) g.DrawString("Nothing is playing", f, b, pad * 1.5f, h / 2f - f.Height / 2f, sf);
            g.Restore(st0); return;
        }
        float master = s.T.Playing ? 1f : .55f;
        if (c.B("LShowCover")) { float cs = h - pad * 2; Cover(g, s, pad, pad, cs); x += cs + pad; }
        float tw = w - x - pad, y = pad * .8f;
        var tf = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };
        if (c.B("LShowTitle"))
        {
            using (var f = new Font(fam, h * .115f, (FontStyle)style, GraphicsUnit.Pixel)) using (var b = new SolidBrush(Al(Color.White, 255 * master))) { g.DrawString(s.T.Title, f, b, new RectangleF(x, y, tw, f.Height), tf); y += f.Height; }
            using (var f = new Font("Segoe UI", h * .085f, FontStyle.Regular, GraphicsUnit.Pixel)) using (var b = new SolidBrush(Al(Color.White, 170 * master))) { g.DrawString(s.T.Artist, f, b, new RectangleF(x, y, tw, f.Height), tf); y += f.Height * 1.1f; }
        }
        if (c.B("LShowLyrics"))
        {
            double pos = s.PosNow() + c.D("LOffset") / 1000.0; int idx = -1;
            if (s.Lines != null) for (int i = 0; i < s.Lines.Count; i++) if (s.Lines[i].T <= pos) idx = i; else break;
            float bottom = h - pad * (c.B("LShowBar") ? 1.5f : .8f), fs = h * .13f;
            string text = s.Lines == null ? (s.LyricsDone ? "No timed lyrics for this song" : "Looking for lyrics…") : (idx >= 0 ? s.Lines[idx].Text : "♪");
            for (int tries = 0; tries < 3; tries++)
            {
                using (var f = new Font(fam, fs, (FontStyle)style, GraphicsUnit.Pixel))
                {
                    var L = Layout(g, text, f, tw, false, sf);
                    if (L.h > bottom - y && tries < 2) { fs *= .82f; continue; }
                    double p = 1; if (s.Lines != null && idx >= 0) { double nt = idx + 1 < s.Lines.Count ? s.Lines[idx + 1].T : s.Lines[idx].T + 4; p = (pos - s.Lines[idx].T) / Math.Max(.3, Math.Min(nt - s.Lines[idx].T, 7) * .85); }
                    int tot = 0; foreach (string wd in L.words) tot += wd.Length + 1; int acc = 0; float ty = y + Math.Max(0, (bottom - y - L.h) / 2);
                    for (int i = 0; i < L.words.Count; i++)
                    {
                        bool lit = s.Lines == null || (double)acc / Math.Max(1, tot) <= p; acc += L.words[i].Length + 1;
                        using (var b = new SolidBrush(Al(Color.White, (lit ? 255 : 100) * master))) g.DrawString(L.words[i], f, b, x + L.xs[i], ty + L.ys[i], sf);
                    }
                }
                break;
            }
        }
        if (c.B("LShowBar") && s.T.Dur > 0)
        {
            float by = h - pad * .75f, bw = w - pad * 2, f2 = (float)Math.Min(1, s.PosNow() / s.T.Dur);
            using (var b = new SolidBrush(Color.FromArgb(55, 255, 255, 255))) g.FillRectangle(b, pad, by, bw, 3);
            using (var b = new SolidBrush(Al(Color.White, 230 * master))) g.FillRectangle(b, pad, by, bw * f2, 3);
        }
        g.Restore(st0);
    }
}

// ---------------------------------------------------------------- the floating widget (its own small window)
class Widget : Form
{
    public const string MutexName = "Driftime.Widget", QuitEvent = "Driftime.Widget.Quit", ReloadEvent = "Driftime.Widget.Reload";
    Config c; LyricsRenderer r = new LyricsRenderer(); System.Windows.Forms.Timer t = new System.Windows.Forms.Timer { Interval = 33 }; DateTime last = DateTime.Now; EventWaitHandle quit, reload;
    ContextMenuStrip menu = new ContextMenuStrip(); ToolStripMenuItem lockItem;
    [System.Runtime.InteropServices.DllImport("user32")] static extern bool ReleaseCapture();
    [System.Runtime.InteropServices.DllImport("user32")] static extern IntPtr SendMessage(IntPtr h, int m, IntPtr w, IntPtr l);

    public static bool IsRunning() { try { Mutex m; if (Mutex.TryOpenExisting(MutexName, out m)) { m.Dispose(); return true; } } catch { } return false; }
    public static void Signal(string name) { try { EventWaitHandle e; if (EventWaitHandle.TryOpenExisting(name, out e)) { e.Set(); e.Dispose(); } } catch { } }

    public Widget()
    {
        c = Config.Load();
        FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true; StartPosition = FormStartPosition.Manual; DoubleBuffered = true; BackColor = Color.Black;
        quit = new EventWaitHandle(false, EventResetMode.AutoReset, QuitEvent); reload = new EventWaitHandle(false, EventResetMode.AutoReset, ReloadEvent);
        menu.Items.Add("Open Driftime settings", null, (o, e) => { try { Process.Start(Application.ExecutablePath); } catch { } });
        lockItem = new ToolStripMenuItem("Lock position") { CheckOnClick = true }; lockItem.CheckedChanged += (o, e) => { var f = Config.Load(); f.Set("WidgetLock", lockItem.Checked ? "1" : "0"); f.Save(); c = f; };
        menu.Items.Add(lockItem);
        menu.Items.Add("Close widget", null, (o, e) => { var f = Config.Load(); f.Set("WidgetOn", "0"); f.Save(); Application.Exit(); });
        ContextMenuStrip = menu;
        Apply(true);
        MouseDown += (o, e) => { if (e.Button == MouseButtons.Left && !c.B("WidgetLock")) { ReleaseCapture(); SendMessage(Handle, 0xA1, (IntPtr)2, IntPtr.Zero); } };
        ResizeEnd += (o, e) => { var f = Config.Load(); f.Set("WidgetX", Left.ToString()); f.Set("WidgetY", Top.ToString()); f.Save(); c = f; };
        t.Tick += (o, e) => OnTick(); t.Start();
        Hub.Start();
    }
    protected override bool ShowWithoutActivation { get { return true; } }
    protected override CreateParams CreateParams { get { var p = base.CreateParams; p.ExStyle |= 0x08000000 | 0x80; return p; } }   // no focus steal, not in Alt+Tab

    public static Size SizeFor(string sz) { return sz == "Small" ? new Size(330, 104) : sz == "Large" ? new Size(520, 170) : new Size(420, 132); }
    void Apply(bool first)
    {
        Size sz0 = SizeFor(c.S("WidgetSize")); int w = sz0.Width, h = sz0.Height;
        Size = new Size(w, h); Opacity = Math.Max(.3, Math.Min(1.0, c.D("WidgetOpacity") / 100.0)); lockItem.Checked = c.B("WidgetLock");
        using (var p = new GraphicsPath()) { int rr = (int)(h * .32); p.AddArc(0, 0, rr, rr, 180, 90); p.AddArc(w - rr, 0, rr, rr, 270, 90); p.AddArc(w - rr, h - rr, rr, rr, 0, 90); p.AddArc(0, h - rr, rr, rr, 90, 90); p.CloseFigure(); Region = new Region(p); }
        int x = (int)c.D("WidgetX"), y = (int)c.D("WidgetY"); var wa = Screen.PrimaryScreen.WorkingArea;
        if (c.S("WidgetX") == "-1" || !SystemInformation.VirtualScreen.Contains(new Point(x + 20, y + 20))) { x = wa.Right - w - 24; y = wa.Bottom - h - 24; }
        Location = new Point(x, y);
    }
    void OnTick()
    {
        if (quit.WaitOne(0)) { Application.Exit(); return; }
        if (reload.WaitOne(0)) { c = Config.Load(); Apply(false); }
        double dt = Math.Min(.2, (DateTime.Now - last).TotalSeconds); last = DateTime.Now;
        Song s = Hub.Current; bool want = !c.B("WidgetAuto") || s != null;
        if (want != Visible) { if (want) { Show(); t.Interval = 33; } else { Hide(); t.Interval = 400; } }
        if (Visible) Invalidate();
    }
    protected override void OnPaintBackground(PaintEventArgs e) { }
    protected override void OnPaint(PaintEventArgs e) { r.DrawWidget(e.Graphics, ClientSize.Width, ClientSize.Height, c, Hub.Current, (DateTime.Now - last).TotalSeconds + .033); }
}
