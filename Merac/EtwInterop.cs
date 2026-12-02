// Structures and calls for the ETW session and the consumer (advapi32).
using System.Runtime.InteropServices;

namespace NetmetarMerac;

static partial class Etw
{
    [StructLayout(LayoutKind.Sequential)]
    struct WNODE_HEADER
    {
        public uint BufferSize;
        public uint ProviderId;
        public ulong HistoricalContext;
        public long TimeStamp;
        public Guid Guid;
        public uint ClientContext;
        public uint Flags;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct EVENT_TRACE_PROPERTIES
    {
        public WNODE_HEADER Wnode;
        public uint BufferSize;
        public uint MinimumBuffers;
        public uint MaximumBuffers;
        public uint MaximumFileSize;
        public uint LogFileMode;
        public uint FlushTimer;
        public uint EnableFlags;
        public int AgeLimit;
        public uint NumberOfBuffers;
        public uint FreeBuffers;
        public uint EventsLost;
        public uint BuffersWritten;
        public uint LogBuffersLost;
        public uint RealTimeBuffersLost;
        public IntPtr LoggerThreadId;
        public uint LogFileNameOffset;
        public uint LoggerNameOffset;
    }

    // EVENT_TRACE_LOGFILEW (x64, 448 bytes) is written by offsets: LogFileName comes BEFORE LoggerName, and CurrentEvent
    // (EVENT_TRACE, 88 bytes) and LogfileHeader (TRACE_LOGFILE_HEADER, 280 bytes) are whole structures inside it, not pointers.
    // Until 0.1.2 this was a C# struct with the two names swapped and pointers in their place, so OpenTrace always failed.
    const int VelicinaLogfile = 448;
    const int PomakLoggerName = 8, PomakProcessTraceMode = 28, PomakEventRecordCallback = 424;

    // EVENT_RECORD (x64): EVENT_HEADER 80 bytes (EventDescriptor.Id at 40), ETW_BUFFER_CONTEXT 4, ExtendedDataCount 2,
    // UserDataLength 2 at 86, ExtendedData at 88, UserData at 96.
    const int PomakId = 40, PomakDuzina = 86, PomakPodaci = 96;

    [UnmanagedFunctionPointer(CallingConvention.Winapi)]
    delegate void DogadjajCallback(IntPtr zapis);

    [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern int StartTraceW(out ulong sesija, string ime, IntPtr svojstva);

    [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern int ControlTraceW(ulong sesija, string ime, IntPtr svojstva, uint kod);

    [DllImport("advapi32.dll", SetLastError = true)]
    static extern int EnableTraceEx2(ulong sesija, ref Guid provajder, uint kod, byte nivo,
        ulong kljucneReci, ulong sveKljucneReci, uint timeout, IntPtr parametri);

    [DllImport("advapi32.dll", SetLastError = true)]
    static extern ulong OpenTraceW(IntPtr fajl);

    [DllImport("advapi32.dll", SetLastError = true)]
    static extern int ProcessTrace(ulong[] handles, uint broj, IntPtr pocetak, IntPtr kraj);

    [DllImport("advapi32.dll", SetLastError = true)]
    static extern int CloseTrace(ulong handle);
}
