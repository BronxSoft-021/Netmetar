// Text of the Help window: what each part does and why. Every line is "srpski | english".
// When the program changes, change this text too: it must describe what the program really does.
namespace Netmetar;

static class Pomoc
{
    public sealed record Odeljak(string Naslov, string[] Stavke);

    public static readonly Odeljak[] Spisak =
    [
        new("ŠTA JE NETMETAR | WHAT NETMETAR IS",
        [
            "Meri koliko podataka prolazi kroz mrežnu karticu ovog računara: brzinu uživo i zbir po danu, nedelji i mesecu. | It measures how much data passes through the network card of this computer: live speed and totals per day, week and month.",
            "Zašto: da znaš koliko si potrošio i koliko je ostalo do kraja obračunskog meseca, bez čekanja na podatke provajdera. | Why: so you know how much you used and how long the billing month still lasts, without waiting for your provider's figures.",
            "Ništa ne šalje na internet i ne traži prava administratora (traži ih samo pomoćni merač, ako se uključi tačna potrošnja po programu). Svi podaci ostaju na ovom računaru. | It sends nothing to the internet and needs no administrator rights (only the helper meter asks for them, if exact traffic per program is turned on). All data stays on this computer.",
            "Verzija se piše 1.0.Y.Z.MMDD.GGGG: Y je broj svih novih stvari od početka, Z broj svih dorada i ispravki, a na kraju je datum izdanja. Spisak je u O PROGRAMU → ŠTA JE NOVO. | The version is written 1.0.Y.Z.MMDD.YYYY: Y counts every new thing since the start, Z every refinement and fix, and the release date comes last. The list is in ABOUT → WHAT'S NEW.",
        ]),
        new("BRZINA I GRAFIKON | SPEED AND GRAPH",
        [
            "DOWNLOAD (▼) je ono što stiže na računar, UPLOAD (▲) ono što računar šalje. Brojevi se osvežavaju jednom u sekundi. | DOWNLOAD (▼) is what arrives at the computer, UPLOAD (▲) what it sends. The numbers refresh once a second.",
            "Stubići pokazuju poslednjih 30 sekundi. Najviši stubić je najveća brzina u tih 30 sekundi, da bi se i mali saobraćaj video. Zato visina stubića nije stalna mera. | The bars show the last 30 seconds. The tallest bar is the highest speed in those 30 seconds, so that small traffic is visible too. That is why bar height is not a fixed scale.",
            "Jedinica (KB/s, MB/s ili Mbit/s) bira se u Opcijama; podrazumevano je Mbit/s, kako brzinu pišu provajderi i speed testovi. U KB/s prikazu brzina od 1000 KB/s i više sama prelazi na MB/s, jer displej ima tri cifre. | The unit (KB/s, MB/s or Mbit/s) is chosen in Options; Mbit/s is the default, the way providers and speed tests write a speed. In KB/s mode a speed of 1000 KB/s or more switches to MB/s by itself, because the display has three digits.",
            "Ispod grafikona piše MAX: najveća brzina danas (sa jedinicom) i vreme kada je zabeležena. Ostaje i posle zatvaranja programa, a počinje iznova u ponoć. | Under the graph MAX shows the highest speed today (with its unit) and when it was recorded. It survives a restart and starts again at midnight.",
            "Uz DOWNLOAD piše koliko je veza iskorišćena (npr. 12% VEZE), a ako ih je bilo, i greške mrežne kartice od pokretanja programa. | Next to DOWNLOAD it shows how much of the link is used (e.g. 12% LINK) and, if there were any, network card errors since the program started.",
            "Gore desno u zaglavlju piše brzina koju je kartica dogovorila sa prekidačem (1 GBIT). Ako padne na manju (npr. 100 MBIT zbog lošeg kabla), ceo natpis postaje crven. | The header on the right shows the speed the card negotiated with the switch (1 GBIT). If it drops (e.g. 100 MBIT because of a bad cable), the whole text turns red.",
            "Kad nešto prenosi mnogo podataka, levo u zaglavlju piše PRENOS i koliko je preneto i koliko traje; nestaje posle nekoliko mirnih sekundi. | When something moves a lot of data, the header on the left shows TRANSFER with how much has moved and for how long; it goes away after a few quiet seconds.",
        ]),
        new("DANAS, NEDELJA, MESEC | TODAY, WEEK, MONTH",
        [
            "Svaki zbir je download i upload zajedno, jer se potrošnja obično tako računa. | Every total is download and upload together, because that is how usage is usually counted.",
            "NEDELJA ide od ponedeljka do nedelje. MESEC je obračunski mesec (vidi ispod), a ne kalendarski. | WEEK runs from Monday to Sunday. MONTH is the billing month (see below), not the calendar month.",
            "Mesečni limit se upisuje u Opcijama (0 = bez limita). Tada kod MESEC piše koliko je limita potrošeno, a tanka traka ispod broja pokazuje isto. Od 80 % su natpis i traka narandžasti, preko limita crveni. | The monthly limit is set in Options (0 = no limit). MONTH then shows how much of it is used, and a thin bar under the number shows the same. From 80 % the label and the bar are orange, over the limit red.",
            "1 GB je 1000 MB, kao kod provajdera. Windows računa 1 GB = 1024 MB, pa kod njega isti saobraćaj izgleda malo manji. | 1 GB is 1000 MB, as with providers. Windows counts 1 GB = 1024 MB, so the same traffic looks a little smaller there.",
        ]),
        new("OBRAČUNSKI MESEC | BILLING MONTH",
        [
            "U Opcijama upiši dan kada ti provajder počinje novi obračun. Period traje od tog dana do dana pre sledećeg resetovanja. | In Options enter the day your provider starts a new billing period. The period runs from that day until the day before the next reset.",
            "Zašto: da se zbir MESEC poklapa sa obračunom provajdera, a ne sa kalendarom. Ako ti je obračun kalendarski, ostavi 1. | Why: so the MONTH total follows your provider's billing, not the calendar. If your billing follows the calendar, leave it at 1.",
            "Ako mesec nema taj dan (npr. 31. u novembru), reset je poslednjeg dana tog meseca. | If a month has no such day (e.g. the 31st in November), the reset is on the last day of that month.",
            "Stari periodi se ne brišu. I kad promeniš dan resetovanja, završeni periodi ostaju kakvi su bili. | Old periods are not deleted. Even when you change the reset day, finished periods stay as they were.",
        ]),
        new("DUGMAD DAN, NED, MES I S/S | DAY, WEEK, MONTH AND S/S BUTTONS",
        [
            "DAN, NED i MES otvaraju istoriju: veliki zbir i tabelu poslednjih 7 dana, 7 nedelja ili 7 obračunskih perioda, sa trakom za poređenje. Dole su ova i prošla nedelja i dva prethodna perioda. | DAY, WEEK and MONTH open the history: a big total and a table of the last 7 days, 7 weeks or 7 billing periods, with a bar for comparing them. Below are this and last week and the two previous periods.",
            "U istoriji taster T ili klik na naslov tabele pokazuje KO JE POJEO INTERNET: sedam programa koji su najviše potrošili danas, ove nedelje ili u ovom periodu, sa trakom za poređenje. Isto još jednom vraća tabelu. Za ovo treba tačna potrošnja po programu. | In the history the T key or a click on the table heading shows WHO ATE THE INTERNET: the seven programs that used the most today, this week or in this period, with a bar to compare them. The same again brings the table back. This needs exact traffic per program.",
            "Isto dugme još jednom ili taster Esc vraća živi prikaz. Kod MES prvi klik daje obračunske periode, drugi dane u tekućem periodu, treći vraća živi prikaz. | The same button again, or the Esc key, returns to the live display. On MONTH the first click shows the billing periods, the second the days of the current period, the third returns to the live display.",
            "Dani perioda: tabela ide dan po dan (točkić miša ili strelice je pomeraju). Gore desno piše PROJEKCIJA - dokle bi period stigao na dosadašnjem tempu. Uz naslov tabele je podela ▼ primljeno i ▲ poslato za ceo period. | Days of the period: the table goes day by day (the mouse wheel or the arrows scroll it). The top right shows PROJECTED - where the period would end at the current pace. Next to the table heading is the split of the whole period into ▼ received and ▲ sent.",
            "Prosek po danu: na DAN piše prosek poslednjih 7 dana, a na NED i MES zbir podeljen brojem proteklih dana u toj nedelji ili obračunskom periodu. | Average per day: on DAY it is the average of the last 7 days, and on WEEK and MONTH the total divided by the days that have passed in that week or billing period.",
            "S/S je pauza: dok je uključena, saobraćaj se ne broji i ne ulazi u zbirove. Posle ponovnog pokretanja programa pauza nije uključena, da merenje ne bi ostalo ugašeno greškom. | S/S is pause: while it is on, traffic is not counted and does not enter the totals. After the program restarts the pause is off, so metering cannot stay off by mistake.",
        ]),
        new("NA INTERNETU SADA | ONLINE NOW",
        [
            "Spisak programa koji upravo imaju otvorenu vezu ka drugom računaru. Početni ekran pokazuje prva četiri, a klik na naslov NA INTERNETU SADA otvara sve (točkić miša ili strelice pomeraju, Esc vraća). | The list of programs that have an open connection to another computer right now. The main screen shows the first four; a click on the ONLINE NOW heading opens all of them (mouse wheel or arrow keys scroll, Esc goes back).",
            "VEZE je broj veza, a ne količina podataka: program sa jednom vezom može da skida mnogo više od programa sa deset veza. | CONNECTIONS is the number of connections, not the amount of data: a program with one connection can download much more than one with ten.",
            "DANAS je koliko je program danas bio povezan sa internetom. To je vreme, a ne potrošnja: program koji samo drži otvorenu vezu skuplja vreme i kad ništa ne skida. Broji se i dok su prozori sakriveni, a ne broji se u pauzi. | TODAY is how long the program was connected to the internet today. It is time, not usage: a program that only keeps a connection open collects time even when it downloads nothing. It is counted while the windows are hidden too, but not during a pause.",
            "MB po programu Windows daje samo programima sa pravima administratora. Zato ih glavni program sam ne broji, a procena po broju veza bi bila netačna; tačne brojeve daje pomoćni merač (vidi TAČNA POTROŠNJA PO PROGRAMU). | Windows gives MB per program only to programs with administrator rights. So the main program does not count them itself, and an estimate from the number of connections would be wrong; the exact numbers come from the helper meter (see EXACT TRAFFIC PER PROGRAM).",
            "Procesi koji ne mogu da se pročitaju bez tih prava se preskaču. | Processes that cannot be read without those rights are skipped.",
            "Klik na program otvara njegove veze: portove na kojima sluša (SLUŠA) i otvorene veze sa adresama i portovima. Imena sajtova se ne traže, jer program ne ide na internet. | A click on a program opens its connections: the ports it listens on (LISTENS) and open connections with their addresses and ports. Website names are not looked up, because the program never goes online.",
            "Mala tačka posle imena znači da program sluša na nekom portu i može da primi vezu sa mreže (server). Programi bez tačke se samo kače na druge (klijent). Port otvoren samo za ovaj računar (127.0.0.1) se ne računa, jer do njega ne može niko spolja. | A small dot after the name means the program listens on a port and can accept a connection from the network (server). Programs without the dot only connect to others (client). A port open only to this computer (127.0.0.1) does not count, because nobody outside can reach it.",
        ]),
        new("TAČNA POTROŠNJA PO PROGRAMU | EXACT TRAFFIC PER PROGRAM",
        [
            "Uključi se u Opcijama. Windows tada jednom pita za dozvolu, jer se tačni bajtovi po programu mogu pročitati samo sa pravima administratora; glavni program ih ne traži. | Turn it on in Options. Windows then asks for permission once, because exact bytes per program can be read only with administrator rights; the main program does not ask for them.",
            "Pomoćni program se posle pokreće sam (zakazani zadatak) i šalje brojeve glavnom programu; kada se glavni program zatvori, gasi se i on. | The helper then starts by itself (a scheduled task) and sends the numbers to the main program; when the main program closes, it stops too.",
            "Klik na program pokazuje ▼ i ▲ brzinu i koliko je taj program preneo danas; brojevi se pamte po danu, kao i vreme na mreži. | A click on a program shows the ▼ and ▲ speed and how much that program moved today; the numbers are kept per day, like the time online.",
            "Isključivanjem u Opcijama program se zaustavlja. Uklanjanje zadatka: \"BronxSoft Netmetar Merac.exe\" --remove. | Turning it off in Options stops it. Removing the task: \"BronxSoft Netmetar Merac.exe\" --remove.",
        ]),
        new("ČUVAR | WATCH",
        [
            "Čuvar pazi na program koji mora da ostane na internetu, na primer na program za emitovanje. Uključuje se klikom na krug u koloni ČUVAR, na spisku svih programa, a isto tako se i isključuje. | The Watch looks after a program that must stay online, for example a broadcasting program. Turn it on with a click on the circle in the WATCH column of the full program list, and turn it off the same way.",
            "Pun krug znači da program ima vezu. Ako je izgubi na duže od 20 sekundi, a i dalje radi, krug postaje crven, a u mini prikazu i na ikonici kod sata piše PREKID. Zato se vidi i dok je veliki prozor sakriven. | A full circle means the program is connected. If it loses the connection for more than 20 seconds while it keeps running, the circle turns red, and DOWN is shown on the mini display and on the icon by the clock. So you see it even while the big window is hidden.",
            "Kratak prekid se ne računa, jer se programi sami ponovo povežu. Ni program koji si sam ugasio nije prekid: on piše kao UGAŠEN. Vreme poslednjeg prekida ostaje zapisano pored programa. | A short break does not count, because programs reconnect by themselves. A program you closed yourself is not an outage either: it is shown as NOT RUNNING. The time of the last outage stays written next to the program.",
            "Programi pod Čuvarom stoje na vrhu spiska, pa se vide i na početnom ekranu. | Watched programs stand at the top of the list, so they are visible on the main screen too.",
            "Program se iz Čuvara uklanja i u Opcijama, dugmetom Ukloni pored njegovog reda; važi kad se klikne Sačuvaj. | A program can also be taken off the Watch in Options, with the Remove button next to its row; it takes effect on Save.",
            "Za program koji emituje, u Opcijama se upisuje najmanji upload u kbit/s. Ako je program povezan, a duže od 20 sekundi šalje manje od toga, to je TIHO: stream je na vezi, ali bez zvuka, što se samo po vezi ne bi videlo. Tada se pored programa vidi i koliko trenutno šalje. Za ovo treba tačna potrošnja. | For a broadcasting program, the lowest upload in kbit/s is set in Options. If the program is connected but sends less than that for more than 20 seconds, that is SILENT: the stream is connected but carries no sound, which the connection alone would not show. The current upload is then shown next to the program. This needs exact traffic.",
            "Veze Čuvar čita samo za TCP. Veza znači da je program povezan, ali ne i da zaista šalje zvuk ili podatke - za to služi najmanji upload (TIHO). | The Watch reads TCP connections only. A connection means the program is connected, not that it really sends sound or data - that is what the minimum upload (SILENT) is for.",
        ]),
        new("WI-FI | WI-FI",
        [
            "Kad je računar na Wi-Fi-ju, pored UPLOAD piše WI-FI, jačina signala u procentima i ime mreže. To daje sam Windows, bez administratora. | When the computer is on Wi-Fi, WI-FI, the signal strength in percent and the network name are shown next to UPLOAD. Windows itself gives this, without administrator rights.",
            "Noviji Windows 11 ime mreže i signal daje samo programima kojima je dozvoljena lokacija (Podešavanja → Privatnost i bezbednost → Lokacija → dozvoli aplikacijama za računare). Bez toga piše samo WI-FI. | Newer Windows 11 gives the network name and signal only to programs that may use the location (Settings → Privacy & security → Location → let desktop apps access your location). Without it only WI-FI is shown.",
        ]),
        new("PREKIDI | OUTAGES",
        [
            "Netmetar beleži i kad nestane interneta. To ne proverava sam, nego pita Windows, koji to ionako stalno prati, pa program i dalje ništa ne šalje. Pad duži od 10 sekundi se upisuje, u zaglavlju piše BEZ INTERNETA, a isto piše i u mini prikazu i kod sata. | Netmetar also records when the internet is gone. It does not check this itself but asks Windows, which watches it anyway, so the program still sends nothing. A drop longer than 10 seconds is recorded, NO INTERNET shows in the header, on the mini display and by the clock.",
            "Dok nema interneta, programi pod Čuvarom se ne beleže kao prekidi, jer je uzrok poznat. | While there is no internet, watched programs are not recorded as outages, because the cause is known.",
            "Ekran PREKIDI pokazuje sve prekide iz poslednjih 30 dana: kad je počeo, šta je palo (internet ili program), vrstu (BEZ INTERNETA, BEZ VEZE, TIHO) i koliko je trajao. Gore su broj prekida i njihovo ukupno trajanje. Prekid koji traje je crven. To je dobar dokaz kad se zove provajder. | The OUTAGES screen shows every outage of the last 30 days: when it began, what went down (the internet or a program), the kind (NO INTERNET, NO CONNECTION, SILENT) and how long it lasted. At the top are the number of outages and their total time. An ongoing outage is red. It is good evidence when calling the provider.",
            "Otvara se tasterom P, klikom na naslov ČUVAR na spisku programa ili iz menija ikonice kod sata. P ili Esc vraća. | It opens with the P key, a click on the WATCH heading of the program list, or from the menu of the icon by the clock. P or Esc goes back.",
            "Na istom spisku su i promene veze: izvučen ili vraćen kabl, povezan ili prekinut Wi-Fi, i kad kartica pređe na manju brzinu (npr. 1 GBIT NA 100 MBIT, što obično znači loš kabl). One nisu prekidi, pa nemaju trajanje i ne ulaze u zbir gore. Kod Wi-Fi-ja se beleži samo povezivanje, jer mu se brzina stalno menja. | The same list shows changes of the link: a cable pulled out or back, Wi-Fi connected or lost, and a card dropping to a lower speed (e.g. 1 GBIT TO 100 MBIT, which usually means a bad cable). They are not outages, so they have no duration and are not in the totals at the top. For Wi-Fi only connecting is recorded, because its speed changes all the time.",
            "Ako je program ugašen usred prekida, kraj se ne zna i piše ?. | If a program was closed during an outage, the end is not known and ? is shown.",
        ]),
        new("MINI PRIKAZ | MINI DISPLAY",
        [
            "Mali displej uvek na vrhu, sa brzinama i današnjim zbirom, da stanje vidiš bez otvaranja velikog prozora. | A small display that is always on top, with the speeds and today's total, so you can see the state without opening the big window.",
            "Klik otvara veliki prozor, prevlačenje ga pomera (mesto se pamti), a desni klik otvara meni. Uključuje se i isključuje u meniju ili u Opcijama. | A click opens the big window, dragging moves it (the place is remembered) and a right click opens the menu. It is turned on and off in the menu or in Options.",
            "Treće polje mini prikaza se bira u Opcijama: DANAS GB, MESEC GB (sa procentom limita, ako je upisan) ili koliko trenutno šalje program pod Čuvarom (u kbit/s, uz tačnu potrošnju). | The third field of the mini display is chosen in Options: TODAY GB, MONTH GB (with the percentage of the limit, if one is set) or how much the watched program sends right now (in kbit/s, with exact traffic).",
            "Kućište i ekran su providni, da ne štrči preko drugih programa, a brojevi ostaju puni. Kad miš pređe preko njega, ceo postaje pun. Providnost se bira u Opcijama. | The case and the screen are see-through, so it does not stand out over other programs, while the numbers stay solid. When the mouse moves over it, all of it turns solid. The transparency is chosen in Options.",
        ]),
        new("IKONICA KOD SATA I ZATVARANJE | ICON BY THE CLOCK AND CLOSING",
        [
            "Program meri i kad je prozor zatvoren. X samo sakriva prozor, jer bi se inače brojanje zaustavilo. Program se potpuno gasi sa Izlaz u meniju ikonice. | The program measures even when the window is closed. X only hides the window, because counting would stop otherwise. The program is fully closed with Exit in the icon's menu.",
            "Klik na ikonicu otvara prozor, desni klik meni, a kad zadržiš miša vidiš brzine i današnji zbir. | A click on the icon opens the window, a right click the menu, and hovering shows the speeds and today's total.",
            "Strelice na ikonici trepću kad ima saobraćaja: ▼ zeleno za download, ▲ svetlo za upload. | The arrows on the icon blink when there is traffic: ▼ green for download, ▲ bright for upload.",
        ]),
        new("OPCIJE | OPTIONS",
        [
            "Pokreni sa Windowsom: preporučeno, jer se saobraćaj broji samo dok program radi. | Start with Windows: recommended, because traffic is counted only while the program runs.",
            "Računaj i VPN adaptere: saobraćaj kroz VPN prolazi i kroz mrežnu karticu, pa se sa ovom opcijom broji dva puta. Zato je podrazumevano isključena. | Count VPN adapters too: traffic through a VPN also passes through the network card, so with this option it is counted twice. That is why it is off by default.",
            "U Opcijama piše i koje se mrežne kartice mere. | Options also show which network cards are measured.",
        ]),
        new("ZAŠTO SE BROJ RAZLIKUJE OD PROVAJDEROVOG | WHY THE NUMBER DIFFERS FROM THE PROVIDER'S",
        [
            "Broji se sav saobraćaj kroz karticu, pa i onaj u kućnoj mreži (npr. kopiranje na drugi računar), koji provajder ne računa. | All traffic through the card is counted, also traffic inside your home network (e.g. copying to another computer), which the provider does not count.",
            "Ne broji se saobraćaj drugih uređaja na istoj mreži: telefona, televizora, drugih računara. | Traffic of other devices on the same network is not counted: phones, TVs, other computers.",
            "Ne broji se ništa dok je program ugašen, dok računar ne radi i dok je uključena pauza. | Nothing is counted while the program is closed, while the computer is off or while pause is on.",
            "Virtuelni adapteri (VirtualBox, VMware, Hyper-V, WSL, Bluetooth) se ne broje, da se isti saobraćaj ne bi sabrao dva puta. | Virtual adapters (VirtualBox, VMware, Hyper-V, WSL, Bluetooth) are not counted, so the same traffic is not added twice.",
        ]),
        new("PODACI | DATA",
        [
            "Za novu verziju dovoljno je pokrenuti novi Setup: on zatvori program koji radi, sačeka da upiše poslednji minut i zameni ga. | For a new version just run the new Setup: it closes the running program, waits until it has written the last minute, and replaces it.",
            "Instalacija (Setup) stavlja program u %LOCALAPPDATA%\\Programs\\BronxSoft Netmetar, bez prava administratora, sa prečicom na radnoj površini i u Start meniju. Uklanja se iz Windows podešavanja (Aplikacije); istorija i podešavanja tada ostaju. | The installer (Setup) puts the program into %LOCALAPPDATA%\\Programs\\BronxSoft Netmetar, without administrator rights, with a shortcut on the desktop and in the Start menu. It is removed in Windows Settings (Apps); the history and settings stay.",
            "Istorija i podešavanja su u folderu koji otvara dugme Otvori folder u Opcijama. Ne briši taj folder ako želiš da sačuvaš istoriju. | The history and settings are in the folder opened by the Open folder button in Options. Do not delete that folder if you want to keep the history.",
            "U bazu se upisuje jednom u minuti, da disk ne radi bez potrebe, i još jednom pri izlasku ili gašenju Windowsa. | The database is written once a minute, so the disk is not used needlessly, and once more on exit or when Windows shuts down.",
            "Podaci po minutu stariji od 90 dana sažimaju se u dnevne zbirove, da baza ostane mala. Dnevni zbirovi ostaju. | Per-minute data older than 90 days is folded into daily totals, so the database stays small. The daily totals remain.",
            "Izvezi period u CSV (meni ikonice): fajl sa svakim danom perioda, zbirom, prosekom i projekcijom, za Excel. | Export the period to CSV (icon menu): a file with every day of the period, the total, the average and the projection, for Excel.",
        ]),
        new("TASTERI I PROZOR | KEYS AND WINDOW",
        [
            "F1 otvara ovu pomoć. Esc vraća živi prikaz i zatvara ovaj prozor. | F1 opens this help. Esc returns to the live display and closes this window.",
            "Tasteri D, N i M otvaraju istoriju dana, nedelja i meseci (M drugi put dane u periodu), a Space uključuje i isključuje pauzu - isto kao dugmad ispod ekrana. U tabelama strelice gore i dole pomeraju listu. | D, N and M open the days, weeks and months history (M again the days of the period) and Space turns pause on and off - the same as the buttons under the display. In the tables the up and down arrows scroll.",
            "P otvara PREKIDE, a T u istoriji prebacuje na programe koji su najviše potrošili. | P opens OUTAGES, and T in the history switches to the programs that used the most.",
            "Prozor se pomera prevlačenjem zaglavlja, a veličina prevlačenjem ivice; odnos strana se zadržava. Najmanje 700 piksela širine, najviše dvostruka veličina dizajna ili koliko stane na ekran. Mesto i veličina se pamte; ako se promeni raspored ekrana, prozor se sam ugura u vidljivi deo. | The window is moved by dragging its header and resized by dragging an edge; the proportions are kept. At least 700 pixels wide, at most twice the design size or what fits the screen. Its place and size are remembered; if the screens change, the window is pushed back into view.",
            "Ctrl i točkić miša menjaju veličinu u koracima: 50, 75, 100, 125, 150 i 200 procenata. Dupli klik na zaglavlje prebacuje 100 procenata i ceo ekran, a Ctrl+0 vraća na 100. | Ctrl and the mouse wheel step the size: 50, 75, 100, 125, 150 and 200 percent. A double click on the header switches between 100 percent and the whole screen, and Ctrl+0 returns to 100.",
            "Klik na natpis sa stanjem u zaglavlju (npr. ● MERI) otvara Opcije. | A click on the status text in the header (e.g. ● METERING) opens Options.",
        ]),
    ];
}
