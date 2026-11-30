// What is known about the programs online: time online today, their icons and the Watch (a program that must stay online).
// Also the internet itself: when Windows says there is no internet, that is an outage too.
// Runs every 3 seconds, also while the windows are hidden: the Watch is useful exactly then.
namespace Netmetar;

enum Cuvanje { Ne, Radi, Prekid, Ugasen }

/// <summary>One row of the program list; a watched program that is offline has Veza = 0.</summary>
sealed record RedPrograma(string Ime, int Veza, string Putanja, long Sekundi, Cuvanje Cuvar, string Napomena, bool Slusa);

/// <summary>One outage for the OUTAGES screen. Kraj is null while it lasts, or when the program was closed during it.</summary>
sealed record Prekid(string Sta, string Vrsta, DateTime Pocetak, DateTime? Kraj, bool Traje, string Opis);

sealed class Pracenje
{
    const int Milost = 20_000;          // a short break is not an outage: programs reconnect, and they need time after they start
    const int MilostInterneta = 10_000; // Windows has already waited before it says "no internet"
    const int TihoPosle = 20_000;       // a stream below its threshold for this long is silent
    const int ProveraProcesa = 30_000;  // the list of all processes costs: it is read rarely, and only when a watched program is offline
    const int Budjenje = 15_000;        // a longer gap between two readings = the computer was asleep
    const int Uzoraka = 5;              // upload is judged on the average of the last five seconds, single seconds jump

    public const string VrstaVeza = "veza", VrstaTiho = "tiho", VrstaInternet = "internet", VrstaMreza = "mreza";
    const int Smiri = 5000;              // a change of the link counts when it has stayed for this long (no flapping)
    public const string ImeInterneta = "Internet";

    sealed class Cuvani
    {
        public long Videno;             // last time online (or the start of the waiting), TickCount64
        public DateTime VidenoKada;
        public bool Ugasen;
        public long SledecaProvera;     // for a program whose state is already known; a fresh loss is checked at once
        public long PrekidId;
        public string PrekidVrsta;      // veza or tiho while an outage lasts
        public DateTime? PrekidOd;
        public DateTime? PoslednjiOd, PoslednjiDo;
        public string PoslednjiVrsta;
        // upload from the meter, one sample per second
        public readonly Queue<long> Uzorci = new();
        public long PoslednjiUzorak;
        public double Kbit;
        public long IspodOd;            // TickCount64 when the stream fell below its threshold, 0 = it is above
        public DateTime IspodKada;
    }

    readonly Podesavanja p;
    readonly Baza baza;
    readonly Dictionary<string, Cuvani> cuvani = [];
    readonly Dictionary<string, string> putanje = [];
    Dictionary<string, long> sekundi = [];
    Dictionary<(string dan, string ime), long> naCekanju = [];
    List<VezaPrograma> veze = [];
    DateOnly dan = DateOnly.FromDateTime(DateTime.Today);
    long poslednje = Environment.TickCount64;

    // the internet, as Windows sees it
    long netVideno = Environment.TickCount64;
    DateTime netVidenoKada = DateTime.Now;
    long netPrekidId;
    DateTime? netPrekidOd;
    dynamic nlm;
    bool nlmNema;

    public List<RedPrograma> Redovi { get; private set; } = [];
    /// <summary>What the mini display and the tray icon say when something is wrong (no internet first), or null.</summary>
    public string Uzbuna { get; private set; }
    public bool BezInterneta => netPrekidOd != null;
    /// <summary>The outages of the last 30 days, newest first.</summary>
    public List<Prekid> Prekidi { get; private set; } = [];

    public Pracenje(Podesavanja podesavanja, Baza b)
    {
        p = podesavanja;
        baza = b;
        try { sekundi = baza.ProgramiDana(dan); }
        catch (Exception e) { Podesavanja.Log("Vreme programa nije pročitano", e); }
        foreach (var ime in p.CuvaniProgrami) Dodaj(ime);
        UcitajPrekide();
    }

    Cuvani Dodaj(string ime)
    {
        var c = new Cuvani { Videno = Environment.TickCount64, VidenoKada = DateTime.Now };
        try { (c.PoslednjiOd, c.PoslednjiDo, c.PoslednjiVrsta) = baza.PoslednjiPrekid(ime); }
        catch (Exception e) { Podesavanja.Log("Poslednji prekid nije pročitan", e); }
        return cuvani[ime] = c;
    }

    int Prag(string ime) => p.CuvarPragovi.GetValueOrDefault(ime);

    /// <summary>Turns the Watch on or off for a program.</summary>
    public void Prebaci(string ime)
    {
        if (cuvani.TryGetValue(ime, out var c))
        {
            Zatvori(c);
            cuvani.Remove(ime);
        }
        else Dodaj(ime);
        p.CuvaniProgrami = [.. cuvani.Keys];
        p.Sacuvaj();
        Slozi();
    }

    /// <summary>After Options: programs taken off the Watch there are dropped here too (an open outage is closed).</summary>
    public void UskladiCuvane()
    {
        foreach (var ime in cuvani.Keys.Where(x => !p.CuvaniProgrami.Contains(x)).ToList())
        {
            Zatvori(cuvani[ime]);
            cuvani.Remove(ime);
        }
        Slozi();
    }

    /// <summary>One second of exact traffic from the meter: the upload of the watched programs (a missing program sent nothing).</summary>
    public void Protok(Dictionary<string, (long d, long u)> sek)
    {
        long sada = Environment.TickCount64;
        foreach (var (ime, c) in cuvani)
        {
            c.Uzorci.Enqueue(sek.TryGetValue(ime, out var v) ? v.u : 0);
            while (c.Uzorci.Count > Uzoraka) c.Uzorci.Dequeue();
            c.PoslednjiUzorak = sada;
            c.Kbit = c.Uzorci.Average() * 8 / 1000;
            int prag = Prag(ime);
            if (prag <= 0 || c.Uzorci.Count < Uzoraka || c.Kbit >= prag)
            {
                c.IspodOd = 0;
                if (c.PrekidVrsta == VrstaTiho) Zatvori(c);   // the stream is back
            }
            else if (c.IspodOd == 0)
            {
                // the silence began with the first of the last seconds that were themselves below the threshold
                int ispod = c.Uzorci.Reverse().TakeWhile(x => x * 8 / 1000.0 < prag).Count();
                c.IspodOd = sada - ispod * 1000L;
                c.IspodKada = DateTime.Now.AddSeconds(-ispod);
            }
        }
    }

    public void Osvezi(bool pauza, List<Merenje.Adapter> kartice)
    {
        long sada = Environment.TickCount64, proteklo = sada - poslednje;
        bool budjenje = proteklo > Budjenje;
        var danas = DateOnly.FromDateTime(DateTime.Today);
        if (danas != dan)
        {
            dan = danas;
            sekundi = [];
        }
        veze = Merenje.ProgramiNaInternetu();
        foreach (var v in veze)
            if (v.Putanja != null) putanje[v.Ime] = v.Putanja;
        if (budjenje) poslednje = sada;
        else if (proteklo >= 1000)
        {
            long sek = proteklo / 1000;
            poslednje += sek * 1000;
            if (!pauza)
                foreach (var v in veze)
                {
                    sekundi[v.Ime] = sekundi.GetValueOrDefault(v.Ime) + sek;
                    var kljuc = (dan.ToString("yyyy-MM-dd"), v.Ime);
                    naCekanju[kljuc] = naCekanju.GetValueOrDefault(kljuc) + sek;
                }
        }
        ProveriInternet(sada, budjenje);
        ProveriKartice(kartice, sada);
        Prati(sada, budjenje);
        Slozi();
    }

    // ---- the internet ----

    /// <summary>Windows' own answer (Network List Manager): it checks the internet itself, Netmetar sends nothing. Null = cannot tell.</summary>
    bool? ImaInterneta()
    {
        // test runs can switch the internet "off" with a file in the test folder
        if (!string.IsNullOrEmpty(Podesavanja.TestFolder) && File.Exists(Path.Combine(Podesavanja.TestFolder, "bez_interneta"))) return false;
        if (nlmNema) return null;
        try
        {
            nlm ??= Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("DCB00C01-570F-4A9B-8D69-199FDBA5723B")));
            return (bool)nlm.IsConnectedToInternet;
        }
        catch (Exception e)
        {
            nlmNema = true;   // asked once: without it there is simply no internet log
            Podesavanja.Log("Windows ne kaže da li ima interneta", e);
            return null;
        }
    }

    void ProveriInternet(long sada, bool budjenje)
    {
        var ima = ImaInterneta();
        if (ima == null) return;
        if (ima.Value || budjenje)
        {
            // after waking up the network needs a moment, that is not an outage
            netVideno = sada;
            netVidenoKada = DateTime.Now;
            if (ima.Value && netPrekidOd != null)
            {
                try { if (netPrekidId != 0) baza.ZavrsiPrekid(netPrekidId, DateTime.Now); }
                catch (Exception e) { Podesavanja.Log("Kraj pada interneta nije upisan", e); }
                netPrekidOd = null;
                netPrekidId = 0;
                UcitajPrekide();
            }
            return;
        }
        if (netPrekidOd != null || sada - netVideno < MilostInterneta) return;
        netPrekidOd = netVidenoKada;   // it began when the internet was last there
        try { netPrekidId = baza.PocniPrekid(ImeInterneta, netVidenoKada, VrstaInternet); }
        catch (Exception e) { Podesavanja.Log("Pad interneta nije upisan", e); }
        UcitajPrekide();
    }

    // ---- changes of the link ----

    readonly Dictionary<string, (bool povezan, ulong brzina)> kartice = [];
    readonly Dictionary<string, (bool povezan, ulong brzina, long od, DateTime kada)> kandidati = [];

    /// <summary>A cable pulled out, a Wi-Fi connected, 1 Gbit dropped to 100 Mbit: written when the new state has stayed for 5 s.
    /// A Wi-Fi speed changes all the time, so for Wi-Fi only connected / disconnected counts.</summary>
    void ProveriKartice(List<Merenje.Adapter> sve, long sada)
    {
        foreach (var a in sve)
        {
            var novo = (a.Povezan, a.Povezan && !a.Bezicni ? a.Brzina : 0UL);
            if (!kartice.TryGetValue(a.Ime, out var staro))
            {
                kartice[a.Ime] = novo;   // the first reading is only the start
                continue;
            }
            if (staro == novo)
            {
                kandidati.Remove(a.Ime);
                continue;
            }
            if (!kandidati.TryGetValue(a.Ime, out var k) || (k.povezan, k.brzina) != novo)
            {
                kandidati[a.Ime] = (novo.Item1, novo.Item2, sada, DateTime.Now);
                continue;
            }
            if (sada - k.od < Smiri) continue;
            string opis = !novo.Item1 ? "iskljucen"
                : !staro.povezan ? $"povezan:{novo.Item2}"
                : $"brzina:{staro.brzina}>{novo.Item2}";
            try { baza.PromenaVeze(a.Ime, k.kada, opis); }
            catch (Exception e) { Podesavanja.Log("Promena veze nije upisana", e); }
            kartice[a.Ime] = novo;
            kandidati.Remove(a.Ime);
            UcitajPrekide();
        }
    }

    /// <summary>The upload of the first watched program (one with a threshold first), for the mini display; kbit null = the meter says nothing.</summary>
    public (string ime, double? kbit) CuvarProtok
    {
        get
        {
            long sada = Environment.TickCount64;
            var izbor = cuvani.OrderByDescending(x => Prag(x.Key) > 0).FirstOrDefault();
            if (izbor.Value == null) return (null, null);
            return (izbor.Key, sada - izbor.Value.PoslednjiUzorak < 5000 ? izbor.Value.Kbit : null);
        }
    }

    // ---- the Watch ----

    void Prati(long sada, bool budjenje)
    {
        if (cuvani.Count == 0) return;
        var naMrezi = veze.Select(v => v.Ime).ToHashSet();
        HashSet<string> pokrenuti = null;
        foreach (var (ime, c) in cuvani)
        {
            if (naMrezi.Contains(ime))
            {
                Vidjen(c, sada);
                c.Ugasen = false;
                c.SledecaProvera = 0;
                if (c.PrekidVrsta == VrstaVeza) Zatvori(c);
                // connected, but silent: the meter shows that the upload stayed under the threshold
                bool meri = sada - c.PoslednjiUzorak < 5000;
                if (c.PrekidOd == null && meri && c.IspodOd != 0 && sada - c.IspodOd >= TihoPosle && !BezInterneta)
                    Otvori(ime, c, VrstaTiho, c.IspodKada);
                continue;
            }
            c.IspodOd = 0;
            if (c.PrekidVrsta == VrstaTiho) Zatvori(c);   // a silent stream that lost its connection: checked as a missing one now
            // when the whole internet is gone, the program is not to blame: the wait starts again when the internet is back
            if (budjenje || BezInterneta) Vidjen(c, sada);
            if (sada - c.Videno < Milost || sada < c.SledecaProvera) continue;
            pokrenuti ??= Merenje.PokrenutiProgrami();
            c.SledecaProvera = sada + ProveraProcesa;
            if (!pokrenuti.Contains(ime))
            {
                // closed on purpose is not an outage
                Zatvori(c);
                c.Ugasen = true;
                Vidjen(c, sada);
            }
            else if (c.Ugasen)
            {
                c.Ugasen = false;            // it has just started: it gets time to connect
                Vidjen(c, sada);
            }
            else if (c.PrekidOd == null) Otvori(ime, c, VrstaVeza, c.VidenoKada);
        }
    }

    static void Vidjen(Cuvani c, long sada)
    {
        c.Videno = sada;
        c.VidenoKada = DateTime.Now;
    }

    void Otvori(string ime, Cuvani c, string vrsta, DateTime od)
    {
        c.PrekidOd = od;
        c.PrekidVrsta = vrsta;
        try { c.PrekidId = baza.PocniPrekid(ime, od, vrsta); }
        catch (Exception e) { Podesavanja.Log("Prekid nije upisan", e); }
        UcitajPrekide();
    }

    void Zatvori(Cuvani c)
    {
        if (c.PrekidOd == null) return;
        var kraj = DateTime.Now;
        try { if (c.PrekidId != 0) baza.ZavrsiPrekid(c.PrekidId, kraj); }
        catch (Exception e) { Podesavanja.Log("Kraj prekida nije upisan", e); }
        (c.PoslednjiOd, c.PoslednjiDo, c.PoslednjiVrsta) = (c.PrekidOd, kraj, c.PrekidVrsta);
        c.PrekidOd = null;
        c.PrekidVrsta = null;
        c.PrekidId = 0;
        UcitajPrekide();
    }

    /// <summary>Read again whenever an outage starts or ends; the screen computes the running durations itself.</summary>
    void UcitajPrekide()
    {
        try
        {
            var otvoreni = cuvani.Values.Where(c => c.PrekidId != 0).Select(c => c.PrekidId).Append(netPrekidId).ToHashSet();
            Prekidi = [.. baza.Prekidi(DateTime.Now.AddDays(-30))
                .Select(r => new Prekid(r.program, r.vrsta, r.pocetak, r.kraj, r.kraj == null && otvoreni.Contains(r.id), r.opis))];
        }
        catch (Exception e) { Podesavanja.Log("Prekidi nisu pročitani", e); }
    }

    static string Vreme(DateTime t) => t.Date == DateTime.Today ? $"{t:HH:mm}" : $"{t:dd.MM HH:mm}";

    static string Trajanje(DateTime od, DateTime doKad) => Format.Trajanje((long)(doKad - od).TotalSeconds);

    static string NatpisVrste(string vrsta) => vrsta == VrstaTiho ? Jez.T("TIHO", "SILENT") : Jez.T("PREKID", "DOWN");

    /// <summary>Builds the rows again (also after a change of language): outages first, then the other watched programs, then the rest.</summary>
    public void Slozi()
    {
        var naMrezi = new List<RedPrograma>();
        var bezVeze = new List<RedPrograma>();
        long sada = Environment.TickCount64;
        foreach (var v in veze)
        {
            var (stanje, napomena) = (Cuvanje.Ne, "");
            if (cuvani.TryGetValue(v.Ime, out var c))
            {
                if (c.PrekidOd is DateTime tiho)
                    (stanje, napomena) = (Cuvanje.Prekid, $"{NatpisVrste(c.PrekidVrsta)} {Vreme(tiho)} · {Trajanje(tiho, DateTime.Now)}");
                else
                {
                    stanje = Cuvanje.Radi;
                    // with a threshold and the meter running, the current upload is shown: the threshold can be set by it
                    var protok = Prag(v.Ime) > 0 && sada - c.PoslednjiUzorak < 5000 ? $"▲ {c.Kbit:0} KBIT/S" : null;
                    var poslednji = c.PoslednjiOd is DateTime od
                        ? $"{NatpisVrste(c.PoslednjiVrsta)} {Vreme(od)}" + (protok == null && c.PoslednjiDo is DateTime kraj ? $" · {Trajanje(od, kraj)}" : "")
                        : null;
                    napomena = protok != null
                        ? protok + (poslednji != null ? " · " + poslednji : "")
                        : poslednji ?? Jez.T("RADI", "OK");
                }
            }
            naMrezi.Add(new(v.Ime, v.Veza, v.Putanja, sekundi.GetValueOrDefault(v.Ime), stanje, napomena, v.Slusa));
        }
        foreach (var (ime, c) in cuvani)
        {
            if (veze.Any(v => v.Ime == ime)) continue;
            var (stanje, napomena) = c.PrekidOd is DateTime od
                ? (Cuvanje.Prekid, $"{NatpisVrste(c.PrekidVrsta)} {Vreme(od)} · {Trajanje(od, DateTime.Now)}")
                : (Cuvanje.Ugasen, c.Ugasen ? Jez.T("UGAŠEN", "NOT RUNNING") : BezInterneta ? Jez.T("BEZ INTERNETA", "NO INTERNET") : Jez.T("PROVERAVAM", "CHECKING"));
            bezVeze.Add(new(ime, 0, putanje.GetValueOrDefault(ime), sekundi.GetValueOrDefault(ime), stanje, napomena, false));
        }
        Redovi = [.. bezVeze.Where(r => r.Cuvar == Cuvanje.Prekid), .. naMrezi.Where(r => r.Cuvar == Cuvanje.Prekid),
            .. naMrezi.Where(r => r.Cuvar is Cuvanje.Radi), .. bezVeze.Where(r => r.Cuvar != Cuvanje.Prekid),
            .. naMrezi.Where(r => r.Cuvar == Cuvanje.Ne)];
        var prvi = cuvani.FirstOrDefault(x => x.Value.PrekidOd != null);
        Uzbuna = BezInterneta ? Jez.T("BEZ INTERNETA", "NO INTERNET")
            : prvi.Value != null ? $"{NatpisVrste(prvi.Value.PrekidVrsta)}: {prvi.Key}" : null;
    }

    /// <summary>Time online goes to the database once a minute, together with the traffic.</summary>
    public void Upisi()
    {
        if (naCekanju.Count == 0) return;
        try
        {
            baza.UpisiPrograme(naCekanju);
            naCekanju = [];
        }
        catch (Exception e) { Podesavanja.Log("Vreme programa nije upisano, pokušavam ponovo za minut", e); }
    }
}

/// <summary>Icons of the programs, taken from their .exe files; read once per program.</summary>
static class Ikonice
{
    static readonly Dictionary<string, Bitmap> slike = [];

    public static Bitmap Za(string ime, string putanja)
    {
        if (slike.TryGetValue(ime, out var b)) return b;
        if (putanja == null) return null;   // may become known later
        try
        {
            using var ikona = Icon.ExtractAssociatedIcon(putanja);
            b = ikona?.ToBitmap();
        }
        catch { /* the file cannot be read: the row stays without an icon */ }
        return slike[ime] = b;
    }
}
