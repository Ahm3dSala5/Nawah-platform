# FinalQ

[![build](https://github.com/Ahm3dSala5/Nawah-platform/actions/workflows/build.yml/badge.svg)](https://github.com/Ahm3dSala5/Nawah-platform/actions/workflows/build.yml)

AI study platform for university students in Egypt. Upload a lecture, and FinalQ splits it into slides,
explains them and generates questions under each one. You can also build a timed exam from several
lectures, or from everything you uploaded during the year. It does not sell or host courses.

## Features

- Lecture upload (PDF, PPTX, DOCX, TXT, images), folders, search and favourites
- AI questions per slide: multiple choice, true/false, fill the blank, short answer and essay
- Slide explanations and highlights, practice, timed exams and weak-concept review
- Flashcards, notes, study planner, analytics, study groups and an AI assistant
- Accounts with a 6-digit email code, Continue with Google, university and faculty selection
- Free and Pro plans (400 EGP a month, payments approved manually)
- Arabic and English interface, light and dark themes

## Architecture

Clean Architecture on .NET 9. Dependencies point inwards.

| Project | Contents |
|---|---|
| `FinalQ.Domain` | Entities and enums |
| `FinalQ.Application` | One folder per feature (service, DTOs, FluentValidation validators) and the abstractions they need |
| `FinalQ.Infrastructure` | EF Core with `IEntityTypeConfiguration` and seed data, security, storage, AI client, background jobs |
| `FinalQ.API` | Controllers, filters, middleware and the web interface in `wwwroot` |
| `mobile` | Reserved for the mobile app (empty for now) |

## Getting started

Requirements: the .NET 9 SDK, SQL Server (LocalDB is enough) and an Anthropic API key.

```bash
git clone https://github.com/Ahm3dSala5/Nawah-platform.git
cd Nawah-platform
dotnet user-secrets --project FinalQ.API set "Jwt:Key" "<random text, 32 characters or more>"
dotnet user-secrets --project FinalQ.API set "Ai:ApiKey" "<Anthropic API key>"
dotnet run --project FinalQ.API
```

Open the address printed in the console. In Development the database is created on first run if it
does not exist, and verification codes are written to the log while `Smtp:Host` is empty. With an
existing database, apply changes with EF Core migrations.

## Original file view
The lecture studio shows uploads as their authors made them, page by page. PDFs and images work out of the box. Every other type (PowerPoint, Word, OpenDocument, RTF, text) is converted on the server with [LibreOffice](https://www.libreoffice.org/download/), so install it on the machine that runs the API:

- Windows: install with the default path, nothing else to configure.
- Linux: `apt install libreoffice-writer libreoffice-impress`, plus the fonts your lecturers use.
- Any other location: set `Preview:LibreOfficePath` to the `soffice` executable.

Without it, PPTX, DOCX and TXT are shown as text only, and PPT, DOC, ODT, ODP and RTF uploads fail. Converted files are cached beside the upload and removed with it.

## Configuration

| Key | Purpose |
|---|---|
| `ConnectionStrings:Default` | SQL Server connection |
| `Jwt:Key` | Token signing key (required, keep it secret) |
| `Ai:ApiKey`, `Ai:Model` | AI provider |
| `App:BaseUrl` | Address used in email links |
| `App:GoogleClientId` | Shows the "Continue with Google" button when set |
| `Smtp:*` | Email delivery (keep the password in user-secrets) |
| `Subscription:*` | Price, payment instructions and plan limits |

Never put passwords or keys in `appsettings.json`; use user-secrets:

```bash
dotnet user-secrets --project FinalQ.API set "Smtp:Password" "<app password>"
```

### Continue with Google

1. In [Google Cloud Console](https://console.cloud.google.com/apis/credentials) create an OAuth client ID of type **Web application**.
2. Add the site's address to **Authorized JavaScript origins**, for example `http://localhost:5104` and `https://localhost:7208`.
3. Set the client ID: `dotnet user-secrets --project FinalQ.API set "App:GoogleClientId" "<client id>"`.

Google accounts are already verified, so they sign in without a code.

### Email verification

Registering with email and password sends a 6-digit code that lasts 10 minutes. A new one can be
requested after 60 seconds, and five wrong codes lock the account for 15 minutes.

### Support and social links

Set them in `FinalQ.API/wwwroot/js/site-config.js`. Empty values are not shown on the site.

To make a user an admin, set `IsAdmin = 1` on their row in the `User` table.

## Universities and faculties

The seed data lists Egypt's public, private, national, technological and international universities,
taken from the [accredited list published for 2026](https://gate.ahram.org.eg/News/5850253.aspx)
plus Al-Azhar and institutions established by agreement. Faculties are assigned by university type,
so they are **not verified per university**. Correct them in
`FinalQ.Infrastructure/Persistence/Seed/FacultySeed.cs`.

## Before production

Build Tailwind CSS instead of loading it from the CDN, and configure SMTP,
payment instructions and `App:BaseUrl`. Make `og:image` in `index.html` an absolute address.
