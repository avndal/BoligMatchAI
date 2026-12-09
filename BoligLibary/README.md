# BoligLibary

`BoligLibary` er et .NET 8 class library til **BoligMatch** med:

- **Scraping** af boligdata fra boligsiden.dk via Microsoft Playwright (`BoligLibary.Scraping`)
- **Database** helpers (EF Core context + SQL helper) (`BoligLibary.Database`)
- **Bruger & login** (Argon2 password hashing + repository) (`BoligLibary`)
- **Chatbot**-service til chat completions API (`BoligLibary.Chatbot`)

## Struktur

- Kode ligger i `BoligLibary/` (`BoligLibary/BoligLibary.csproj`)

## Krav

- .NET SDK 8 (`net8.0`)
- Playwright browser-installation (Chromium anbefales)
- (Valgfrit) SQL Server hvis du bruger database-delen

## Installation

Hvis projektet ikke er udgivet som NuGet-pakke endnu, så brug en project reference:

```bash
dotnet add <din-app>.csproj reference ./BoligLibary/BoligLibary.csproj
```

## Playwright (første gang)

Efter `dotnet build` ligger Playwright-install scriptet i output-mappen:

```bash
dotnet build
pwsh ./BoligLibary/bin/Debug/net8.0/playwright.ps1 install chromium
```

Bruger du `Release`, så skift til `./BoligLibary/bin/Release/net8.0/...`.

## Scraping (Boligsiden)

Primære entrypoints:

- `BoligsidenScraper.CreateAsync(...)` (`BoligLibary/Scraping/BoligsidenScraper.cs`)
- `ScrapeSearchResultsAsync(PropertySearchFilters)` (`BoligLibary/Scraping/PropertySearchFilters.cs`)
- `ScrapePropertyDetailsAsync(url)`

Eksempel:

```csharp
using BoligLibary.Scraping;
using System.Text.Json;

await using var scraper = await BoligsidenScraper.CreateAsync(new BoligsidenScraperOptions { Headless = true });

var filters = new PropertySearchFilters
{
    Location = "Aarhus",
    MinPrice = 1_500_000,
    MaxPrice = 4_500_000,
    MinSize = 70
};

var result = await scraper.ScrapeSearchResultsAsync(filters);
var json = JsonSerializer.Serialize(result.Listings);
```

Scrape et enkelt opslag:

```csharp
using BoligLibary.Scraping;

await using var scraper = await BoligsidenScraper.CreateAsync(new BoligsidenScraperOptions { Headless = true });
var details = await scraper.ScrapePropertyDetailsAsync("https://www.boligsiden.dk/...");
```

Hvis du allerede har en søge-URL (fx genereret via `BuildSearchUrl(...)`), kan du også kalde:
`ScrapeSearchResultsAsync(string searchUrl)`.

### Konfiguration og selectors

Hvis boligsiden.dk ændrer markup, kan du justere selectors via `BoligsidenScraperOptions.Selectors`
(`BoligLibary/Scraping/BoligsidenScraperOptions.cs`).

Caching er slået til som standard (se `EnableCaching`, `CacheDirectory`, `CacheDuration`, osv.).
Scraperen antager danske talformater og normaliserer fx `1.295.000 kr.`.

### Blokering (Cloudflare)

Hvis scraping bliver blokeret kan der kastes en `ScrapingBlockedException`
(`BoligLibary/Scraping/ScrapingBlockedException.cs`). Ved lokal udvikling kan du køre med `Headless = false`
og lade `AllowInteractiveChallengeSolve = true`, så du manuelt kan løse en challenge.

## Runtime options (fx API)

Til at styre scraper-konfiguration ved runtime kan du bruge:

- `IBoligsidenScraperOptionsStore` (`BoligLibary/Scraping/IBoligsidenScraperOptionsStore.cs`)
- `InMemoryBoligsidenScraperOptionsStore` (`BoligLibary/Scraping/InMemoryBoligsidenScraperOptionsStore.cs`)
- `BoligsidenScraperOptionsDto` til API/frontend (`BoligLibary/Scraping/BoligsidenScraperOptionsDto.cs`)

## Database og brugere

- EF Core context: `BoligMatchDbContext` (`BoligLibary/Database/BoligMatchDbContext.cs`)
- Repository: `UserRepository` (`BoligLibary/UserRepository.cs`)
- Login: `AuthenticateUser` + `PasswordHasher` (`BoligLibary/AuthenticateUser.cs`)

Password hashing (Argon2) eksempel:

```csharp
using BoligLibary;

var passwordHash = PasswordHasher.HashPassword("DitPassword123");
```

## Chatbot

`ChatbotService` (`BoligLibary/Chatbot/ChatbotService.cs`) forventer en `HttpClient` med:

- `BaseAddress` sat til OpenAI API (fx `https://api.openai.com`)
- `Authorization: Bearer <API_KEY>`

Bemærk: gem aldrig nøgler i kode eller repo – brug environment variables eller secret storage.

