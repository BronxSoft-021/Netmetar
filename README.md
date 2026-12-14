# BronxSoft Netmetar

**[English](#english) · [Srpski](#srpski)**

![BronxSoft Netmetar](docs/slike/en/live.png)

---

## English

A simple internet traffic meter for Windows in the look of an old LCD display, without a pile of options.
The program speaks English and Serbian (Options → Language).

**Version 1.0** - the number is `1.0.Y.Z.MMDD.YYYY`: Y counts every new thing since the start, Z every
refinement and fix, and the release date comes last. The full list is in the program (ABOUT → WHAT'S NEW) and in
[CHANGELOG.md](CHANGELOG.md).

### Features

- **Live speed**: download and upload once a second, a graph of the last 30 seconds and today's top speed
  (KB/s, MB/s or Mbit/s). The header shows the link speed and how much of the link is used; on Wi-Fi also the
  signal strength and the network name.
- **Totals**: today, this week and the billing month with a reset day you choose, a projection to the end of the
  period and a **monthly limit** (a bar that turns orange from 80 % and red over the limit).
- **History** by days, weeks and billing periods, export to CSV for Excel and **"who ate the internet"**: the
  programs that used the most today, this week or in the period.
- **Programs online** with icons, time online today, ports and connections.
- **Watch** keeps an eye on a program that must stay online (e.g. a broadcasting program): it tells you when it
  loses its connection and when it is connected but sends less than it should (**SILENT**, a stream without sound).
- **Outages**: internet drops (Windows is asked, the program sends nothing), outages of watched programs and link
  changes (cable pulled out, 1 Gbit dropping to 100 Mbit), all for the last 30 days.
- **Exact traffic per program** through a small helper (`BronxSoft Netmetar Merac.exe`; it asks for administrator
  rights once and is turned on in Options).
- **Mini display** above the clock (see-through, third field of your choice), a tray icon and start with Windows.
- **Help** in the program itself: the HELP button or F1 explains every part and why it works the way it does.

The program sends nothing to the internet; it only measures the traffic on this computer.

| Programs online | Outages and link changes |
|---|---|
| ![Programs online](docs/slike/en/programs.png) | ![Outages](docs/slike/en/outages.png) |
| **Days of the billing period**, with the projection | **Who ate the internet** (T key in the history) |
| ![History](docs/slike/en/history.png) | ![Who ate the internet](docs/slike/en/who-ate.png) |
| **Help** (HELP button or F1) | **About** with the list of changes |
| ![Help](docs/slike/en/help.png) | ![About](docs/slike/en/about.png) |

**Mini display** above the clock:

![Mini display](docs/slike/en/mini.png)

Rest the mouse on it and a **card** shows the programs online now, today, the billing month and the pace - whether the monthly limit will hold:

![Card above the mini display](docs/slike/en/card.png)

### Installation

1. Download **`BronxSoft-Netmetar-Setup-….exe`** from the [Releases](../../releases) page and run it.
2. The Setup needs no administrator rights and no .NET: it carries everything. The program goes to
   `%LOCALAPPDATA%\Programs\BronxSoft Netmetar`, with a shortcut on the desktop and in the Start menu.
   It is not code-signed, so Windows SmartScreen may ask on the first run ("More info" → "Run anyway").
3. In **Options** (the OPTIONS button) set the reset day of the billing month, the monthly limit and the language.
   Start with Windows is on by default.
4. For traffic per program turn on **Exact traffic per program**: Windows asks for administrator rights once,
   after that the helper starts by itself.

- To update, just run the new Setup: it closes the running program (no data is lost) and replaces it.
- Uninstall it in Windows Settings (Apps). The history and settings stay in `%APPDATA%\BronxSoft Netmetar\`.
- Without installing: the zip `BronxSoft-Netmetar-…-win-x64.zip` is small (about 0.5 MB) but needs the
  [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0); unzip it and run `BronxSoft Netmetar.exe`.
- Windows 10 or 11, 64-bit.

### Building from source

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download). The program uses no extra packages.

```bat
dotnet build Netmetar.csproj
```

`Napravi exe.bat` builds `dist\BronxSoft Netmetar.exe` and the helper `dist\BronxSoft Netmetar Merac.exe`
(project in the `Merac/` folder), and `Napravi instalaciju.bat` builds the Setup (needs
[Inno Setup](https://jrsoftware.org/isinfo.php) 7). Names in the code are in Serbian.

### License

Netmetar's own code is licensed under **MIT** (see [LICENSE](LICENSE)). The DSEG and Rajdhani fonts are under
the SIL Open Font License 1.1; the list is in [Licence.txt](Licence.txt).

### Author

**BronxSoft**, Novi Sad. The program is free and has no ads.

---

## Srpski

![BronxSoft Netmetar](docs/slike/sr/live.png)

Jednostavan merač internet saobraćaja za Windows, u izgledu starog LCD displeja, bez gomile opcija.
Program je na engleskom i srpskom (Opcije → Jezik).

**Verzija 1.0** - broj je `1.0.Y.Z.MMDD.GGGG`: Y je broj svih novih stvari od početka, Z broj svih dorada i
ispravki, a na kraju je datum izdanja. Ceo spisak je u programu (O PROGRAMU → ŠTA JE NOVO) i u
[CHANGELOG.md](CHANGELOG.md).

### Šta radi

- **Brzina uživo**: preuzimanje i slanje jednom u sekundi, grafikon poslednjih 30 sekundi i najveća brzina danas
  (KB/s, MB/s ili Mbit/s). U zaglavlju su brzina linka i koliko je veze iskorišćeno; na Wi-Fi-ju i jačina
  signala i ime mreže.
- **Zbirovi**: danas, ova nedelja i obračunski mesec sa danom resetovanja koji biraš sam, projekcijom do kraja
  perioda i **mesečnim limitom** (traka koja postaje narandžasta od 80 % i crvena preko limita).
- **Istorija** po danima, nedeljama i obračunskim periodima, izvoz u CSV za Excel i **„ko je pojeo internet“**:
  programi koji su najviše potrošili danas, ove nedelje ili u periodu.
- **Programi na internetu** sa ikonicama, vremenom na mreži danas, portovima i vezama.
- **Čuvar** pazi na program koji mora da ostane na vezi (npr. program za emitovanje): javlja kad izgubi vezu i
  kad je povezan, a šalje manje nego što treba (**TIHO**, stream bez zvuka).
- **Prekidi**: padovi interneta (pita se Windows, program ništa ne šalje), prekidi programa pod Čuvarom i promene
  veze (izvučen kabl, pad sa 1 Gbit na 100 Mbit), sve za poslednjih 30 dana.
- **Tačna potrošnja po programu** preko pomoćnog programa (`BronxSoft Netmetar Merac.exe`; traži administratorska
  prava jednom, uključuje se u Opcijama).
- **Mini prikaz** iznad sata (providan, treće polje po izboru), ikonica pored sata i pokretanje sa Windowsom.
- **Pomoć** u samom programu: dugme POMOĆ ili F1 objašnjava svaki deo i zašto radi tako kako radi.

Program ne šalje ništa na internet; samo meri saobraćaj na ovom računaru.

| Programi na internetu | Prekidi i promene veze |
|---|---|
| ![Programi](docs/slike/sr/programs.png) | ![Prekidi](docs/slike/sr/outages.png) |
| **Dani obračunskog perioda**, sa projekcijom | **Ko je pojeo internet** (taster T u istoriji) |
| ![Istorija](docs/slike/sr/history.png) | ![Ko je pojeo internet](docs/slike/sr/who-ate.png) |
| **Pomoć** (dugme POMOĆ ili F1) | **O programu** sa spiskom izmena |
| ![Pomoć](docs/slike/sr/help.png) | ![O programu](docs/slike/sr/about.png) |

**Mini prikaz** iznad sata:

![Mini prikaz](docs/slike/sr/mini.png)

Kad miš zastane na njemu, **kartica** pokaže programe koji su sada na internetu, danas, obračunski mesec i tempo - da li će mesečni limit držati:

![Kartica iznad mini prikaza](docs/slike/sr/card.png)

### Instalacija

1. Na strani [Releases](../../releases) preuzmi **`BronxSoft-Netmetar-Setup-….exe`** i pokreni ga.
2. Setup ne traži administratora i ne treba mu .NET: sve nosi sa sobom. Program ide u
   `%LOCALAPPDATA%\Programs\BronxSoft Netmetar`, sa prečicom na radnoj površini i u Start meniju.
   Pošto nije digitalno potpisan, Windows SmartScreen pri prvom pokretanju može da pita
   („Više informacija“ → „Svejedno pokreni“).
3. U **Opcijama** (dugme OPCIJE) podesi dan resetovanja obračunskog meseca, mesečni limit i jezik.
   Pokretanje sa Windowsom je uključeno samo od sebe.
4. Za potrošnju po programu uključi **Tačna potrošnja po programu**: Windows jednom pita za administratorska
   prava, posle se pomoćni program pokreće sam.

- Za novu verziju samo pokreni novi Setup: zatvoriće program koji radi (bez gubitka podataka) i zameniti ga.
- Uklanja se iz Windows podešavanja (Aplikacije). Istorija i podešavanja ostaju u `%APPDATA%\BronxSoft Netmetar\`.
- Bez instalacije: zip `BronxSoft-Netmetar-…-win-x64.zip` je mali (oko 0,5 MB), ali traži
  [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0); raspakuj i pokreni `BronxSoft Netmetar.exe`.
- Windows 10 ili 11, 64-bitni.

### Pravljenje iz koda

Treba [.NET 10 SDK](https://dotnet.microsoft.com/download). Program ne koristi dodatne pakete.

```bat
dotnet build Netmetar.csproj
```

`Napravi exe.bat` pravi `dist\BronxSoft Netmetar.exe` i pomoćni `dist\BronxSoft Netmetar Merac.exe`
(projekat u folderu `Merac/`), a `Napravi instalaciju.bat` pravi Setup (treba
[Inno Setup](https://jrsoftware.org/isinfo.php) 7).

### Licenca

Kod Netmetra je pod licencom **MIT** (vidi [LICENSE](LICENSE)). Fontovi DSEG i Rajdhani su pod SIL Open Font
License 1.1; spisak je u [Licence.txt](Licence.txt).

### Autor

**BronxSoft**, Novi Sad. Program je besplatan i nema reklama.
