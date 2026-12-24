// Second Row - https://github.com/gorukmezadm-hub/taskbar-second-row (MIT)
// Ikinci gorev cubugu: Windows gorev cubugunun ustunde, her acik pencereyi adiyla gosteren sira.
// Yonetici izni gerekmez, Windows'un kendi dosyalarina dokunmaz. Kapatinca ekran eski haline doner.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows.Automation;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: System.Reflection.AssemblyTitle("Second Row")]
[assembly: System.Reflection.AssemblyVersion(Guncelle.Surum + ".0")]

class Pencere {
    public IntPtr H; public uint Pid; public string Ad, Kisa = "", Grup, Prog = "", Urun = ""; public int Sayi = -1; public Icon Simge; public DateTime SimgeZamani; public int Sira;
    public Rectangle Yer; public Font Yazi; public int En; public int Ekr; // Ekr: hangi ekranda (soldan saga)
    public bool Ayrac; public int BosSol, BosSag; // ekranlar arasi kirmizi cizgi; bos ekranin yeri genis birakilir
}

// Ana ekranin gercek yeri ve olcegi. Ekran takilip cikarilinca ya da olcek degisince program calisirken degisir;
// .NET'in Screen sinifi ve punto yazilar acilistaki olcekte kaldigi icin dogrudan Windows'a sorulur.
static class Ekran {
    [StructLayout(LayoutKind.Sequential)] struct RECT { public int L, T, R, B; }
    [StructLayout(LayoutKind.Sequential)] struct BILGI { public int boy; public RECT ekran, is_; public uint bayrak; }
    [DllImport("user32.dll")] static extern IntPtr MonitorFromPoint(Point p, uint f);
    [DllImport("user32.dll")] static extern bool GetMonitorInfo(IntPtr m, ref BILGI b);
    [DllImport("shcore.dll")] static extern int GetDpiForMonitor(IntPtr m, int tip, out uint x, out uint y);
    [DllImport("user32.dll")] static extern bool SetProcessDpiAwarenessContext(IntPtr c);
    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
    public static Rectangle Yer; public static float Olcek = 1f;
    public static void Baslat() { try { if (SetProcessDpiAwarenessContext(new IntPtr(-4))) return; } catch { } SetProcessDPIAware(); } // her ekranin kendi olcegi
    public static bool Degisti() { // yeni degerleri okur
        IntPtr m = MonitorFromPoint(Point.Empty, 1); BILGI b = new BILGI(); b.boy = Marshal.SizeOf(typeof(BILGI)); if (!GetMonitorInfo(m, ref b)) return false;
        uint x = 96, y; try { if (GetDpiForMonitor(m, 0, out x, out y) != 0) x = 96; } catch { using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) x = (uint)g.DpiX; }
        Rectangle r = Rectangle.FromLTRB(b.ekran.L, b.ekran.T, b.ekran.R, b.ekran.B); float o = x / 96f;
        if (r.Width < 1 || (r == Yer && o == Olcek)) return false; Yer = r; Olcek = o; return true;
    }
    delegate bool EkranProc(IntPtr m, IntPtr dc, ref RECT r, IntPtr l);
    [DllImport("user32.dll")] static extern bool EnumDisplayMonitors(IntPtr dc, IntPtr r, EkranProc p, IntPtr l);
    [DllImport("user32.dll")] static extern IntPtr MonitorFromWindow(IntPtr h, uint f);
    static readonly List<KeyValuePair<IntPtr, Point>> hepsi = new List<KeyValuePair<IntPtr, Point>>();
    public static int Sayi { get { return Math.Max(1, hepsi.Count); } }
    public static void Say() { // ekranlar soldan saga, ayni hizadaysa yukaridan asagi
        hepsi.Clear(); EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, delegate(IntPtr m, IntPtr dc, ref RECT r, IntPtr l) { hepsi.Add(new KeyValuePair<IntPtr, Point>(m, new Point(r.L, r.T))); return true; }, IntPtr.Zero);
        hepsi.Sort(delegate(KeyValuePair<IntPtr, Point> a, KeyValuePair<IntPtr, Point> b) { int c = a.Value.X.CompareTo(b.Value.X); return c != 0 ? c : a.Value.Y.CompareTo(b.Value.Y); });
    }
    public static int Hangi(IntPtr h) { IntPtr m = MonitorFromWindow(h, 2); int i = hepsi.FindIndex(delegate(KeyValuePair<IntPtr, Point> x) { return x.Key == m; }); return Math.Max(0, i); } // kucultulmusse onceki yeri sayilir
    public static int Hangi(Point n) { IntPtr m = MonitorFromPoint(n, 2); return Math.Max(0, hepsi.FindIndex(delegate(KeyValuePair<IntPtr, Point> x) { return x.Key == m; })); }
    public static bool Bilgi(int i, out Rectangle alan, out float olcek) { // calisma alani ve olcek
        alan = Rectangle.Empty; olcek = 1; if (i < 0 || i >= hepsi.Count) return false;
        BILGI b = new BILGI(); b.boy = Marshal.SizeOf(typeof(BILGI)); if (!GetMonitorInfo(hepsi[i].Key, ref b)) return false;
        uint x, y; try { if (GetDpiForMonitor(hepsi[i].Key, 0, out x, out y) == 0) olcek = x / 96f; } catch { }
        alan = Rectangle.FromLTRB(b.is_.L, b.is_.T, b.is_.R, b.is_.B); return true;
    }
    public static Font Yazi(string ad, float punto) { return new Font(ad, punto * 96 / 72 * Olcek, GraphicsUnit.Pixel); }
}

static class Cizim {
    public static GraphicsPath Yuvarlak(RectangleF r, float yc) {
        float c = Math.Max(0.1f, Math.Min(2 * yc, Math.Min(r.Width, r.Height))); GraphicsPath p = new GraphicsPath();
        p.AddArc(r.X, r.Y, c, c, 180, 90); p.AddArc(r.Right - c, r.Y, c, c, 270, 90);
        p.AddArc(r.Right - c, r.Bottom - c, c, c, 0, 90); p.AddArc(r.X, r.Bottom - c, c, c, 90, 90); p.CloseFigure(); return p;
    }
    static Color Ton(Color c, int d) { return Color.FromArgb(Math.Max(0, Math.Min(255, c.R + d)), Math.Max(0, Math.Min(255, c.G + d)), Math.Max(0, Math.Min(255, c.B + d))); }
    // Kabarik dugme: yumusak golge, yukaridan isik, ince parlak kenar
    public static void Dugme(Graphics g, Rectangle r, Color renk, float olcek, bool acikTema, int guc) {
        float yc = 7 * olcek; SmoothingMode eski = g.SmoothingMode; g.SmoothingMode = SmoothingMode.AntiAlias;
        RectangleF q = new RectangleF(r.X + 0.5f, r.Y + 0.5f, r.Width - 1, r.Height - 2);
        for (int i = 3; i >= 1; i--) {
            RectangleF s = RectangleF.Inflate(q, i * 0.6f * olcek, i * 0.5f * olcek); s.Offset(0, 1.3f * olcek);
            using (GraphicsPath p = Yuvarlak(s, yc + i * 0.5f)) using (SolidBrush f = new SolidBrush(Color.FromArgb(acikTema ? 16 : 48, 0, 0, 0))) g.FillPath(f, p);
        }
        using (GraphicsPath p = Yuvarlak(q, yc)) {
            using (LinearGradientBrush f = new LinearGradientBrush(new RectangleF(q.X, q.Y - 1, q.Width, q.Height + 2), Ton(renk, guc), Ton(renk, -guc), 90f)) g.FillPath(f, p);
            using (LinearGradientBrush f = new LinearGradientBrush(new RectangleF(q.X, q.Y - 1, q.Width, q.Height + 2), Color.FromArgb(acikTema ? 255 : 70, 255, 255, 255), acikTema ? Color.FromArgb(45, 0, 0, 0) : Color.FromArgb(14, 255, 255, 255), 90f))
            using (Pen k = new Pen(f, 1f)) g.DrawPath(k, p);
        }
        g.SmoothingMode = eski;
    }
}

// Pencereyi baska ekrana tasir: ayni goreli yere, ayni gorunen boyda; tam ekransa orada da tam ekran olur
static class Tasi {
    [StructLayout(LayoutKind.Sequential)] struct RECT { public int L, T, R, B; }
    [StructLayout(LayoutKind.Sequential)] struct YERLESIM { public int boy, bayrak, durum; public Point enk, enb; public RECT normal; }
    [DllImport("user32.dll")] static extern bool GetWindowPlacement(IntPtr h, ref YERLESIM y);
    [DllImport("user32.dll")] static extern bool SetWindowPlacement(IntPtr h, ref YERLESIM y);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out RECT r);
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr a, int x, int y, int w, int hh, uint f);
    [DllImport("user32.dll")] static extern bool ShowWindowAsync(IntPtr h, int c);
    static int Orantila(int bas, int boy, int kBas, int kBoy, int hBas, int hBoy, int yeniBoy) {
        double o = kBoy <= boy ? 0 : Math.Max(0, Math.Min(1, (double)(bas - kBas) / (kBoy - boy))); return hBas + (int)(o * (hBoy - yeniBoy));
    }
    static RECT Yeni(RECT r, Rectangle k, float ko, Rectangle h, float ho) {
        int w = Math.Min(h.Width, (int)((r.R - r.L) * ho / ko)), b = Math.Min(h.Height, (int)((r.B - r.T) * ho / ko)); RECT y = new RECT();
        y.L = Orantila(r.L, r.R - r.L, k.X, k.Width, h.X, h.Width, w); y.T = Orantila(r.T, r.B - r.T, k.Y, k.Height, h.Y, h.Height, b); y.R = y.L + w; y.B = y.T + b; return y;
    }
    public static void Basla(IntPtr p, int kaynak, int hedef, Action<bool> bitti) { // cevap vermeyen pencere cubugu bekletmesin diye arkada
        Rectangle k, h; float ko, ho; if (!Ekran.Bilgi(kaynak, out k, out ko) || !Ekran.Bilgi(hedef, out h, out ho)) { bitti(false); return; }
        ThreadPool.QueueUserWorkItem(delegate {
            YERLESIM y = new YERLESIM(); y.boy = Marshal.SizeOf(typeof(YERLESIM)); bool ok = GetWindowPlacement(p, ref y);
            if (ok && (y.durum == 2 || y.durum == 3)) { // kucultulmus ya da tam ekran: once asil yeri tasinir
                bool tam = y.durum == 3 || (y.bayrak & 2) != 0; y.normal = Yeni(y.normal, k, ko, h, ho); y.durum = 1; y.bayrak = 4;
                ok = SetWindowPlacement(p, ref y); Thread.Sleep(150); if (tam) ShowWindowAsync(p, 3);
            } else if (ok) {
                RECT r; ok = GetWindowRect(p, out r); r = Yeni(r, k, ko, h, ho);
                for (int i = 0; ok && i < 2; i++) { ok = SetWindowPos(p, IntPtr.Zero, r.L, r.T, r.R - r.L, r.B - r.T, 0x4014); Thread.Sleep(150); } // ikincisi: program yeni olcege gore boyunu degistirdiyse duzeltir
            }
            Thread.Sleep(250); bitti(ok && Ekran.Hangi(p) == hedef);
        });
    }
}

// Surukleme sirasinda cubuktan kalkip imlecle gelen dugme (saydam pencere); birakilinca ucar ya da sonup kaybolur
class SurukDugmesi : Form {
    [StructLayout(LayoutKind.Sequential, Pack = 1)] struct KARISIM { public byte islem, bayrak, alfa, bicim; }
    [DllImport("user32.dll")] static extern bool UpdateLayeredWindow(IntPtr h, IntPtr ekran, ref Point yer, ref Size boy, IntPtr kaynak, ref Point bas, int renk, ref KARISIM k, int f);
    [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr h);
    [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr h, IntPtr dc);
    [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
    [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc, IntPtr o);
    [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr o);
    Bitmap resim; Point yer; public Point Konum { get { return yer; } } System.Windows.Forms.Timer saat;
    public SurukDugmesi() { FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true; StartPosition = FormStartPosition.Manual; AutoScaleMode = AutoScaleMode.None; Text = "Suruklenen dugme"; Bounds = new Rectangle(0, 0, 1, 1); }
    protected override bool ShowWithoutActivation { get { return true; } }
    protected override CreateParams CreateParams { get { CreateParams c = base.CreateParams; c.ExStyle |= 0x08000000 | 0x80 | 0x8 | 0x20 | 0x80000; return c; } } // imlece engel olmaz
    protected override void OnFormClosed(FormClosedEventArgs e) { if (saat != null) saat.Dispose(); if (resim != null) resim.Dispose(); resim = null; base.OnFormClosed(e); }
    public void Goster(Bitmap b, Point p) { if (resim != null) resim.Dispose(); resim = b; yer = p; Bas(b, p, 255); if (!Visible) { Show(); Bas(b, p, 255); } }
    void Bas(Bitmap b, Point p, byte alfa) {
        IntPtr e = GetDC(IntPtr.Zero), m = CreateCompatibleDC(e), hb = b.GetHbitmap(Color.FromArgb(0)), eski = SelectObject(m, hb);
        Size s = b.Size; Point sifir = Point.Empty; KARISIM k = new KARISIM(); k.alfa = alfa; k.bicim = 1; UpdateLayeredWindow(Handle, e, ref p, ref s, m, ref sifir, 0, ref k, 2);
        SelectObject(m, eski); DeleteObject(hb); DeleteDC(m); ReleaseDC(IntPtr.Zero, e);
    }
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr a, int x, int y, int w, int hh, uint f);
    public void UsteAl() { SetWindowPos(Handle, new IntPtr(-1), 0, 0, 0, 0, 0x13); }
    public void Uc(Point hedef, float olcekSon, int alfaSon, int ms) { // hedefe kayar, kuculur, soner, kapanir
        if (resim == null) { Close(); return; } Point ilk = yer; Stopwatch w = Stopwatch.StartNew(); saat = new System.Windows.Forms.Timer(); saat.Interval = 15;
        saat.Tick += delegate {
            double o = Math.Min(1, w.ElapsedMilliseconds / (double)ms); if (o >= 1 || resim == null) { Close(); return; } o = o * (2 - o);
            float k = (float)(1 + (olcekSon - 1) * o); int en = Math.Max(1, (int)(resim.Width * k)), boy = Math.Max(1, (int)(resim.Height * k));
            using (Bitmap b = new Bitmap(en, boy, System.Drawing.Imaging.PixelFormat.Format32bppPArgb)) {
                using (Graphics g = Graphics.FromImage(b)) { g.InterpolationMode = InterpolationMode.HighQualityBilinear; g.DrawImage(resim, 0, 0, en, boy); }
                Bas(b, new Point((int)(ilk.X + (hedef.X - ilk.X) * o) + (resim.Width - en) / 2, (int)(ilk.Y + (hedef.Y - ilk.Y) * o) + (resim.Height - boy) / 2), (byte)(255 + (alfaSon - 255) * o));
            }
        }; saat.Start();
    }
}

// Buyuk canli onizleme (DWM)
class Onizleme : Form {
    [StructLayout(LayoutKind.Sequential)] struct RECT { public int L, T, R, B; }
    [StructLayout(LayoutKind.Sequential)] struct SIZE { public int W, H; }
    [StructLayout(LayoutKind.Sequential)] struct OZELLIK { public uint bayrak; public RECT hedef, kaynak; public byte opak; [MarshalAs(UnmanagedType.Bool)] public bool gorunur; [MarshalAs(UnmanagedType.Bool)] public bool yalnizIc; }
    [StructLayout(LayoutKind.Sequential)] struct YERLESIM { public int boy, bayrak, durum; public Point enk, enb; public RECT normal; }
    [DllImport("dwmapi.dll")] static extern int DwmRegisterThumbnail(IntPtr hedef, IntPtr kaynak, out IntPtr id);
    [DllImport("dwmapi.dll")] static extern int DwmUnregisterThumbnail(IntPtr id);
    [DllImport("dwmapi.dll")] static extern int DwmQueryThumbnailSourceSize(IntPtr id, out SIZE s);
    [DllImport("dwmapi.dll")] static extern int DwmUpdateThumbnailProperties(IntPtr id, ref OZELLIK o);
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int s);
    [DllImport("user32.dll")] static extern bool GetWindowPlacement(IntPtr h, ref YERLESIM y);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
    const int EN = 1120, BOY = 700; // en buyuk onizleme boyu (%100 olcekte)
    public readonly IntPtr Kaynak; readonly string ad; readonly Icon simge; readonly bool acik; readonly int ust, kenar; IntPtr kucuk;
    public Onizleme(Pencere p, Rectangle dugme, float olcek, bool acikTema) {
        Kaynak = p.H; ad = p.Ad; simge = p.Simge; acik = acikTema; ust = (int)(30 * olcek); kenar = (int)(8 * olcek);
        FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true; StartPosition = FormStartPosition.Manual;
        AutoScaleMode = AutoScaleMode.None; DoubleBuffered = true; Text = "Onizleme"; Font = Ekran.Yazi("Segoe UI", 9.5f);
        int kod = DwmRegisterThumbnail(Handle, Kaynak, out kucuk); SIZE s = new SIZE(); if (kod == 0) DwmQueryThumbnailSourceSize(kucuk, out s);
        if (IsIconic(Kaynak) || s.W < 50 || s.H < 50) { // kucultulmus pencerede asil boyu al
            YERLESIM y = new YERLESIM(); y.boy = Marshal.SizeOf(typeof(YERLESIM));
            if (GetWindowPlacement(Kaynak, ref y) && (s.W < 200 || s.H < 100)) {
                Rectangle ek = Screen.FromPoint(new Point(y.normal.L + 10, y.normal.T + 10)).WorkingArea; bool tam = (y.bayrak & 2) != 0;
                s.W = tam ? ek.Width : y.normal.R - y.normal.L; s.H = tam ? ek.Height : y.normal.B - y.normal.T;
            }
        }
        Rectangle ekran = Ekran.Yer; // ekrana sigmazsa kucult
        double buy = olcek * Ayar.OnizBoy / 100, o = Math.Min(Math.Min(EN * buy, ekran.Width - 4 * kenar) / Math.Max(1, s.W), Math.Min(BOY * buy, dugme.Top - ekran.Top - ust - 3 * kenar) / Math.Max(1, s.H)); int w = Math.Max(1, (int)(s.W * o)), h = Math.Max(1, (int)(s.H * o));
        int gw = Math.Max(w, (int)(260 * olcek)) + 2 * kenar, gh = h + ust + kenar; Rectangle e = Ekran.Yer;
        Bounds = new Rectangle(Math.Max(e.Left + kenar, Math.Min(dugme.X + dugme.Width / 2 - gw / 2, e.Right - gw - kenar)), Math.Max(e.Top, dugme.Top - gh - kenar), gw, gh);
        if (kucuk != IntPtr.Zero) {
            int x = (gw - w) / 2; OZELLIK z = new OZELLIK(); z.bayrak = 1 | 4 | 8; z.opak = 255; z.gorunur = true;
            z.hedef.L = x; z.hedef.T = ust; z.hedef.R = x + w; z.hedef.B = ust + h; DwmUpdateThumbnailProperties(kucuk, ref z);
        }
    }
    protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); int v = 2; try { DwmSetWindowAttribute(Handle, 33, ref v, 4); } catch { } }
    protected override bool ShowWithoutActivation { get { return true; } }
    protected override CreateParams CreateParams { get { CreateParams c = base.CreateParams; c.ExStyle |= 0x08000000 | 0x80 | 0x8; return c; } }
    protected override void OnFormClosed(FormClosedEventArgs e) { if (kucuk != IntPtr.Zero) DwmUnregisterThumbnail(kucuk); kucuk = IntPtr.Zero; base.OnFormClosed(e); }
    protected override void OnPaint(PaintEventArgs e) {
        Graphics g = e.Graphics; g.Clear(acik ? Color.FromArgb(243, 243, 246) : Color.FromArgb(43, 43, 46)); int s = ust / 2;
        if (simge != null) try { g.DrawIcon(simge, new Rectangle(kenar + 2, (ust - s) / 2, s, s)); } catch { }
        TextRenderer.DrawText(g, ad, Font, new Rectangle(kenar + s + 8, 0, Width - 2 * kenar - s - 8, ust), acik ? Color.Black : Color.White, TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
    }
}

// Kisayol (.lnk) okuma/yazma; Unicode oldugu icin Turkce adlar bozulmaz
static class Kisayol {
    [ComImport, Guid("00021401-0000-0000-C000-000000000046")] class ShellLink { }
    [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("000214F9-0000-0000-C000-000000000046")] interface IShellLinkW {
        void GetPath([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder s, int n, IntPtr fd, uint f); void GetIDList(out IntPtr p); void SetIDList(IntPtr p);
        void GetDescription([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder s, int n); void SetDescription([MarshalAs(UnmanagedType.LPWStr)] string s);
        void GetWorkingDirectory([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder s, int n); void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string s);
        void GetArguments([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder s, int n); void SetArguments([MarshalAs(UnmanagedType.LPWStr)] string s);
        void GetHotkey(out short k); void SetHotkey(short k); void GetShowCmd(out int c); void SetShowCmd(int c);
        void GetIconLocation([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder s, int n, out int i); void SetIconLocation([MarshalAs(UnmanagedType.LPWStr)] string s, int i);
        void SetRelativePath([MarshalAs(UnmanagedType.LPWStr)] string s, uint r); void Resolve(IntPtr h, uint f); void SetPath([MarshalAs(UnmanagedType.LPWStr)] string s);
    }
    public static string[] Oku(string yol) { // hedef, parametre, klasor, aciklama
        IShellLinkW l = (IShellLinkW)new ShellLink(); ((System.Runtime.InteropServices.ComTypes.IPersistFile)l).Load(yol, 0);
        StringBuilder a = new StringBuilder(1024), b = new StringBuilder(1024), c = new StringBuilder(1024), d = new StringBuilder(1024);
        l.GetPath(a, 1024, IntPtr.Zero, 0); l.GetArguments(b, 1024); l.GetWorkingDirectory(c, 1024); l.GetDescription(d, 1024);
        return new string[] { a.ToString(), b.ToString(), c.ToString(), d.ToString() };
    }
    public static void Yaz(string yol, string hedef) {
        IShellLinkW l = (IShellLinkW)new ShellLink(); l.SetPath(hedef); l.SetWorkingDirectory(System.IO.Path.GetDirectoryName(hedef));
        ((System.Runtime.InteropServices.ComTypes.IPersistFile)l).Save(yol, true);
    }
    public static void Aciklama(string yol, string s) {
        IShellLinkW l = (IShellLinkW)new ShellLink(); System.Runtime.InteropServices.ComTypes.IPersistFile p = (System.Runtime.InteropServices.ComTypes.IPersistFile)l;
        p.Load(yol, 2); l.SetDescription(s); p.Save(yol, true);
    }
    public static bool Gizli(string yol) { try { string a = Oku(yol)[3]; return a == "gizli" || a == "hidden"; } catch { return false; } }
    public static bool Betik(string yol) { try { string h = Oku(yol)[0].ToLowerInvariant(); return h.EndsWith(".bat") || h.EndsWith(".cmd"); } catch { return false; } }
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct SHFILEOPSTRUCT { public IntPtr hwnd; public uint islem; public string kimden, kime; public ushort bayrak; public int iptal; public IntPtr esleme; public string baslik; }
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern int SHFileOperation(ref SHFILEOPSTRUCT s);
    public static bool CopeAt(string yol) { SHFILEOPSTRUCT s = new SHFILEOPSTRUCT(); s.islem = 3; s.kimden = yol + "\0"; s.bayrak = 0x40 | 0x10 | 0x4 | 0x400; return SHFileOperation(ref s) == 0; } // geri alinabilir
}

// Sag tik menusu: cubuk hic etkin pencere olmadigi icin disariya tiklaninca kendimiz kapatiriz
static class Menu2 {
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int k);
    public static void Goster(ContextMenuStrip m, Control c, Point n) {
        System.Windows.Forms.Timer s = new System.Windows.Forms.Timer(); s.Interval = 40; bool birakildi = false;
        s.Tick += delegate {
            bool basili = (GetAsyncKeyState(1) & 0x8000) != 0 || (GetAsyncKeyState(2) & 0x8000) != 0; if (!basili) birakildi = true;
            if (basili && birakildi && !m.Bounds.Contains(Cursor.Position)) m.Close();
        };
        m.Closed += delegate { s.Dispose(); }; s.Start(); m.Font = Ekran.Yazi("Segoe UI", 9f); m.Show(c, n, ToolStripDropDownDirection.AboveLeft);
    }
}

class KutuPenceresi : Form {
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int s);
    readonly float olcek;
    protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); int v = 2; try { DwmSetWindowAttribute(Handle, 33, ref v, 4); } catch { } } // Windows 11 yuvarlak kose + golge
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int k);
    readonly List<string> dosya = new List<string>(); readonly List<Icon> simge = new List<Icon>();
    readonly System.Windows.Forms.Timer saat = new System.Windows.Forms.Timer();
    readonly Action<string> calistir; readonly Action ekle; readonly ToolTip ipucu = new ToolTip(); readonly int bas; bool menuAcik, artiUstunde; Rectangle dugme; readonly string yer;
    Rectangle Arti { get { int b = bas - kenar / 2; return new Rectangle(Width - kenar - b, kenar, b, b); } }
    readonly bool acik; readonly int satirBoyu, kenar, sb; int ustunde = -1;
    public KutuPenceresi(string klasor, Rectangle dugme, float olcek, bool acikTema, Action<string> c, Action ekleme) {
        this.olcek = olcek; this.dugme = dugme; yer = klasor; calistir = c; ekle = ekleme; acik = acikTema;
        satirBoyu = (int)(38 * olcek); kenar = (int)(6 * olcek); sb = (int)(24 * olcek); bas = (int)(30 * olcek);
        FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true; StartPosition = FormStartPosition.Manual;
        AutoScaleMode = AutoScaleMode.None; DoubleBuffered = true; Text = "Hizli erisim kutusu"; Font = Ekran.Yazi("Segoe UI", 10f); Doldur();
        saat.Interval = 40; saat.Tick += delegate { // disariya tiklaninca kapan
            bool basili = (GetAsyncKeyState(1) & 0x8000) != 0 || (GetAsyncKeyState(2) & 0x8000) != 0;
            if (basili && !menuAcik && !Bounds.Contains(Cursor.Position) && !this.dugme.Contains(Cursor.Position)) Close();
        };
        saat.Start();
    }
    void Doldur() {
        foreach (Icon i in simge) if (i != null) i.Dispose(); simge.Clear(); dosya.Clear(); ustunde = -1;
        foreach (string y in System.IO.Directory.GetFiles(yer)) if (!y.EndsWith("desktop.ini", StringComparison.OrdinalIgnoreCase)) dosya.Add(y);
        dosya.Sort(StringComparer.CurrentCultureIgnoreCase);
        foreach (string y in dosya) { Icon i = null; try { i = Icon.ExtractAssociatedIcon(y); } catch { } simge.Add(i); }
        int en = (int)(240 * olcek), boy = bas + Math.Max(1, dosya.Count) * satirBoyu + 2 * kenar;
        Bounds = new Rectangle(dugme.Right - en, dugme.Top - boy - kenar, en, boy); Invalidate();
    }
    protected override bool ShowWithoutActivation { get { return true; } }
    protected override CreateParams CreateParams { get { CreateParams c = base.CreateParams; c.ExStyle |= 0x08000000 | 0x80 | 0x8; return c; } }
    protected override void WndProc(ref Message m) { if (m.Msg == 0x21) { m.Result = new IntPtr(3); return; } base.WndProc(ref m); }
    protected override void OnFormClosed(FormClosedEventArgs e) { saat.Dispose(); foreach (Icon i in simge) if (i != null) i.Dispose(); base.OnFormClosed(e); }
    int Sira(Point n) { int i = (n.Y - kenar - bas) / satirBoyu; return n.Y >= kenar + bas && i < dosya.Count ? i : -1; }
    protected override void OnMouseMove(MouseEventArgs e) {
        int i = Sira(e.Location); bool a = Arti.Contains(e.Location); if (i == ustunde && a == artiUstunde) return;
        if (a != artiUstunde) ipucu.SetToolTip(this, a ? Cubuk.D("K\u0131sayol ekle", "Add shortcut") : "");
        ustunde = i; artiUstunde = a; Invalidate();
    }
    protected override void OnMouseLeave(EventArgs e) { ustunde = -1; artiUstunde = false; Invalidate(); }
    void SagMenu(string y, Point n) {
        ContextMenuStrip m = new ContextMenuStrip();
        if (y.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase) && Kisayol.Betik(y)) {
            bool g = Kisayol.Gizli(y); ToolStripMenuItem o = new ToolStripMenuItem(Cubuk.D("Siyah pencere a\u00e7madan \u00e7al\u0131\u015ft\u0131r", "Run without a console window"));
            o.Checked = g; o.Click += delegate { try { Kisayol.Aciklama(y, g ? "" : Cubuk.D("gizli", "hidden")); } catch { } }; m.Items.Add(o);
        }
        m.Items.Add(Cubuk.D("Kutudan \u00e7\u0131kar", "Remove from box"), null, delegate { if (Kisayol.CopeAt(y)) Doldur(); });
        m.Closed += delegate { if (IsHandleCreated) BeginInvoke((MethodInvoker)delegate { menuAcik = false; }); }; menuAcik = true; Menu2.Goster(m, this, n);
    }
    protected override void OnMouseUp(MouseEventArgs e) {
        int i = Sira(e.Location);
        if (e.Button == MouseButtons.Left && Arti.Contains(e.Location)) { Close(); ekle(); return; }
        if (e.Button == MouseButtons.Right && i >= 0) { SagMenu(dosya[i], e.Location); return; }
        if (e.Button != MouseButtons.Left || i < 0) return;
        string y = dosya[i]; Close(); calistir(y);
    }
    protected override void OnPaint(PaintEventArgs e) {
        Graphics g = e.Graphics; g.Clear(acik ? Color.FromArgb(246, 246, 248) : Color.FromArgb(43, 43, 43));
        Color yazi = acik ? Color.Black : Color.White; TextFormatFlags b = TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;
        TextRenderer.DrawText(g, Cubuk.D("K\u0131sayollar", "Shortcuts"), Font, new Rectangle(2 * kenar, kenar, Width - 2 * bas, bas - kenar / 2), acik ? Color.FromArgb(95, 95, 100) : Color.FromArgb(170, 170, 175), b);
        Rectangle ar = Arti; Cizim.Dugme(g, ar, artiUstunde ? Color.FromArgb(250, 168, 60) : acik ? Color.FromArgb(232, 232, 237) : Color.FromArgb(66, 67, 72), olcek, acik, 6);
        using (Pen k = new Pen(artiUstunde ? Color.White : yazi, 2 * olcek)) { float mx = ar.X + ar.Width / 2f, my = ar.Y + ar.Height / 2f, u = ar.Width * 0.22f; g.DrawLine(k, mx - u, my, mx + u, my); g.DrawLine(k, mx, my - u, mx, my + u); }
        if (dosya.Count == 0) TextRenderer.DrawText(g, Cubuk.D("Kutu bo\u015f, + ile ekle", "Empty. Add with +"), Font, new Rectangle(0, bas, Width, Height - bas), yazi, b | TextFormatFlags.HorizontalCenter);
        for (int i = 0; i < dosya.Count; i++) {
            Rectangle r = new Rectangle(kenar, kenar + bas + i * satirBoyu, Width - 2 * kenar, satirBoyu);
            if (i == ustunde) Cizim.Dugme(g, Rectangle.Inflate(r, -1, -2), acik ? Color.FromArgb(236, 236, 240) : Color.FromArgb(72, 72, 76), olcek, acik, 6);
            if (simge[i] != null) g.DrawIcon(simge[i], new Rectangle(r.X + kenar, r.Y + (r.Height - sb) / 2, sb, sb));
            TextRenderer.DrawText(g, System.IO.Path.GetFileNameWithoutExtension(dosya[i]), Font, new Rectangle(r.X + 2 * kenar + sb, r.Y, r.Width - 3 * kenar - sb, r.Height), yazi, b);
        }
    }
}

// Arayuz dilleri. Yeni dil: Kod, Ad, her satira bir ceviri ve bir kilavuz eklenir
static class Dil {
    public static readonly string[] Kod = { "tr", "en", "fr", "es", "de", "it", "pt", "da" };
    public static readonly string[] Ad = { "Türkçe", "English", "Français", "Español", "Deutsch", "Italiano", "Português", "Dansk" };
    // secilmediyse: "Kutu" klasoru varsa Turkce, yoksa Windows'un dili, o da yoksa Ingilizce
    static readonly int kendi = System.IO.Directory.Exists(System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Kutu")) ? 0 : Math.Max(-1, Array.IndexOf(Kod, System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName));
    public static int No { get { int i = Array.IndexOf(Kod, Ayar.Dili); return i >= 0 ? i : kendi >= 0 ? kendi : 1; } }
    public static string Cevir(string tr, string en) { int n = No; string[] c; return n == 0 ? tr : n > 1 && ceviri.TryGetValue(en, out c) ? c[n - 2] : en; }
    static readonly Dictionary<string, string[]> ceviri = new Dictionary<string, string[]> { // Ingilizcesi: fr, es, de, it, pt, da
        { "Run without a console window", new string[] { "Exécuter sans fenêtre de console", "Ejecutar sin ventana de consola", "Ohne Konsolenfenster ausführen", "Esegui senza finestra della console", "Executar sem janela de consola", "Kør uden konsolvindue" } },
        { "Remove from box", new string[] { "Retirer de la boîte", "Quitar de la caja", "Aus der Box entfernen", "Rimuovi dal riquadro", "Remover da caixa", "Fjern fra boksen" } },
        { "Add shortcut", new string[] { "Ajouter un raccourci", "Añadir acceso directo", "Verknüpfung hinzufügen", "Aggiungi collegamento", "Adicionar atalho", "Tilføj genvej" } },
        { "Shortcuts", new string[] { "Raccourcis", "Accesos directos", "Verknüpfungen", "Collegamenti", "Atalhos", "Genveje" } },
        { "Empty. Add with +", new string[] { "Vide. Ajouter avec +", "Vacía. Añade con +", "Leer. Mit + hinzufügen", "Vuoto. Aggiungi con +", "Vazia. Adicione com +", "Tom. Tilføj med +" } },
        { " s", new string[] { " s", " s", " s", " s", " s", " s" } },
        { "Preview", new string[] { "Aperçu", "Vista previa", "Vorschau", "Anteprima", "Pré-visualização", "Forhåndsvisning" } },
        { "Show window preview", new string[] { "Afficher l'aperçu", "Mostrar vista previa", "Fenstervorschau anzeigen", "Mostra anteprima", "Mostrar pré-visualização", "Vis forhåndsvisning" } },
        { "Delay", new string[] { "Délai", "Espera", "Wartezeit", "Attesa", "Espera", "Ventetid" } },
        { "Preview size", new string[] { "Taille de l'aperçu", "Tamaño de la vista previa", "Vorschaugröße", "Dimensione anteprima", "Tamanho da pré-visualização", "Størrelse" } },
        { "Notification light", new string[] { "Voyant de notification", "Luz de notificación", "Benachrichtigungslicht", "Luce di notifica", "Luz de notificação", "Notifikationslys" } },
        { "Show light", new string[] { "Afficher le voyant", "Mostrar luz", "Licht anzeigen", "Mostra luce", "Mostrar luz", "Vis lys" } },
        { "Colour speed", new string[] { "Vitesse des couleurs", "Velocidad del color", "Farbgeschwindigkeit", "Velocità dei colori", "Velocidade da cor", "Farvehastighed" } },
        { "Buttons", new string[] { "Boutons", "Botones", "Schaltflächen", "Pulsanti", "Botões", "Knapper" } },
        { "Button size", new string[] { "Taille des boutons", "Tamaño de los botones", "Größe der Schaltflächen", "Dimensione pulsanti", "Tamanho dos botões", "Knapstørrelse" } },
        { "Widest when few windows are open", new string[] { "Largeur max. avec peu de fenêtres", "Ancho máx. con pocas ventanas", "Max. Breite bei wenigen Fenstern", "Larghezza max. con poche finestre", "Largura máx. com poucas janelas", "Maks. bredde ved få vinduer" } },
        { "Smallest text", new string[] { "Texte le plus petit", "Texto más pequeño", "Kleinste Schrift", "Testo più piccolo", "Texto mais pequeno", "Mindste tekst" } },
        { " pt", new string[] { " pt", " pt", " pt", " pt", " pt", " pt" } },
        { "Version", new string[] { "Version", "Versión", "Version", "Versione", "Versão", "Version" } },
        { "Update", new string[] { "Mettre à jour", "Actualizar", "Aktualisieren", "Aggiorna", "Atualizar", "Opdater" } },
        { "Checking...", new string[] { "Vérification...", "Comprobando...", "Wird geprüft...", "Verifica...", "A verificar...", "Søger..." } },
        { "Up to date", new string[] { "À jour", "Actualizado", "Aktuell", "Aggiornato", "Atualizado", "Opdateret" } },
        { "Downloading...", new string[] { "Téléchargement...", "Descargando...", "Wird geladen...", "Download...", "A transferir...", "Henter..." } },
        { "Installing...", new string[] { "Installation...", "Instalando...", "Wird installiert...", "Installazione...", "A instalar...", "Installerer..." } },
        { "Failed, open page", new string[] { "Échec, ouvrir la page", "Error, abrir página", "Fehler, Seite öffnen", "Errore, apri pagina", "Falhou, abrir página", "Fejl, åbn siden" } },
        { "Updated: ", new string[] { "Mis à jour : ", "Actualizado: ", "Aktualisiert: ", "Aggiornato: ", "Atualizado: ", "Opdateret: " } },
        { "Group by screen", new string[] { "Grouper par écran", "Agrupar por pantalla", "Nach Bildschirm gruppieren", "Raggruppa per schermo", "Agrupar por ecrã", "Gruppér efter skærm" } },
        { "Could not move: ", new string[] { "Déplacement impossible : ", "No se pudo mover: ", "Verschieben nicht möglich: ", "Impossibile spostare: ", "Não foi possível mover: ", "Kunne ikke flyttes: " } },
        { "Reset to defaults", new string[] { "Valeurs par défaut", "Restablecer valores", "Auf Standard zurücksetzen", "Ripristina predefiniti", "Repor predefinições", "Gendan standard" } },
        { "Choose a program or file to add", new string[] { "Choisissez un programme ou un fichier à ajouter", "Elige un programa o archivo para añadir", "Programm oder Datei zum Hinzufügen wählen", "Scegli un programma o file da aggiungere", "Escolha um programa ou ficheiro a adicionar", "Vælg et program eller en fil, der skal tilføjes" } },
        { "All files", new string[] { "Tous les fichiers", "Todos los archivos", "Alle Dateien", "Tutti i file", "Todos os ficheiros", "Alle filer" } },
        { "Could not add: ", new string[] { "Ajout impossible : ", "No se pudo añadir: ", "Hinzufügen nicht möglich: ", "Impossibile aggiungere: ", "Não foi possível adicionar: ", "Kunne ikke tilføjes: " } },
        { " failed", new string[] { " a échoué", " ha fallado", " ist fehlgeschlagen", " non riuscito", " falhou", " mislykkedes" } },
        { " ready, paste with Ctrl+V", new string[] { " prêt, collez avec Ctrl+V", " listo, pega con Ctrl+V", " bereit, mit Strg+V einfügen", " pronto, incolla con Ctrl+V", " pronto, cole com Ctrl+V", " klar, indsæt med Ctrl+V" } },
        { " done", new string[] { " terminé", " listo", " fertig", " completato", " concluído", " færdig" } },
        { " could not be opened: ", new string[] { " n'a pas pu être ouvert : ", " no se pudo abrir: ", " konnte nicht geöffnet werden: ", " non può essere aperto: ", " não pôde ser aberto: ", " kunne ikke åbnes: " } },
        { "Settings", new string[] { "Paramètres", "Ajustes", "Einstellungen", "Impostazioni", "Definições", "Indstillinger" } },
        { "Close window: ", new string[] { "Fermer la fenêtre : ", "Cerrar ventana: ", "Fenster schließen: ", "Chiudi finestra: ", "Fechar janela: ", "Luk vindue: " } },
        { "Open shortcuts folder", new string[] { "Ouvrir le dossier des raccourcis", "Abrir carpeta de accesos directos", "Verknüpfungsordner öffnen", "Apri cartella collegamenti", "Abrir pasta de atalhos", "Åbn genvejsmappen" } },
        { "Exit second row", new string[] { "Fermer la deuxième barre", "Cerrar la segunda barra", "Zweite Leiste beenden", "Chiudi la seconda barra", "Fechar a segunda barra", "Luk den anden linje" } },
        { "Language", new string[] { "Langue", "Idioma", "Sprache", "Lingua", "Idioma", "Sprog" } },
        { "Quick guide", new string[] { "Guide rapide", "Guía rápida", "Kurzanleitung", "Guida rapida", "Guia rápido", "Kort vejledning" } },
    };
    public static readonly string[][] Kilavuz = { // baslik, metin; {0} = onizleme bekleme suresi
        new string[] { "Pencereler", "Her açık pencere kendi adıyla bir düğmedir. Tıkla, pencere gelir; bir daha tıkla, küçülür. Kapatmak için sağ tıkla. Başka ekrana taşımak için düğmesini o ekranın bölümüne, kapatmak için yukarıda çıkan çarpılı yuvarlağa sürükle.",
            "Çizgiler", "Mavi: seçili pencere. Açık mavi: hiçbiri seçili değilken en üstte görünen pencere. Akan renkler: yeni bildirim. Bordo dik çizgi: ekranlarını soldan sağa ayırır.",
            "Önizleme", "Bir düğmenin üstünde {0} bekle, büyük önizleme açılır. Sonra öbür düğmelerde beklemeden açılır. Herhangi bir yere tıklayınca süre baştan başlar.",
            "Turuncu kutu", "Kısayolların burada durur. + ile ekle. Kısayola sağ tıklayıp kutudan çıkar; asıl dosya silinmez.",
            "Ayarlar", "En sağdaki ince çizgiye tıkla. Değişiklikler kendiliğinden kaydedilir. Güncelle düğmesi son sürümü kurar. Çubuğu kapatmak için boş bir yerine sağ tıkla." },
        new string[] { "Windows", "Every open window has its own button with its name. Click to bring it up, click again to minimise it. Right-click to close it. Drag its button to another screen's section to move it there, or into the ✕ circle above to close it.",
            "Lines", "Blue: the selected window. Light blue: the topmost visible window when none is selected. Flowing colours: a new notification. Dark red vertical line: separates your screens, left to right.",
            "Preview", "Rest on a button for {0} to open a large preview. After that, other buttons open theirs at once. Any click starts the delay again.",
            "Orange box", "Your shortcuts. Add one with +. Right-click a shortcut to remove it; the original file is not deleted.",
            "Settings", "Click the thin line at the far right. Changes are saved automatically. Update installs the latest version. To exit, right-click an empty part of the bar." },
        new string[] { "Fenêtres", "Chaque fenêtre ouverte a son bouton, avec son nom. Cliquez pour l'afficher, cliquez encore pour la réduire. Clic droit pour la fermer. Glissez son bouton vers la section d'un autre écran pour l'y déplacer, ou dans le cercle ✕ au-dessus pour la fermer.",
            "Lignes", "Bleu : la fenêtre sélectionnée. Bleu clair : la fenêtre visible au premier plan si aucune n'est sélectionnée. Couleurs mouvantes : nouvelle notification. Trait vertical rouge foncé : sépare vos écrans, de gauche à droite.",
            "Aperçu", "Restez {0} sur un bouton pour ouvrir un grand aperçu. Ensuite, les autres s'ouvrent aussitôt. Tout clic relance le délai.",
            "Boîte orange", "Vos raccourcis. Ajoutez-en avec +. Clic droit sur un raccourci pour le retirer ; le fichier d'origine n'est pas supprimé.",
            "Paramètres", "Cliquez sur la fine ligne tout à droite. Les changements sont enregistrés automatiquement. Mettre à jour installe la dernière version. Pour quitter, clic droit sur une zone vide de la barre." },
        new string[] { "Ventanas", "Cada ventana abierta tiene su botón con su nombre. Haz clic para mostrarla y otra vez para minimizarla. Clic derecho para cerrarla. Arrastra su botón a la sección de otra pantalla para moverla allí, o al círculo ✕ de arriba para cerrarla.",
            "Líneas", "Azul: la ventana seleccionada. Azul claro: la ventana visible en primer plano si no hay ninguna seleccionada. Colores en movimiento: nueva notificación. Línea vertical rojo oscuro: separa tus pantallas, de izquierda a derecha.",
            "Vista previa", "Quédate {0} sobre un botón para abrir una vista previa grande. Después, las demás se abren al instante. Cualquier clic reinicia la espera.",
            "Caja naranja", "Tus accesos directos. Añade con +. Clic derecho en uno para quitarlo; el archivo original no se borra.",
            "Ajustes", "Haz clic en la línea fina del extremo derecho. Los cambios se guardan solos. Actualizar instala la última versión. Para salir, clic derecho en una zona vacía de la barra." },
        new string[] { "Fenster", "Jedes offene Fenster hat eine Schaltfläche mit seinem Namen. Klicken holt es nach vorn, erneutes Klicken minimiert es. Rechtsklick zum Schließen. Schaltfläche in den Bereich eines anderen Bildschirms ziehen, um es dorthin zu verschieben, oder in den ✕-Kreis darüber, um es zu schließen.",
            "Linien", "Blau: das ausgewählte Fenster. Hellblau: das oberste sichtbare Fenster, wenn keines ausgewählt ist. Fließende Farben: neue Benachrichtigung. Dunkelrote senkrechte Linie: trennt Ihre Bildschirme, von links nach rechts.",
            "Vorschau", "{0} auf einer Schaltfläche verweilen, dann öffnet sich eine große Vorschau. Danach öffnen sich die anderen sofort. Jeder Klick startet die Wartezeit neu.",
            "Orange Box", "Ihre Verknüpfungen. Mit + hinzufügen. Rechtsklick auf eine Verknüpfung entfernt sie; die Originaldatei bleibt erhalten.",
            "Einstellungen", "Auf die dünne Linie ganz rechts klicken. Änderungen werden automatisch gespeichert. Aktualisieren installiert die neueste Version. Zum Beenden Rechtsklick auf eine leere Stelle der Leiste." },
        new string[] { "Finestre", "Ogni finestra aperta ha un pulsante con il suo nome. Fai clic per mostrarla, ancora clic per ridurla. Clic destro per chiuderla. Trascina il pulsante nella sezione di un altro schermo per spostarla lì, o nel cerchio ✕ in alto per chiuderla.",
            "Linee", "Blu: la finestra selezionata. Azzurro: la finestra visibile in primo piano se nessuna è selezionata. Colori in movimento: nuova notifica. Linea verticale rosso scuro: separa i tuoi schermi, da sinistra a destra.",
            "Anteprima", "Resta {0} su un pulsante per aprire una grande anteprima. Poi le altre si aprono subito. Qualsiasi clic fa ripartire l'attesa.",
            "Riquadro arancione", "I tuoi collegamenti. Aggiungi con +. Clic destro su un collegamento per rimuoverlo; il file originale non viene eliminato.",
            "Impostazioni", "Fai clic sulla linea sottile all'estrema destra. Le modifiche si salvano da sole. Aggiorna installa l'ultima versione. Per uscire, clic destro su un punto vuoto della barra." },
        new string[] { "Janelas", "Cada janela aberta tem um botão com o seu nome. Clique para a mostrar e clique de novo para a minimizar. Clique direito para a fechar. Arraste o botão para a secção de outro ecrã para a mover para lá, ou para o círculo ✕ acima para a fechar.",
            "Linhas", "Azul: a janela selecionada. Azul-claro: a janela visível em primeiro plano quando nenhuma está selecionada. Cores em movimento: nova notificação. Linha vertical vermelho-escura: separa os seus ecrãs, da esquerda para a direita.",
            "Pré-visualização", "Fique {0} sobre um botão para abrir uma pré-visualização grande. Depois, as outras abrem de imediato. Qualquer clique reinicia a espera.",
            "Caixa laranja", "Os seus atalhos. Adicione com +. Clique direito num atalho para o remover; o ficheiro original não é apagado.",
            "Definições", "Clique na linha fina à direita. As alterações são guardadas automaticamente. Atualizar instala a versão mais recente. Para sair, clique direito numa zona vazia da barra." },
        new string[] { "Vinduer", "Hvert åbent vindue har sin egen knap med navn. Klik for at vise det, klik igen for at minimere det. Højreklik for at lukke det. Træk knappen til en anden skærms sektion for at flytte det dertil, eller til ✕-cirklen ovenover for at lukke det.",
            "Linjer", "Blå: det valgte vindue. Lyseblå: det øverste synlige vindue, når intet er valgt. Farver i bevægelse: ny notifikation. Mørkerød lodret linje: adskiller dine skærme, fra venstre mod højre.",
            "Forhåndsvisning", "Hold musen {0} over en knap for at åbne en stor forhåndsvisning. Derefter åbner de andre med det samme. Ethvert klik starter ventetiden forfra.",
            "Orange boks", "Dine genveje. Tilføj med +. Højreklik på en genvej for at fjerne den; den oprindelige fil slettes ikke.",
            "Indstillinger", "Klik på den tynde linje længst til højre. Ændringer gemmes automatisk. Opdater installerer den nyeste version. Afslut ved at højreklikke på et tomt sted på linjen." },
    };
}

// Kisa kullanim kilavuzu: ayar penceresinin soluna acilir
class YardimPenceresi : Form {
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int s);
    readonly bool acik; readonly float k; readonly string[] metin = Dil.Kilavuz[Dil.No]; readonly Font kalin = Ekran.Yazi("Segoe UI Semibold", 9.5f), baslik = Ekran.Yazi("Segoe UI Semibold", 11f); bool carpida;
    const TextFormatFlags B = TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding;
    int P(int v) { return (int)Math.Round(v * k); }
    Rectangle Carpi { get { return new Rectangle(Width - P(36), P(10), P(26), P(26)); } }
    public YardimPenceresi(float dpi, bool acikTema) {
        k = dpi; acik = acikTema; FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true; StartPosition = FormStartPosition.Manual;
        AutoScaleMode = AutoScaleMode.None; DoubleBuffered = true; Text = "Kullanim kilavuzu"; Font = Ekran.Yazi("Segoe UI", 9.5f); Width = P(380);
        using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) Height = Ciz(g, false) + P(8);
    }
    int Ciz(Graphics g, bool boya) { // ayni yol hem olcer hem cizer
        int x = P(18), w = Width - 2 * x, y = P(46); Color yazi = acik ? Color.Black : Color.FromArgb(235, 235, 238);
        for (int i = 0; i + 1 < metin.Length; i += 2) {
            string m = string.Format(metin[i + 1], Ayar.Bekleme.ToString("0.#") + Cubuk.D(" sn", " s"));
            if (boya) TextRenderer.DrawText(g, metin[i], kalin, new Point(x, y), Color.FromArgb(40, 150, 255), B); y += P(20);
            int h = TextRenderer.MeasureText(g, m, Font, new Size(w, 10000), B).Height; if (boya) TextRenderer.DrawText(g, m, Font, new Rectangle(x, y, w, h + P(2)), yazi, B); y += h + P(11);
        }
        return y;
    }
    protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); int v = 2; try { DwmSetWindowAttribute(Handle, 33, ref v, 4); } catch { } }
    protected override bool ShowWithoutActivation { get { return true; } }
    protected override CreateParams CreateParams { get { CreateParams c = base.CreateParams; c.ExStyle |= 0x08000000 | 0x80 | 0x8; return c; } }
    protected override void WndProc(ref Message m) { if (m.Msg == 0x21) { m.Result = new IntPtr(3); return; } base.WndProc(ref m); }
    protected override void OnFormClosed(FormClosedEventArgs e) { kalin.Dispose(); baslik.Dispose(); base.OnFormClosed(e); }
    protected override void OnMouseMove(MouseEventArgs e) { bool c = Carpi.Contains(e.Location); if (c != carpida) { carpida = c; Invalidate(); } }
    protected override void OnMouseLeave(EventArgs e) { carpida = false; Invalidate(); }
    protected override void OnMouseUp(MouseEventArgs e) { if (Carpi.Contains(e.Location)) Close(); }
    protected override void OnPaint(PaintEventArgs e) {
        Graphics g = e.Graphics; g.Clear(acik ? Color.FromArgb(246, 246, 248) : Color.FromArgb(43, 43, 46)); g.SmoothingMode = SmoothingMode.AntiAlias; Color yazi = acik ? Color.Black : Color.White;
        TextRenderer.DrawText(g, Cubuk.D("Kısa kullanım kılavuzu", "Quick guide"), baslik, new Rectangle(P(18), P(10), Width - P(60), P(26)), yazi, TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        Rectangle c = Carpi; if (carpida) Cizim.Dugme(g, c, acik ? Color.FromArgb(232, 232, 237) : Color.FromArgb(82, 84, 90), k, acik, 6);
        float u = P(5), mx = c.X + c.Width / 2f, my = c.Y + c.Height / 2f; using (Pen p = new Pen(yazi, 1.5f * k)) { g.DrawLine(p, mx - u, my - u, mx + u, my + u); g.DrawLine(p, mx - u, my + u, mx + u, my - u); }
        Ciz(g, true);
    }
}

// Guncelleme: yalniz dugmeye basilinca GitHub'a baglanir; son surumu indirir, SHA-256 ozetini dogrular, exe'yi degistirip yeniden acar
static class Guncelle {
    public const string Surum = "1.3.0", Sayfa = "https://github.com/gorukmezadm-hub/taskbar-second-row/releases/latest";
    static string Api = "https://api.github.com/repos/gorukmezadm-hub/taskbar-second-row/releases/latest", Kok = "https://github.com/gorukmezadm-hub/taskbar-second-row/releases/download/";
    public static volatile int Durum; // 0 bos, 1 bakiliyor, 2 guncel, 3 indiriliyor, 4 olmadi, 5 kuruluyor (virus taramasi yuzunden 5-15 sn surebilir)
    public static void Basla(Form ana) {
        if (Durum == 1 || Durum == 3 || Durum == 5) return; if (Durum == 4) { Durum = 0; try { Process.Start(Sayfa); } catch { } return; }
        Durum = 1; ThreadPool.QueueUserWorkItem(delegate {
            try {
                System.Net.ServicePointManager.SecurityProtocol = (System.Net.SecurityProtocolType)3072; // TLS 1.2
                string j = Encoding.UTF8.GetString(Indir(Api)); Match s = Regex.Match(j, "\"tag_name\"\\s*:\\s*\"v?([0-9.]+)\"");
                if (!s.Success) throw new Exception("surum okunamadi");
                if (new Version(s.Groups[1].Value) <= new Version(Surum)) { Durum = 2; return; }
                Match u = Regex.Match(j, "\"browser_download_url\"\\s*:\\s*\"(" + Regex.Escape(Kok) + "[^\"]*SecondRow\\.zip)\""), o = Regex.Match(j, "\"digest\"\\s*:\\s*\"sha256:([0-9a-f]{64})\"");
                if (!u.Success || !o.Success) throw new Exception("dosya bulunamadi");
                Durum = 3; byte[] z = Indir(u.Groups[1].Value);
                using (System.Security.Cryptography.SHA256 h = System.Security.Cryptography.SHA256.Create())
                    if (BitConverter.ToString(h.ComputeHash(z)).Replace("-", "").ToLowerInvariant() != o.Groups[1].Value) throw new Exception("ozet tutmadi");
                byte[] exe; using (System.IO.Compression.ZipArchive a = new System.IO.Compression.ZipArchive(new System.IO.MemoryStream(z)))
                using (System.IO.Stream g = a.GetEntry("SecondRow.exe").Open()) using (System.IO.MemoryStream m = new System.IO.MemoryStream()) { g.CopyTo(m); exe = m.ToArray(); }
                Durum = 5; Kur(exe); ana.BeginInvoke((MethodInvoker)delegate { ana.Close(); });
            } catch { Durum = 4; }
        });
    }
    static byte[] Indir(string adres) { using (System.Net.WebClient w = new System.Net.WebClient()) { w.Headers["User-Agent"] = "SecondRow"; return w.DownloadData(adres); } }
    static void Tasi(string a, string b) { for (int i = 0; ; i++) try { System.IO.File.Move(a, b); return; } catch (System.IO.IOException) { if (i >= 40) throw; Thread.Sleep(500); } } // virus taramasi dosyayi kisa sure tutabilir
    static void Kur(byte[] exe) { // calisan exe silinemez ama adi degistirilebilir; olmazsa eskisi geri konur
        string y = Application.ExecutablePath, eski = y + ".old", yeni = y + ".new";
        System.IO.File.WriteAllBytes(yeni, exe); if (System.IO.File.Exists(eski)) System.IO.File.Delete(eski); Tasi(y, eski);
        try { Tasi(yeni, y); Process.Start(y, "--updated"); }
        catch { if (System.IO.File.Exists(y)) System.IO.File.Delete(y); System.IO.File.Move(eski, y); throw; }
    }
    public static void Temizle() { ThreadPool.QueueUserWorkItem(delegate { for (int i = 0; i < 10; i++) try { System.IO.File.Delete(Application.ExecutablePath + ".old"); return; } catch { Thread.Sleep(1000); } }); }
}

// Ayarlar: programin yanindaki settings.ini dosyasinda durur
static class Ayar {
    public static string Dili = ""; public static bool OnizAcik, IsikAcik, EkranAyir; public static double Bekleme, OnizBoy, RenkHizi, DugmeBoy, Genisleme, EnKucuk;
    static string Dosya { get { return System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "settings.ini"); } }
    static Ayar() { Varsayilan(); }
    public static void Varsayilan() { OnizAcik = IsikAcik = EkranAyir = true; Bekleme = 2; OnizBoy = 100; RenkHizi = 1; DugmeBoy = 90; Genisleme = 2; EnKucuk = 7; }
    static double Oku(string s, double az, double cok, double ilk) {
        double v; return double.TryParse(s, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out v) && v >= az && v <= cok ? v : ilk;
    }
    public static void Yukle() {
        try {
            if (!System.IO.File.Exists(Dosya)) return;
            foreach (string s in System.IO.File.ReadAllLines(Dosya)) {
                int i = s.IndexOf('='); if (i < 1) continue; string a = s.Substring(0, i).Trim(), v = s.Substring(i + 1).Trim();
                if (a == "language") Dili = v; else if (a == "preview") OnizAcik = v != "0"; else if (a == "group_by_screen") EkranAyir = v != "0"; else if (a == "light") IsikAcik = v != "0";
                else if (a == "preview_delay") Bekleme = Oku(v, 0.5, 5, 2); else if (a == "preview_size") OnizBoy = Oku(v, 40, 150, 100);
                else if (a == "light_speed") RenkHizi = Oku(v, 0.2, 3, 1); else if (a == "button_size") DugmeBoy = Oku(v, 50, 140, 90);
                else if (a == "min_font") EnKucuk = Oku(v, 5, 9, 7);
                else if (a == "max_width") Genisleme = Oku(v, 1, 3, 2);
            }
        } catch { }
    }
    public static void Kaydet() {
        try {
            System.IO.File.WriteAllText(Dosya, string.Format(System.Globalization.CultureInfo.InvariantCulture,
                "language={7}\r\npreview={0}\r\npreview_delay={1}\r\npreview_size={2}\r\nlight={3}\r\nlight_speed={4}\r\nbutton_size={5}\r\nmax_width={6}\r\nmin_font={8}\r\ngroup_by_screen={9}\r\n",
                OnizAcik ? 1 : 0, Bekleme, OnizBoy, IsikAcik ? 1 : 0, RenkHizi, DugmeBoy, Genisleme, Dili, EnKucuk, EkranAyir ? 1 : 0));
        } catch { }
    }
}

class AyarSatiri {
    public int Tip; public string Ad; public Func<double> Al; public Action<double> Ver; public Func<double, string> Yaz; public Func<bool> Etkin;
    public double Az, Cok, Adim, Ilk; public bool BirakincaUygula; public Rectangle Yer; // Tip: 0 baslik, 1 anahtar, 2 kaydirici, 3 renk ornegi, 4 dugme, 5 dil, 6 pencere basligi ve ?, 7 surum ve guncelle
}

class AyarPenceresi : Form {
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int k);
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int s);
    readonly List<AyarSatiri> satirlar = new List<AyarSatiri>(); readonly System.Windows.Forms.Timer saat = new System.Windows.Forms.Timer();
    readonly Action<bool> degisti; readonly Action dilDegisti; YardimPenceresi yardim; int gorulen; bool menuAcik; readonly bool acik; readonly float k; int suruk = -1, ustunde = -1; double gecici;
    readonly Font kalin = Ekran.Yazi("Segoe UI Semibold", 9.5f), baslik = Ekran.Yazi("Segoe UI Semibold", 11f);
    int P(int v) { return (int)Math.Round(v * k); }
    Rectangle Soru { get { return new Rectangle(Width - P(18) - P(26), P(10), P(26), P(26)); } }
    public bool YardimAcik { get { return yardim != null && !yardim.IsDisposed; } }
    public void YardimAcKapat() {
        if (YardimAcik) { yardim.Close(); yardim = null; Invalidate(); return; }
        yardim = new YardimPenceresi(k, acik); yardim.FormClosed += delegate { Invalidate(); }; YardimYanas(); yardim.Show(); Invalidate();
    }
    void YardimYanas() { if (YardimAcik) yardim.Location = new Point(Math.Max(0, Left - yardim.Width - P(8)), Math.Max(0, Bottom - yardim.Height)); }
    Rectangle GuncelleYeri(Rectangle r) { return new Rectangle(r.Right - P(190), r.Bottom - P(30), P(190), P(30)); }
    void DilMenusu(Rectangle r) {
        ContextMenuStrip m = new ContextMenuStrip();
        for (int i = 0; i < Dil.Kod.Length; i++) {
            string kod = Dil.Kod[i]; ToolStripMenuItem o = new ToolStripMenuItem(Dil.Ad[i]); o.Checked = i == Dil.No;
            o.Click += delegate { Ayar.Dili = kod; Ayar.Kaydet(); dilDegisti(); }; m.Items.Add(o);
        }
        m.Closed += delegate { if (IsHandleCreated) BeginInvoke((MethodInvoker)delegate { menuAcik = false; }); }; menuAcik = true; Menu2.Goster(m, this, new Point(r.Right, r.Y));
    }
    void Ekle(int tip, string ad, int boy, Func<double> al, Action<double> ver, double az, double cok, double adim, double ilk, Func<double, string> yaz, Func<bool> etkin) {
        int y = satirlar.Count == 0 ? P(10) : satirlar[satirlar.Count - 1].Yer.Bottom; AyarSatiri s = new AyarSatiri();
        s.Tip = tip; s.Ad = ad; s.Al = al; s.Ver = ver; s.Az = az; s.Cok = cok; s.Adim = adim; s.Ilk = ilk; s.Yaz = yaz; s.Etkin = etkin;
        s.Yer = new Rectangle(P(18), y, P(324), P(boy)); satirlar.Add(s);
    }
    public AyarPenceresi(Rectangle dugme, float dpi, bool acikTema, Action<bool> degisince, Action dilDegisince) {
        degisti = degisince; dilDegisti = dilDegisince; acik = acikTema; k = dpi;
        FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true; StartPosition = FormStartPosition.Manual;
        AutoScaleMode = AutoScaleMode.None; DoubleBuffered = true; Text = "Cubuk ayarlari"; Font = Ekran.Yazi("Segoe UI", 9.5f);
        Func<double, string> yuzde = delegate(double v) { return "%" + v.ToString("0"); }, kat = delegate(double v) { return v.ToString("0.0") + "x"; };
        if (Dil.No != 0) yuzde = delegate(double v) { return v.ToString("0") + "%"; };
        Func<double, string> sn = delegate(double v) { return v.ToString("0.0") + Cubuk.D(" sn", " s"); };
        Func<bool> hep = delegate { return true; }, onizVar = delegate { return Ayar.OnizAcik; }, isikVar = delegate { return Ayar.IsikAcik; };
        Ekle(6, Cubuk.D("Ayarlar", "Settings"), 34, null, null, 0, 0, 0, 0, null, hep);
        string dilAdi = Cubuk.D("Dil", "Language"); // yanlis dil secilirse de bulunsun
        Ekle(5, dilAdi == "Language" ? dilAdi : dilAdi + " (Language)", 34, null, null, 0, 0, 0, 0, null, hep);
        Ekle(0, Cubuk.D("\u00d6nizleme", "Preview"), 26, null, null, 0, 0, 0, 0, null, hep);
        Ekle(1, Cubuk.D("\u00d6nizleme penceresi", "Show window preview"), 32, delegate { return Ayar.OnizAcik ? 1 : 0; }, delegate(double v) { Ayar.OnizAcik = v > 0; }, 0, 1, 1, 1, null, hep);
        Ekle(2, Cubuk.D("Bekleme s\u00fcresi", "Delay"), 46, delegate { return Ayar.Bekleme; }, delegate(double v) { Ayar.Bekleme = v; }, 0.5, 5, 0.1, 2, sn, onizVar);
        Ekle(2, Cubuk.D("\u00d6nizleme boyutu", "Preview size"), 52, delegate { return Ayar.OnizBoy; }, delegate(double v) { Ayar.OnizBoy = v; }, 40, 150, 5, 100, yuzde, onizVar);
        Ekle(0, Cubuk.D("Bildirim \u0131\u015f\u0131\u011f\u0131", "Notification light"), 26, null, null, 0, 0, 0, 0, null, hep);
        Ekle(1, Cubuk.D("I\u015f\u0131k", "Show light"), 32, delegate { return Ayar.IsikAcik ? 1 : 0; }, delegate(double v) { Ayar.IsikAcik = v > 0; }, 0, 1, 1, 1, null, hep);
        Ekle(2, Cubuk.D("Renk h\u0131z\u0131", "Colour speed"), 42, delegate { return Ayar.RenkHizi; }, delegate(double v) { Ayar.RenkHizi = v; }, 0.2, 3, 0.1, 1, kat, isikVar);
        Ekle(3, "", 18, null, null, 0, 0, 0, 0, null, isikVar);
        Ekle(0, Cubuk.D("D\u00fc\u011fmeler", "Buttons"), 26, null, null, 0, 0, 0, 0, null, hep);
        Ekle(1, Cubuk.D("Ekranlara göre ayır", "Group by screen"), 32, delegate { return Ayar.EkranAyir ? 1 : 0; }, delegate(double v) { Ayar.EkranAyir = v > 0; }, 0, 1, 1, 1, null, hep);
        Ekle(2, Cubuk.D("D\u00fc\u011fme boyutu", "Button size"), 46, delegate { return Ayar.DugmeBoy; }, delegate(double v) { Ayar.DugmeBoy = v; }, 50, 140, 5, 90, yuzde, hep);
        satirlar[satirlar.Count - 1].BirakincaUygula = true;
        Ekle(2, Cubuk.D("En küçük yazı", "Smallest text"), 46, delegate { return Ayar.EnKucuk; }, delegate(double v) { Ayar.EnKucuk = v; }, 5, 9, 0.5, 7, delegate(double v) { return v.ToString("0.0") + Cubuk.D(" punto", " pt"); }, hep);
        satirlar[satirlar.Count - 1].BirakincaUygula = true;
        Ekle(2, Cubuk.D("Az pencerede en \u00e7ok geni\u015fleme", "Widest when few windows are open"), 52, delegate { return Ayar.Genisleme; }, delegate(double v) { Ayar.Genisleme = v; }, 1, 3, 0.1, 2, kat, hep);
        Ekle(4, Cubuk.D("Varsay\u0131lana d\u00f6n", "Reset to defaults"), 32, null, null, 0, 0, 0, 0, null, hep);
        Ekle(7, Cubuk.D("Sürüm", "Version") + " " + Guncelle.Surum, 42, null, null, 0, 0, 0, 0, null, hep); if (Guncelle.Durum == 2 || Guncelle.Durum == 4) Guncelle.Durum = 0;
        Size = new Size(P(360), satirlar[satirlar.Count - 1].Yer.Bottom + P(12)); Yanas(dugme);
        saat.Interval = 40; saat.Tick += delegate {
            bool basili = (GetAsyncKeyState(1) & 0x8000) != 0 || (GetAsyncKeyState(2) & 0x8000) != 0;
            if (suruk < 0 && basili && !menuAcik && !(YardimAcik && yardim.Bounds.Contains(Cursor.Position)) && !Bounds.Contains(Cursor.Position) && !DugmeYeri.Contains(Cursor.Position)) { Close(); return; }
            foreach (AyarSatiri s in satirlar) if (s.Tip == 3 || (s.Tip == 7 && gorulen != Guncelle.Durum)) Invalidate(s.Yer); gorulen = Guncelle.Durum;
        }; saat.Start();
    }
    Rectangle DugmeYeri;
    public void Yanas(Rectangle dugme) { DugmeYeri = dugme; Location = new Point(dugme.Right - Width - P(8), dugme.Top - Height - P(8)); YardimYanas(); }
    protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); int v = 2; try { DwmSetWindowAttribute(Handle, 33, ref v, 4); } catch { } }
    protected override bool ShowWithoutActivation { get { return true; } }
    protected override CreateParams CreateParams { get { CreateParams c = base.CreateParams; c.ExStyle |= 0x08000000 | 0x80 | 0x8; return c; } }
    protected override void WndProc(ref Message m) { if (m.Msg == 0x21) { m.Result = new IntPtr(3); return; } base.WndProc(ref m); }
    protected override void OnFormClosed(FormClosedEventArgs e) { saat.Dispose(); if (YardimAcik) yardim.Close(); kalin.Dispose(); baslik.Dispose(); base.OnFormClosed(e); }
    int Bul(Point n) { for (int i = 0; i < satirlar.Count; i++) if (satirlar[i].Yer.Contains(n) && satirlar[i].Tip != 0 && satirlar[i].Tip != 3 && (satirlar[i].Tip != 6 || Soru.Contains(n)) && satirlar[i].Etkin()) return i; return -1; }
    void Sur(int x) {
        AyarSatiri s = satirlar[suruk]; double o = Math.Max(0, Math.Min(1, (double)(x - s.Yer.X - P(7)) / (s.Yer.Width - P(14))));
        gecici = Math.Round(Math.Round((s.Az + o * (s.Cok - s.Az)) / s.Adim) * s.Adim, 2);
        if (!s.BirakincaUygula && gecici != s.Al()) { s.Ver(gecici); degisti(false); } Invalidate();
    }
    protected override void OnMouseDown(MouseEventArgs e) {
        int i = Bul(e.Location); if (e.Button != MouseButtons.Left || i < 0) return; AyarSatiri s = satirlar[i];
        if (s.Tip == 2) { suruk = i; Sur(e.X); return; }
        if (s.Tip > 4) return; // fare birakilinca acilir
        if (s.Tip == 1) s.Ver(s.Al() > 0 ? 0 : 1); else Ayar.Varsayilan();
        Ayar.Kaydet(); degisti(s.Tip == 4); Invalidate();
    }
    protected override void OnMouseMove(MouseEventArgs e) { if (suruk >= 0) { Sur(e.X); return; } int i = Bul(e.Location); if (i != ustunde) { ustunde = i; Invalidate(); } }
    protected override void OnMouseUp(MouseEventArgs e) {
        if (suruk < 0) {
            int i = Bul(e.Location); if (i < 0 || e.Button != MouseButtons.Left) return;
            if (satirlar[i].Tip == 5) DilMenusu(satirlar[i].Yer); else if (satirlar[i].Tip == 6) YardimAcKapat(); else if (satirlar[i].Tip == 7 && GuncelleYeri(satirlar[i].Yer).Contains(e.Location)) { Guncelle.Basla(Cubuk.Ana); Invalidate(); } return;
        }
        AyarSatiri s = satirlar[suruk]; suruk = -1; bool b = s.BirakincaUygula && gecici != s.Al(); s.Ver(gecici); Ayar.Kaydet(); degisti(b); Invalidate();
    }
    protected override void OnMouseLeave(EventArgs e) { ustunde = -1; Invalidate(); }
    protected override void OnPaint(PaintEventArgs e) {
        Graphics g = e.Graphics; g.Clear(acik ? Color.FromArgb(246, 246, 248) : Color.FromArgb(43, 43, 46)); g.SmoothingMode = SmoothingMode.AntiAlias; g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        Color yazi = acik ? Color.Black : Color.White, soluk = Color.FromArgb(130, 130, 135), ray = acik ? Color.FromArgb(205, 205, 210) : Color.FromArgb(85, 85, 90), mavi = Color.FromArgb(40, 150, 255);
        TextFormatFlags sol = TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding, sag = sol | TextFormatFlags.Right;
        for (int i = 0; i < satirlar.Count; i++) {
            AyarSatiri s = satirlar[i]; Rectangle r = s.Yer; bool et = s.Etkin(); Color y = et ? yazi : soluk;
            if (s.Tip == 0) TextRenderer.DrawText(g, s.Ad, kalin, r, mavi, sol);
            else if (s.Tip == 6) {
                TextRenderer.DrawText(g, s.Ad, baslik, new Rectangle(r.X, P(10), r.Width - P(30), P(26)), yazi, sol); Rectangle c = Soru; bool a = YardimAcik || ustunde == i;
                using (SolidBrush f = new SolidBrush(a ? mavi : ray)) g.FillEllipse(f, c);
                TextRenderer.DrawText(g, "?", baslik, c, a || !acik ? Color.White : Color.Black, sol | TextFormatFlags.HorizontalCenter);
            } else if (s.Tip == 7) {
                Rectangle c = GuncelleYeri(r); int n = Guncelle.Durum; TextRenderer.DrawText(g, s.Ad, Font, new Rectangle(r.X, c.Y, c.X - r.X, c.Height), soluk, sol);
                Cizim.Dugme(g, c, ustunde == i ? (acik ? Color.White : Color.FromArgb(82, 84, 90)) : (acik ? Color.FromArgb(232, 232, 237) : Color.FromArgb(60, 61, 66)), k, acik, 6);
                TextRenderer.DrawText(g, n == 1 ? Cubuk.D("Bakılıyor...", "Checking...") : n == 2 ? Cubuk.D("Son sürüm bu", "Up to date") : n == 3 ? Cubuk.D("İndiriliyor...", "Downloading...") : n == 5 ? Cubuk.D("Kuruluyor...", "Installing...") : n == 4 ? Cubuk.D("Olmadı, sayfayı aç", "Failed, open page") : Cubuk.D("Güncelle", "Update"), Font, c, yazi, sol | TextFormatFlags.HorizontalCenter);
            } else if (s.Tip == 5) {
                TextRenderer.DrawText(g, s.Ad, Font, r, yazi, sol); Rectangle c = new Rectangle(r.Right - P(130), r.Y + P(3), P(130), P(26));
                Cizim.Dugme(g, c, ustunde == i ? (acik ? Color.White : Color.FromArgb(82, 84, 90)) : (acik ? Color.FromArgb(232, 232, 237) : Color.FromArgb(60, 61, 66)), k, acik, 6);
                TextRenderer.DrawText(g, Dil.Ad[Dil.No], Font, new Rectangle(c.X + P(10), c.Y, c.Width - P(30), c.Height), yazi, sol);
                float x = c.Right - P(15), o = c.Y + c.Height / 2f, h = P(4); using (Pen f = new Pen(yazi, 1.5f * k)) g.DrawLines(f, new PointF[] { new PointF(x - h, o - h / 2), new PointF(x, o + h / 2), new PointF(x + h, o - h / 2) });
            }
            else if (s.Tip == 1) {
                TextRenderer.DrawText(g, s.Ad, Font, r, y, sol); bool a = s.Al() > 0; RectangleF q = new RectangleF(r.Right - P(38), r.Y + (r.Height - P(20)) / 2f, P(38), P(20));
                using (GraphicsPath p = Cizim.Yuvarlak(q, q.Height / 2)) using (SolidBrush f = new SolidBrush(a ? mavi : ray)) g.FillPath(f, p);
                float c = P(14); using (SolidBrush f = new SolidBrush(Color.White)) g.FillEllipse(f, a ? q.Right - c - P(3) : q.X + P(3), q.Y + (q.Height - c) / 2, c, c);
            } else if (s.Tip == 2) {
                double v = suruk == i ? gecici : s.Al(); Rectangle ust = new Rectangle(r.X, r.Y, r.Width, P(22));
                TextRenderer.DrawText(g, s.Ad, Font, ust, y, sol); TextRenderer.DrawText(g, s.Yaz(v), Font, ust, y, sag);
                float yc = r.Y + P(31), x0 = r.X + P(7), en = r.Width - P(14), x = x0 + (float)(en * (v - s.Az) / (s.Cok - s.Az)), xi = x0 + (float)(en * (s.Ilk - s.Az) / (s.Cok - s.Az)), c = P(suruk == i || ustunde == i ? 16 : 14);
                using (GraphicsPath p = Cizim.Yuvarlak(new RectangleF(x0, yc - P(2), en, P(4)), P(2))) using (SolidBrush f = new SolidBrush(ray)) g.FillPath(f, p);
                using (SolidBrush f = new SolidBrush(soluk)) g.FillRectangle(f, xi - 1, yc + P(6), 2, P(4)); // varsayilanin yeri
                if (x - x0 > 2) using (GraphicsPath p = Cizim.Yuvarlak(new RectangleF(x0, yc - P(2), x - x0, P(4)), P(2))) using (SolidBrush f = new SolidBrush(et ? mavi : soluk)) g.FillPath(f, p);
                using (SolidBrush f = new SolidBrush(et ? Color.White : ray)) g.FillEllipse(f, x - c / 2, yc - c / 2, c, c);
                using (Pen f = new Pen(et ? mavi : soluk, 2 * k)) g.DrawEllipse(f, x - c / 2, yc - c / 2, c, c);
            } else if (s.Tip == 3) { if (et) Cubuk.RenkCizgisi(g, new RectangleF(r.X + P(7), r.Y + P(2), r.Width - P(14), P(3))); }
            else {
                Cizim.Dugme(g, r, ustunde == i ? (acik ? Color.White : Color.FromArgb(82, 84, 90)) : (acik ? Color.FromArgb(232, 232, 237) : Color.FromArgb(60, 61, 66)), k, acik, 6);
                TextRenderer.DrawText(g, s.Ad, Font, r, yazi, sol | TextFormatFlags.HorizontalCenter);
            }
        }
    }
}

class Cubuk : Form {
    delegate bool EnumProc(IntPtr h, IntPtr l);
    [StructLayout(LayoutKind.Sequential)] struct RECT { public int L, T, R, B; }
    [StructLayout(LayoutKind.Sequential)] struct APPBARDATA { public int cbSize; public IntPtr hWnd; public uint msg; public uint edge; public RECT rc; public IntPtr lParam; }
    [DllImport("shell32.dll")] static extern IntPtr SHAppBarMessage(uint m, ref APPBARDATA d);
    [DllImport("user32.dll")] static extern bool EnumWindows(EnumProc p, IntPtr l);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr h, uint c);
    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")] static extern IntPtr GetWindowLongPtr(IntPtr h, int i);
    [DllImport("user32.dll", EntryPoint = "GetClassLongPtrW")] static extern IntPtr GetClassLongPtr(IntPtr h, int i);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowText(IntPtr h, StringBuilder s, int n);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")] static extern bool ShowWindowAsync(IntPtr h, int c);
    [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h, uint m, IntPtr w, IntPtr l);
    [DllImport("user32.dll", EntryPoint = "SendMessageTimeoutW")] static extern IntPtr SendMessageTimeout(IntPtr h, uint m, IntPtr w, IntPtr l, uint f, uint t, out IntPtr r);
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr a, int x, int y, int w, int hh, uint f);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern uint RegisterWindowMessage(string s);
    [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h, int a, out int v, int s);

    public static string D(string tr, string en) { return Dil.Cevir(tr, en); }

    const uint APPMSG = 0x8001;
    readonly uint taskbarCreated = RegisterWindowMessage("TaskbarCreated");
    readonly List<Pencere> liste = new List<Pencere>();
    readonly Dictionary<IntPtr, Pencere> bilinen = new Dictionary<IntPtr, Pencere>();
    readonly System.Windows.Forms.Timer saat = new System.Windows.Forms.Timer();
    readonly ToolTip ipucu = new ToolTip();
    Font[] yazilar, buyukYazilar; float dpi = 1f;
    Font[] YaziYap(params float[] b) { // ayardaki en kucuk yazidan kucugu kullanilmaz; sigmayan adin sonu "..." olur
        float enk = Math.Min((float)Ayar.EnKucuk, (Px(38) - 2 * Px(3) - 1) / (1.78f * dpi)); List<Font> f = new List<Font>(); // en az bir satir dugmeye sigsin
        foreach (float v in b) { float y = v * (float)Ayar.DugmeBoy / 100; if (y > enk + 0.05f) f.Add(Ekran.Yazi("Segoe UI", y)); }
        if (f.Count < b.Length) f.Add(Ekran.Yazi("Segoe UI", enk)); return f.ToArray();
    }
    void BoyKur() { // dugme boyu ayari: butun olculer ve yazilar birlikte buyur
        olcek = dpi * (float)Ayar.DugmeBoy / 100; olculen.Clear();
        yazilar = YaziYap(8.5f, 8f, 7.5f, 7f, 6.5f, 6f); buyukYazilar = YaziYap(10f, 9.25f);
    }
    IntPtr aktif, uzerinde, gorunen; // gorunen: hicbiri secili degilken ekranda en ustte duran
    bool kayitli, acik, kutuUstunde;
    int sayac, satir = 1;
    float olcek = 1f;
    string imza = "";

    public static Cubuk Ana; public static bool YeniKuruldu;
    Cubuk() {
        Ana = this;
        FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true;
        StartPosition = FormStartPosition.Manual; AutoScaleMode = AutoScaleMode.None;
        Text = "Ikinci gorev cubugu"; DoubleBuffered = true;
        Ekran.Degisti(); dpi = Ekran.Olcek; Bounds = new Rectangle(Ekran.Yer.Left, Ekran.Yer.Bottom - 1, Ekran.Yer.Width, 1);
        Ayar.Yukle(); BoyKur();
        Font = Ekran.Yazi("Segoe UI", 9f);
        ipucu.InitialDelay = 400; ipucu.ShowAlways = true;
        bekle.Tick += delegate { // bir dugmede ayardaki sure (ilk deger 2 sn) kadar beklemek kilidi acar
            bekle.Stop(); Pencere p = liste.Find(delegate(Pencere q) { return q.H == uzerinde; });
            if (p == null || !Bounds.Contains(Cursor.Position)) return;
            kilitAcik = true; TiklandiMi(); tiklama.Start(); Goster(p);
        };
        tiklama.Interval = 30; tiklama.Tick += delegate { if (TiklandiMi()) Kilitle(); }; // herhangi bir yere tiklaninca 2 saniye bastan
        kapat.Interval = 150; kapat.Tick += delegate { OnizKapat(); };
        saat.Interval = 400; saat.Tick += delegate { Yenile(); };
    }
    protected override bool ShowWithoutActivation { get { return true; } }
    protected override CreateParams CreateParams {
        get { CreateParams c = base.CreateParams; c.ExStyle |= 0x08000000 | 0x80 | 0x8; return c; } // NOACTIVATE, TOOLWINDOW, TOPMOST
    }
    int Px(int v) { return (int)Math.Round(v * olcek); }

    protected override void OnShown(EventArgs e) { base.OnShown(e); Kaydol(); RegisterShellHookWindow(Handle); Yenile(); saat.Start(); Guncelle.Temizle(); if (YeniKuruldu) Haber(D("Güncellendi: ", "Updated: ") + Guncelle.Surum);
        Thread t = new Thread(RozetOku); t.IsBackground = true; t.SetApartmentState(ApartmentState.MTA); t.Start();
        led.Interval = 60; led.Tick += delegate { // akici gecis; yalniz yanan dugmeler yeniden cizilir
            double an = saatIsigi.Elapsed.TotalSeconds; isikFazi += (an - sonAn) * Ayar.RenkHizi / 3; sonAn = an; // hiz 1: 3 saniyede bir tur
            bool v = yanan.Count > 0 && Ayar.IsikAcik; if (v) { foreach (Pencere p in liste) if (yanan.Contains(p.H)) Invalidate(p.Yer); } else if (ledVardi) Invalidate();
            ledVardi = v;
        }; led.Start(); }
    protected override void OnFormClosed(FormClosedEventArgs e) { saat.Stop(); Cik(); base.OnFormClosed(e); }

    APPBARDATA Veri() { APPBARDATA d = new APPBARDATA(); d.cbSize = Marshal.SizeOf(typeof(APPBARDATA)); d.hWnd = Handle; d.edge = 3; return d; }
    void Kaydol() { APPBARDATA d = Veri(); d.msg = APPMSG; SHAppBarMessage(0, ref d); kayitli = true; Yerles(); }
    void Cik() { if (!kayitli) return; APPBARDATA d = Veri(); SHAppBarMessage(1, ref d); kayitli = false; }
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out RECT r);
    int deneme; DateTime sonDeneme;
    // Ekran takildi/cikarildi ya da olcek degisti: her seyi yeni olcekle bastan kur
    void EkranBak() {
        if (!kayitli) return;
        if (Ekran.Degisti()) {
            dpi = Ekran.Olcek; Kilitle(); if (kutu != null && !kutu.IsDisposed) kutu.Close(); if (ayar != null && !ayar.IsDisposed) ayar.Close();
            BoyKur(); satir = 1; imza = ""; Cik(); Kaydol(); deneme = 0; sonDeneme = DateTime.Now; return;
        }
        RECT w, c; if (deneme >= 5 || (DateTime.Now - sonDeneme).TotalSeconds < 2 || !GetWindowRect(FindWindow("Shell_TrayWnd", null), out w) || !GetWindowRect(Handle, out c)) return;
        bool binmis = w.B - w.T > 4 && c.L < w.R && w.L < c.R && c.T < w.B && w.T < c.B, yanlis = c.R - c.L != Ekran.Yer.Width || c.B - c.T != Px(38) * satir;
        if (binmis || yanlis) { deneme++; sonDeneme = DateTime.Now; Cik(); Kaydol(); } else deneme = 0; // Windows cubugu gec yerlesirse
    }
    void Yerles() {
        if (!kayitli) return;
        Rectangle b = Ekran.Yer; int h = Px(38) * satir;
        APPBARDATA d = Veri();
        d.rc.L = b.Left; d.rc.R = b.Right; d.rc.B = b.Bottom; d.rc.T = b.Bottom - h;
        SHAppBarMessage(2, ref d); d.rc.T = d.rc.B - h;
        SHAppBarMessage(3, ref d);
        SetWindowPos(Handle, new IntPtr(-1), d.rc.L, d.rc.T, d.rc.R - d.rc.L, d.rc.B - d.rc.T, 0x10);
        Hesapla(); Invalidate();
    }

    protected override void WndProc(ref Message m) {
        if (m.Msg == (int)APPMSG) {
            int n = m.WParam.ToInt32();
            if (n == 1) Yerles();
            else if (n == 2) SetWindowPos(Handle, new IntPtr(m.LParam != IntPtr.Zero ? 1 : -1), 0, 0, 0, 0, 0x13); // tam ekranda alta in
            return;
        }
        if (taskbarCreated != 0 && m.Msg == (int)taskbarCreated) { kayitli = false; Kaydol(); return; }
        if (kabuk != 0 && m.Msg == (int)kabuk) { DateTime so; // az once bakilan pencerenin geciken sinyali sayilmaz
            if (m.WParam.ToInt64() == 0x8006 && m.LParam != GetForegroundWindow() && !(sonOnde.TryGetValue(m.LParam, out so) && (DateTime.Now - so).TotalSeconds < 3)) titreyen.Add(m.LParam);
            if (m.WParam.ToInt64() == 4 || m.WParam.ToInt64() == 0x8004) { // pencere one geldi: gorulmus say
                titreyen.Remove(m.LParam); Pencere a; if (bilinen.TryGetValue(m.LParam, out a)) sonAcilan = a.Prog;
            }
            return; }
        if (m.Msg == 0x21) { m.Result = new IntPtr(3); return; } // MA_NOACTIVATE
        base.WndProc(ref m);
        if (m.Msg == 0x7E || m.Msg == 0x2E0) { EkranBak(); if (kayitli) Yerles(); } // cozunurluk ya da olcek degisti
    }

    // --- Bildirim: (1) pencere dikkat istedi, (2) Windows cubugundaki rozet, (3) basliktaki "(3)" sayisi artti ---
    [DllImport("user32.dll")] static extern bool RegisterShellHookWindow(IntPtr h);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindow(string c, string t);
    readonly uint kabuk = RegisterWindowMessage("SHELLHOOK");
    readonly System.Windows.Forms.Timer led = new System.Windows.Forms.Timer();
    readonly HashSet<IntPtr> titreyen = new HashSet<IntPtr>();
    HashSet<IntPtr> yanan = new HashSet<IntPtr>();
    readonly Dictionary<string, string> goruldu = new Dictionary<string, string>();
    volatile Dictionary<string, string> rozetler = new Dictionary<string, string>();
    bool ledVardi; string sonAcilan = "";
    readonly Dictionary<string, DateTime> dikkat = new Dictionary<string, DateTime>(); // Windows isaretinin son goruldugu an

    void RozetOku() { // arka planda, 2 saniyede bir; yalniz dugme adi ve rozet yazisi okunur, kaydedilmez
        while (true) {
            try {
                Dictionary<string, string> y = new Dictionary<string, string>();
                AutomationElement k = AutomationElement.FromHandle(FindWindow("Shell_TrayWnd", null));
                foreach (AutomationElement e in k.FindAll(TreeScope.Descendants, new PropertyCondition(AutomationElement.ClassNameProperty, "Taskbar.TaskListButtonAutomationPeer"))) {
                    string r = e.Current.HelpText; if (!string.IsNullOrEmpty(r)) y[e.Current.AutomationId.ToLowerInvariant()] = r;
                }
                rozetler = y;
            } catch { }
            Thread.Sleep(2000);
        }
    }
    static bool Ayni(string id, string prog) {
        if (prog == "olk") return id.Contains("outlookforwindows");
        if (prog == "ms-teams") return id.Contains("msteams");
        if (prog == "outlook") return id.Contains("outlook.exe");
        prog = prog.Split('.')[0]; return prog.Length > 3 && id.Contains(prog);
    }
    void BildirimBak(List<Pencere> l) {
        HashSet<IntPtr> y = new HashSet<IntPtr>(); HashSet<string> bakilan = new HashSet<string>();
        string aktifProg = ""; foreach (Pencere p in l) if (p.H == aktif) aktifProg = p.Prog;
        if (aktifProg == "") aktifProg = sonAcilan; sonAcilan = "";
        Dictionary<string, string> rz = rozetler; DateTime sonDikkat; // isaret yanip sonerken kisa sure kaybolur, 5 sn beklenir
        titreyen.Remove(aktif); sonOnde[aktif] = DateTime.Now; if (sonOnde.Count > 500) sonOnde.Clear();
        foreach (Pencere p in l) {
            Match m = Regex.Match(p.Ad, @"^\((\d{1,4})\+?\)"); int n = m.Success ? int.Parse(m.Groups[1].Value) : 0;
            if (p.Sayi >= 0 && n > p.Sayi && p.H != aktif) titreyen.Add(p.H);
            p.Sayi = n;
            if (titreyen.Contains(p.H)) y.Add(p.H);
            if (!bakilan.Add(p.Prog)) continue; // rozet programin ilk penceresinde yanar
            string yazi = null; foreach (KeyValuePair<string, string> r in rz) if (Ayni(r.Key, p.Prog)) { yazi = r.Value; break; }
            if (yazi != null && p.Prog == "ms-teams" && (yazi.StartsWith("No ") || !Regex.IsMatch(yazi, @"\d"))) yazi = null; // yalniz musaitlik isareti
            if (yazi == "Attention requested") { dikkat[p.Prog] = DateTime.Now; yazi = null; } // titreyen pencere zaten biliniyor
            else if (dikkat.TryGetValue(p.Prog, out sonDikkat) && (DateTime.Now - sonDikkat).TotalSeconds > 5 && dikkat.Remove(p.Prog)) foreach (Pencere q in l) if (q.Prog == p.Prog) { titreyen.Remove(q.H); y.Remove(q.H); } // Windows isareti kaldirdi
            if (yazi == null) { goruldu.Remove(p.Prog); continue; }
            IntPtr hedef = p.H; // yazi bir pencerenin adiysa o pencere yanar
            foreach (Pencere q in l) if (q.Prog == p.Prog && q.Ad == yazi) { hedef = q.H; yazi = "rozet" + q.H; break; }
            string g; if (aktifProg == p.Prog) goruldu[p.Prog] = yazi;
            else if (!goruldu.TryGetValue(p.Prog, out g) || g != yazi) y.Add(hedef);
        }
        titreyen.RemoveWhere(delegate(IntPtr h) { return !bilinen.ContainsKey(h); });
        if (!yanan.SetEquals(y)) Invalidate();
        yanan = y;
    }
    // Tron cizgisi: kesintisiz ince isik; turkuaz > mavi > mor > pembe yumusak gecisle kenarda yavasca akar
    static readonly Color[] tron = { Color.FromArgb(0, 225, 255), Color.FromArgb(40, 120, 255), Color.FromArgb(140, 80, 255), Color.FromArgb(255, 80, 200), Color.FromArgb(140, 80, 255), Color.FromArgb(40, 120, 255) };
    static Color TronRenk(double h, int saydam) {
        h = (h - Math.Floor(h)) * tron.Length; int a = (int)h % tron.Length; double k = h - Math.Floor(h); k = k * k * (3 - 2 * k);
        Color c = tron[a], d = tron[(a + 1) % tron.Length];
        return Color.FromArgb(saydam, (int)(c.R + (d.R - c.R) * k), (int)(c.G + (d.G - c.G) * k), (int)(c.B + (d.B - c.B) * k));
    }
    // Alt cizgi: yuvarlak uclu; acik pencerede mavi, bildirimde akan renk
    void AltCizgi(Graphics g, Rectangle r, bool bildirim, bool soluk = false) {
        int ic = Px(7), k = Px(3); RectangleF c = new RectangleF(r.X + ic, r.Bottom - k - 0.5f, r.Width - 2 * ic, k);
        using (GraphicsPath y = Cizim.Yuvarlak(c, k / 2f)) {
            if (!bildirim) { using (SolidBrush f = new SolidBrush(soluk ? (acik ? Color.FromArgb(140, 200, 250) : Color.FromArgb(160, 212, 255)) : Color.FromArgb(40, 150, 255))) g.FillPath(f, y); return; }
        }
        RenkCizgisi(g, c);
    }
    static double isikFazi; double sonAn;
    public static void RenkCizgisi(Graphics g, RectangleF c) {
        const int n = 16; ColorBlend b = new ColorBlend(n + 1);
        for (int i = 0; i <= n; i++) { b.Positions[i] = (float)i / n; b.Colors[i] = TronRenk((double)i / n * 0.7 - isikFazi, 255); }
        using (GraphicsPath y = Cizim.Yuvarlak(c, c.Height / 2))
        using (LinearGradientBrush f = new LinearGradientBrush(new RectangleF(c.X - 1, c.Y, c.Width + 2, c.Height), Color.Black, Color.Black, 0f)) { f.InterpolationColors = b; g.FillPath(f, y); }
    }
    readonly Stopwatch saatIsigi = Stopwatch.StartNew();
    readonly Dictionary<IntPtr, DateTime> sonOnde = new Dictionary<IntPtr, DateTime>();
    bool Uygun(IntPtr h) {
        if (h == Handle || !IsWindowVisible(h)) return false;
        long ex = GetWindowLongPtr(h, -20).ToInt64();
        if ((ex & 0x80) != 0) return false;
        bool app = (ex & 0x40000) != 0;
        if (!app && (GetWindow(h, 4) != IntPtr.Zero || (ex & 0x08000000) != 0)) return false;
        int gizli; if (DwmGetWindowAttribute(h, 14, out gizli, 4) == 0 && gizli != 0) return false;
        return true;
    }
    static string Baslik(IntPtr h) { StringBuilder s = new StringBuilder(512); GetWindowText(h, s, 512); return s.ToString().Trim(); }

    Icon SimgeAl(IntPtr h, uint pid) {
        try {
            IntPtr r = IntPtr.Zero;
            foreach (int t in new int[] { 1, 2, 0 }) { // buyuk, kucuk2, kucuk
                SendMessageTimeout(h, 0x7F, new IntPtr(t), IntPtr.Zero, 2, 60, out r);
                if (r != IntPtr.Zero) break;
            }
            if (r == IntPtr.Zero) r = GetClassLongPtr(h, -14);
            if (r == IntPtr.Zero) r = GetClassLongPtr(h, -34);
            if (r != IntPtr.Zero) using (Icon i = Icon.FromHandle(r)) return (Icon)i.Clone();
            using (Process p = Process.GetProcessById((int)pid)) return Icon.ExtractAssociatedIcon(p.MainModule.FileName);
        } catch { return null; }
    }

    static string GrupAl(uint pid) { // ayni program = ayni grup; klasik (OUTLOOK) ve yeni (olk) Outlook birlikte
        try { using (Process p = Process.GetProcessById((int)pid)) { string a = p.ProcessName.ToLowerInvariant(); return a; } }
        catch { return "pid" + pid; }
    }

    void Yenile() {
        EkranBak(); if (surukleniyor && (GetAsyncKeyState(0x1B) != 0 || (GetAsyncKeyState(1) >= 0 && GetAsyncKeyState(2) >= 0))) Birak(); // Esc ya da kacirilan birakma
        if ((uzerinde != IntPtr.Zero || kutuUstunde || ayarUstunde) && !Bounds.Contains(Cursor.Position)) Ayrildi();
        IntPtr on = GetForegroundWindow();
        List<Pencere> yeni = new List<Pencere>(); if (Ayar.EkranAyir) Ekran.Say();
        HashSet<IntPtr> var = new HashSet<IntPtr>();
        EnumWindows(delegate(IntPtr h, IntPtr l) {
            if (!Uygun(h)) return true;
            string ad = Baslik(h); if (ad.Length == 0) return true;
            Pencere p;
            if (!bilinen.TryGetValue(h, out p)) {
                p = new Pencere(); p.H = h; p.Sira = ++sayac; GetWindowThreadProcessId(h, out p.Pid); p.Prog = GrupAl(p.Pid); p.Urun = UrunAl(p.Pid); p.Grup = p.Prog == "olk" ? "outlook" : p.Prog; bilinen[h] = p;
            }
            if (p.Simge == null && (DateTime.Now - p.SimgeZamani).TotalSeconds > 10) { p.SimgeZamani = DateTime.Now; p.Simge = SimgeAl(h, p.Pid); }
            if (p.Ad != ad) { p.Ad = ad; p.Kisa = Kisa(ad, p.Urun); } p.Ekr = Ayar.EkranAyir ? Ekran.Hangi(h) : 0; yeni.Add(p); var.Add(h);
            return true;
        }, IntPtr.Zero);
        IntPtr enUst = IntPtr.Zero; bool secili = false; // liste bu anda ustten alta sirali
        foreach (Pencere p in yeni) if (!IsIconic(p.H)) { if (enUst == IntPtr.Zero) enUst = p.H; if (p.H == on) secili = true; }
        gorunen = secili ? IntPtr.Zero : enUst;
        List<IntPtr> sil = new List<IntPtr>();
        foreach (IntPtr h in bilinen.Keys) if (!var.Contains(h)) sil.Add(h);
        foreach (IntPtr h in sil) { if (bilinen[h].Simge != null) bilinen[h].Simge.Dispose(); bilinen.Remove(h); }
        // ayni programin pencereleri yan yana, acilis sirasiyla
        Dictionary<string, int> ilk = new Dictionary<string, int>();
        foreach (Pencere p in yeni) { int s; if (!ilk.TryGetValue(p.Grup, out s) || p.Sira < s) ilk[p.Grup] = p.Sira; }
        yeni.Sort(delegate(Pencere a, Pencere b) { if (a.Ekr != b.Ekr) return a.Ekr.CompareTo(b.Ekr); int c = ilk[a.Grup].CompareTo(ilk[b.Grup]); if (c == 0) c = a.Pid.CompareTo(b.Pid); return c != 0 ? c : a.Sira.CompareTo(b.Sira); });

        if (on != Handle) aktif = on;
        BildirimBak(yeni);
        StringBuilder im = new StringBuilder(); im.Append(aktif).Append(gorunen).Append('e').Append(EkranSayisi);
        foreach (Pencere p in yeni) im.Append('|').Append(p.H).Append(p.Ad).Append(p.Simge != null).Append(IsIconic(p.H)).Append(p.Ekr);
        if (im.ToString() == imza) return;
        imza = im.ToString();
        liste.Clear(); liste.AddRange(yeni);
        if (oniz != null && !bilinen.ContainsKey(oniz.Kaynak)) OnizKapat();
        int gerek = Hesapla();
        if (gerek != satir) { satir = gerek; Yerles(); } else Invalidate();
    }

    static int EkranSayisi { get { return Ayar.EkranAyir ? Ekran.Sayi : 1; } }
    readonly List<Pencere> dizi = new List<Pencere>(); // cubuktaki sira: pencereler ve ekran ayraclari
    int CizgiEni { get { return Math.Max(2, (int)Math.Round(1.8 * dpi)); } } // yaklasik yarim mm
    void Dizile() {
        dizi.Clear(); int e = 0, n = EkranSayisi, genis = Px(22); Pencere son = null;
        for (int i = 0; i <= liste.Count; i++) {
            int hedef = i < liste.Count ? Math.Min(liste[i].Ekr, n - 1) : n - 1;
            for (; e < hedef; e++) { son = new Pencere(); son.Ayrac = true; son.BosSol = dizi.Count == 0 || dizi[dizi.Count - 1].Ayrac ? genis : Px(4); son.BosSag = Px(4); dizi.Add(son); }
            if (i < liste.Count) dizi.Add(liste[i]);
        }
        if (dizi.Count > 0 && dizi[dizi.Count - 1].Ayrac) son.BosSag = genis;
    }
    static StringFormat Bicim() {
        StringFormat sf = new StringFormat(); sf.LineAlignment = StringAlignment.Center;
        sf.Trimming = StringTrimming.EllipsisCharacter; sf.FormatFlags = StringFormatFlags.LineLimit; return sf;
    }
    int SolBosluk { get { return Px(5) + Px(14) + Px(2); } } // simge ve cevresi

    // Kisa ad: dar dugme, buyuk yazi. Uzun ad: once alt satira gecer, sonra genisler, sonra yazi kuculur.
    readonly Dictionary<string, KeyValuePair<Font, int>> olculen = new Dictionary<string, KeyValuePair<Font, int>>();
    void Olc(Graphics g, StringFormat sf, Pencere p, int enCok, int yuk) { // olculen adlar saklanir, kalabalikta yavaslamasin
        string a = enCok + "|" + p.Kisa; KeyValuePair<Font, int> o;
        if (!olculen.TryGetValue(a, out o)) {
            OlcYeni(g, sf, p, enCok, yuk); o = new KeyValuePair<Font, int>(p.Yazi, p.En);
            if (olculen.Count > 3000) olculen.Clear(); olculen[a] = o;
        }
        p.Yazi = o.Key; p.En = o.Value;
    }
    void OlcYeni(Graphics g, StringFormat sf, Pencere p, int enCok, int yuk) {
        string ad = p.Kisa; int sigan, sat;
        int tek = (int)Math.Ceiling(g.MeasureString(ad, yazilar[0], 10000, sf).Width) + 1;
        if (tek <= Px(52)) { p.Yazi = yazilar[0]; p.En = Math.Max(tek, Px(24)); return; }
        foreach (Font y in yazilar) {
            float kelime = 0; // en uzun kelime ortadan bolunmesin
            foreach (string k in ad.Split(' ')) kelime = Math.Max(kelime, g.MeasureString(k, y, 10000, sf).Width);
            int bas = Math.Max(Px(40), Math.Min((int)Math.Ceiling(kelime) + 1, enCok));
            for (int w = bas; w <= enCok; w += Px(4)) {
                g.MeasureString(ad, y, new SizeF(w, yuk), sf, out sigan, out sat);
                if (sigan >= ad.Length) { p.Yazi = y; p.En = w; return; }
            }
        }
        p.Yazi = yazilar[yazilar.Length - 1]; p.En = enCok;
    }

    // Az pencere: 2 kat genislik. Cubugun %80'i dolunca genislik kademeli duser, doluluk %80'den %100'e cikar; %100'de normal boy.
    void Genislet(bool rahat, Graphics g, StringFormat sf, int yuk, int bos) {
        if (liste.Count == 0) return;
        double normal = 0; int ayrac = 0; foreach (Pencere p in dizi) if (p.Ayrac) ayrac += p.Yer.Width; else normal += p.Yer.Width;
        double alan = Width - Px(42) - bos - dizi.Count * bos - ayrac, oran = normal / alan;
        double enk = Ayar.Genisleme, esik = 0.8 / enk; // enk: az pencerede en cok kac kat
        double kat = !rahat ? Math.Max(1, 1 / oran) : oran >= 1 ? 1 : oran <= esik ? enk : (0.8 + 0.2 * (oran - esik) / (1 - esik)) / oran;
        int x = bos;
        foreach (Pencere p in dizi) {
            if (p.Ayrac) { p.Yer = new Rectangle(x, p.Yer.Y, p.Yer.Width, p.Yer.Height); x += p.Yer.Width + bos; continue; }
            int w = Math.Max(p.Yer.Width, (int)(p.Yer.Width * kat));
            p.En += w - p.Yer.Width; p.Yer = new Rectangle(x, p.Yer.Y, w, p.Yer.Height); x += w + bos;
            string ad = p.Kisa; // yer acilinca yazi da buyusun
            foreach (Font y in buyukYazilar.Concat(yazilar)) {
                if (y == p.Yazi) break;
                float kelime = 0; foreach (string k in ad.Split(' ')) if (k.Length <= 22) kelime = Math.Max(kelime, g.MeasureString(k, y, 10000, sf).Width);
                int sigan, sat; g.MeasureString(ad, y, new SizeF(p.En, yuk), sf, out sigan, out sat);
                if (kelime <= p.En && sigan >= ad.Length) { p.Yazi = y; break; }
            }
        }
    }

    int Hesapla() { // dugmeleri yerlestirir, gereken satir sayisini verir
        int bos = Px(3), h = Px(38), son = 1; Dizile();
        using (Graphics g = CreateGraphics()) using (StringFormat sf = Bicim()) {
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            foreach (int en in new int[] { 74, 64, 54, 74 }) { // sigmazsa daralt; o da yetmezse alt siraya gec
                int x = bos; son = 1;
                foreach (Pencere p in dizi) {
                    if (!p.Ayrac) Olc(g, sf, p, Px(en), h - 2 * bos);
                    int w = p.Ayrac ? p.BosSol + CizgiEni + p.BosSag : SolBosluk + p.En + Px(3);
                    if (x + w > Width - Px(42) && x > bos) { x = bos; son++; }
                    p.Yer = new Rectangle(x, (son - 1) * h + bos, w, h - 2 * bos);
                    x += w + bos;
                }
                if (son == 1) Genislet(en == 74, g, sf, h - 2 * bos, bos);
                if (son == 1 || (en == 54 && son > 2)) break; // cok kalabaliksa dar kalsin
            }
        }
        for (int i = 0; i < dizi.Count; ) { // her sirayi ekranin ortasina al, sagdaki kutuya binmesin
            int j = i; while (j + 1 < dizi.Count && dizi[j + 1].Yer.Y == dizi[i].Yer.Y) j++;
            int uzun = dizi[j].Yer.Right - dizi[i].Yer.X;
            int kay = Math.Max(bos, Math.Min((Width - uzun) / 2, Width - Px(42) - uzun)) - dizi[i].Yer.X;
            for (; i <= j; i++) dizi[i].Yer.Offset(kay, 0);
        }
        return Math.Min(son, 8);
    }
    static bool AcikTema() {
        object v = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "SystemUsesLightTheme", 0);
        return v is int && (int)v == 1;
    }
    protected override void OnPaint(PaintEventArgs e) {
        acik = AcikTema(); Graphics g = e.Graphics; g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.Clear(acik ? Color.FromArgb(238, 238, 242) : Color.FromArgb(32, 32, 32));
        Color yazi = acik ? Color.Black : Color.White, soluk = acik ? Color.FromArgb(95, 95, 95) : Color.FromArgb(175, 175, 175);
        Rectangle ky = KutuYeri; // hizli erisim kutusu
        g.SmoothingMode = SmoothingMode.AntiAlias; g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        Cizim.Dugme(g, ky, kutuUstunde ? Color.FromArgb(250, 168, 60) : Color.FromArgb(232, 138, 26), olcek, acik, 16);
        using (Font sf2 = Ekran.Yazi("Segoe UI Symbol", 13f * (float)Ayar.DugmeBoy / 100)) TextRenderer.DrawText(g, "\u26A1", sf2, ky, Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        Rectangle ay = AyarYeri; float ince = Px(ayarUstunde ? 3 : 2), uzunluk = Px(ayarUstunde ? 26 : 20);
        using (GraphicsPath yol = Cizim.Yuvarlak(new RectangleF(ay.X + (ay.Width - ince) / 2f, ay.Y + (ay.Height - uzunluk) / 2f, ince, uzunluk), ince / 2))
        using (SolidBrush f = new SolidBrush(ayarUstunde ? Color.FromArgb(40, 150, 255) : Color.FromArgb(135, 135, 140))) g.FillPath(f, yol);
        foreach (Pencere p in dizi) if (p.Ayrac) using (SolidBrush f = new SolidBrush(Color.FromArgb(150, 38, 56))) g.FillRectangle(f, p.Yer.X + p.BosSol, p.Yer.Y - Px(3), CizgiEni, Px(38)); // ekran siniri
        foreach (Pencere p in liste) {
            bool a = p.H == aktif && !IsIconic(p.H), gr = p.H == gorunen, u = p.H == uzerinde;
            if (surukleniyor && p.H == tutulan) { using (GraphicsPath y = Cizim.Yuvarlak(p.Yer, 7 * olcek)) using (Pen k = new Pen(Color.FromArgb(90, 128, 128, 135), 1)) g.DrawPath(k, y); continue; } // yerinden kalkti
            Color z = acik ? (a ? Color.FromArgb(252, 252, 255) : u ? Color.FromArgb(246, 246, 250) : Color.FromArgb(232, 232, 237))
                           : (a ? Color.FromArgb(82, 84, 90) : u ? Color.FromArgb(70, 71, 76) : Color.FromArgb(52, 53, 57));
            Cizim.Dugme(g, p.Yer, z, olcek, acik, acik ? 5 : 9);
            if (a || gr) AltCizgi(g, p.Yer, false, gr);
            int s = Px(14), x = p.Yer.X + Px(5);
            if (p.Simge != null) try { using (Bitmap b = p.Simge.ToBitmap()) g.DrawImage(b, new Rectangle(x, p.Yer.Y + (p.Yer.Height - s) / 2, s, s)); } catch { }
            using (SolidBrush f = new SolidBrush(IsIconic(p.H) ? soluk : yazi)) using (StringFormat sf = Bicim()) {
                g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
                g.DrawString(p.Kisa, p.Yazi ?? yazilar[0], f, new RectangleF(p.Yer.X + SolBosluk, p.Yer.Y, p.En, p.Yer.Height), sf);
            }
            if (Ayar.IsikAcik && yanan.Contains(p.H)) AltCizgi(g, p.Yer, true);
        }
        if (surukleniyor) SurukCiz(g);
    }

    // Simge zaten programi gosteriyor; adin sonundaki program adini at, dosya adina yer kalsin
    static readonly string[] sonAdlar = { "Google Chrome", "File Explorer", "Excel", "Word", "PowerPoint", "Visual Studio Code", "Outlook", "Microsoft Teams", "Mozilla Firefox", "Microsoft Edge", "Notepad" };
    static string Kisa(string s, string urun) {
        Match m = Regex.Match(s, @"^(.+?)\s+[-\u2013\u2014|]\s+((?:(?!\s[-\u2013\u2014|]\s).)+)$"); if (!m.Success) return s;
        string son = m.Groups[2].Value.Replace("\u200b", "").Trim(); bool at = false;
        foreach (string e in sonAdlar) if (son.Equals(e, StringComparison.OrdinalIgnoreCase)) at = true;
        // "Adobe Acrobat (64-bit)" gibi: programin kendi adiyla basliyorsa
        if (!at && urun.Length > 3 && Regex.IsMatch(son, "^" + Regex.Escape(urun) + @"(\s|$)", RegexOptions.IgnoreCase) && son.Length <= urun.Length + 20 && !Regex.IsMatch(son, @"\.\w{2,5}$")) at = true;
        return at ? m.Groups[1].Value.Trim() : s;
    }
    static string UrunAl(uint pid) {
        try { using (Process p = Process.GetProcessById((int)pid)) return (p.MainModule.FileVersionInfo.FileDescription ?? "").Trim(); } catch { return ""; }
    }

    // Hizli erisim kutusu: "Kutu" klasorundeki kisayollar. Aciklamasi "gizli" olan penceresiz calisir.
    Rectangle KutuYeri { get { return new Rectangle(Width - Px(39), Height - Px(35), Px(32), Px(32)); } }
    Rectangle AyarYeri { get { return new Rectangle(Width - Px(7), Height - Px(38), Px(7), Px(38)); } } // kutunun sagindaki ince cizgi
    bool ayarUstunde; AyarPenceresi ayar;
    void AyarAcKapat() {
        if (ayar != null && !ayar.IsDisposed) { ayar.Close(); ayar = null; return; }
        ayar = new AyarPenceresi(RectangleToScreen(AyarYeri), dpi, AcikTema(), delegate(bool boyut) {
            Kilitle(); if (boyut) BoyKur(); satir = boyut ? 1 : satir; int s = Hesapla();
            if (boyut || s != satir) { satir = s; Yerles(); if (ayar != null && !ayar.IsDisposed) ayar.Yanas(RectangleToScreen(AyarYeri)); } else Invalidate();
        }, delegate { BeginInvoke((MethodInvoker)delegate { bool y = ayar != null && !ayar.IsDisposed && ayar.YardimAcik; if (ayar != null && !ayar.IsDisposed) AyarAcKapat(); AyarAcKapat(); if (y) ayar.YardimAcKapat(); }); }); // yeni dille yeniden ac
        ayar.Show();
    }
    static string KutuKlasoru { get { string b = AppDomain.CurrentDomain.BaseDirectory, k = System.IO.Path.Combine(b, "Kutu"); if (!System.IO.Directory.Exists(k)) k = System.IO.Path.Combine(b, "Shortcuts"); System.IO.Directory.CreateDirectory(k); return k; } }
    readonly ToolTip haber = new ToolTip();
    KutuPenceresi kutu;
    void KutuAcKapat() {
        if (kutu != null && !kutu.IsDisposed) { kutu.Close(); kutu = null; return; }
        kutu = new KutuPenceresi(KutuKlasoru, RectangleToScreen(KutuYeri), dpi, AcikTema(), Calistir, KisayolEkle);
        kutu.Show();
    }
    string DosyaSec() {
        using (OpenFileDialog o = new OpenFileDialog()) {
            o.Title = D("Kutuya eklenecek program\u0131 veya dosyay\u0131 se\u00e7", "Choose a program or file to add"); o.DereferenceLinks = false;
            o.InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory); o.Filter = D("T\u00fcm dosyalar", "All files") + "|*.*";
            return o.ShowDialog(this) == DialogResult.OK ? o.FileName : null;
        }
    }
    void KisayolEkle() {
        string s = DosyaSec();
        if (s != null) try {
            string ad = System.IO.Path.GetFileNameWithoutExtension(s);
            if (s.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) { string t = FileVersionInfo.GetVersionInfo(s).FileDescription; if (!string.IsNullOrEmpty(t) && t.Trim().Length > 0) ad = t.Trim(); }
            foreach (char x in System.IO.Path.GetInvalidFileNameChars()) ad = ad.Replace(x, ' ');
            bool kisa = s.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase) || s.EndsWith(".url", StringComparison.OrdinalIgnoreCase); string uz = kisa ? System.IO.Path.GetExtension(s) : ".lnk";
            string y = System.IO.Path.Combine(KutuKlasoru, ad + uz); for (int i = 2; System.IO.File.Exists(y); i++) y = System.IO.Path.Combine(KutuKlasoru, ad + " (" + i + ")" + uz);
            if (kisa) System.IO.File.Copy(s, y); else Kisayol.Yaz(y, s);
        } catch (Exception h) { Haber(D("Eklenemedi: ", "Could not add: ") + h.Message); return; }
        if (kutu == null || kutu.IsDisposed) KutuAcKapat(); // eklenen gorunsun
    }
    [DllImport("user32.dll")] static extern uint GetClipboardSequenceNumber();
    void Haber(string s) { haber.ShowAlways = true; haber.Show(s, this, Width - Px(260), -Px(30), 2000); }
    void Calistir(string yol) {
        string ad = System.IO.Path.GetFileNameWithoutExtension(yol);
        try {
            string hedef = null, arg = "", klasor = "";
            if (yol.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase)) {
                string[] l = Kisayol.Oku(yol); if (l[3] == "gizli" || l[3] == "hidden") { hedef = l[0]; arg = l[1]; klasor = l[2]; }
            }
            if (hedef == null) { Process.Start(yol); return; }
            uint once = GetClipboardSequenceNumber();
            ProcessStartInfo b = new ProcessStartInfo("cmd.exe", "/d /c \"\"" + hedef + "\" " + arg + "\"");
            b.UseShellExecute = false; b.CreateNoWindow = true; b.WorkingDirectory = klasor;
            Process p = new Process(); p.StartInfo = b; p.EnableRaisingEvents = true; p.SynchronizingObject = this;
            p.Exited += delegate {
                Haber(p.ExitCode != 0 ? ad + D(" \u00e7al\u0131\u015fmad\u0131", " failed") : GetClipboardSequenceNumber() != once ? ad + D(" haz\u0131r, Ctrl+V ile yap\u0131\u015ft\u0131r", " ready, paste with Ctrl+V") : ad + D(" tamam", " done"));
                p.Dispose();
            };
            p.Start();
        } catch (Exception h) { Haber(ad + D(" a\u00e7\u0131lamad\u0131: ", " could not be opened: ") + h.Message); }
    }

    Pencere Bul(Point n) { foreach (Pencere p in liste) if (p.Yer.Contains(n)) return p; return null; }
    // Dugmeyi surukleyip baska ekranin bolumune birakmak: pencere o ekrana gecer
    IntPtr tutulan; Point tutusYeri, surukYeri; bool surukleniyor, uzak; int hedefEkran; // hedefEkran: -1 vazgec, -2 kapat
    SurukDugmesi havada; Point tutusFarki; // tutusFarki: dugmenin neresinden tutuldu
    // Kapatma hedefi: surukleme baslayinca dugmenin yukarisinda cikan carpili yuvarlak; yalniz icine birakilirsa kapanir
    SurukDugmesi hedefPencere; Point hedefOrta; bool hedefIcinde;
    void HedefCiz(bool icinde) {
        int c = Px(icinde ? 80 : 64), b = c + Px(24); Bitmap r = new Bitmap(b, b, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
        using (Graphics g = Graphics.FromImage(r)) {
            g.SmoothingMode = SmoothingMode.AntiAlias; float o = (b - c) / 2f, m = b / 2f, u = c * 0.17f;
            for (int i = 4; i >= 1; i--) using (SolidBrush f = new SolidBrush(Color.FromArgb(22, 0, 0, 0))) g.FillEllipse(f, o - i * Px(2), o - i * Px(2) + Px(2), c + i * Px(4), c + i * Px(4)); // golge
            using (SolidBrush f = new SolidBrush(icinde ? Color.FromArgb(232, 40, 54) : Color.FromArgb(225, 58, 58, 64))) g.FillEllipse(f, o, o, c, c);
            using (Pen k = new Pen(icinde ? Color.White : Color.FromArgb(225, 232, 90, 100), Px(3))) g.DrawEllipse(k, o + Px(2), o + Px(2), c - Px(4), c - Px(4));
            using (Pen k = new Pen(Color.White, Px(icinde ? 5 : 4))) { k.StartCap = k.EndCap = LineCap.Round; g.DrawLine(k, m - u, m - u, m + u, m + u); g.DrawLine(k, m - u, m + u, m + u, m - u); }
        }
        if (hedefPencere == null) { hedefPencere = new SurukDugmesi(); hedefPencere.Text = "Kapatma hedefi"; }
        hedefPencere.Goster(r, new Point(hedefOrta.X - b / 2, hedefOrta.Y - b / 2)); hedefIcinde = icinde;
    }
    int Bolum(Point n) { int e = 0; foreach (Pencere p in dizi) if (p.Ayrac && (p.Yer.Y + p.Yer.Height + Px(3) <= n.Y || (p.Yer.Y - Px(3) <= n.Y && p.Yer.X + p.BosSol < n.X))) e++; return e; }
    protected override void OnMouseDown(MouseEventArgs e) {
        Pencere p = e.Button == MouseButtons.Left ? Bul(e.Location) : null; tutulan = p == null ? IntPtr.Zero : p.H; tutusYeri = e.Location; if (p != null) tutusFarki = new Point(e.X - p.Yer.X, e.Y - p.Yer.Y); if (surukleniyor) Birak();
    }
    void Birak() { Birak(0); }
    void Birak(int nasil) { // 0 yerine doner, 1 kapaniyor, 2 baska ekrana gitti
        if (hedefPencere != null) { hedefPencere.Uc(hedefPencere.Konum, 0.6f, 0, nasil == 1 ? 380 : 150); hedefPencere = null; hedefIcinde = false; }
        if (havada != null) { SurukDugmesi s = havada; havada = null; Pencere t = liste.Find(delegate(Pencere q) { return q.H == tutulan; }); int m = Px(16); if (nasil == 1 && t != null) s.Uc(new Point(hedefOrta.X - t.Yer.Width / 2 - m, hedefOrta.Y - t.Yer.Height / 2 - m), 0.15f, 0, 260); // yuvarlagin icine cekilir
             else if (nasil == 2 || t == null) s.Uc(sonYer, 0.85f, 0, 160); else { Point y = PointToScreen(t.Yer.Location); s.Uc(new Point(y.X - m, y.Y - m), 1, 160, 170); } }
        surukleniyor = false; tutulan = IntPtr.Zero; Cursor = Cursors.Default; Invalidate(); }
    bool Surukle(Point n) {
        if (tutulan == IntPtr.Zero) return false;
        if (!surukleniyor) { if (Math.Abs(n.X - tutusYeri.X) < Px(10) && Math.Abs(n.Y - tutusYeri.Y) < Px(24)) return false; surukleniyor = true; uzak = false; Kilitle(); Point ub = PointToScreen(tutusYeri); hedefOrta = new Point(Math.Max(Ekran.Yer.Left + Px(60), Math.Min(Ekran.Yer.Right - Px(60), ub.X)), Top - Px(120)); HedefCiz(false); ipucu.SetToolTip(this, ""); Cursor = Cursors.SizeAll; }
        if (Math.Abs(n.X - tutusYeri.X) > Px(40) || Math.Abs(n.Y - tutusYeri.Y) > Px(28)) uzak = true; surukYeri = n; Point im = PointToScreen(n); double ux = im.X - hedefOrta.X, uy = im.Y - hedefOrta.Y; bool ic = ux * ux + uy * uy <= Px(44) * Px(44);
        hedefEkran = ClientRectangle.Contains(n) ? Bolum(n) : ic ? -2 : -1; Invalidate(); bool onceIc = hedefIcinde; if (ic != hedefIcinde) HedefCiz(ic);
        Pencere t = liste.Find(delegate(Pencere q) { return q.H == tutulan; }); if (t == null) { Birak(); return true; }
        if (havada == null) havada = new SurukDugmesi(); Point c = PointToScreen(n); sonYer = new Point(c.X - tutusFarki.X - Px(16), c.Y - tutusFarki.Y - Px(16));
        havada.Goster(SurukResmi(t, hedefEkran == -2), sonYer); if (ic && !onceIc) hedefPencere.UsteAl(); // carpi dugmenin onunde
        return true;
    }
    Point sonYer;
    Bitmap SurukResmi(Pencere t, bool kapanir) { // yuvarlagin icindeyken kizarir
        int m = Px(16); Bitmap b = new Bitmap(t.Yer.Width + 2 * m, t.Yer.Height + 2 * m, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
        using (Graphics g = Graphics.FromImage(b)) {
            g.SmoothingMode = SmoothingMode.AntiAlias; g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            Rectangle r = new Rectangle(m, m, t.Yer.Width, t.Yer.Height); Color z = kapanir ? Color.FromArgb(176, 40, 52) : acik ? Color.White : Color.FromArgb(96, 100, 110);
            Cizim.Dugme(g, r, z, olcek, acik, 8); int si = Px(14);
            if (t.Simge != null) try { using (Bitmap s = t.Simge.ToBitmap()) g.DrawImage(s, new Rectangle(r.X + Px(5), r.Y + (r.Height - si) / 2, si, si)); } catch { }
            using (SolidBrush f = new SolidBrush(acik && !kapanir ? Color.Black : Color.White)) using (StringFormat sf = Bicim()) g.DrawString(t.Kisa, t.Yazi ?? yazilar[0], f, new RectangleF(r.X + SolBosluk, r.Y, t.En, r.Height), sf);
        }
        return b;
    }
    void KapatBasla(Pencere p) { // programin kendi kapatmasi: kaydedilmemis is varsa sorar, soru gorunsun diye pencere one getirilir
        IntPtr h = p.H; PostMessage(h, 0x10, IntPtr.Zero, IntPtr.Zero); System.Windows.Forms.Timer z = new System.Windows.Forms.Timer(); z.Interval = 700;
        z.Tick += delegate { z.Dispose(); if (IsWindowVisible(h)) Git(h); Yenile(); }; z.Start();
    }
    void SurukCiz(Graphics g) { // hedef bolum aydinlanir
        int e = 0, h = Px(38), bas = 0; int sat = 0, son = dizi.Count == 0 ? 0 : dizi[dizi.Count - 1].Yer.Y / h; Rectangle alan = Rectangle.Empty;
        using (SolidBrush f = new SolidBrush(Color.FromArgb(acik ? 70 : 60, 60, 160, 255))) {
            foreach (Pencere p in dizi) if (p.Ayrac) {
                int s = p.Yer.Y / h, x = p.Yer.X + p.BosSol;
                if (e == hedefEkran) { for (; sat < s; sat++, bas = 0) g.FillRectangle(f, bas, sat * h, Width - Px(42) - bas, h); g.FillRectangle(f, bas, s * h, x - bas, h); }
                e++; sat = s; bas = x + CizgiEni;
            }
            if (e == hedefEkran) for (; sat <= son; sat++, bas = 0) g.FillRectangle(f, bas, sat * h, Width - Px(42) - bas, h);
        }
    }
    void SurukBitir() {
        Pencere p = liste.Find(delegate(Pencere q) { return q.H == tutulan; }); int hedef = hedefEkran; Birak(hedef == -2 ? 1 : hedef == -1 || (p != null && hedef == p.Ekr) ? 0 : 2); if (p == null || hedef == p.Ekr || hedef == -1) return; // ayni bolume birakmak = vazgecmek
        IntPtr h = p.H; string ad = p.Kisa;
        if (hedef == -2) { KapatBasla(p); return; }
        Tasi.Basla(h, p.Ekr, hedef, delegate(bool ok) { try { BeginInvoke((MethodInvoker)delegate { if (ok) SetForegroundWindow(h); else Haber(D("Ta\u015f\u0131namad\u0131: ", "Could not move: ") + ad); Yenile(); }); } catch { } });
    }
    protected override void OnMouseMove(MouseEventArgs e) {
        if (Surukle(e.Location)) return;
        bool ku = KutuYeri.Contains(e.Location);
        if (ku != kutuUstunde) { kutuUstunde = ku; Invalidate(); }
        Pencere p = Bul(e.Location); IntPtr h = p == null ? IntPtr.Zero : p.H;
        if (h != uzerinde) { uzerinde = h; bekle.Stop(); kapat.Stop();
            ipucu.SetToolTip(this, p == null || (kilitAcik && Ayar.OnizAcik) ? "" : p.Ad);
            if (p == null) { if (oniz != null) kapat.Start(); } else if (!Ayar.OnizAcik) OnizKapat(); else if (kilitAcik) Goster(p); else { OnizKapat(); bekle.Interval = (int)(Ayar.Bekleme * 1000); bekle.Start(); } Invalidate(); }
        bool au = AyarYeri.Contains(e.Location); // en son: ad yazisini o belirler
        if (au != ayarUstunde) { ayarUstunde = au; ipucu.SetToolTip(this, au ? D("Ayar", "Settings") : p == null ? "" : p.Ad); Invalidate(); }
    }
    protected override void OnMouseLeave(EventArgs e) { if (!Bounds.Contains(Cursor.Position)) Ayrildi(); } // ad yazisi imlecin altina girince de tetiklenir, o sayilmaz
    void Ayrildi() { OnizKapat(); uzerinde = IntPtr.Zero; kutuUstunde = ayarUstunde = false; Invalidate(); }
    readonly System.Windows.Forms.Timer bekle = new System.Windows.Forms.Timer();
    Onizleme oniz;
    // Kilit acikken uzerine gelinen her dugmenin onizlemesi beklemeden acilir; tiklama kilidi kapatir
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int k);
    readonly System.Windows.Forms.Timer tiklama = new System.Windows.Forms.Timer(), kapat = new System.Windows.Forms.Timer();
    bool kilitAcik;
    static bool TiklandiMi() { bool a = GetAsyncKeyState(1) != 0, b = GetAsyncKeyState(2) != 0, c = GetAsyncKeyState(4) != 0; return a || b || c; }
    void Kilitle() { kilitAcik = false; tiklama.Stop(); OnizKapat(); }
    void Goster(Pencere p) {
        if (oniz != null && oniz.Kaynak == p.H) return;
        Onizleme eski = oniz; ipucu.SetToolTip(this, ""); oniz = new Onizleme(p, RectangleToScreen(p.Yer), dpi, AcikTema()); oniz.Show();
        if (eski != null) eski.Close(); // once yenisi acilir, goz kirpmaz
    }
    void OnizKapat() { bekle.Stop(); kapat.Stop(); if (oniz != null) { oniz.Close(); oniz = null; } }
    static void Git(IntPtr h) { if (IsIconic(h)) ShowWindowAsync(h, 9); SetForegroundWindow(h); }
    protected override void OnMouseUp(MouseEventArgs e) {
        if (surukleniyor && !uzak && e.Button == MouseButtons.Left) { Pencere b0 = Bul(e.Location); if (b0 != null && b0.H == tutulan) Birak(); } // eli azicik kaydi: normal tiklama. Uzaklasip donduyse vazgecmistir
        if (surukleniyor) { if (e.Button == MouseButtons.Left) SurukBitir(); else Birak(); return; } tutulan = IntPtr.Zero;
        Kilitle(); Pencere p = Bul(e.Location);
        if (e.Button == MouseButtons.Left && AyarYeri.Contains(e.Location)) { AyarAcKapat(); return; }
        if (e.Button == MouseButtons.Left && KutuYeri.Contains(e.Location)) { KutuAcKapat(); return; }
        if (e.Button == MouseButtons.Left && p != null) {
            if (p.H == GetForegroundWindow() && !IsIconic(p.H)) ShowWindowAsync(p.H, 6); else Git(p.H);
        } else if (e.Button == MouseButtons.Right) {
            ContextMenuStrip m = new ContextMenuStrip();
            if (p != null) {
                IntPtr h = p.H; string ad = p.Ad.Length > 50 ? p.Ad.Substring(0, 50) + "..." : p.Ad;
                m.Items.Add(D("Pencereyi kapat: ", "Close window: ") + ad.Replace("&", "&&"), null, delegate { PostMessage(h, 0x10, IntPtr.Zero, IntPtr.Zero); });
                m.Items.Add(new ToolStripSeparator());
            }
            m.Items.Add(D("Kutu klas\u00f6r\u00fcn\u00fc a\u00e7", "Open shortcuts folder"), null, delegate { Process.Start(KutuKlasoru); });
            m.Items.Add(D("Ayarlar", "Settings"), null, delegate { AyarAcKapat(); });
            m.Items.Add(D("\u0130kinci \u00e7ubu\u011fu kapat", "Exit second row"), null, delegate { Close(); });
            Menu2.Goster(m, this, e.Location);
        }
    }

    [STAThread] static void Main(string[] a) {
        bool ilk; using (Mutex k = new Mutex(true, "IkinciGorevCubugu", out ilk)) {
            YeniKuruldu = Array.IndexOf(a, "--updated") >= 0; // guncelleme: eskisinin kapanmasini bekle
            if (!ilk && YeniKuruldu) try { ilk = k.WaitOne(15000); } catch (AbandonedMutexException) { ilk = true; }
            if (!ilk) return;
            Ekran.Baslat(); Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new Cubuk());
        }
    }
}
