# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

Collini "GestioneInterventi": intervention/job management app. ASP.NET Core (net10.0) Web API + Angular 21 SPA (Kendo UI) served from the same host. Domain and UI language is Italian (Commesse = Jobs, Ordini = Orders, Preventivi = Quotations, Interventi = Activities).

No automated tests, no CI workflows exist.

## Commands

Backend (from repo root):
- Build: `dotnet build "src/Collini - GestioneInterventi.sln"`
- Run: `dotnet run --project src/Collini.GestioneInterventi.WebApi`
- EF migrations (Dal project holds migrations, WebApi is startup project):
  - `dotnet ef migrations add <Name> --project src/Collini.GestioneInterventi.Dal --startup-project src/Collini.GestioneInterventi.WebApi`
  - `dotnet ef database update --project src/Collini.GestioneInterventi.Dal --startup-project src/Collini.GestioneInterventi.WebApi`

Frontend (from `src/Collini.GestioneInterventi.WebApi/Collini`):
- `npm start` — `ng serve` on http://localhost:4200
- `npm run release` — production build into `../wwwroot`, which the WebApi serves (`UseDefaultFiles`/`UseStaticFiles`)
- `npm test` — Karma (no specs currently)
- `npm run kendo-license` / `npm run kendo-translate` — Kendo license activation (key in `%AppData%\Telerik\telerik-license.txt`, never commit it) / Italian translations. Missing translations fail the build: check both production and development

Config (`src/Collini.GestioneInterventi.WebApi/appsettings*.json`): `Collini` section (AllowCors, CorsOrigins, AttachmentsPath) is mandatory — startup throws if missing. `ConnectionStrings:Default` points to SQL Server.

## Architecture

Layered solution, dependencies flow Domain <- Dal <- Application <- WebApi; `Framework` holds cross-cutting abstractions (session, exceptions, password/token generators, `IColliniConfiguration`).

- **Domain**: entities in `Docs/` (Activity, Job, Order, Quotation, Note + attachments), `Registry/`, `Security/`. Base types: `BaseEntity`, `AuditedEntity`, `FullAuditedEntity`, `ISoftDelete`.
- **Dal**: EF Core. Generic `IRepository<TEntity>` / `Repository<TEntity>` over `IColliniDbContext`; entity configs in `Mappings/`; `Migrations/`. Connection string read in `DalConfiguration`.
- **Application**: one folder per feature (Activities, Customers, Jobs, Notes, Orders, Quotations, Security), each with `DTOs/`, `Services/` (interface + implementation in same file, e.g. `IOrderService`/`OrderService`), and an AutoMapper profile.
- **WebApi**: thin controllers (`api/[controller]`, `ColliniApiController` base). DI is chained in `WebApiConfiguration.AddWebApi`: `AddFramework<ColliniSession>` → `AddDal` → `AddApplication<AccessTokenProvider>` → `AddMappings`.

Cross-cutting behavior to know:
- AutoMapper config is validated at startup (`AssertConfigurationIsValid`): an incompletely mapped DTO/profile prevents the app from booting.
- Global exception handler (`WebApiConfiguration.HandleError`): `UnauthorizedException` → 401, `NotFoundException` → 404, `ColliniException` → 400 (text/plain message), anything else → 500. Services signal errors by throwing these.
- Auth: global `AuthorizeFilter` plus `RequireRole` / `RequireUser` attributes (`WebApi/Auth`); tokens from `AccessTokenProvider`.
- JSON uses Newtonsoft with `DateTimeOffset` parsing and a custom `DateTimeOffsetModelBinder`.

Frontend (`WebApi/Collini/src/app`): Angular 21 (NgModule, zone.js, template con `*ngIf`/`*ngFor`) + Kendo UI 21.4. Feature folders per entity (customers, jobs, orders, quotations, activities, calendar, notes…), with `*-modal` components for edit dialogs; HTTP access in `services/` (one per API area), plus `interceptors/` and `guards/`. The WebApi csproj excludes the `Collini\**` folder from .NET compilation.
