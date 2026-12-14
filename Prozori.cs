// The big window, the mini display above the clock and the settings dialog.
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace Netmetar;

sealed class Istorija
{
    public string Kuciste = "ISTORIJA", Naslov = "", DesnoNaslov = "", DesnoVrednost = "", DesnoJedinica = "", TabelaNaslov = "", Kolona = "";
    public long Zbir;
    public int DesnoMesta = 2;
    /// <summary>Average per day; an empty label means there is nothing to show.</summary>
    public string ProsekNatpis = "";
    public long Prosek;
    /// <summary>Days-in-period screen: the big number and ▼/▲ cover the whole period, the right side shows the projection.</summary>
    public bool DaniPerioda;
    public long Down, Up;
    public List<(string natpis, long d, long u)> Redovi = [];
    public List<(string natpis, long bajtova)> Dole = [];
}

/// <summary>What the windows show; implemented by the program.</summary>
interface IStanje
{
    bool Pauza { get; }
    int DanReseta { get; }
    string JedinicaBrzine { get; }
    int MiniProvidnost { get; }
    double BrzinaDown { get; }
    double BrzinaUp { get; }
    double MaxDown { get; }
    double MaxUp { get; }
    DateTime? MaxDownKada { get; }
    DateTime? MaxUpKada { get; }
    ulong VezaBrzina { get; }
    ulong VezaNajveca { get; }
    long VezaGreske { get; }
    bool Prenos { get; }
    long PrenosBajtova { get; }
    long PrenosSekundi { get; }
    IReadOnlyCollection<(double d, double u)> Grafikon { get; }
    List<RedPrograma> Programi { get; }
    string Uzbuna { get; }
    bool BezInterneta { get; }
    List<Prekid> Prekidi { get; }
    int MesecniLimitGb { get; }
    string MiniPolje { get; }
    (string ime, double? kbit) CuvarProtok { get; }
    string WiFiNatpis { get; }
    List<(string ime, long d, long u)> NajviseProgrami(string rezim);
    long Danas { get; }
    long Nedelja { get; }
    long Mesec { get; }
    int ResetZa { get; }
    (DateOnly pocetak, DateOnly kraj) Period { get; }
    IReadOnlyDictionary<string, (long d, long u)> ProgramiDanas { get; }
    Istorija Istorija(string rezim);
}

sealed class GlavniProzor : Form
{
    public const float W = 1186, H = 858;
    const float Margina = 14;
    static readonly RectangleF EkranR = new(33, 74, 1120, 655);
    static readonly RectangleF PodesavanjaR = new(790, 28, 240, 34);
    // own title-bar parts (the window has no Windows frame)
    // the version pill ends where the separator starts; its width follows the number (1.0.Y.Z.MMDD.YYYY is long)
    static RectangleF VerzijaR => new(768 - SirinaVerzije, 31, SirinaVerzije, 28);
    static float SirinaVerzije => Math.Max(128, Crtac.Obican(14).Sirina(Podesavanja.VerzijaOznaka) + 28);
    static readonly RectangleF MinR = new(1040, 24, 52, 44);
    // programs online: the "ONLINE NOW" heading opens the full list; in the list the title goes back
    static readonly RectangleF ProgramiR = new(60, 506, 1065, 34);
    static readonly RectangleF ProgramiNaslovR = new(60, 96, 640, 38);
    const int ProgramiRedova = 7;
    const int IstorijaRedova = 7;   // a period can have 31 days: the table scrolls like the list of programs
    const float CuvarX = 832;   // the Watch column of the program list
    int programiPrvi;
    int istorijaPrvi;
    static readonly RectangleF ZatvoriR = new(1096, 24, 52, 44);
    static readonly string[] Kljucevi = ["dan", "ned", "mes", "ss"];
    static string Natpis(string k) => k switch
    {
        "dan" => Jez.T("DAN", "DAY"),
        "ned" => Jez.T("NED", "WEEK"),
        "mes" => Jez.T("MES", "MONTH"),
        _ => "S/S",
    };
    static string NatpisOpcije => Jez.T("OPCIJE", "OPTIONS");
    static string NatpisPomoc => Jez.T("POMOĆ", "HELP");
    static string NatpisOProgramu => Jez.T("O PROGRAMU", "ABOUT");
    RectangleF opcijeR, pomocR, oProgramuR;
    readonly RectangleF[] dugmadR = new RectangleF[4];
    bool? rasporedEn;

    /// <summary>Bottom row, as wide as the content of the screen: the widths follow the labels of the current language.</summary>
    void RasporediDugmad()
    {
        if (rasporedEn == Jez.En) return;
        rasporedEn = Jez.En;
        const float levo = 69, desno = 1117, gore = 751, visina = 70, unutra = 12;
        float[] a = [Crtac.SirinaAkcije(NatpisOpcije), Crtac.SirinaAkcije(NatpisPomoc), Crtac.SirinaAkcije(NatpisOProgramu)];
        float c = Math.Max(104, Kljucevi.Max(k => Crtac.F14(22).Sirina(Natpis(k))) + 26);
        float izmedju = (desno - levo - a.Sum() - 4 * c - 4 * unutra) / 2;
        opcijeR = new(levo, gore, a[0], visina);
        pomocR = new(opcijeR.Right + unutra, gore, a[1], visina);
        for (int i = 0; i < dugmadR.Length; i++)
            dugmadR[i] = new(pomocR.Right + izmedju + i * (c + unutra), gore, c, visina);
        oProgramuR = new(desno - a[2], gore, a[2], visina);
    }

    readonly IStanje s;
    public string Rezim = "uzivo";
    string pritisnuto;
    Bitmap pozadina, okvir;
    object pozadinaKljuc;

    public event Action<string> Pritisak;
    /// <summary>A click on a program in the list: show its connections.</summary>
    public event Action<string> TraziVeze;
    public event Action TraziPodesavanja;
    public event Action TraziOProgramu;
    public event Action TraziPomoc;
    public event Action<string> TraziCuvanje;
    public event Action Sakrivanje;   // right before the window hides: its place is still known
    public event Action<Point> TraziMeni;
    public event Action<bool> GasenjeWindowsa;

    public GlavniProzor(IStanje stanje, Icon ikona)
    {
        s = stanje;
        Text = Podesavanja.Ime;
        Icon = ikona;
        FormBorderStyle = FormBorderStyle.None;
        MaximizeBox = false;
        MinimumSize = new Size(MinSirina, VisinaZa(MinSirina));
        StartPosition = FormStartPosition.Manual;
        KeyPreview = true;
    }

    /// <summary>Smallest and largest width of the device: below it the labels stop being readable, above 2× the
    /// drawing costs too much (measured: 4.7 ms a frame at 980 px, about 27 ms at 2×, once a second).</summary>
    public const int MinSirina = 700;
    static readonly double[] Koraci = [0.5, 0.75, 1, 1.25, 1.5, 2];

    /// <summary>The largest width that still fits the screen: Windows does not let a window be bigger than the screen,
    /// so the width is limited by the height as well (otherwise the proportions would break at the bottom).</summary>
    public static int MaxSirina(int dpi, Screen ekran = null)
    {
        var r = (ekran ?? Screen.PrimaryScreen).WorkingArea;
        int poSirini = Math.Min((int)Math.Round(2 * (double)W * dpi / 96), r.Width);
        return Math.Min(poSirini, SirinaZa(r.Height));
    }

    /// <summary>Width of the device at 100 % on this screen.</summary>
    double Osnova => (double)W * DeviceDpi / 96;

    /// <summary>Ctrl + wheel: the next or the previous of the crisp sizes (the drawing stays sharp there).</summary>
    public void Zum(bool uvecaj)
    {
        double sada = Width / Osnova;
        double cilj = uvecaj
            ? Koraci.FirstOrDefault(k => k > sada + 0.01)
            : Koraci.LastOrDefault(k => k < sada - 0.01);
        if (cilj == 0) return;   // already the largest or the smallest step
        PostaviSirinu((int)Math.Round(Osnova * cilj));
    }

    /// <summary>Back to the design size (Ctrl+0).</summary>
    public void StoPosto() => PostaviSirinu((int)Math.Round(Osnova));

    /// <summary>As large as fits the screen, keeping the proportions (a double click on the header).</summary>
    public void StaneNaEkran()
    {
        var ekran = Screen.FromHandle(Handle);
        var r = ekran.WorkingArea;
        int sirina = Math.Min(r.Width, MaxSirina(DeviceDpi, ekran));
        while (sirina > MinSirina && VisinaZa(sirina) > r.Height) sirina -= 16;
        PostaviSirinu(sirina);
        Left = r.Left + (r.Width - Width) / 2;
        Top = r.Top + (r.Height - Height) / 2;
        Osvezi();
    }

    /// <summary>Sets the width, keeps the centre, clamps into the allowed range.</summary>
    public void PostaviSirinu(int sirina)
    {
        sirina = Math.Clamp(sirina, MinSirina, MaxSirina(DeviceDpi, Screen.FromHandle(Handle)));
        var centar = new Point(Left + Width / 2, Top + Height / 2);
        int visina = VisinaZa(sirina);
        Bounds = new Rectangle(centar.X - sirina / 2, centar.Y - visina / 2, sirina, visina);
        Osvezi();
    }

    // layered window: only the device and its shadow are visible, without a rectangular background
    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ExStyle |= 0x80000;  // WS_EX_LAYERED
            return cp;
        }
    }

    /// <summary>Window height that fits the device exactly at this width (and the other way round).</summary>
    public static int VisinaZa(int sirina) => (int)Math.Round((sirina - 2 * Margina) * H / W + 2 * Margina);
    static int SirinaZa(int visina) => (int)Math.Round((visina - 2 * Margina) * W / H + 2 * Margina);

    [StructLayout(LayoutKind.Sequential)] struct PRAVOUGAONIK { public int Levo, Gore, Desno, Dole; }

    // Resizing keeps the proportions of the device, so that no empty transparent strip appears next to it.
    // The width always stays between MinSirina and MaxSirina, whichever edge is dragged.
    void DrziOdnos(ref Message m)
    {
        var r = Marshal.PtrToStructure<PRAVOUGAONIK>(m.LParam);
        int strana = (int)m.WParam;   // 1 left, 2 right, 3 top, 4 top left, 5 top right, 6 bottom, 7 bottom left, 8 bottom right
        bool gore = strana is 3 or 4 or 5;
        bool levo = strana is 1 or 4 or 7;
        int sirina = strana is 3 or 6 ? SirinaZa(r.Dole - r.Gore) : r.Desno - r.Levo;
        sirina = Math.Clamp(sirina, MinSirina, MaxSirina(DeviceDpi, Screen.FromHandle(Handle)));
        int visina = VisinaZa(sirina);
        if (levo) r.Levo = r.Desno - sirina; else r.Desno = r.Levo + sirina;
        if (gore) r.Gore = r.Dole - visina; else r.Dole = r.Gore + visina;
        Marshal.StructureToPtr(r, m.LParam, false);
        m.Result = 1;
    }

    const int WM_QUERYENDSESSION = 0x11, WM_ENDSESSION = 0x16;
    const int WM_CLOSE = 0x10, WM_NCHITTEST = 0x84, WM_NCLBUTTONDBLCLK = 0xA3, WM_NCRBUTTONUP = 0xA5, WM_SIZING = 0x214;

    // Frameless window: the header drags it, the edges resize it.
    protected override void WndProc(ref Message m)
    {
        // Windows is shutting down or restarting: save at once (true = it really ends), the last minute must not be lost
        if (m.Msg == WM_QUERYENDSESSION) GasenjeWindowsa?.Invoke(false);
        else if (m.Msg == WM_ENDSESSION && m.WParam != IntPtr.Zero) GasenjeWindowsa?.Invoke(true);
        // Closing a visible window only hides it: the program keeps measuring in the tray. A hidden window can be
        // closed only by Windows (Task Manager), so that really closes it, like shutting Windows down does.
        if (m.Msg == WM_CLOSE && Visible)
        {
            Sakrivanje?.Invoke();
            Hide();
            return;
        }
        if (m.Msg == WM_SIZING)
        {
            DrziOdnos(ref m);
            return;
        }
        if (m.Msg == WM_NCLBUTTONDBLCLK && (int)m.WParam == 2)   // HTCAPTION: a double click on the header
        {
            // 100 % <-> as large as the screen; the sides keep their proportions anyway
            if (Width < Osnova * 1.02) StaneNaEkran();
            else StoPosto();
            return;
        }
        if (m.Msg == WM_NCRBUTTONUP)
        {
            long lp = m.LParam.ToInt64();
            TraziMeni?.Invoke(new Point((short)(lp & 0xFFFF), (short)((lp >> 16) & 0xFFFF)));
            return;
        }
        base.WndProc(ref m);
        if (m.Msg != WM_NCHITTEST || (int)m.Result != 1) return;  // 1 = HTCLIENT
        long l = m.LParam.ToInt64();
        var p = PointToClient(new Point((short)(l & 0xFFFF), (short)((l >> 16) & 0xFFFF)));
        int rub = Math.Max(6, 6 * DeviceDpi / 96);
        bool lijevo = p.X < rub, desno = p.X >= ClientSize.Width - rub, gore = p.Y < rub, dole = p.Y >= ClientSize.Height - rub;
        if (gore && lijevo) m.Result = (IntPtr)13;        // HTTOPLEFT
        else if (gore && desno) m.Result = (IntPtr)14;    // HTTOPRIGHT
        else if (dole && lijevo) m.Result = (IntPtr)16;   // HTBOTTOMLEFT
        else if (dole && desno) m.Result = (IntPtr)17;    // HTBOTTOMRIGHT
        else if (lijevo) m.Result = (IntPtr)10;           // HTLEFT
        else if (desno) m.Result = (IntPtr)11;            // HTRIGHT
        else if (gore) m.Result = (IntPtr)12;             // HTTOP
        else if (dole) m.Result = (IntPtr)15;             // HTBOTTOM
        else
        {
            var (sk, ox, oy) = Mera(ClientSize.Width, ClientSize.Height);
            if ((p.Y - oy) / sk < 72 && DugmeNa(p) == null) m.Result = (IntPtr)2;  // HTCAPTION
        }
    }

    static (float s, float ox, float oy) Mera(int w, int h)
    {
        float s = Math.Max(0.05f, Math.Min((w - 2 * Margina) / W, (h - 2 * Margina) / H));
        return (s, (w - W * s) / 2, (h - H * s) / 2);
    }

    string DugmeNa(Point p)
    {
        var (sk, ox, oy) = Mera(ClientSize.Width, ClientSize.Height);
        var t = new PointF((p.X - ox) / sk, (p.Y - oy) / sk);
        if (MinR.Contains(t)) return "min";
        if (ZatvoriR.Contains(t)) return "zatvori";
        RasporediDugmad();
        if (opcijeR.Contains(t)) return "opcije";
        if (pomocR.Contains(t)) return "pomoc";
        if (oProgramuR.Contains(t)) return "oprogramu";
        for (int i = 0; i < Kljucevi.Length; i++)
            if (dugmadR[i].Contains(t)) return Kljucevi[i];
        if (Rezim == "uzivo" && ProgramiR.Contains(t)) return "programi";
        if (Rezim == "programi" && ProgramiNaslovR.Contains(t)) return "programi";
        if (UIstoriji && t.X >= 60 && t.X < 760 && t.Y >= 278 && t.Y < 316) return "najvise";
        // the WATCH heading opens the outages
        if (Rezim == "programi" && t.X >= CuvarX - 12 && t.X < 1125 && t.Y >= 314 && t.Y < 344) return "prekidi";
        if (Rezim == "programi" && t.X >= CuvarX - 12 && t.X < 1125 && t.Y >= 344 && t.Y < 344 + ProgramiRedova * 37)
        {
            int red = programiPrvi + (int)((t.Y - 344) / 37);
            if (red < s.Programi.Count) return "cuvar:" + s.Programi[red].Ime;
        }
        // any other click on a row opens the connections of that program
        if (Rezim == "uzivo" && t.Y >= 545 && t.Y < 545 + 4 * 42)
        {
            int red = (int)((t.Y - 545) / 42);
            if (red < s.Programi.Count) return "veze:" + s.Programi[red].Ime;
        }
        if (Rezim == "programi" && t.Y >= 344 && t.Y < 344 + ProgramiRedova * 37)
        {
            int red = programiPrvi + (int)((t.Y - 344) / 37);
            if (red < s.Programi.Count) return "veze:" + s.Programi[red].Ime;
        }
        return PodesavanjaR.Contains(t) ? "podesavanja" : null;
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left) { pritisnuto = DugmeNa(e.Location); Osvezi(); }
        else if (e.Button == MouseButtons.Right) TraziMeni?.Invoke(PointToScreen(e.Location));
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left) return;
        var k = pritisnuto;
        pritisnuto = null;
        if (k != null && k == DugmeNa(e.Location))
        {
            if (k == "podesavanja" || k == "opcije") TraziPodesavanja?.Invoke();
            else if (k == "oprogramu") TraziOProgramu?.Invoke();
            else if (k == "pomoc") TraziPomoc?.Invoke();
            else if (k == "programi") { Rezim = Rezim == "programi" ? "uzivo" : "programi"; programiPrvi = 0; }
            else if (k == "najvise") IstorijaProgrami = !IstorijaProgrami;
            else if (k.StartsWith("cuvar:")) TraziCuvanje?.Invoke(k["cuvar:".Length..]);
            else if (k.StartsWith("veze:")) TraziVeze?.Invoke(k["veze:".Length..]);
            else if (k == "min") WindowState = FormWindowState.Minimized;
            else if (k == "zatvori") Close();  // only hides: the program keeps measuring in the tray
            else Pritisak?.Invoke(k);
        }
        Osvezi();
    }

    protected override void OnMouseMove(MouseEventArgs e) =>
        Cursor = DugmeNa(e.Location) != null ? Cursors.Hand : Cursors.Default;

    void PomeriPrograme(int redova)
    {
        int maks = Math.Max(0, s.Programi.Count - ProgramiRedova);
        int novo = Math.Clamp(programiPrvi + redova, 0, maks);
        if (novo == programiPrvi) return;
        programiPrvi = novo;
        Osvezi();
    }

    /// <summary>Scrolling of the days-in-period table: a month has more days than fit on the screen.</summary>
    void PomeriIstoriju(int redova)
    {
        int maks = Math.Max(0, s.Istorija("mesdani").Redovi.Count - IstorijaRedova);
        int novo = Math.Clamp(istorijaPrvi + redova, 0, maks);
        if (novo == istorijaPrvi) return;
        istorijaPrvi = novo;
        Osvezi();
    }

    /// <summary>Back to the newest day when the screen is opened again.</summary>
    public void VratiIstorijuNaPocetak() => istorijaPrvi = 0;

    int prekidiPrvi;

    /// <summary>The history table shows the programs that used the most instead of the days (T or a click on the table heading).</summary>
    public bool IstorijaProgrami;
    bool UIstoriji => Rezim is "dan" or "ned" or "mes" or "mesdani";

    /// <summary>The newest outage first when the screen is opened.</summary>
    public void VratiPrekideNaPocetak() => prekidiPrvi = 0;

    void PomeriPrekide(int redova)
    {
        int maks = Math.Max(0, s.Prekidi.Count - ProgramiRedova);
        int novo = Math.Clamp(prekidiPrvi + redova, 0, maks);
        if (novo == prekidiPrvi) return;
        prekidiPrvi = novo;
        Osvezi();
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        // Ctrl + wheel: the window grows or shrinks to the next crisp size
        if ((ModifierKeys & Keys.Control) == Keys.Control)
        {
            Zum(e.Delta > 0);
            return;
        }
        if (Rezim == "programi") PomeriPrograme(-Math.Sign(e.Delta));
        else if (Rezim == "mesdani" && !IstorijaProgrami) PomeriIstoriju(-Math.Sign(e.Delta));
        else if (Rezim == "prekidi") PomeriPrekide(-Math.Sign(e.Delta));
        base.OnMouseWheel(e);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        // Ctrl+0: back to the design size
        if ((ModifierKeys & Keys.Control) == Keys.Control && e.KeyCode is Keys.D0 or Keys.NumPad0)
        {
            StoPosto();
            e.Handled = true;
            e.SuppressKeyPress = true;
            return;
        }
        // D, N, M and Space do the same as the buttons under the display; F1 opens the help.
        string k = e.KeyCode switch
        {
            Keys.F1 => "pomoc",
            Keys.D => "dan",
            Keys.N => "ned",
            Keys.M => "mes",
            Keys.Space => "ss",
            Keys.P => "prekidi",
            _ => "",
        };
        if (e.KeyCode == Keys.T && UIstoriji)
        {
            IstorijaProgrami = !IstorijaProgrami;
            e.Handled = true;
            e.SuppressKeyPress = true;
            Osvezi();
            return;
        }
        if (k.Length > 0)
        {
            e.Handled = true;
            e.SuppressKeyPress = true;
            if (k == "pomoc") TraziPomoc?.Invoke();
            else Pritisak?.Invoke(k);
            return;
        }
        if (Rezim == "programi" && e.KeyCode == Keys.Down) PomeriPrograme(1);
        else if (Rezim == "programi" && e.KeyCode == Keys.Up) PomeriPrograme(-1);
        else if (Rezim == "mesdani" && e.KeyCode == Keys.Down) PomeriIstoriju(1);
        else if (Rezim == "mesdani" && e.KeyCode == Keys.Up) PomeriIstoriju(-1);
        else if (Rezim == "prekidi" && e.KeyCode == Keys.Down) PomeriPrekide(1);
        else if (Rezim == "prekidi" && e.KeyCode == Keys.Up) PomeriPrekide(-1);
        if (e.KeyCode == Keys.Escape && Rezim != "uzivo") { Rezim = "uzivo"; Osvezi(); }
        base.OnKeyDown(e);
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Osvezi();
    }

    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        if (WindowState == FormWindowState.Minimized) OslobodiSlike();
        else Osvezi();
    }

    protected override void OnVisibleChanged(EventArgs e)
    {
        base.OnVisibleChanged(e);
        if (!Visible) OslobodiSlike();
    }

    /// <summary>The window lives in the tray most of the time: its full-size pictures (several MB at 2×) are made again when it is shown.</summary>
    void OslobodiSlike()
    {
        pozadina?.Dispose();
        pozadina = null;
        pozadinaKljuc = null;
        okvir?.Dispose();
        okvir = null;
    }

    /// <summary>Draws the window again (a layered window gets no WM_PAINT).</summary>
    public void Osvezi()
    {
        if (!IsHandleCreated || WindowState == FormWindowState.Minimized) return;
        try
        {
            if (okvir == null || okvir.Width != Width || okvir.Height != Height)
            {
                okvir?.Dispose();
                okvir = new Bitmap(Width, Height, PixelFormat.Format32bppArgb);
            }
            using (var g = Graphics.FromImage(okvir)) Nacrtaj(g, Width, Height);
            Sloj.Prikazi(Handle, okvir);
        }
        catch (Exception ex) { Podesavanja.Log("Greška pri crtanju", ex); }
    }

    public void Nacrtaj(Graphics g, int w, int h)
    {
        if (w < 10 || h < 10) return;
        var (sk, ox, oy) = Mera(w, h);
        // the parts that do not change are painted once into a picture
        var kljuc = (w, h, Rezim, s.Pauza, pritisnuto, Jez.En);
        if (!kljuc.Equals(pozadinaKljuc))
        {
            pozadina?.Dispose();
            pozadina = new Bitmap(w, h, PixelFormat.Format32bppPArgb);
            using var gp = Graphics.FromImage(pozadina);
            Crtac.PozadinaProzora(gp, new RectangleF(ox, oy, W * sk, H * sk), 46 * sk);
            CrtajPozadinu(new Crtac(gp, sk, ox, oy));
            pozadinaKljuc = kljuc;
        }
        g.InterpolationMode = InterpolationMode.NearestNeighbor;
        g.PixelOffsetMode = PixelOffsetMode.Half;
        g.CompositingMode = CompositingMode.SourceCopy;   // over the previous second: the transparency must not add up
        g.DrawImage(pozadina, new Rectangle(0, 0, w, h));
        g.CompositingMode = CompositingMode.SourceOver;
        var c = new Crtac(g, sk, ox, oy);
        bool bezNeta = Rezim == "uzivo" && s.BezInterneta;
        var desno = Rezim == "uzivo"
            ? (s.Pauza ? Jez.T("‖ PAUZA", "‖ PAUSED") : bezNeta ? Jez.T("● BEZ INTERNETA", "● NO INTERNET") : Jez.T("● MERI", "● METERING"))
              + (s.VezaBrzina > 0 && !bezNeta ? $" · {Link(s.VezaBrzina)}" : "") + $" · RESET {s.DanReseta}."
            : Rezim == "programi" ? Jez.T("PROGRAMI · NA INTERNETU", "PROGRAMS · ONLINE")
            : Rezim == "prekidi" ? Jez.T("PREKIDI · 30 DANA", "OUTAGES · 30 DAYS") : s.Istorija(Rezim).Kuciste;
        // a link that got slower than it was (a bad cable drops 1 Gbit to 100 Mbit) turns the text red
        bool sporija = Rezim == "uzivo" && s.VezaBrzina > 0 && s.VezaBrzina < s.VezaNajveca;
        c.Tekst(1018, 50, desno, Crtac.Obican(13, 120), sporija || bezNeta ? Crtac.Uzbuna : Crtac.NatpisKucista, 'd');
        if (Rezim == "uzivo") CrtajUzivo(c);
        else if (Rezim == "programi") CrtajPrograme(c);
        else if (Rezim == "prekidi") CrtajPrekide(c);
        else CrtajIstoriju(c);
    }

    void CrtajPozadinu(Crtac c)
    {
        c.Kuciste(new RectangleF(0, 0, W, H), 46);
        c.Tekst(43, 52, "BRONXSOFT · NETMETAR", Crtac.Obican(20, 124), Crtac.NatpisKucista);
        c.Oval(VerzijaR, Podesavanja.VerzijaOznaka, Crtac.Obican(14), Color.FromArgb(0xe4, 0xe2, 0xdb), Color.FromArgb(0xbf, 0xbd, 0xb5), Crtac.NatpisKucista);
        c.Pravougaonik(new RectangleF(779, 36, 2, 20), Color.FromArgb(0xc0, 0xbe, 0xb7));
        c.Minus(1066, 46, 9, Crtac.NatpisKucista);
        c.Iks(1122, 46, 8.5f, Crtac.NatpisKucista);
        c.Ekran(EkranR, 26);
        RasporediDugmad();
        c.DugmeAkcija(opcijeR, NatpisOpcije, 'z', pritisnuto == "opcije");
        c.DugmeAkcija(pomocR, NatpisPomoc, '?', pritisnuto == "pomoc");
        for (int i = 0; i < Kljucevi.Length; i++)
        {
            var k = Kljucevi[i];
            c.Dugme(dugmadR[i], Natpis(k), k == Rezim || (k == "mes" && Rezim == "mesdani") || (k == "ss" && s.Pauza), pritisnuto == k);
        }
        c.DugmeAkcija(oProgramuR, NatpisOProgramu, 'i', pritisnuto == "oprogramu");
    }

    void CrtajUzivo(Crtac c)
    {
        // a big transfer in progress: how much has moved and for how long (top left, after the name)
        if (s.Prenos && s.PrenosSekundi >= 2)
        {
            var trajanje = s.PrenosSekundi < 60 ? $"{s.PrenosSekundi} S" : $"{s.PrenosSekundi / 60} MIN";
            var tekst = $"{Jez.T("PRENOS", "TRANSFER")} {Format.Gb(s.PrenosBajtova)} GB · {trajanje}";
            float x = 43 + Crtac.Obican(20, 124).Sirina("BRONXSOFT · NETMETAR") + 26;
            c.Tekst(x, 52, tekst, Crtac.Obican(16, 120), Crtac.NatpisKucista);
        }
        // download
        float sirinaDown = c.Tekst(69, 123, "DOWNLOAD", Crtac.F14(20));
        if (s.VezaBrzina > 0)
        {
            // how much of the link is used right now, and adapter errors since the program started
            long posto = Math.Clamp((long)Math.Round(100.0 * 8 * (s.BrzinaDown + s.BrzinaUp) / s.VezaBrzina), 0, 100);
            var veza = $"{posto}% {Jez.T("VEZE", "LINK")}";
            if (s.VezaGreske > 0) veza += $" · {Jez.T("GREŠKE", "ERRORS")} {s.VezaGreske}";
            c.Tekst(69 + sirinaDown + 16, 123, veza, Crtac.F14(16), Crtac.Priguseno);
        }
        c.Strelica(84, 205, 30, true);
        var down = Format.BrzinaPrikaz(s.BrzinaDown, s.JedinicaBrzine);
        c.Seg(348, 233, s.Pauza ? "" : down.vrednost, 3, 96, desno: true);
        c.Tekst(443, 222, down.jedinica.ToUpperInvariant(), Crtac.Mono(30), null, 'd');
        Grafikon(c, new RectangleF(70, 252, 373, 68), false);
        Maksimum(c, 70, 337, s.MaxDown, s.MaxDownKada, false);
        // upload
        float sirinaUp = c.Tekst(743, 123, "UPLOAD", Crtac.F14(20));
        if (s.WiFiNatpis is string wifi)
        {
            var fw = Crtac.F14(16);
            float sw = fw.Sirina(wifi), mesto = 1117 - (743 + sirinaUp + 16);
            if (sw > mesto) fw = Crtac.F14(16 * mesto / sw);   // a long network name is shrunk, never cut
            c.Tekst(743 + sirinaUp + 16, 123, wifi, fw, Crtac.Priguseno);
        }
        c.Strelica(758, 205, 30, false);
        var up = Format.BrzinaPrikaz(s.BrzinaUp, s.JedinicaBrzine);
        c.Seg(1022, 233, s.Pauza ? "" : up.vrednost, 3, 96, desno: true);
        c.Tekst(1117, 222, up.jedinica.ToUpperInvariant(), Crtac.Mono(30), null, 'd');
        Grafikon(c, new RectangleF(744, 252, 373, 68), true);
        Maksimum(c, 1117, 337, s.MaxUp, s.MaxUpKada, true);

        c.Crta(69, 1117, 343);
        int n = s.ResetZa;
        (string, long)[] kolone = [(Jez.T("DANAS", "TODAY"), s.Danas), (Jez.T("NEDELJA", "WEEK"), s.Nedelja), (Jez.T($"MESEC · JOŠ {n} {Format.Dana(n)}", $"MONTH · {n} {Format.Dana(n)} LEFT"), s.Mesec)];
        for (int i = 0; i < kolone.Length; i++)
        {
            float x = 69 + i * 357;
            c.Tekst(x, 386, kolone[i].Item1, Crtac.F14(20), Crtac.Priguseno);
            float sirina = c.Seg(x, 466, Format.Gb(kolone[i].Item2), 4, 64);
            c.Tekst(x + sirina + 16, 464, "GB", Crtac.Mono(22));
        }
        // the monthly limit: how much of it is used, as a percentage and a thin bar; amber from 80 %, red over it
        if (s.MesecniLimitGb > 0)
        {
            double udeo = s.Mesec / (s.MesecniLimitGb * 1e9);
            var boja = BojaLimita(udeo);
            c.Tekst(1117, 386, $"{udeo * 100:0} %", Crtac.F14T(18), boja, 'd');   // the limit itself is in Options; the label has no room for it
            var traka = new RectangleF(783, 476, 334, 5);
            c.Pravougaonik(traka, Color.FromArgb(20, 238, 244, 240));
            c.Pravougaonik(new RectangleF(traka.Left, traka.Top, (float)(traka.Width * Math.Min(1, udeo)), traka.Height), boja);
        }

        c.Crta(69, 1117, 492);
        var programi = s.Programi;
        var naslov = Jez.T("NA INTERNETU SADA", "ONLINE NOW");
        int naMrezi = programi.Count(x => x.Veza > 0);
        if (naMrezi > 0) naslov += $" · {naMrezi} {(naMrezi == 1 ? "PROGRAM" : Jez.T("PROGRAMA", "PROGRAMS"))}";
        c.Tekst(69, 530, naslov, Crtac.F14(20), Crtac.Priguseno);
        c.Tekst(1110, 530, Jez.T("VEZE", "CONN."), Crtac.F14(16), Crtac.Priguseno, 'd');
        c.Tekst(1030, 530, Jez.T("DANAS", "TODAY"), Crtac.F14(16), Crtac.Priguseno, 'd');
        float y = 545;
        if (programi.Count == 0)
            c.Tekst(78, y + 28, s.Pauza ? Jez.T("MERENJE JE PAUZIRANO", "METERING PAUSED") : Jez.T("NEMA AKTIVNIH VEZA", "NO ACTIVE CONNECTIONS"), Crtac.F14(19, true), Crtac.Priguseno);
        foreach (var r in programi.Take(4))
        {
            bool prekid = r.Cuvar == Cuvanje.Prekid;
            c.IkonaPrograma(r.Ime, r.Putanja, new RectangleF(78, y + 9, 24, 24));
            var fp = Crtac.F14(19, true);
            float sir = fp.Sirina(r.Ime);
            if (sir > 700) fp = Crtac.F14(19 * 700 / sir, true);   // a very long name is shrunk, never cut
            c.Tekst(112, y + 28, r.Ime, fp, prekid ? Crtac.Uzbuna : r.Veza == 0 ? Crtac.Priguseno : null);
            if (r.Slusa) c.Lampa(112 + Math.Min(sir, 700) + 13, y + 21, 3.5f, Crtac.Priguseno, true);
            if (prekid) c.Tekst(1110, y + 28, r.Napomena, Crtac.F14T(19, true), Crtac.Uzbuna, 'd');
            else
            {
                c.Tekst(1030, y + 28, Format.Trajanje(r.Sekundi), Crtac.F14T(19, true), Crtac.Priguseno, 'd');
                if (r.Veza > 0) c.Tekst(1110, y + 28, r.Veza.ToString(), Crtac.F14(19, true), null, 'd');
            }
            c.Crta(69, 1117, y + 42, Crtac.LinijaReda, 1.5f);
            y += 42;
        }
    }

    /// <summary>Full list of the programs that are online (all of them, scrollable), with the time online and the Watch.</summary>
    void CrtajPrograme(Crtac c)
    {
        var programi = s.Programi;
        int veza = programi.Sum(p => p.Veza), naMrezi = programi.Count(p => p.Veza > 0);
        c.Tekst(69, 121, Jez.T("NA INTERNETU SADA", "ONLINE NOW"), Crtac.F14(20), Crtac.Priguseno);
        float sirina = c.Seg(79, 238, naMrezi.ToString(), 2, 101);
        c.Tekst(79 + sirina + 18, 234, Jez.T(naMrezi == 1 ? "PROGRAM" : "PROGRAMA", naMrezi == 1 ? "PROGRAM" : "PROGRAMS"), Crtac.Mono(30));
        c.Tekst(1117, 121, Jez.T("UKUPNO VEZA", "CONNECTIONS"), Crtac.F14(20), Crtac.Priguseno, 'd');
        float sj = c.Tekst(1117, 234, Jez.T("VEZA", "TOTAL"), Crtac.Mono(30), null, 'd');
        c.Seg(1117 - sj - 22, 238, veza.ToString(), 3, 101, desno: true);

        c.Crta(69, 1117, 262);
        c.Tekst(69, 303, Jez.T("SPISAK PROGRAMA", "PROGRAM LIST"), Crtac.F14(20), Crtac.Priguseno);
        var mali = Crtac.F14(15, true);
        c.Tekst(79, 334, "PROGRAM", mali, Crtac.Priguseno);
        c.Tekst(630, 334, Jez.T("VEZE", "CONNECTIONS"), mali, Crtac.Priguseno, 'd');
        c.Tekst(792, 334, Jez.T("DANAS", "TODAY"), mali, Crtac.Priguseno, 'd');
        c.Tekst(CuvarX, 334, Jez.T("ČUVAR", "WATCH"), mali, Crtac.Priguseno);
        c.Crta(69, 1117, 344, Crtac.LinijaReda, 1.5f);

        if (programi.Count == 0)
            c.Tekst(79, 344 + 29, s.Pauza ? Jez.T("MERENJE JE PAUZIRANO", "METERING PAUSED") : Jez.T("NEMA AKTIVNIH VEZA", "NO ACTIVE CONNECTIONS"), Crtac.F14(21, true), Crtac.Priguseno);
        int maks = Math.Max(0, programi.Count - ProgramiRedova);
        programiPrvi = Math.Clamp(programiPrvi, 0, maks);
        float y = 344;
        for (int i = programiPrvi; i < Math.Min(programi.Count, programiPrvi + ProgramiRedova); i++)
        {
            var r = programi[i];
            float osnova = y + 29;
            bool prekid = r.Cuvar == Cuvanje.Prekid;
            c.IkonaPrograma(r.Ime, r.Putanja, new RectangleF(79, y + 6, 26, 26));
            var fp = Crtac.F14(21, true);
            float sir = fp.Sirina(r.Ime);
            if (sir > 440) fp = Crtac.F14(21 * 440 / sir, true);   // a very long name is shrunk, never cut
            c.Tekst(115, osnova, r.Ime, fp, prekid ? Crtac.Uzbuna : r.Veza == 0 ? Crtac.Priguseno : null);
            // a program that listens on a port accepts connections: a small dot, the ports are in the dialog
            if (r.Slusa) c.Lampa(115 + Math.Min(sir, 440) + 14, osnova - 7, 3.5f, Crtac.Priguseno, true);
            if (r.Veza > 0) c.Tekst(630, osnova, r.Veza.ToString(), Crtac.F14(21, true), null, 'd');
            c.Tekst(792, osnova, Format.Trajanje(r.Sekundi), Crtac.F14T(19, true), Crtac.Priguseno, 'd');
            c.Lampa(CuvarX + 8, y + 19, 7, r.Cuvar switch { Cuvanje.Radi => Crtac.Cifra, Cuvanje.Prekid => Crtac.Uzbuna, _ => Crtac.Priguseno }, r.Cuvar is Cuvanje.Radi or Cuvanje.Prekid);
            if (r.Cuvar != Cuvanje.Ne) c.Tekst(CuvarX + 26, osnova - 1, r.Napomena, Crtac.F14T(16, true), prekid ? Crtac.Uzbuna : Crtac.Priguseno);
            y += 37;
            c.Crta(69, 1117, y, Crtac.LinijaReda, 1.5f);
        }
        if (maks > 0)
        {
            float vis = ProgramiRedova * 37, ruc = Math.Max(24, vis * ProgramiRedova / programi.Count);
            c.Pravougaonik(new RectangleF(1128, 344 + (vis - ruc) * programiPrvi / maks, 4, ruc), Crtac.Priguseno);
        }

        c.Crta(69, 1117, 625);
        c.Tekst(69, 676, Jez.T("NASLOV ILI ESC: NAZAD  ·  TOČKIĆ: POMERANJE  ·  KRUG: ČUVAR  ·  P: PREKIDI", "TITLE OR ESC: BACK  ·  WHEEL: SCROLL  ·  CIRCLE: WATCH  ·  P: OUTAGES"), Crtac.F14(16, true), Crtac.Priguseno);
    }

    public static Color BojaLimita(double udeo) => udeo >= 1 ? Crtac.Uzbuna : udeo >= 0.8 ? Crtac.Upozorenje : Crtac.Priguseno;

    /// <summary>What a change of the link was, from the code in the database (language-neutral).</summary>
    static string OpisPromene(string opis)
    {
        if (opis == "iskljucen") return Jez.T("ISKLJUČEN", "DISCONNECTED");
        if (opis?.StartsWith("povezan:") == true)
        {
            ulong.TryParse(opis["povezan:".Length..], out var b);
            return Jez.T("POVEZAN", "CONNECTED") + (b > 0 ? " · " + Format.Link(b) : "");
        }
        var d = opis?.StartsWith("brzina:") == true ? opis["brzina:".Length..].Split('>') : [];
        if (d.Length == 2 && ulong.TryParse(d[0], out var bilo) && ulong.TryParse(d[1], out var sada))
            return Jez.T($"{Format.Link(bilo)} NA {Format.Link(sada)}", $"{Format.Link(bilo)} TO {Format.Link(sada)}");
        return Jez.T("PROMENA", "CHANGE");
    }

    static bool Sporija(string opis)
    {
        var d = opis?.StartsWith("brzina:") == true ? opis["brzina:".Length..].Split('>') : [];
        return d.Length == 2 && ulong.TryParse(d[0], out var bilo) && ulong.TryParse(d[1], out var sada) && sada < bilo;
    }

    static string NatpisVrste(string vrsta) => vrsta switch
    {
        Pracenje.VrstaTiho => Jez.T("TIHO", "SILENT"),
        Pracenje.VrstaInternet => Jez.T("BEZ INTERNETA", "NO INTERNET"),
        _ => Jez.T("BEZ VEZE", "NO CONNECTION"),
    };

    static string TrajanjePrekida(long sekundi) => sekundi < 60 ? $"{Math.Max(0, sekundi)} S" : Format.Trajanje(sekundi);

    /// <summary>All outages of the last 30 days: of the internet and of the watched programs (scrollable, newest first).</summary>
    void CrtajPrekide(Crtac c)
    {
        var spisak = s.Prekidi;
        var sada = DateTime.Now;
        long Trajalo(Prekid r) => (long)(((r.Kraj ?? (r.Traje ? sada : r.Pocetak)) - r.Pocetak).TotalSeconds);
        var pravi = spisak.Where(r => r.Vrsta != Pracenje.VrstaMreza).ToList();   // changes of the link are listed, but are not outages
        long ukupno = pravi.Sum(Trajalo);
        c.Tekst(69, 121, Jez.T("POSLEDNJIH 30 DANA", "LAST 30 DAYS"), Crtac.F14(20), Crtac.Priguseno);
        float sirina = c.Seg(79, 238, pravi.Count.ToString(), 3, 101);
        c.Tekst(79 + sirina + 18, 234, Jez.T(pravi.Count == 1 ? "PREKID" : "PREKIDA", pravi.Count == 1 ? "OUTAGE" : "OUTAGES"), Crtac.Mono(30));
        c.Tekst(1117, 121, Jez.T("UKUPNO TRAJANJE", "TOTAL TIME"), Crtac.F14(20), Crtac.Priguseno, 'd');
        float sj = c.Tekst(1117, 234, "MIN", Crtac.Mono(30), null, 'd');
        c.Seg(1117 - sj - 22, 238, (ukupno / 60).ToString(), 4, 101, desno: true);

        c.Crta(69, 1117, 262);
        c.Tekst(69, 303, Jez.T("SPISAK PREKIDA I PROMENA VEZE", "OUTAGES AND LINK CHANGES"), Crtac.F14(20), Crtac.Priguseno);
        var mali = Crtac.F14(15, true);
        c.Tekst(79, 334, Jez.T("POČETAK", "START"), mali, Crtac.Priguseno);
        c.Tekst(300, 334, Jez.T("ŠTA", "WHAT"), mali, Crtac.Priguseno);
        c.Tekst(660, 334, Jez.T("VRSTA", "KIND"), mali, Crtac.Priguseno);
        c.Tekst(1110, 334, Jez.T("TRAJANJE", "DURATION"), mali, Crtac.Priguseno, 'd');
        c.Crta(69, 1117, 344, Crtac.LinijaReda, 1.5f);

        if (spisak.Count == 0)
            c.Tekst(79, 344 + 29, Jez.T("NEMA PREKIDA U POSLEDNJIH 30 DANA", "NO OUTAGES IN THE LAST 30 DAYS"), Crtac.F14(21, true), Crtac.Priguseno);
        int maks = Math.Max(0, spisak.Count - ProgramiRedova);
        prekidiPrvi = Math.Clamp(prekidiPrvi, 0, maks);
        float y = 344;
        for (int i = prekidiPrvi; i < Math.Min(spisak.Count, prekidiPrvi + ProgramiRedova); i++)
        {
            var r = spisak[i];
            float osnova = y + 29;
            if (r.Vrsta == Pracenje.VrstaMreza)
            {
                // a change of the link: a moment, without a duration; a slower link is amber
                var bojaP = Sporija(r.Opis) || r.Opis == "iskljucen" ? Crtac.Upozorenje : Crtac.Priguseno;
                c.Tekst(79, osnova, $"{r.Pocetak:dd.MM HH:mm}", Crtac.F14T(21, true), Crtac.Priguseno);
                c.Tekst(300, osnova, r.Sta, Crtac.F14(21, true), Crtac.Priguseno);
                c.Tekst(660, osnova, OpisPromene(r.Opis), Crtac.F14T(19, true), bojaP);
                c.Tekst(1110, osnova, "-", Crtac.F14T(19, true), Crtac.Priguseno, 'd');
                y += 37;
                c.Crta(69, 1117, y, Crtac.LinijaReda, 1.5f);
                continue;
            }
            Color? boja = r.Traje ? Crtac.Uzbuna : null;
            c.Tekst(79, osnova, $"{r.Pocetak:dd.MM HH:mm}", Crtac.F14T(21, true), boja);
            var fp = Crtac.F14(21, true);
            float sir = fp.Sirina(r.Sta);
            if (sir > 340) fp = Crtac.F14(21 * 340 / sir, true);   // a very long name is shrunk, never cut
            c.Tekst(300, osnova, r.Sta, fp, boja);
            c.Tekst(660, osnova, NatpisVrste(r.Vrsta), Crtac.F14T(19, true), r.Traje ? Crtac.Uzbuna : Crtac.Priguseno);
            // without an end and not lasting: the program was closed during the outage, its end is not known
            var trajanje = r.Traje ? $"{Jez.T("TRAJE", "ONGOING")} · {TrajanjePrekida(Trajalo(r))}"
                : r.Kraj == null ? "?" : TrajanjePrekida(Trajalo(r));
            c.Tekst(1110, osnova, trajanje, Crtac.F14T(19, true), boja, 'd');
            y += 37;
            c.Crta(69, 1117, y, Crtac.LinijaReda, 1.5f);
        }
        if (maks > 0)
        {
            float vis = ProgramiRedova * 37, ruc = Math.Max(24, vis * ProgramiRedova / spisak.Count);
            c.Pravougaonik(new RectangleF(1128, 344 + (vis - ruc) * prekidiPrvi / maks, 4, ruc), Crtac.Priguseno);
        }

        c.Crta(69, 1117, 625);
        c.Tekst(69, 676, Jez.T("P ILI ESC: NAZAD  ·  TOČKIĆ MIŠA: POMERANJE", "P OR ESC: BACK  ·  MOUSE WHEEL: SCROLL"), Crtac.F14(16, true), Crtac.Priguseno);
    }

    /// <summary>"Who ate the internet": the programs that used the most in the period of this history screen (exact traffic).</summary>
    void CrtajNajvise(Crtac c)
    {
        var period = Rezim switch { "dan" => Jez.T("DANAS", "TODAY"), "ned" => Jez.T("OVA NEDELJA", "THIS WEEK"), _ => Jez.T("OVAJ PERIOD", "THIS PERIOD") };
        c.Tekst(69, 303, $"{Jez.T("KO JE POJEO INTERNET", "WHO ATE THE INTERNET")} · {period}", Crtac.F14(20), Crtac.Priguseno);
        c.Tekst(1117, 303, Jez.T("T: NAZAD", "T: BACK"), Crtac.F14(15, true), Crtac.Priguseno, 'd');
        var mali = Crtac.F14(15, true);
        c.Tekst(79, 334, "PROGRAM", mali, Crtac.Priguseno);
        c.Tekst(560, 334, "DOWN", mali, Crtac.Priguseno, 'd');
        c.Tekst(680, 334, "UP", mali, Crtac.Priguseno, 'd');
        c.Tekst(820, 334, Jez.T("UKUPNO GB", "TOTAL GB"), mali, Crtac.Priguseno, 'd');
        c.Crta(69, 1117, 344, Crtac.LinijaReda, 1.5f);
        var spisak = s.NajviseProgrami(Rezim);
        if (spisak.Count == 0)
        {
            c.Tekst(79, 344 + 29, Jez.T("NEMA PODATAKA PO PROGRAMIMA", "NO DATA PER PROGRAM"), Crtac.F14(21, true), Crtac.Priguseno);
            c.Tekst(79, 344 + 66, Jez.T("TREBA TAČNA POTROŠNJA PO PROGRAMU (OPCIJE)", "EXACT TRAFFIC PER PROGRAM IS NEEDED (OPTIONS)"), Crtac.F14(17, true), Crtac.Priguseno);
            return;
        }
        var red = Crtac.F14(21, true);
        double najvise = Math.Max(1, spisak.Max(x => x.d + x.u));
        float y = 344;
        foreach (var (ime, d, u) in spisak)
        {
            float osnova = y + 29;
            c.IkonaPrograma(ime, null, new RectangleF(79, y + 6, 26, 26));
            var fp = Crtac.F14(21, true);
            float sir = fp.Sirina(ime);
            if (sir > 300) fp = Crtac.F14(21 * 300 / sir, true);   // a very long name is shrunk, never cut
            c.Tekst(115, osnova, ime, fp);
            c.Tekst(560, osnova, Format.GbTabela(d), red, null, 'd');
            c.Tekst(680, osnova, Format.GbTabela(u), red, null, 'd');
            c.Tekst(820, osnova, Format.GbTabela(d + u), red, null, 'd');
            var traka = new RectangleF(850, y + 11, 267, 15);
            c.Pravougaonik(traka, Color.FromArgb(20, 238, 244, 240));
            c.Pravougaonik(new RectangleF(traka.Left, traka.Top, (float)(traka.Width * (d + u) / najvise), traka.Height), Color.FromArgb(215, 238, 244, 240));
            y += 37;
            c.Crta(69, 1117, y, Crtac.LinijaReda, 1.5f);
        }
    }

    /// <summary>"1 GBIT", "2.5 GBIT", "100 MBIT": the speed the adapter negotiated with the switch.</summary>
    static string Link(ulong b) => b >= 1_000_000_000
        ? (b / 1e9).ToString("0.#") + " GBIT"
        : b >= 1_000_000 ? (b / 1e6).ToString("0") + " MBIT"
        : (b / 1e3).ToString("0") + " KBIT";

    /// <summary>The highest speed of the day and when it happened, under the graph. The unit is written too: the same
    /// number means different things in KB/s, MB/s and Mbit/s, and KB/s switches to MB/s above 999.5 by itself.</summary>
    void Maksimum(Crtac c, float x, float y, double vrednost, DateTime? kada, bool desno)
    {
        if (vrednost <= 0) return;
        var (broj, jedinica) = Format.BrzinaPrikaz(vrednost, s.JedinicaBrzine, 4);
        var tekst = $"MAX {broj} {jedinica.ToUpperInvariant()}";
        if (kada is DateTime k) tekst += $" · {k:HH:mm}";
        c.Tekst(x, y, tekst, Crtac.F14T(14), Crtac.Priguseno, desno ? 'd' : 'l');
    }

    void Grafikon(Crtac c, RectangleF r, bool upload)
    {
        var istorija = s.Grafikon.ToList();
        const int n = 30;
        float korak = r.Width / n, sirina = korak * 0.68f;
        double najvise = Math.Max(50_000, istorija.Count > 0
            ? istorija.Max(x => upload ? x.u : x.d) : 0);
        int prazno = n - istorija.Count;
        for (int i = 0; i < n; i++)
        {
            float x = r.Left + i * korak;
            c.Pravougaonik(new RectangleF(x, r.Top, sirina, r.Height), Crtac.Duh);
            if (i < prazno) continue;
            var (d, u) = istorija[i - prazno];
            double vrednost = upload ? u : d;
            float visina = (float)(r.Height * vrednost / najvise);
            if (vrednost > 0) visina = Math.Max(visina, 2);
            c.Pravougaonik(new RectangleF(x, r.Bottom - visina, sirina, visina),
                Color.FromArgb(220, 238, 244, 240));
        }
    }

    void CrtajIstoriju(Crtac c)
    {
        var h = s.Istorija(Rezim);
        c.Tekst(69, 121, h.Naslov, Crtac.F14(20), Crtac.Priguseno);
        float sirina = c.Seg(79, 238, Format.Gb(h.Zbir), 4, 101);
        float gb = c.Tekst(79 + sirina + 18, 234, "GB", Crtac.Mono(30));
        if (h.ProsekNatpis.Length > 0)
            c.Tekst(79 + sirina + 18 + gb + 26, 240, $"{h.ProsekNatpis} {Format.Gb(h.Prosek)} GB", Crtac.F14(16), Crtac.Priguseno);
        c.Tekst(1117, 121, h.DesnoNaslov, Crtac.F14(20), Crtac.Priguseno, 'd');
        float sj = c.Tekst(1117, 234, h.DesnoJedinica, Crtac.Mono(30), null, 'd');
        c.Seg(1117 - sj - 22, 238, h.DesnoVrednost, h.DesnoMesta, 101, desno: true);

        c.Crta(69, 1117, 262);
        if (IstorijaProgrami)
        {
            CrtajNajvise(c);
            CrtajDole(c, h);
            return;
        }
        c.Tekst(69, 303, h.TabelaNaslov, Crtac.F14(20), Crtac.Priguseno);
        if (!h.DaniPerioda) c.Tekst(1117, 303, Jez.T("T: PROGRAMI", "T: PROGRAMS"), Crtac.F14(15, true), Crtac.Priguseno, 'd');
        var mali = Crtac.F14(15, true);
        c.Tekst(79, 334, h.Kolona, mali, Crtac.Priguseno);
        c.Tekst(420, 334, "DOWN", mali, Crtac.Priguseno, 'd');
        c.Tekst(541, 334, "UP", mali, Crtac.Priguseno, 'd');
        c.Tekst(747, 334, Jez.T("UKUPNO GB", "TOTAL GB"), mali, Crtac.Priguseno, 'd');
        // days in the period: the split of the whole period stands on the right, next to the table heading
        if (h.DaniPerioda)
            c.Tekst(1117, 303, $"▼ {Format.Gb(h.Down)} GB   ▲ {Format.Gb(h.Up)} GB", Crtac.F14T(16), Crtac.Priguseno, 'd');
        c.Crta(69, 1117, 344, Crtac.LinijaReda, 1.5f);
        var red = Crtac.F14(21, true);
        var redTekst = Crtac.F14T(21, true);   // row labels (dates) are text: clean font
        double najvise = Math.Max(1, h.Redovi.Count > 0 ? h.Redovi.Max(x => x.d + x.u) : 1);
        int maks = Math.Max(0, h.Redovi.Count - IstorijaRedova);
        istorijaPrvi = Math.Clamp(istorijaPrvi, 0, maks);
        float y = 344;
        for (int i = istorijaPrvi; i < Math.Min(h.Redovi.Count, istorijaPrvi + IstorijaRedova); i++)
        {
            var (natpis, d, u) = h.Redovi[i];
            float osnova = y + 29;
            c.Tekst(79, osnova, natpis, redTekst);
            c.Tekst(420, osnova, Format.GbTabela(d), red, null, 'd');
            c.Tekst(541, osnova, Format.GbTabela(u), red, null, 'd');
            c.Tekst(747, osnova, Format.GbTabela(d + u), red, null, 'd');
            var traka = new RectangleF(787, y + 11, 330, 15);
            c.Pravougaonik(traka, Color.FromArgb(20, 238, 244, 240));
            c.Pravougaonik(new RectangleF(traka.Left, traka.Top, (float)(traka.Width * (d + u) / najvise), traka.Height), Color.FromArgb(215, 238, 244, 240));
            y += 37;
            c.Crta(69, 1117, y, Crtac.LinijaReda, 1.5f);
        }
        if (maks > 0)
        {
            float vis = IstorijaRedova * 37, ruc = Math.Max(24, vis * IstorijaRedova / h.Redovi.Count);
            c.Pravougaonik(new RectangleF(1128, 344 + (vis - ruc) * istorijaPrvi / maks, 4, ruc), Crtac.Priguseno);
        }

        CrtajDole(c, h);
    }

    /// <summary>The row of totals under the history table.</summary>
    static void CrtajDole(Crtac c, Istorija h)
    {
        c.Crta(69, 1117, 625);
        // Donja statistika: ravnomerne kolone, naslovi i vrednosti centrirani.
        const float sirinaDole = (1117 - 69) / 4f;
        for (int i = 0; i < h.Dole.Count; i++)
        {
            float centar = 69 + sirinaDole * (i + 0.5f);
            c.Tekst(centar, 665, h.Dole[i].natpis, Crtac.F14(18), Crtac.Priguseno, 'c');
            c.Tekst(centar, 704, Format.GbTabela(h.Dole[i].bajtova), Crtac.F14(20, true), null, 'c');
        }
    }
}

/// <summary>Small borderless display above the clock; a layered window, so its rounded corners are smooth.</summary>
sealed class MiniProzor : Form
{
    public const float W = 480, H = 120, Skala = 0.72f;
    static readonly RectangleF EkranR = new(12, 12, W - 24, H - 24);
    static readonly float[] Kolone = [34, 168, 302];

    readonly IStanje s;
    Bitmap pozadina, okvir;
    float pozadinaSkala, pozadinaAlfa;
    Point start, pozicija;
    bool pritisnut, vucem, preko;
    readonly MiniKartica kartica;
    readonly System.Windows.Forms.Timer cekanjeKartice = new() { Interval = 600 };

    public event Action Otvori;
    public event Action<int, int> Pomeren;
    public event Action<Point> TraziMeni;

    public MiniProzor(IStanje stanje)
    {
        s = stanje;
        Text = Podesavanja.Ime;
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        TopMost = true;
        StartPosition = FormStartPosition.Manual;
        Cursor = Cursors.Hand;
        Promeni();
        kartica = new MiniKartica(stanje);
        // the card comes after a short rest of the mouse, not while it only passes over the display
        cekanjeKartice.Tick += (_, _) =>
        {
            cekanjeKartice.Stop();
            if (preko && !pritisnut && Visible) kartica.Pokazi(this, Faktor);
        };
    }

    /// <summary>The card as a picture at the design size (test snapshots and --snimak).</summary>
    public Bitmap SlikaKartice() => kartica.Slika();

    void SakrijKarticu()
    {
        cekanjeKartice.Stop();
        kartica.Hide();
    }

    protected override void OnVisibleChanged(EventArgs e)
    {
        base.OnVisibleChanged(e);
        if (!Visible) SakrijKarticu();
    }

    float Faktor => Skala * DeviceDpi / 96f;

    /// <summary>Opacity of the case (the screen loses half as much); the numbers stay solid, and all of it is solid under the mouse.</summary>
    float Alfa => preko || pritisnut ? 1f : 1f - s.MiniProvidnost / 100f;

    void Promeni() => Size = new Size((int)Math.Round(W * Faktor), (int)Math.Round(H * Faktor));

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ExStyle |= 0x80000 | 0x80 | 0x8000000 | 0x8; // LAYERED | TOOLWINDOW | NOACTIVATE | TOPMOST
            return cp;
        }
    }

    protected override bool ShowWithoutActivation => true;

    protected override void OnDpiChanged(DpiChangedEventArgs e)
    {
        base.OnDpiChanged(e);
        Promeni();
        Osvezi();
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        base.OnMouseEnter(e);
        preko = true;
        Osvezi();
        cekanjeKartice.Start();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        preko = false;
        Osvezi();
        SakrijKarticu();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        SakrijKarticu();
        if (e.Button == MouseButtons.Left) { pritisnut = true; vucem = false; start = Cursor.Position; pozicija = Location; }
        else if (e.Button == MouseButtons.Right) TraziMeni?.Invoke(Cursor.Position);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (!pritisnut) return;
        var p = Cursor.Position;
        int dx = p.X - start.X, dy = p.Y - start.Y;
        if (vucem || Math.Abs(dx) + Math.Abs(dy) > 4)
        {
            vucem = true;
            Location = new Point(pozicija.X + dx, pozicija.Y + dy);
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left || !pritisnut) return;
        pritisnut = false;
        if (vucem) Pomeren?.Invoke(Left, Top);
        else Otvori?.Invoke();
    }

    public Bitmap Slika()
    {
        var bmp = new Bitmap(Width, Height, PixelFormat.Format32bppArgb);
        Iscrtaj(bmp, Faktor);
        return bmp;
    }

    /// <summary>The case and the screen; they change only with the size or the transparency.</summary>
    void PripremiPozadinu(float f)
    {
        float alfa = Alfa;
        if (pozadina != null && pozadinaSkala == f && pozadinaAlfa == alfa) return;
        using var puna = new Bitmap(Width, Height, PixelFormat.Format32bppPArgb);
        using var ekran = new Bitmap(Width, Height, PixelFormat.Format32bppPArgb);
        using (var gp = Graphics.FromImage(puna))
        {
            var cp = new Crtac(gp, f, 0, 0);
            cp.Kuciste(new RectangleF(0, 0, W, H), 22, 2);
            cp.Ekran(EkranR, 14);
        }
        using (var ge = Graphics.FromImage(ekran)) new Crtac(ge, f, 0, 0).Ekran(EkranR, 14);
        pozadina?.Dispose();
        pozadina = new Bitmap(Width, Height, PixelFormat.Format32bppPArgb);
        using (var g = Graphics.FromImage(pozadina))
        {
            Zalepi(g, puna, alfa);
            // the bright case is what stands out, the dark screen keeps the white numbers readable:
            // the screen loses only half as much, so it gets a second, partial coat
            float alfaEkrana = (1 + alfa) / 2;
            if (alfa < 1) Zalepi(g, ekran, (alfaEkrana - alfa) / (1 - alfa));
        }
        pozadinaSkala = f;
        pozadinaAlfa = alfa;
    }

    void Zalepi(Graphics g, Bitmap slika, float alfa)
    {
        using var atributi = new ImageAttributes();
        atributi.SetColorMatrix(new ColorMatrix { Matrix33 = alfa });
        g.DrawImage(slika, new Rectangle(0, 0, Width, Height), 0, 0, Width, Height, GraphicsUnit.Pixel, atributi);
    }

    void Iscrtaj(Bitmap bmp, float f)
    {
        PripremiPozadinu(f);
        using var g = Graphics.FromImage(bmp);
        g.CompositingMode = CompositingMode.SourceCopy;
        g.DrawImage(pozadina, 0, 0, bmp.Width, bmp.Height);
        g.CompositingMode = CompositingMode.SourceOver;
        var c = new Crtac(g, f, 0, 0);
        var down = Format.BrzinaPrikaz(s.BrzinaDown, s.JedinicaBrzine);
        var up = Format.BrzinaPrikaz(s.BrzinaUp, s.JedinicaBrzine);
        // top row: labels centered in the columns, as on the approved mockup
        // the arrow stands just left of the unit, so a long unit (MBIT/S) does not run into it
        float sd = c.Tekst(Kolone[0] + 72, 37, down.jedinica.ToUpperInvariant(), Crtac.F14(13), null, 'c');
        float su = c.Tekst(Kolone[1] + 72, 37, up.jedinica.ToUpperInvariant(), Crtac.F14(13), null, 'c');
        c.Strelica(Kolone[0] + 72 - sd / 2 - 10, 31, 10, true);
        c.Strelica(Kolone[1] + 72 - su / 2 - 10, 31, 10, false);
        // the third field is chosen in Options; an outage replaces its label
        var (natpis, boja, vrednost) = TrecePolje();
        if (s.Uzbuna is string uzbuna) (natpis, boja) = (uzbuna.ToUpperInvariant(), Crtac.Uzbuna);
        var fp = Crtac.F14(13);
        float sirina = fp.Sirina(natpis);
        if (sirina > 180) fp = Crtac.F14(13 * 180 / sirina);
        c.Tekst(Kolone[2] + 67, 37, natpis, fp, boja, 'c');
        c.Seg(Kolone[0], 94, s.Pauza ? "" : down.vrednost, 3, 44);
        c.Seg(Kolone[1], 94, s.Pauza ? "" : up.vrednost, 3, 44);
        c.Seg(Kolone[2], 94, vrednost, 4, 44);
    }

    /// <summary>Label, its colour and the number of the third field: today, the billing month (with the limit) or the watched upload.</summary>
    (string natpis, Color boja, string vrednost) TrecePolje()
    {
        switch (s.MiniPolje)
        {
            case "mesec":
                if (s.MesecniLimitGb > 0)
                {
                    double udeo = s.Mesec / (s.MesecniLimitGb * 1e9);
                    return ($"{Jez.T("MESEC", "MONTH")} · {udeo * 100:0} %", GlavniProzor.BojaLimita(udeo), Format.Gb(s.Mesec));
                }
                return (Jez.T("MESEC GB", "MONTH GB"), Crtac.Priguseno, Format.Gb(s.Mesec));
            case "cuvar":
                var (ime, kbit) = s.CuvarProtok;
                if (ime == null) return (Jez.T("NIŠTA POD ČUVAROM", "NOTHING WATCHED"), Crtac.Priguseno, "");
                return ($"▲ {ime.ToUpperInvariant()} KBIT/S", Crtac.Priguseno, kbit is double k ? Math.Min(9999, Math.Round(k)).ToString("0") : "");
            default:
                return (Jez.T("DANAS GB", "TODAY GB"), Crtac.Priguseno, Format.Gb(s.Danas));
        }
    }

    string poslednjaSlika;

    /// <summary>Everything the mini display shows: when it is the same as a second ago, nothing is drawn (an idle line shows 0.00 for hours).</summary>
    string KljucSlike()
    {
        var down = Format.BrzinaPrikaz(s.BrzinaDown, s.JedinicaBrzine);
        var up = Format.BrzinaPrikaz(s.BrzinaUp, s.JedinicaBrzine);
        var (natpis, boja, vrednost) = TrecePolje();
        return string.Join('|', down.vrednost, down.jedinica, up.vrednost, up.jedinica, natpis, boja.ToArgb(), vrednost,
            s.Uzbuna, s.Pauza, Alfa, Faktor, Jez.En);
    }

    public void Osvezi()
    {
        if (!IsHandleCreated) return;
        if (kartica.Visible) kartica.Osvezi();
        try
        {
            var kljuc = KljucSlike();
            bool nova = okvir == null || okvir.Width != Width || okvir.Height != Height;
            if (!nova && kljuc == poslednjaSlika) return;
            poslednjaSlika = kljuc;
            if (nova)
            {
                okvir?.Dispose();
                okvir = Slika();
            }
            else Iscrtaj(okvir, Faktor);
            Sloj.Prikazi(Handle, okvir);
        }
        catch (Exception e) { Podesavanja.Log("Mini prikaz nije osvežen", e); }
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Osvezi();
    }
}


/// <summary>The card above the mini display, while the mouse rests on it: the programs online now, today and the billing
/// period, and whether the monthly limit will hold at this pace. The mouse goes through it.</summary>
sealed class MiniKartica : Form
{
    const float W = MiniProzor.W, Red = 32, NajviseRedova = 5;
    readonly IStanje s;
    float faktor = 1;
    Bitmap slika;

    public MiniKartica(IStanje stanje)
    {
        s = stanje;
        Text = Podesavanja.Ime;
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        TopMost = true;
        StartPosition = FormStartPosition.Manual;
    }

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ExStyle |= 0x80000 | 0x80 | 0x8000000 | 0x8 | 0x20; // LAYERED | TOOLWINDOW | NOACTIVATE | TOPMOST | TRANSPARENT
            return cp;
        }
    }

    protected override bool ShowWithoutActivation => true;

    /// <summary>Above the mini display when there is room on its screen, otherwise below it.</summary>
    public void Pokazi(Form uz, float f)
    {
        mini = uz;
        faktor = f;
        if (!Visible) Show();
        Osvezi();
    }

    Form mini;

    void Postavi(Size vel)
    {
        var radno = Screen.FromControl(mini).WorkingArea;
        int razmak = (int)Math.Round(8 * faktor);
        int x = Math.Clamp(mini.Left + (mini.Width - vel.Width) / 2, radno.Left, Math.Max(radno.Left, radno.Right - vel.Width));
        int y = mini.Top - vel.Height - razmak >= radno.Top ? mini.Top - vel.Height - razmak : mini.Bottom + razmak;
        Bounds = new Rectangle(x, Math.Clamp(y, radno.Top, Math.Max(radno.Top, radno.Bottom - vel.Height)), vel.Width, vel.Height);
    }

    static float Visina(int redova) => 62 + Math.Max(1, redova) * Red + 168;

    /// <summary>Programs with a connection now, the ones that used the most today first; and how many more there are.</summary>
    (List<RedPrograma> redovi, int jos) Spisak()
    {
        var danas = s.ProgramiDanas;
        var na = s.Programi.Where(p => p.Veza > 0)
            .OrderByDescending(p => danas.TryGetValue(p.Ime, out var b) ? b.d + b.u : 0)
            .ThenByDescending(p => p.Veza).ToList();
        int n = na.Count > NajviseRedova ? (int)NajviseRedova - 1 : na.Count;   // the last row then says how many are left
        return (na.Take(n).ToList(), na.Count - n);
    }

    static string Mb(long b) => b >= 1e9 ? Format.Gb(b) + " GB" : b < 1e6 ? "< 1 MB" : $"{b / 1e6:0} MB";

    /// <summary>The whole billing period at the pace so far; null in its first day, when the pace says nothing yet.</summary>
    double? Procena()
    {
        var (od, doDana) = s.Period;
        var pocetak = od.ToDateTime(TimeOnly.MinValue);
        double proslo = (DateTime.Now - pocetak).TotalHours;
        double ukupno = (doDana.AddDays(1).ToDateTime(TimeOnly.MinValue) - pocetak).TotalHours;
        if (proslo < 24 || ukupno <= 0) return null;
        return s.Mesec * ukupno / proslo;
    }

    public Bitmap Slika()
    {
        var (programi, jos) = Spisak();
        int redova = programi.Count + (jos > 0 ? 1 : 0);
        float h = Visina(redova);
        var bmp = new Bitmap((int)Math.Round(W * faktor), (int)Math.Round(h * faktor), PixelFormat.Format32bppArgb);
        using var g = Graphics.FromImage(bmp);
        var c = new Crtac(g, faktor, 0, 0);
        c.Kuciste(new RectangleF(0, 0, W, h), 22, 2);
        c.Ekran(new RectangleF(12, 12, W - 24, h - 24), 14);
        const float L = 34, D = W - 34;

        var naslov = Jez.T("NA INTERNETU SADA", "ONLINE NOW");
        int naMrezi = programi.Count + jos;
        if (naMrezi > 0) naslov += $" · {naMrezi}";
        c.Tekst(L, 46, naslov, Crtac.F14(15), Crtac.Priguseno);
        float y = 56;
        if (naMrezi == 0)
            c.Tekst(L, y + 22, s.Pauza ? Jez.T("MERENJE JE PAUZIRANO", "METERING PAUSED") : Jez.T("NEMA AKTIVNIH VEZA", "NO ACTIVE CONNECTIONS"), Crtac.F14(16, true), Crtac.Priguseno);
        var danas = s.ProgramiDanas;
        foreach (var r in programi)
        {
            c.IkonaPrograma(r.Ime, r.Putanja, new RectangleF(L, y + 6, 20, 20));
            string desno = danas.TryGetValue(r.Ime, out var b) && b.d + b.u > 0 ? Mb(b.d + b.u)
                : $"{r.Veza} {Jez.T("VEZA", "CONN.")}";
            var fd = Crtac.F14T(15, true);
            float sd = fd.Sirina(desno);
            c.Tekst(D, y + 22, desno, fd, Crtac.Priguseno, 'd');
            var fp = Crtac.F14(16, true);
            float mesto = D - sd - 16 - (L + 30), sir = fp.Sirina(r.Ime);
            if (sir > mesto) fp = Crtac.F14(16 * mesto / sir, true);   // a long name is shrunk, never cut
            c.Tekst(L + 30, y + 22, r.Ime, fp, r.Cuvar == Cuvanje.Prekid ? Crtac.Uzbuna : null);
            y += Red;
        }
        if (jos > 0)
        {
            c.Tekst(L + 30, y + 22, Jez.T($"+ JOŠ {jos}", $"+ {jos} MORE"), Crtac.F14(15, true), Crtac.Priguseno);
            y += Red;
        }
        if (naMrezi == 0) y += Red;

        c.Crta(L, D, y + 6, Crtac.Linija, 1.5f);
        var oznaka = Crtac.F14(15);
        var vrednost = Crtac.F14T(17, true);
        c.Tekst(L, y + 38, Jez.T("DANAS", "TODAY"), oznaka, Crtac.Priguseno);
        c.Tekst(D, y + 38, Format.Gb(s.Danas) + " GB", vrednost, null, 'd');
        int n = s.ResetZa;
        c.Tekst(L, y + 70, Jez.T($"MESEC · JOŠ {n} {Format.Dana(n)}", $"MONTH · {n} {Format.Dana(n)} LEFT"), oznaka, Crtac.Priguseno);
        int limit = s.MesecniLimitGb;
        double udeo = limit > 0 ? s.Mesec / (limit * 1e9) : 0;
        c.Tekst(D, y + 70, Format.Gb(s.Mesec) + (limit > 0 ? $" / {limit} GB" : " GB"), vrednost, limit > 0 ? GlavniProzor.BojaLimita(udeo) : null, 'd');
        if (limit > 0)
        {
            var traka = new RectangleF(L, y + 82, D - L, 5);
            c.Pravougaonik(traka, Color.FromArgb(20, 238, 244, 240));
            c.Pravougaonik(new RectangleF(traka.Left, traka.Top, (float)(traka.Width * Math.Min(1, udeo)), traka.Height), GlavniProzor.BojaLimita(udeo));
        }

        // the pace: where the period ends if it goes on like this
        c.Tekst(L, y + 118, Jez.T("OVIM TEMPOM", "AT THIS PACE"), oznaka, Crtac.Priguseno);
        var procena = Procena();
        if (procena is not double p)
        {
            c.Tekst(D, y + 118, Jez.T("POSLE PRVOG DANA", "AFTER THE FIRST DAY"), Crtac.F14(15, true), Crtac.Priguseno, 'd');
            return bmp;
        }
        double udeoProcene = limit > 0 ? p / (limit * 1e9) : 0;
        c.Tekst(D, y + 118, "~" + Format.Gb(p) + " GB", vrednost, limit > 0 ? GlavniProzor.BojaLimita(udeoProcene) : null, 'd');
        if (limit > 0)
        {
            string ocena = udeoProcene >= 1
                ? Jez.T($"PREKO LIMITA ZA ~{Format.Gb(p - limit * 1e9)} GB", $"OVER THE LIMIT BY ~{Format.Gb(p - limit * 1e9)} GB")
                : udeoProcene >= 0.8 ? Jez.T("BLIZU LIMITA", "CLOSE TO THE LIMIT") : Jez.T("U OKVIRU LIMITA", "WITHIN THE LIMIT");
            c.Tekst(D, y + 146, ocena, Crtac.F14(15, true), GlavniProzor.BojaLimita(udeoProcene), 'd');
        }
        return bmp;
    }

    public void Osvezi()
    {
        if (!IsHandleCreated || mini == null) return;
        try
        {
            var nova = Slika();
            if (nova.Size != Size || !Visible) Postavi(nova.Size);   // a program came or went: the card grows away from the display
            slika?.Dispose();
            slika = nova;
            Sloj.Prikazi(Handle, slika);
        }
        catch (Exception e) { Podesavanja.Log("Kartica mini prikaza nije osvežena", e); }
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Osvezi();
    }

    protected override void OnVisibleChanged(EventArgs e)
    {
        base.OnVisibleChanged(e);
        if (Visible) return;
        slika?.Dispose();   // nothing is kept while the card is not shown
        slika = null;
    }
}

sealed class PodesavanjaDijalog : Form
{
    readonly NumericUpDown dan = new() { Minimum = 1, Maximum = 31, Width = 64 };
    readonly CheckBox start = new() { Text = Jez.T("Pokreni sa Windowsom", "Start with Windows"), AutoSize = true };
    readonly CheckBox mini = new() { Text = Jez.T("Prikaži mini prikaz iznad sata", "Show the mini display above the clock"), AutoSize = true };
    readonly CheckBox vpn = new() { Text = Jez.T("Računaj i VPN adaptere", "Count VPN adapters too"), AutoSize = true };
    readonly CheckBox tacna = new() { Text = Jez.T("Tačna potrošnja po programu", "Exact traffic per program"), AutoSize = true };
    readonly ComboBox jedinica = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 100 };
    readonly ComboBox jezik = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 100 };
    readonly ComboBox providnost = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 100 };
    static readonly int[] Providnosti = [0, 20, 40, 60];
    readonly Dictionary<string, NumericUpDown> pragovi = [];
    readonly HashSet<string> uklonjeni = [];   // taken off the Watch with the Remove button; applied on Save
    readonly NumericUpDown limit = new() { Minimum = 0, Maximum = 1_000_000, Increment = 100, Width = 90 };
    readonly ComboBox polje = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 230 };
    static readonly string[] Polja = ["danas", "mesec", "cuvar"];
    readonly bool biloTacna;

    /// <summary>True when the switch for exact traffic was changed (the program then starts or stops the helper).</summary>
    public bool MeracPromenjen => tacna.Checked != biloTacna;

    public PodesavanjaDijalog(Podesavanja p, IEnumerable<string> adapteri, Icon ikona)
    {
        Text = $"{Jez.T("Podešavanja", "Settings")} - {Podesavanja.Ime}";
        Icon = ikona;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.FromArgb(0xf1, 0xf0, 0xeb);
        ForeColor = Color.FromArgb(0x2b, 0x2a, 0x27);
        Font = new Font("Segoe UI", 9.75f);
        AutoScaleMode = AutoScaleMode.Dpi;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        ShowInTaskbar = false;

        dan.Value = p.DanReseta;
        start.Checked = p.PokretanjeSaWindowsom;
        mini.Checked = p.MiniPrikaz;
        vpn.Checked = p.Vpn;
        tacna.Checked = p.TacnaPotrosnja;
        biloTacna = p.TacnaPotrosnja;
        jedinica.Items.AddRange(["KB/s", "MB/s", "Mbit/s"]);
        jedinica.SelectedItem = p.JedinicaBrzine is "KB/s" or "Mbit/s" ? p.JedinicaBrzine : "MB/s";
        jezik.Items.AddRange(["Srpski", "English"]);
        jezik.SelectedIndex = p.Jezik == "en" ? 1 : 0;
        providnost.Items.AddRange([.. Providnosti.Select(x => (object)$"{x} %")]);
        providnost.SelectedIndex = Math.Max(0, Array.IndexOf(Providnosti, p.MiniProvidnost));
        limit.Value = Math.Clamp(p.MesecniLimitGb, 0, 1_000_000);
        polje.Items.AddRange([Jez.T("Danas GB", "Today GB"), Jez.T("Mesec GB (i % limita)", "Month GB (and % of the limit)"), Jez.T("Upload programa pod Čuvarom", "Upload of the watched program")]);
        polje.SelectedIndex = Math.Max(0, Array.IndexOf(Polja, p.MiniPolje));

        var lay = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoSize = true,
            Padding = new Padding(18, 14, 18, 12), Dock = DockStyle.Fill,
        };
        lay.Controls.Add(new Label { Text = "BRONXSOFT · NETMETAR", AutoSize = true, ForeColor = Color.FromArgb(0x5a, 0x58, 0x52), Font = new Font("Segoe UI", 11.25f, FontStyle.Bold), Margin = new Padding(0, 0, 0, 10) });
        var red = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0) };
        red.Controls.Add(new Label { Text = Jez.T("Dan resetovanja obračunskog meseca:", "Billing month reset day:"), AutoSize = true, Margin = new Padding(0, 6, 8, 0) });
        red.Controls.Add(dan);
        lay.Controls.Add(red);
        lay.Controls.Add(Napomena(Jez.T("Period traje od tog dana do dana pre sledećeg resetovanja. Ako mesec nema taj dan (npr. 31. u novembru), reset je poslednjeg dana u mesecu. Stari periodi ostaju u istoriji.", "The period runs from that day until the day before the next reset. If a month has no such day (e.g. the 31st in November), the reset is on the last day of the month. Old periods stay in the history.")));
        var redLimit = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0, 4, 0, 0) };
        redLimit.Controls.Add(new Label { Text = Jez.T("Mesečni limit (GB, 0 = bez limita):", "Monthly limit (GB, 0 = no limit):"), AutoSize = true, Margin = new Padding(0, 6, 8, 0) });
        redLimit.Controls.Add(limit);
        lay.Controls.Add(redLimit);
        var redJedinica = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0, 4, 0, 0) };
        redJedinica.Controls.Add(new Label { Text = Jez.T("Jedinica brzine:", "Speed unit:"), AutoSize = true, Margin = new Padding(0, 6, 8, 0) });
        redJedinica.Controls.Add(jedinica);
        lay.Controls.Add(redJedinica);
        var redJezik = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0, 4, 0, 0) };
        redJezik.Controls.Add(new Label { Text = "Jezik / Language:", AutoSize = true, Margin = new Padding(0, 6, 8, 0) });
        redJezik.Controls.Add(jezik);
        lay.Controls.Add(redJezik);
        var redProvidnost = new FlowLayoutPanel { AutoSize = true, WrapContents = false };
        redProvidnost.Controls.Add(new Label { Text = Jez.T("Providnost mini prikaza:", "Mini display transparency:"), AutoSize = true, Margin = new Padding(0, 6, 8, 0) });
        redProvidnost.Controls.Add(providnost);
        var redPolje = new FlowLayoutPanel { AutoSize = true, WrapContents = false };
        redPolje.Controls.Add(new Label { Text = Jez.T("Treće polje mini prikaza:", "Third field of the mini display:"), AutoSize = true, Margin = new Padding(0, 6, 8, 0) });
        redPolje.Controls.Add(polje);
        foreach (var c in new Control[] { start, mini, redProvidnost, redPolje, vpn, tacna })
        {
            c.Margin = new Padding(0, 4, 0, 0);
            lay.Controls.Add(c);
        }
        lay.Controls.Add(Napomena(Jez.T("Saobraćaj kroz VPN prolazi i kroz mrežnu karticu, pa bi se sa VPN adapterom brojao dva puta.", "Traffic through a VPN also passes through the network card, so with the VPN adapter it would be counted twice.")));
        lay.Controls.Add(Napomena(Jez.T("Tačna potrošnja traži mali pomoćni program sa pravima administratora; Windows pita jednom, posle se pokreće sam. Bez njega se vidi koliko programa ima veza, ali ne i koliko koji troši.", "Exact traffic needs a small helper with administrator rights; Windows asks once, later it starts by itself. Without it you see how many connections a program has, but not how much it uses.")));
        lay.Controls.Add(new Label { Text = Jez.T("Čuvar - najmanji upload (kbit/s, 0 = samo veza):", "Watch - minimum upload (kbit/s, 0 = connection only):"), AutoSize = true, Margin = new Padding(0, 10, 0, 0) });
        if (p.CuvaniProgrami.Length == 0)
            lay.Controls.Add(Napomena(Jez.T("Nijedan program nije pod Čuvarom. Uključuje se klikom na krug na spisku programa.", "No program is watched. Click the circle on the program list to watch one.")));
        foreach (var ime in p.CuvaniProgrami)
        {
            var broj = new NumericUpDown { Minimum = 0, Maximum = 100_000, Increment = 16, Width = 80, Value = Math.Clamp(p.CuvarPragovi.GetValueOrDefault(ime), 0, 100_000) };
            pragovi[ime] = broj;
            var redPraga = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(12, 2, 0, 0) };
            redPraga.Controls.Add(new Label { Text = ime, AutoSize = true, MinimumSize = new Size(170, 0), Margin = new Padding(0, 6, 8, 0) });
            redPraga.Controls.Add(broj);
            redPraga.Controls.Add(new Label { Text = "kbit/s", AutoSize = true, Margin = new Padding(6, 6, 0, 0) });
            var ukloni = new Button { Text = Jez.T("Ukloni", "Remove"), AutoSize = true, Margin = new Padding(14, 2, 0, 0) };
            ukloni.Click += (_, _) =>
            {
                uklonjeni.Add(ime);
                redPraga.Visible = false;   // the dialog shrinks by itself (AutoSize); Cancel keeps the program watched
            };
            redPraga.Controls.Add(ukloni);
            lay.Controls.Add(redPraga);
        }
        lay.Controls.Add(Napomena(Jez.T("Za program koji emituje (npr. Radioboss): ako je povezan, a duže od 20 sekundi šalje manje od ovoga, to je TIHO - stream je na vezi, ali bez zvuka. Radi samo uz tačnu potrošnju.", "For a broadcasting program (e.g. Radioboss): if it is connected but sends less than this for more than 20 seconds, that is SILENT - the stream is connected but carries no sound. Works only with exact traffic.")));
        var lista = string.Join(", ", adapteri);
        lay.Controls.Add(Napomena(Jez.T("Mere se: ", "Measured: ") + (lista.Length > 0 ? lista : Jez.T("nijedan adapter nije pronađen", "no adapter found"))));
        var folder = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0, 6, 0, 0) };
        var putanja = Napomena($"{Jez.T("Podaci", "Data")}: {Podesavanja.Folder}");
        putanja.MaximumSize = new Size(330, 0);
        folder.Controls.Add(putanja);
        var otvori = new Button { Text = Jez.T("Otvori folder", "Open folder"), AutoSize = true };
        otvori.Click += (_, _) =>
        {
            try
            {
                Directory.CreateDirectory(Podesavanja.Folder);
                System.Diagnostics.Process.Start("explorer.exe", $"\"{Podesavanja.Folder}\"");
            }
            catch (Exception e) { Podesavanja.Log("Folder nije otvoren", e); }
        };
        folder.Controls.Add(otvori);
        lay.Controls.Add(folder);
        lay.Controls.Add(Napomena($"{Podesavanja.Ime} {Podesavanja.VerzijaZaPrikaz} · " + Jez.T("ništa ne šalje na internet, sve ostaje na ovom računaru.", "sends nothing to the internet, everything stays on this computer.")));
        var dugmad = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.RightToLeft, Anchor = AnchorStyles.Right, Margin = new Padding(0, 12, 0, 0), Width = 460 };
        var otkazi = new Button { Text = Jez.T("Otkaži", "Cancel"), DialogResult = DialogResult.Cancel, AutoSize = true };
        var sacuvaj = new Button { Text = Jez.T("Sačuvaj", "Save"), DialogResult = DialogResult.OK, AutoSize = true };
        dugmad.Controls.Add(otkazi);
        dugmad.Controls.Add(sacuvaj);
        lay.Controls.Add(dugmad);
        AcceptButton = sacuvaj;
        CancelButton = otkazi;
        Controls.Add(lay);
    }

    static Label Napomena(string s) => new()
    {
        Text = s, AutoSize = true, MaximumSize = new Size(460, 0),
        ForeColor = Color.FromArgb(0x6b, 0x69, 0x62), Font = new Font("Segoe UI", 9f), Margin = new Padding(0, 4, 0, 2),
    };

    public void Upisi(Podesavanja p)
    {
        p.DanReseta = (int)dan.Value;
        p.PokretanjeSaWindowsom = start.Checked;
        p.MiniPrikaz = mini.Checked;
        p.MiniProvidnost = Providnosti[Math.Max(0, providnost.SelectedIndex)];
        p.Vpn = vpn.Checked;
        p.TacnaPotrosnja = tacna.Checked;
        foreach (var (ime, broj) in pragovi) p.CuvarPragovi[ime] = (int)broj.Value;
        if (uklonjeni.Count > 0)
        {
            p.CuvaniProgrami = [.. p.CuvaniProgrami.Where(x => !uklonjeni.Contains(x))];
            foreach (var ime in uklonjeni) p.CuvarPragovi.Remove(ime);
        }
        p.MesecniLimitGb = (int)limit.Value;
        p.MiniPolje = Polja[Math.Max(0, polje.SelectedIndex)];
        p.JedinicaBrzine = jedinica.SelectedItem?.ToString() switch { "KB/s" => "KB/s", "Mbit/s" => "Mbit/s", _ => "MB/s" };
        p.Jezik = jezik.SelectedIndex == 1 ? "en" : "sr";
    }
}
