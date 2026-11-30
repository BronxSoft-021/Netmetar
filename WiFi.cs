// Wi-Fi: the name of the network and the signal, from Windows' own WLAN service (wlanapi.dll, no administrator rights).
// On newer Windows 11 the network name is given only to programs with location access; then only the signal or nothing is known.
using System.Runtime.InteropServices;
using System.Text;

namespace Netmetar;

static class WiFi
{
    [DllImport("wlanapi.dll")] static extern int WlanOpenHandle(uint verzija, IntPtr rezervisano, out uint dogovoreno, out IntPtr rucka);
    [DllImport("wlanapi.dll")] static extern int WlanEnumInterfaces(IntPtr rucka, IntPtr rezervisano, out IntPtr spisak);
    [DllImport("wlanapi.dll")] static extern int WlanQueryInterface(IntPtr rucka, ref Guid kartica, int sta, IntPtr rezervisano, out int velicina, out IntPtr podaci, IntPtr tip);
    [DllImport("wlanapi.dll")] static extern void WlanFreeMemory(IntPtr memorija);

    const int Povezan = 1;                // wlan_interface_state_connected
    const int TrenutnaVeza = 7;           // wlan_intf_opcode_current_connection
    const int VelicinaKartice = 532;      // WLAN_INTERFACE_INFO: GUID 16 + WCHAR[256] + state 4

    static IntPtr rucka;
    static bool nema;

    /// <summary>Network name (null when Windows does not say) and signal 0-100 (-1 unknown).</summary>
    public sealed record Stanje(string Mreza, int Signal);

    /// <summary>The connected Wi-Fi, or null when there is none (or no WLAN service at all).</summary>
    public static Stanje Procitaj()
    {
        if (nema) return null;
        try
        {
            if (rucka == IntPtr.Zero && WlanOpenHandle(2, IntPtr.Zero, out _, out rucka) != 0)
            {
                nema = true;   // a computer without Wi-Fi: asked once
                return null;
            }
            if (WlanEnumInterfaces(rucka, IntPtr.Zero, out var spisak) != 0) return null;
            try
            {
                int n = Marshal.ReadInt32(spisak);
                for (int i = 0; i < n; i++)
                {
                    var kartica = spisak + 8 + i * VelicinaKartice;
                    if (Marshal.ReadInt32(kartica + 528) != Povezan) continue;
                    var guid = Marshal.PtrToStructure<Guid>(kartica);
                    // refused without location access: connected, but nothing more is known
                    if (WlanQueryInterface(rucka, ref guid, TrenutnaVeza, IntPtr.Zero, out _, out var p, IntPtr.Zero) != 0)
                        return new Stanje(null, -1);
                    try
                    {
                        // WLAN_CONNECTION_ATTRIBUTES: state, mode, profile name WCHAR[256], then the SSID (length + 32 bytes),
                        // BSS type, BSSID[6] (+2 padding), PHY type, PHY index, signal quality
                        int duzina = Math.Clamp(Marshal.ReadInt32(p + 520), 0, 32);
                        var bajtovi = new byte[duzina];
                        Marshal.Copy(p + 524, bajtovi, 0, duzina);
                        string mreza = duzina > 0 ? Encoding.UTF8.GetString(bajtovi) : null;
                        int signal = Marshal.ReadInt32(p + 576);
                        return new Stanje(mreza, signal is >= 0 and <= 100 ? signal : -1);
                    }
                    finally { WlanFreeMemory(p); }
                }
                return null;
            }
            finally { WlanFreeMemory(spisak); }
        }
        catch (Exception e)
        {
            nema = true;
            Podesavanja.Log("Wi-Fi nije pročitan", e);
            return null;
        }
    }
}
