# BoligAPI

ASP.NET Core (.NET 8) Web API til boligsøgning via scraping (Boligsiden), brugerhåndtering og chatbot.

## Krav

- .NET SDK 8
- Adgang til SQL Server (til `ConnectionStrings:DefaultConnection`)
- OpenAI API-nøgle (kun nødvendig for chatbot-endpointet)
- Playwright-browsere (kun nødvendig for scraping)

## Kom i gang

1. Byg afhængigheden `BoligLibary` (projektet refererer pt. til en lokal DLL):
   - `dotnet build ..\BoligLibary\BoligLibary\BoligLibary.csproj`
2. (Valgfrit) Installer Playwright-browsere:
   - `dotnet build .\BoligAPI\BoligAPI.csproj`
   - `pwsh .\BoligAPI\bin\Debug\net8.0\playwright.ps1 install`
3. Sæt konfiguration (se næste afsnit).
4. Kør API'et:
   - `dotnet run --project .\BoligAPI\BoligAPI.csproj --launch-profile https`
   - Swagger: `https://localhost:7083/swagger`

## Konfiguration

- Database: `ConnectionStrings:DefaultConnection`
- Chatbot: `OpenAI:ApiKey` (eller miljøvariablen `OPENAI_API_KEY`)
- Scraper (valgfrit): `BoligsidenScraper` (kan også ændres runtime via endpointet nedenfor)

Tip: `appsettings.Development.json` er ignoreret af git, så læg lokale secrets der eller brug user-secrets/miljøvariabler.

## Endpoints (udvalg)

- `GET /api/properties/search?location=...&minPrice=...&maxPrice=...`
- `GET /api/properties/detail?url=...`
- `GET /api/scraping/boligsiden/options`
- `PUT /api/scraping/boligsiden/options`
- `POST /api/scraping/boligsiden/options/reset`
- `POST /api/Chatbot/ask` body: `{ "userMessage": "...", "context": "..." }`
- `POST /api/Login/login` body: `{ "username": "...", "password": "..." }`
- `POST /api/Users` (opret bruger)
- `GET /api/Users` (hent alle brugere)
- `GET /api/Users/{id}` (hent bruger)
- `PUT /api/Users/{id}` (opdater bruger)

Se også `BoligAPI/BoligAPI.http` for eksempler på requests.
