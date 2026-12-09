# BoligMatchFrontend

Frontend til BoligMatch AI bygget med React + Vite.

## Funktioner

- Boligsøgning med lokale filtre
- AI-chat (inkl. kontekst fra React Query og browser storage)
- Login, opret bruger og profil
- Admin-side til Boligsiden-scraper indstillinger

## Krav

- Node.js 18+ (anbefalet 20+)
- npm

## Kom i gang

```bash
npm install
npm run dev
```

Åbn den URL som Vite udskriver (typisk `http://localhost:5173`).

## Scripts

- `npm run dev` - start udviklingsserver
- `npm run build` - build til `dist/`
- `npm run preview` - kør build lokalt
- `npm run lint` - kør ESLint

## Backend (lokalt)

Frontend kalder som udgangspunkt en backend på `https://localhost:7083`.

- API-endpoints og base-URL: `src/constants/api.js`
- Auth-state i browseren: `src/utils/auth.js`

## Projektstruktur

- `src/pages/` - routes/pages
- `src/components/` - UI-komponenter
- `src/api/` - API-kald
- `src/utils/` - helpers og formatering

