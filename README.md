# Voltige – tävlingsadministration

Webbapplikation för svenska voltigetävlingar. Den hanterar startlistor och protokoll och skapar
Excel- och PDF-filer till tävlingarna.

Det här dokumentet beskriver projektet `WebApplication1/VoltigeCore.csproj.
Den kan köras i en Linux-container med Docker eller direkt i Windows.

## Förutsättningar

- [Docker Desktop](https://www.docker.com/products/docker-desktop/) med WSL2 och Linux-containrar
- Visual Studio 2026 med arbetsbelastningen *ASP.NET and web development* (för debuggning)
- Valfritt: SQL Server Management Studio (SSMS) för att titta i databasen

### Katalogstruktur

Appen läser mallar och skriver filer utanför repot, så repot (`voltexc`) ska ligga i en
katalog som även innehåller `output/`:

```
VoltigeClosedXML/          <- monteras som /voltige i containern
├── output/                <- protokoll, utskriftsfiler och PDF:er hamnar här
└── voltexc/               <- det här repot
    ├── mallar/            <- Excel-mallar för protokollen
    ├── output/            <- startlistor och resultatfiler
    ├── db backup/         <- databasbackupen som läses in i SQL Server-containern
    ├── docker/            <- skript för återställning av databasen
    ├── docker-compose.yml
    └── WebApplication1/   <- själva applikationen
```

## Kom igång med Docker

### 1. Skapa `.env`

Kopiera `.env.example` till `.env` i `voltexc/` och byt lösenordet på **båda** raderna.
SQL Server kräver minst 8 tecken med versaler, gemener, siffror och specialtecken.

```powershell
Copy-Item .env.example .env
notepad .env
```

`.env` innehåller lösenord och checkas inte in.

> **Viktigt:** SQL Server läser `MSSQL_SA_PASSWORD` bara första gången databasen skapas.
> Bestäm lösenordet *innan* du kör `docker compose up` första gången. Om du byter lösenord i
> `.env` efteråt slår det inte igenom, och inloggningen misslyckas. Se
> [Byta lösenord](#byta-lösenord-i-efterhand).

### 2. Starta databasen

```powershell
docker compose up -d
```

Första gången återställs databasen automatiskt från `db backup/vaultingbackup`. Det tar några sekunder.
Kontrollera att det gick bra:

```powershell
docker compose logs db-init
```

Det ska sluta med `Klart.`. Nästa gång du startar ligger databasen kvar, och återställningen hoppas över.

### 3a. Debugga i Visual Studio

1. Öppna `WebApplication1/VoltigeCore.sln`.
2. Välj startprofilen **Container (Dockerfile)** i listan bredvid startknappen.
3. Tryck **F5**.

Första gången tar det några minuter eftersom imagen byggs, bland annat med LibreOffice.
Därefter startar appen i containern, webbläsaren öppnas och brytpunkter fungerar som vanligt.

Databasen måste vara igång (steg 2) innan du trycker F5, annars hittar appen inte nätverket
`voltige_default`.

### 3b. Köra utan Visual Studio

```powershell
docker compose --profile app up -d --build
```

Öppna http://localhost:8080. Stoppa med `docker compose --profile app down`.

## Köra direkt i Windows (utan Docker)

Profilerna `http` och `https` i Visual Studio kör appen direkt i Windows.
Då används inställningarna i `WebApplication1/appsettings.json`:

- `ConnectionStrings:VaultingDB` pekar på en lokal SQL Server Express (`localhost\SQLEXPRESS`).
- `AppSettings:BasePath` ska vara sökvägen till `VoltigeClosedXML\`.
- LibreOffice måste vara installerat för att skapa PDF:er.

Om du vill använda databasen i containern i stället, sätt connection string till
`Server=localhost,14333;Database=WebApplication1.Classes.VaultingContextProtokoll2019;User Id=sa;Password=<lösenordet>;TrustServerCertificate=True`,
till exempel med `dotnet user-secrets` så att lösenordet inte hamnar i repot.

## Inställningar

Inställningarna ligger i `appsettings.json` under `AppSettings`. De kan skrivas över med
miljövariabler, till exempel `AppSettings__ContestId`.

| Inställning | Betydelse |
|---|---|
| `ContestId` | Vilken tävling som läses in |
| `Trahasttavling` | `True` för trähästtävling |
| `HorsePointTraHastTavling` | Fast hästpoäng vid trähästtävling |
| `BasePath` | Rotkatalogen `VoltigeClosedXML`. I containern är den `/voltige/` |
| `LibreOfficePath` | Sökväg till `soffice`. Lämna tom för att leta automatiskt |

Tävlingsdata cachas i minnet. Startsidan läser om från databasen, men vid större ändringar är
det säkrast att starta om appen.

## Databasen

| | |
|---|---|
| Server från Windows (SSMS) | `localhost,14333` |
| Server från appen i containern | `db,1433` |
| Användare | `sa` (lösenord i `.env`) |
| Databas | `WebApplication1.Classes.VaultingContextProtokoll2019` |

### Läsa in en ny backup

Backupen måste komma från SQL Server 2025 eller äldre. Så här gör du en ny från din lokala SQLEXPRESS:

```powershell
sqlcmd -S "localhost\SQLEXPRESS" -E -Q "BACKUP DATABASE [WebApplication1.Classes.VaultingContextProtokoll2019] TO DISK = N'C:\Temp\vaultingbackup' WITH INIT, COPY_ONLY"
Copy-Item C:\Temp\vaultingbackup "db backup\vaultingbackup" -Force
```

SQL Server-tjänsten måste kunna skriva till `C:\Temp`. Kopiera sedan filen till `db backup\`.

Ta bort den gamla databasen i containern och läs in den nya:

```powershell
docker compose down -v
docker compose up -d
```

**Obs!** `down -v` raderar allt som har ändrats i containerns databas sedan den lästes in.

### Byta lösenord i efterhand

Databasen behåller lösenordet den skapades med, oavsett vad som står i `.env`.

**Om du vill behålla datan:** byt lösenordet i databasen innan du ändrar `.env`. Öppna ett skal i
databascontainern och kör `sqlcmd` där, med ditt nya lösenord i stället för `NyttLosen!123`:

```powershell
docker compose exec db bash
```

```bash
set +H   # annars tolkar bash ! i lösenordet som ett historikkommando
/opt/mssql-tools18/bin/sqlcmd -C -S localhost -U sa -P "$MSSQL_SA_PASSWORD" -Q "ALTER LOGIN sa WITH PASSWORD = N'NyttLosen!123'"
exit
```

Uppdatera sedan båda raderna i `.env` och starta om databascontainern med `docker compose up -d`.

Har du redan ändrat `.env`? Kommandot fungerar ändå, så länge databascontainern inte har startats om
sedan dess, eftersom den fortfarande har det gamla lösenordet i sin miljö.

**Om datan inte spelar någon roll:** `docker compose down -v` följt av `docker compose up -d`
skapar databasen på nytt från backupen, med lösenordet som står i `.env`.

## PDF och utskrift

- **Skapa pdf:er** konverterar protokollen till PDF med LibreOffice och slår ihop dem per klass i
  `output/utskrift_<datum>/printPdf/`. I containern monteras Windows egna typsnitt in
  (`C:\Windows\Fonts`), så att PDF:erna ser ut som i Excel.
- **Skapa fil för att skapa pdf:er för utskrift** ger en bat-fil per tävlingsdag att ladda ner.
  Bat-filen körs på din Windows-dator, inte i containern. Den anropar
  `..\..\printSheets\printSheets.exe` med relativa sökvägar, så den måste flyttas till samma
  plats som tidigare innan den körs.

## Vanliga problem

| Problem | Lösning |
|---|---|
| `network voltige_default not found` vid F5 | Starta databasen: `docker compose up -d` |
| *Login failed for user 'sa'* fast `.env` ser rätt ut | Lösenordet har ändrats i `.env` efter att databasen skapades. Se [Byta lösenord](#byta-lösenord-i-efterhand) |
| Appen får inte kontakt med databasen | Kontrollera att lösenordet är detsamma på båda raderna i `.env`. Se `docker compose logs db` |
| `db-init` misslyckas med *database version ... is incompatible* | Backupen kommer från en nyare SQL Server än den i `docker-compose.yml` |
| En mall hittas inte i containern | Linux skiljer på stora och små bokstäver. Filnamnet i databasen måste stämma exakt med filen i `mallar/` |
| `docker compose exec` i Git Bash ger konstiga sökvägar | Lägg till `MSYS_NO_PATHCONV=1` före kommandot, eller använd PowerShell |
| Ändringar i `.env` eller `Dockerfile` slår inte igenom | Visual Studio: *Build → Rebuild*. Compose: `docker compose --profile app up -d --build` |
