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

class Pencere {
    public IntPtr H; public uint Pid; public string Ad, Grup, Prog = ""; public int Sayi = -1; public Icon Simge; public DateTime SimgeZamani; public int Sira;
    public Rectangle Yer; public Font Yazi; public int En;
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

class KutuPenceresi : Form {
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int s);
    readonly float olcek;
    protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); int v = 2; try { DwmSetWindowAttribute(Handle, 33, ref v, 4); } catch { } } // Windows 11 yuvarlak kose + golge
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int k);
    readonly List<string> dosya = new List<string>(); readonly List<Icon> simge = new List<Icon>();
    readonly System.Windows.Forms.Timer saat = new System.Windows.Forms.Timer();
    readonly Action<string> calistir; readonly bool acik; readonly int satirBoyu, kenar, sb; int ustunde = -1;
    public KutuPenceresi(string klasor, Rectangle dugme, float olcek, bool acikTema, Action<string> c) {
        this.olcek = olcek; calistir = c; acik = acikTema; satirBoyu = (int)(38 * olcek); kenar = (int)(6 * olcek); sb = (int)(24 * olcek);
        foreach (string y in System.IO.Directory.GetFiles(klasor)) if (!y.EndsWith("desktop.ini", StringComparison.OrdinalIgnoreCase)) dosya.Add(y);
        dosya.Sort(StringComparer.CurrentCultureIgnoreCase);
        foreach (string y in dosya) { Icon i = null; try { i = Icon.ExtractAssociatedIcon(y); } catch { } simge.Add(i); }
        FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true; StartPosition = FormStartPosition.Manual;
        AutoScaleMode = AutoScaleMode.None; DoubleBuffered = true; Text = "Hizli erisim kutusu"; Font = new Font("Segoe UI", 10f);
        int en = (int)(230 * olcek), boy = Math.Max(1, dosya.Count) * satirBoyu + 2 * kenar;
        Bounds = new Rectangle(dugme.Right - en, dugme.Top - boy - kenar, en, boy);
        saat.Interval = 40; saat.Tick += delegate { // disariya tiklaninca kapan
            bool basili = (GetAsyncKeyState(1) & 0x8000) != 0 || (GetAsyncKeyState(2) & 0x8000) != 0;
            if (basili && !Bounds.Contains(Cursor.Position) && !dugme.Contains(Cursor.Position)) Close();
        };
        saat.Start();
    }
    protected override bool ShowWithoutActivation { get { return true; } }
    protected override CreateParams CreateParams { get { CreateParams c = base.CreateParams; c.ExStyle |= 0x08000000 | 0x80 | 0x8; return c; } }
    protected override void WndProc(ref Message m) { if (m.Msg == 0x21) { m.Result = new IntPtr(3); return; } base.WndProc(ref m); }
    protected override void OnFormClosed(FormClosedEventArgs e) { saat.Dispose(); foreach (Icon i in simge) if (i != null) i.Dispose(); base.OnFormClosed(e); }
    int Sira(Point n) { int i = (n.Y - kenar) / satirBoyu; return n.Y >= kenar && i < dosya.Count ? i : -1; }
    protected override void OnMouseMove(MouseEventArgs e) { int i = Sira(e.Location); if (i != ustunde) { ustunde = i; Invalidate(); } }
    protected override void OnMouseLeave(EventArgs e) { ustunde = -1; Invalidate(); }
    protected override void OnMouseUp(MouseEventArgs e) {
        int i = Sira(e.Location); if (e.Button != MouseButtons.Left || i < 0) return;
        string y = dosya[i]; Close(); calistir(y);
    }
    protected override void OnPaint(PaintEventArgs e) {
        Graphics g = e.Graphics; g.Clear(acik ? Color.FromArgb(246, 246, 248) : Color.FromArgb(43, 43, 43));
        Color yazi = acik ? Color.Black : Color.White; TextFormatFlags b = TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;
        if (dosya.Count == 0) TextRenderer.DrawText(g, Cubuk.D("Kutu bo\u015f", "No shortcuts yet"), Font, ClientRectangle, yazi, b | TextFormatFlags.HorizontalCenter);
        for (int i = 0; i < dosya.Count; i++) {
            Rectangle r = new Rectangle(kenar, kenar + i * satirBoyu, Width - 2 * kenar, satirBoyu);
            if (i == ustunde) Cizim.Dugme(g, Rectangle.Inflate(r, -1, -2), acik ? Color.FromArgb(236, 236, 240) : Color.FromArgb(72, 72, 76), olcek, acik, 6);
            if (simge[i] != null) g.DrawIcon(simge[i], new Rectangle(r.X + kenar, r.Y + (r.Height - sb) / 2, sb, sb));
            TextRenderer.DrawText(g, System.IO.Path.GetFileNameWithoutExtension(dosya[i]), Font, new Rectangle(r.X + 2 * kenar + sb, r.Y, r.Width - 3 * kenar - sb, r.Height), yazi, b);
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
    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
    [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h, int a, out int v, int s);

    // Arayuz dili: Windows Turkce ise ya da "Kutu" klasoru varsa Turkce, degilse Ingilizce
    static readonly bool turkce = System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "tr" || System.IO.Directory.Exists(System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Kutu"));
    public static string D(string tr, string en) { return turkce ? tr : en; }

    const uint APPMSG = 0x8001;
    readonly uint taskbarCreated = RegisterWindowMessage("TaskbarCreated");
    readonly List<Pencere> liste = new List<Pencere>();
    readonly Dictionary<IntPtr, Pencere> bilinen = new Dictionary<IntPtr, Pencere>();
    readonly System.Windows.Forms.Timer saat = new System.Windows.Forms.Timer();
    readonly ToolTip ipucu = new ToolTip();
    readonly Font[] yazilar = { new Font("Segoe UI", 8.5f), new Font("Segoe UI", 8f), new Font("Segoe UI", 7.5f), new Font("Segoe UI", 7f), new Font("Segoe UI", 6.5f), new Font("Segoe UI", 6f) };
    IntPtr aktif, uzerinde;
    bool kayitli, acik, kutuUstunde;
    int sayac, satir = 1;
    float olcek = 1f;
    string imza = "";

    Cubuk() {
        FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true;
        StartPosition = FormStartPosition.Manual; AutoScaleMode = AutoScaleMode.None;
        Text = "Ikinci gorev cubugu"; DoubleBuffered = true;
        using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) olcek = g.DpiX / 96f;
        Font = new Font("Segoe UI", 9f);
        ipucu.InitialDelay = 400; ipucu.ShowAlways = true;
        saat.Interval = 400; saat.Tick += delegate { Yenile(); };
    }
    protected override bool ShowWithoutActivation { get { return true; } }
    protected override CreateParams CreateParams {
        get { CreateParams c = base.CreateParams; c.ExStyle |= 0x08000000 | 0x80 | 0x8; return c; } // NOACTIVATE, TOOLWINDOW, TOPMOST
    }
    int Px(int v) { return (int)Math.Round(v * olcek); }

    protected override void OnShown(EventArgs e) { base.OnShown(e); Kaydol(); RegisterShellHookWindow(Handle); Yenile(); saat.Start();
        Thread t = new Thread(RozetOku); t.IsBackground = true; t.SetApartmentState(ApartmentState.MTA); t.Start();
        led.Interval = 60; led.Tick += delegate { // akici gecis; yalniz yanan dugmeler yeniden cizilir
            bool v = yanan.Count > 0; if (v) { foreach (Pencere p in liste) if (yanan.Contains(p.H)) Invalidate(p.Yer); } else if (ledVardi) Invalidate();
            ledVardi = v;
        }; led.Start(); }
    protected override void OnFormClosed(FormClosedEventArgs e) { saat.Stop(); Cik(); base.OnFormClosed(e); }

    APPBARDATA Veri() { APPBARDATA d = new APPBARDATA(); d.cbSize = Marshal.SizeOf(typeof(APPBARDATA)); d.hWnd = Handle; d.edge = 3; return d; }
    void Kaydol() { APPBARDATA d = Veri(); d.msg = APPMSG; SHAppBarMessage(0, ref d); kayitli = true; Yerles(); }
    void Cik() { if (!kayitli) return; APPBARDATA d = Veri(); SHAppBarMessage(1, ref d); kayitli = false; }
    void Yerles() {
        if (!kayitli) return;
        Rectangle b = Screen.PrimaryScreen.Bounds; int h = Px(38) * satir;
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
        if (m.Msg == 0x7E) Yerles(); // cozunurluk degisti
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
    void AltCizgi(Graphics g, Rectangle r, bool bildirim) {
        int ic = Px(7), k = Px(3); RectangleF c = new RectangleF(r.X + ic, r.Bottom - k - 0.5f, r.Width - 2 * ic, k);
        using (GraphicsPath y = Cizim.Yuvarlak(c, k / 2f)) {
            if (!bildirim) { using (SolidBrush f = new SolidBrush(Color.FromArgb(40, 150, 255))) g.FillPath(f, y); return; }
            double faz = saatIsigi.Elapsed.TotalSeconds / 3; const int n = 16; // 3 saniyede bir tur
            ColorBlend b = new ColorBlend(n + 1);
            for (int i = 0; i <= n; i++) { b.Positions[i] = (float)i / n; b.Colors[i] = TronRenk((double)i / n * 0.7 - faz, 255); }
            using (LinearGradientBrush f = new LinearGradientBrush(new RectangleF(c.X - 1, c.Y, c.Width + 2, c.Height), Color.Black, Color.Black, 0f)) { f.InterpolationColors = b; g.FillPath(f, y); }
        }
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
        IntPtr on = GetForegroundWindow();
        List<Pencere> yeni = new List<Pencere>();
        HashSet<IntPtr> var = new HashSet<IntPtr>();
        EnumWindows(delegate(IntPtr h, IntPtr l) {
            if (!Uygun(h)) return true;
            string ad = Baslik(h); if (ad.Length == 0) return true;
            Pencere p;
            if (!bilinen.TryGetValue(h, out p)) {
                p = new Pencere(); p.H = h; p.Sira = ++sayac; GetWindowThreadProcessId(h, out p.Pid); p.Prog = GrupAl(p.Pid); p.Grup = p.Prog == "olk" ? "outlook" : p.Prog; bilinen[h] = p;
            }
            if (p.Simge == null && (DateTime.Now - p.SimgeZamani).TotalSeconds > 10) { p.SimgeZamani = DateTime.Now; p.Simge = SimgeAl(h, p.Pid); }
            p.Ad = ad; yeni.Add(p); var.Add(h);
            return true;
        }, IntPtr.Zero);
        List<IntPtr> sil = new List<IntPtr>();
        foreach (IntPtr h in bilinen.Keys) if (!var.Contains(h)) sil.Add(h);
        foreach (IntPtr h in sil) { if (bilinen[h].Simge != null) bilinen[h].Simge.Dispose(); bilinen.Remove(h); }
        // ayni programin pencereleri yan yana, acilis sirasiyla
        Dictionary<string, int> ilk = new Dictionary<string, int>();
        foreach (Pencere p in yeni) { int s; if (!ilk.TryGetValue(p.Grup, out s) || p.Sira < s) ilk[p.Grup] = p.Sira; }
        yeni.Sort(delegate(Pencere a, Pencere b) { int c = ilk[a.Grup].CompareTo(ilk[b.Grup]); if (c == 0) c = a.Pid.CompareTo(b.Pid); return c != 0 ? c : a.Sira.CompareTo(b.Sira); });

        if (on != Handle) aktif = on;
        BildirimBak(yeni);
        StringBuilder im = new StringBuilder(); im.Append(aktif);
        foreach (Pencere p in yeni) im.Append('|').Append(p.H).Append(p.Ad).Append(p.Simge != null).Append(IsIconic(p.H));
        if (im.ToString() == imza) return;
        imza = im.ToString();
        liste.Clear(); liste.AddRange(yeni);
        int gerek = Hesapla();
        if (gerek != satir) { satir = gerek; Yerles(); } else Invalidate();
    }

    static StringFormat Bicim() {
        StringFormat sf = new StringFormat(); sf.LineAlignment = StringAlignment.Center;
        sf.Trimming = StringTrimming.EllipsisCharacter; sf.FormatFlags = StringFormatFlags.LineLimit; return sf;
    }
    int SolBosluk { get { return Px(5) + Px(14) + Px(2); } } // simge ve cevresi

    // Kisa ad: dar dugme, buyuk yazi. Uzun ad: once alt satira gecer, sonra genisler, sonra yazi kuculur.
    readonly Dictionary<string, KeyValuePair<Font, int>> olculen = new Dictionary<string, KeyValuePair<Font, int>>();
    void Olc(Graphics g, StringFormat sf, Pencere p, int enCok, int yuk) { // olculen adlar saklanir, kalabalikta yavaslamasin
        string a = enCok + "|" + p.Ad; KeyValuePair<Font, int> o;
        if (!olculen.TryGetValue(a, out o)) {
            OlcYeni(g, sf, p, enCok, yuk); o = new KeyValuePair<Font, int>(p.Yazi, p.En);
            if (olculen.Count > 3000) olculen.Clear(); olculen[a] = o;
        }
        p.Yazi = o.Key; p.En = o.Value;
    }
    void OlcYeni(Graphics g, StringFormat sf, Pencere p, int enCok, int yuk) {
        string ad = Kisa(p.Ad); int sigan, sat;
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

    readonly Font[] buyukYazilar = { new Font("Segoe UI", 10f), new Font("Segoe UI", 9.25f) };
    // Az pencere: 2 kat genislik. Cubugun %80'i dolunca genislik kademeli duser, doluluk %80'den %100'e cikar; %100'de normal boy.
    void Genislet(bool rahat, Graphics g, StringFormat sf, int yuk, int bos) {
        if (liste.Count == 0) return;
        double normal = 0; foreach (Pencere p in liste) normal += p.Yer.Width;
        double alan = Width - Px(38) - bos - liste.Count * bos, oran = normal / alan;
        double kat = !rahat ? Math.Max(1, 1 / oran) : oran <= 0.4 ? 2 : oran >= 1 ? 1 : (0.8 + 0.2 * (oran - 0.4) / 0.6) / oran;
        int x = bos;
        foreach (Pencere p in liste) {
            int w = Math.Max(p.Yer.Width, (int)(p.Yer.Width * kat));
            p.En += w - p.Yer.Width; p.Yer = new Rectangle(x, p.Yer.Y, w, p.Yer.Height); x += w + bos;
            string ad = Kisa(p.Ad); // yer acilinca yazi da buyusun
            foreach (Font y in buyukYazilar.Concat(yazilar)) {
                if (y == p.Yazi) break;
                float kelime = 0; foreach (string k in ad.Split(' ')) kelime = Math.Max(kelime, g.MeasureString(k, y, 10000, sf).Width);
                int sigan, sat; g.MeasureString(ad, y, new SizeF(p.En, yuk), sf, out sigan, out sat);
                if (kelime <= p.En && sigan >= ad.Length) { p.Yazi = y; break; }
            }
        }
    }

    int Hesapla() { // dugmeleri yerlestirir, gereken satir sayisini verir
        int bos = Px(3), h = Px(38), son = 1;
        using (Graphics g = CreateGraphics()) using (StringFormat sf = Bicim()) {
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            foreach (int en in new int[] { 74, 64, 54, 74 }) { // sigmazsa daralt; o da yetmezse alt siraya gec
                int x = bos; son = 1;
                foreach (Pencere p in liste) {
                    Olc(g, sf, p, Px(en), h - 2 * bos);
                    int w = SolBosluk + p.En + Px(3);
                    if (x + w > Width - Px(38) && x > bos) { x = bos; son++; }
                    p.Yer = new Rectangle(x, (son - 1) * h + bos, w, h - 2 * bos);
                    x += w + bos;
                }
                if (son == 1) Genislet(en == 74, g, sf, h - 2 * bos, bos);
                if (son == 1 || (en == 54 && son > 2)) break; // cok kalabaliksa dar kalsin
            }
        }
        for (int i = 0; i < liste.Count; ) { // her sirayi ekranin ortasina al, sagdaki kutuya binmesin
            int j = i; while (j + 1 < liste.Count && liste[j + 1].Yer.Y == liste[i].Yer.Y) j++;
            int uzun = liste[j].Yer.Right - liste[i].Yer.X;
            int kay = Math.Max(bos, Math.Min((Width - uzun) / 2, Width - Px(38) - uzun)) - liste[i].Yer.X;
            for (; i <= j; i++) liste[i].Yer.Offset(kay, 0);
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
        using (Font sf2 = new Font("Segoe UI Symbol", 13f)) TextRenderer.DrawText(g, "\u26A1", sf2, ky, Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        foreach (Pencere p in liste) {
            bool a = p.H == aktif, u = p.H == uzerinde;
            Color z = acik ? (a ? Color.FromArgb(252, 252, 255) : u ? Color.FromArgb(246, 246, 250) : Color.FromArgb(232, 232, 237))
                           : (a ? Color.FromArgb(82, 84, 90) : u ? Color.FromArgb(70, 71, 76) : Color.FromArgb(52, 53, 57));
            Cizim.Dugme(g, p.Yer, z, olcek, acik, acik ? 5 : 9);
            if (a) AltCizgi(g, p.Yer, false);
            int s = Px(14), x = p.Yer.X + Px(5);
            if (p.Simge != null) try { using (Bitmap b = p.Simge.ToBitmap()) g.DrawImage(b, new Rectangle(x, p.Yer.Y + (p.Yer.Height - s) / 2, s, s)); } catch { }
            using (SolidBrush f = new SolidBrush(IsIconic(p.H) ? soluk : yazi)) using (StringFormat sf = Bicim()) {
                g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
                g.DrawString(Kisa(p.Ad), p.Yazi ?? yazilar[0], f, new RectangleF(p.Yer.X + SolBosluk, p.Yer.Y, p.En, p.Yer.Height), sf);
            }
            if (yanan.Contains(p.H)) AltCizgi(g, p.Yer, true);
        }
    }

    // Simge zaten programi gosteriyor; adin sonundaki program adini at, dosya adina yer kalsin
    static string Kisa(string s) {
        foreach (string e in new string[] { " - Google Chrome", " - File Explorer", " - Excel", " - Word", " - PowerPoint", " - Visual Studio Code", " - Outlook", " | Microsoft Teams" })
            if (s.Length > e.Length && s.EndsWith(e, StringComparison.OrdinalIgnoreCase)) return s.Substring(0, s.Length - e.Length);
        return s;
    }

    // Hizli erisim kutusu: "Kutu" klasorundeki kisayollar. Aciklamasi "gizli" olan penceresiz calisir.
    Rectangle KutuYeri { get { return new Rectangle(Width - Px(35), Height - Px(35), Px(32), Px(32)); } }
    static string KutuKlasoru { get { string b = AppDomain.CurrentDomain.BaseDirectory, k = System.IO.Path.Combine(b, "Kutu"); if (!System.IO.Directory.Exists(k)) k = System.IO.Path.Combine(b, "Shortcuts"); System.IO.Directory.CreateDirectory(k); return k; } }
    readonly ToolTip haber = new ToolTip();
    KutuPenceresi kutu;
    void KutuAcKapat() {
        if (kutu != null && !kutu.IsDisposed) { kutu.Close(); kutu = null; return; }
        kutu = new KutuPenceresi(KutuKlasoru, RectangleToScreen(KutuYeri), olcek, AcikTema(), Calistir);
        kutu.Show();
    }
    [DllImport("user32.dll")] static extern uint GetClipboardSequenceNumber();
    void Haber(string s) { haber.ShowAlways = true; haber.Show(s, this, Width - Px(260), -Px(30), 2000); }
    static object Al(object o, string ad) { return o.GetType().InvokeMember(ad, System.Reflection.BindingFlags.GetProperty, null, o, null); }
    void Calistir(string yol) {
        string ad = System.IO.Path.GetFileNameWithoutExtension(yol);
        try {
            string hedef = null, arg = "", klasor = "";
            if (yol.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase)) {
                object sh = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
                object l = sh.GetType().InvokeMember("CreateShortcut", System.Reflection.BindingFlags.InvokeMethod, null, sh, new object[] { yol });
                if (((string)Al(l, "Description") == "gizli" || (string)Al(l, "Description") == "hidden")) { hedef = (string)Al(l, "TargetPath"); arg = (string)Al(l, "Arguments"); klasor = (string)Al(l, "WorkingDirectory"); }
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
    protected override void OnMouseMove(MouseEventArgs e) {
        bool ku = KutuYeri.Contains(e.Location);
        if (ku != kutuUstunde) { kutuUstunde = ku; Invalidate(); }
        Pencere p = Bul(e.Location); IntPtr h = p == null ? IntPtr.Zero : p.H;
        if (h != uzerinde) { uzerinde = h; ipucu.SetToolTip(this, p == null ? "" : p.Ad); Invalidate(); }
    }
    protected override void OnMouseLeave(EventArgs e) { uzerinde = IntPtr.Zero; kutuUstunde = false; Invalidate(); }
    static void Git(IntPtr h) { if (IsIconic(h)) ShowWindowAsync(h, 9); SetForegroundWindow(h); }
    protected override void OnMouseUp(MouseEventArgs e) {
        Pencere p = Bul(e.Location);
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
            m.Items.Add(D("\u0130kinci \u00e7ubu\u011fu kapat", "Exit second row"), null, delegate { Close(); });
            m.Show(this, e.Location, ToolStripDropDownDirection.AboveRight);
        }
    }

    [STAThread] static void Main() {
        bool ilk; using (Mutex k = new Mutex(true, "IkinciGorevCubugu", out ilk)) {
            if (!ilk) return;
            SetProcessDPIAware(); Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new Cubuk());
        }
    }
}
