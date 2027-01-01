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
- Accounts with email confirmation, Google sign-in, university and faculty selection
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

Open the address printed in the console. In Development the database is created on first run, and
confirmation links are written to the log while `Smtp:Host` is empty. The database is not upgraded
automatically: after pulling a change to the model or seed data, delete it and run again.

## Configuration

| Key | Purpose |
|---|---|
| `ConnectionStrings:Default` | SQL Server connection |
| `Jwt:Key` | Token signing key (required, keep it secret) |
| `Ai:ApiKey`, `Ai:Model` | AI provider |
| `App:BaseUrl` | Address used in email links |
| `App:GoogleClientId` | Shows the Google button when set |
| `Smtp:*` | Email delivery |
| `Subscription:*` | Price, payment instructions and plan limits |

To make a user an admin, set `IsAdmin = 1` on their row in the `User` table.

## Universities and faculties

The seed data lists Egypt's public, private, national, technological and international universities,
taken from the [accredited list published for 2026](https://gate.ahram.org.eg/News/5850253.aspx)
plus Al-Azhar and institutions established by agreement. Faculties are assigned by university type,
so they are **not verified per university**. Correct them in
`FinalQ.Infrastructure/Persistence/Seed/FacultySeed.cs`.

## Before production

Add EF Core migrations, build Tailwind CSS instead of loading it from the CDN, and configure SMTP,
payment instructions and `App:BaseUrl`.
