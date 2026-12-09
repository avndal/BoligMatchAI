# BoligMatchAI

BoligMatchAI er en fullstack-studieprototype udviklet som afsluttende projekt på datamatikeruddannelsen ved Zealand Erhvervsakademi. Formålet er at gøre boligsøgning mere overskuelig ved at kombinere boligannoncer, søgefiltre og en kontekstbaseret AI-assistent, der kan forklare boligøkonomi og foreslå relevante boliger. Assistentens svar er vejledende, ikke finansiel eller juridisk rådgivning.

## Funktionalitet

- Boligsøgning med filtrering og visning af boligoplysninger.
- Indsamling af boligdata fra Boligsiden med Playwright, konfigurerbare selectors og caching.
- Lagring af boligdata i SQL Server med håndtering af dubletter.
- AI-chat med OpenAI Chat Completions API og kontekst fra applikationen.
- Oprettelse af brugere, login, profil og Argon2id-passwordhashing.
- Konfiguration af scraper via frontend og REST API.

## Arkitektur og teknologier

```text
BoligMatchFrontend (React, Vite, JavaScript, React Query)
                         |
                     REST / JSON
                         |
BoligAPI (ASP.NET Core, .NET 8, Swagger)
                         |
BoligLibary (C# class library)
         |               |                |
     Playwright      EF Core / SQL     OpenAI API
```

| Komponent | Ansvar |
| --- | --- |
| [BoligMatchFrontend](BoligMatchFrontend/) | Brugergrænseflade, søgning, chat, profil og API-integration |
| [BoligAPI](BoligAPI/) | REST-endpoints, dependency injection og konfiguration |
| [BoligLibary](BoligLibary/) | Scraping, repositories, datamodel, passwordhashing og chatbot-service |

## Mine bidrag – Rasmus Avndal Hansen

Jeg arbejdede på tværs af frontend og backend med særligt fokus på AI-chatbotten, webscraperen og brugergrænsefladen. Som Scrum Master bidrog jeg også til koordinering af udviklingsprocessen og samarbejdet på tværs af teamet. Det, jeg især er glad for, er at have været med til at integrere de forskellige teknologier i én sammenhængende løsning, der adresserer en konkret problemstilling.

Projektet blev udviklet i fællesskab af Tan Ti Khuu, Rasmus Avndal Hansen, Silas Stilling-Jørgensen og Zimon Thais Jacobsen. Denne samlede kopi er en porteføljepræsentation af gruppeprojektet, ikke et individuelt udviklet projekt.

## Lokal opsætning

Krav: .NET 8 SDK, Node.js 22.12+ (eller kompatibel nyere version), npm og en lokal SQL Server til testdata. En OpenAI API-nøgle er nødvendig for chatbotten. Kør kun med syntetiske testdata.

Fra repository-roden, i PowerShell:

```powershell
dotnet build ./BoligAPI/BoligAPI/BoligAPI.csproj
dotnet dev-certs https --trust
pwsh ./BoligAPI/BoligAPI/bin/Debug/net8.0/playwright.ps1 install chromium
```

Sæt miljøvariabler i samme terminal med egne lokale værdier (commit aldrig hemmeligheder):

```powershell
$env:ConnectionStrings__DefaultConnection = '<local SQL Server connection string>'
$env:OPENAI_API_KEY = '<your API key>'
```

Med EF Core CLI 8.x installeret kan den medfølgende migration anvendes på en tom testdatabase:

```powershell
dotnet ef database update --project ./BoligAPI/BoligAPI/BoligAPI.csproj --startup-project ./BoligAPI/BoligAPI/BoligAPI.csproj
dotnet run --project ./BoligAPI/BoligAPI/BoligAPI.csproj --launch-profile https
```

Swagger: https://localhost:7083/swagger

I en anden terminal:

```powershell
cd BoligMatchFrontend
npm ci
npm run dev
```

Åbn den lokale URL, som Vite viser. Frontend forventer som standard API'et på `https://localhost:7083`. Se komponenternes egne README-filer for flere detaljer. Tredjepartsscraping afhænger af adgang, markup og kildeejers vilkår; brug kun datakilder, du har tilladelse til at anvende.

## Status og videreudvikling

Dette er en studieprototype til lokal demonstration, ikke en produktionsklar tjeneste. Før deployment skal der blandt andet implementeres server-side sessions/tokenvalidering og autorisation, afgrænsede bruger-DTO'er uden passwordhashes, dataminimering i AI-konteksten, rate limiting, restriktiv CORS og yderligere automatiserede tests. Anvend ikke virkelige brugerdata, og eksponer ikke API'et offentligt.

## Om denne kopi

De tre projekter er samlet fra ZIP-eksporter af de oprindelige repositories. Den oprindelige Git-historik følger ikke med. Ved samlingen er den lokale DLL-reference erstattet med en project reference, og logning af API-nøglens præfiks er fjernet. Der er tilføjet fælles dokumentation og gitignore; øvrig applikationskode er bevaret. Opsætningen er ikke verificeret ved en komplet build eller integrationstest.
