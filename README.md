<div align="center">

# Roshetta

**Smart online pharmacy and medication management**

An ASP.NET Core MVC (.NET 10) application that brings pharmacy shopping, personal medication plans with reminders, and a pharmacist-reviewed medication safety assistant into one place.

</div>

---

## Contents

1. [Overview](#overview)
2. [Screenshots](#screenshots)
3. [Project status](#project-status)
4. [Features](#features)
5. [Tech stack](#tech-stack)
6. [Architecture](#architecture)
7. [Repository layout](#repository-layout)
8. [Getting started](#getting-started)
9. [Configuration](#configuration)
10. [Database](#database)
11. [Demo data](#demo-data)
12. [Branches and pull requests](#branches-and-pull-requests)
13. [Team](#team)
14. [Known limitations](#known-limitations)
15. [License](#license)

---

## Overview

Roshetta (Arabic for *prescription*) is a single ASP.NET Core MVC solution that models the everyday pharmacy journey: browse and order medicines from a partner pharmacy, keep track of a personal medication plan with dose reminders and refill alerts, check drug interactions, and ask an assistant that answers from pharmacist-reviewed content when a reviewed document matches the question, and says plainly when it is answering from general knowledge instead.

The application is one solution with three projects, one shared `RoshettaDbContext`, 41 tables, 26 controllers and 78 Razor views.

- **Team:** six people, one module each, merged through pull requests.
- **Program:** DEPI (Digital Egypt Pioneers Initiative), Full Stack .NET track.
- **Language of the UI:** English, with Arabic medicine names and Arabic answers in the assistant.

## Screenshots

| Medicine catalogue | Medication plan |
|---|---|
| ![Medicine catalogue with search, filters and add to cart](docs/screenshots/01-catalogue.png) | ![Medication plan with daily doses marked taken or not taken](docs/screenshots/02-medication-plan.png) |

*Both screens are from the team's project presentation. The files live in `docs/screenshots/` next to this README, so the links resolve on GitHub.*

## Project status

| # | Module | Owner | Routes | State |
|---|---|---|---|---|
| 1a | Authentication and user management (account, profile, addresses, consent) | Malak Hossam | `/Account`, `/Profile`, `/Address`, `/Consent` | Merged |
| 1b | Roles, access and audit log (user administration, role changes, audit trail) | Fady Maged | `/UserAdmin`, `/AuditLog` | Merged |
| 2 | Medicine catalogue and medicine administration | Mahmoud Siam | `/Catalog`, `/MedicineAdmin`, `/ProductAdmin` | Merged |
| 3 | Cart, checkout and customer orders | David Salama | `/Cart`, `/Checkout`, `/Orders` | Cart merged; checkout and orders are on the `landing-page` branch, not merged yet |
| 4 | Pharmacy dashboard and inventory (dashboard, stock, pharmacist orders, medicine review) | Nourhan Gamal | `/PharmacyDashboard`, `/Inventory`, `/PharmacistOrders`, `/MedicineReview` | Merged |
| 5 | Medication plans and reminders (plans, schedules, doses, refill alerts, notifications) | Yahya Elwakeel | `/MedicationPlans`, `/MedicationSchedules`, `/DoseEvents`, `/RefillAlerts`, `/Notifications` | Merged; service registration still to be switched on in `Program.cs` |
| 6 | AI assistant and medication safety (assistant, interaction checker, knowledge base, safety flags) | Fady Maged | `/Assistant`, `/Interaction`, `/KnowledgeBase`, `/SafetyFlags` | Merged |

## Features

### Accounts, profile and consent

- Register, login and logout with cookie authentication. Passwords are hashed with ASP.NET Core `PasswordHasher<AppUser>`, never stored in plain text.
- Every new account gets the `Customer` role. Roles are written into the auth cookie as role claims, so `[Authorize]` and `IsInRole` work without another database round trip.
- Profile view and edit, saved delivery addresses with a default address, and consent records that can be granted and withdrawn.
- Routes: `/Account/Register`, `/Account/Login`, `/Account/Logout`, `/Profile`, `/Address`, `/Consent`.

### Catalogue

- Browse medicines with brand, pack size, price and stock per pharmacy; search in English and Arabic; a details page with intended use, side effects, warnings and prescription type.
- Administration screens for medicines and products (create, edit, delete) and stock and price editing per pharmacy.
- Product images are uploaded to `wwwroot/images/medicines/uploads/`, and a linker matches seeded product images by SKU or brand-name slug.
- Routes: `/Catalog`, `/Catalog/Search`, `/Catalog/Details/{id}`, `/MedicineAdmin`, `/ProductAdmin`, `/Inventory`.

### Cart

- Add to cart, change quantity, remove a line, clear the cart. The cart count is kept in sync in the sidebar and the top bar through `/Cart/Count`.
- Routes: `/Cart`, `/Cart/Add`, `/Cart/UpdateQuantity`, `/Cart/Remove`, `/Cart/Clear`.

### Checkout and orders

- The business layer and the data model are in place: `OrderService` (`PlaceOrderAsync`, `GetUserOrdersAsync`, `GetOrderDetailsAsync`, `GetOrderTrackingAsync`, `ReorderAsync`), `CheckoutDto`, `OrderSummaryDto`, `OrderDetailsDto`, `OrderTrackingDto`, and the `CUSTOMER_ORDER`, `ORDER_ITEM`, `PAYMENT`, `ORDER_STATUS_HISTORY` and `RX_UPLOAD` tables.
- The customer-facing controllers and views (`CheckoutController`, `OrdersController`, order history, order details, tracking) are on the `landing-page` branch and are not merged yet. Until they are, `/Checkout` and `/Orders` are not available on `main`.

### Pharmacy operations

- Dashboard with order, stock and review counters.
- Pharmacist order queue with prescription review: approve or reject an uploaded prescription, then move the order through its statuses.
- Medicine content review: a pharmacist approves or rejects the content of a medicine record before it is shown as approved.

### Medication plans and reminders

- Medication plans with plan items, schedules (times of day and weekdays), dose events that can be marked taken, skipped or snoozed, refill alerts, and an in-app notification list.
- Notifications are rows in the `NOTIFICATION` table, created when a schedule or a refill alert is set up, and read when the user opens `/Notifications`. There is no background scheduler and no email or push delivery.
- Services are registered by the `AddMedicationModule()` extension in `Roshetta.BLL/DependencyInjection/MedicationModule.cs`.

### Roles, access and audit log

- Three roles, `Admin`, `Pharmacist` and `Customer`, created on startup. Roles are written into the auth cookie as claims, so `[Authorize(Roles = ...)]` and `IsInRole` work without another database round trip.
- `/UserAdmin` (Admin only) shows the accounts with a counter per role, a name or email search, role tabs (Everyone, Customer, Pharmacist, Admin), a role selector on every account and a Deactivate action. Both actions are POST requests with an antiforgery token.
- Every role change and deactivation writes an `AUDIT_LOG` row (`User.RoleChange`, `User.Deactivate`) recording the actor, the entity type and id, and the time. `/AuditLog` lists the trail with a search box plus action and date filters, and `/AuditLog/Details/{id}` shows one entry with the account that made the change.
- An Admin sees two extra entries in the sidebar, `Users & Roles` and `Audit Log`, right under Profile, so the admin screens do not have to be typed as URLs. Other roles do not see them, and the controllers keep enforcing the `Admin` role on their own.
- A signed-in customer who opens `/UserAdmin` or `/AuditLog` is sent to `/Account/AccessDenied`.
- Routes: `/UserAdmin`, `/UserAdmin/ChangeRole`, `/UserAdmin/Deactivate`, `/AuditLog`, `/AuditLog/Details/{id}`.

### AI assistant and medication safety

- **Assistant:** answers are written by the Gemini API for every question, behind the safety screener. When a published, pharmacist-approved knowledge-base document matches the question, the model is given those excerpts and the answer carries numbered citations. When nothing matches, the model answers from general knowledge and the reply carries a one-line note that this is general information and not a substitute for a pharmacist. The model is set in configuration: the default is `gemini-3.5-flash-lite`, and `gemini-3.5-flash` gives longer answers a few seconds slower. The API key comes from an environment variable and is never committed. If the key is missing, the model call fails or the call times out, the assistant falls back to the reviewed template answer instead of failing the request. Every model answer is checked again after it arrives: an answer that would change a dose, give a diagnosis or handle an emergency is rejected and replaced by the reviewed template. The safety refusals (emergency, dose changes, pregnancy and breastfeeding, young children, prescription-only medicines, diagnosis requests) are always written by the rule-based screener, never by the model. English and Arabic (right to left) are supported, conversations are stored and can be reopened from the history page.
- **Interaction checker:** pick at least two medicines (from the active plan plus a searchable catalogue in English and Arabic) and get findings colour-coded by the highest severity (Minor, Moderate, Major, Contraindicated), each with effect, recommended action and source. Every check stores the ruleset version and a snapshot of the findings, so it can be audited later.
- **Safety screening:** a rule-based screener runs on every message in both languages and creates a pharmacist review flag for emergency symptoms, overdose or self-harm, dose changes, pregnancy and breastfeeding, young children, requests for prescription-only medicines, and diagnosis requests. Emergency messages get emergency guidance only.
- **Staff screens:** knowledge base (list, search, create, edit, publish; editing a published document returns it to Draft and cited text is locked) and the safety-flag review queue with full conversation context.
- Routes: `/Assistant`, `/Assistant/History`, `/Interaction/Check`, `/Interaction/Result/{id}`, `/Interaction/History`, `/KnowledgeBase`, `/SafetyFlags`.

## Tech stack

| Area | Choice |
|---|---|
| Language and runtime | C#, .NET 10 (`net10.0`) |
| Web framework | ASP.NET Core MVC with Razor views |
| Data access | Entity Framework Core 10.0.15 (SQL Server provider, InMemory provider for demos) |
| Authentication | ASP.NET Core cookie authentication, role claims, `PasswordHasher<AppUser>` |
| Frontend | Razor, Bootstrap 5.3.3 and Bootstrap Icons, jQuery with jQuery Validation (vendored in `wwwroot/lib`), Figtree and Grand Hotel fonts, custom theme in `wwwroot/css` |
| Solution | `Roshetta.slnx` with three projects |
| Tooling | Git, GitHub pull requests, Visual Studio or VS Code |

## Architecture

A classic three-layer solution over one shared database context. Business logic lives in services behind interfaces; controllers only handle requests and call services; entities, Fluent API configurations and the `DbContext` live in the data project.

```mermaid
flowchart LR
    PL["Roshetta.PL<br/>Controllers, Razor views, wwwroot, Program.cs"] --> BLL["Roshetta.BLL<br/>Services, DTOs, ViewModels, seeders"]
    BLL --> DAL["Rosetta.DAL<br/>Entities, configurations, DbContext, migrations"]
    DAL --> DB[("InMemory (default)<br/>or SQL Server")]
```

| Project | Responsibility |
|---|---|
| `Roshetta.PL` | Presentation layer: MVC controllers, Razor views, static assets, `Program.cs` (composition root and startup seeding), web-layer helpers in `Services/`. |
| `Roshetta.BLL` | Business layer: service interfaces and implementations, DTOs, view models, demo-data seeders, and DI extensions such as `AddSafetyModule()` and `AddMedicationModule()`. |
| `Rosetta.DAL` | Data layer: entities grouped by domain, Fluent API configurations, `RoshettaDbContext`, EF Core migrations. The project and namespace are spelled `Rosetta` (one *t*) and `Entites`; keep that spelling when adding files. |

Rules the team follows:

- Business logic in services, not in controllers or views.
- One feature branch per member, merged through a pull request, never pushed straight to `main`.
- Shared files (`Program.cs`, `RoshettaDbContext`, `_Layout.cshtml`, `site.css`) change only by agreement, and the change is described in the pull request.
- Not every action needs a view: `Add`, `Delete`, `Approve`, `MarkTaken` and similar are POST actions that redirect back.

## Repository layout

```text
Roshetta/
├─ Roshetta.PL/                     # Presentation layer
│  ├─ Controllers/                  # 22 MVC controllers and 2 shared base controllers
│  ├─ Views/                        # Razor views, one folder per controller, plus Shared/
│  ├─ Services/                     # CurrentUserService, SafetyAccess, product image storage
│  ├─ Models/                       # ErrorViewModel
│  ├─ wwwroot/                      # css/, js/, images/, lib/ (Bootstrap, jQuery)
│  ├─ appsettings.json              # Logging, connection string, ForceSqlServer
│  └─ Program.cs                    # Composition root, EnsureCreated and seeding
├─ Roshetta.BLL/                    # Business layer
│  ├─ Services/                     # Interfaces and implementations, Medication/, Safety/
│  ├─ Services/DataSeeder/          # DemoDataSeeder, PharmacyModuleSeeder
│  ├─ DTOs/                         # Auth, profile, address, cart, checkout, order, safety DTOs
│  ├─ ViewModels/                   # Medication module view models
│  └─ DependencyInjection/          # MedicationModule (AddMedicationModule)
├─ Rosetta.DAL/                     # Data layer
│  ├─ Entites/                      # Entities by domain: Core, Catalog, Cart, Order, Pharmacy, Plan, ...
│  ├─ Data/Configurations/          # Fluent API mappings
│  ├─ Data/Contexts/                # RoshettaDbContext (41 DbSets)
│  ├─ Data/Seed/                    # CatalogSeeder
│  └─ Migrations/                   # EF Core migrations
├─ docs/screenshots/                # README screenshots
├─ Scripts/                         # SQL helper scripts
├─ Directory.Build.props
├─ nuget.config
├─ Roshetta.slnx
├─ INTEGRATION.md                   # Integration notes for the safety module
└─ README.md
```

## Getting started

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download) (`dotnet --version` should print `10.x`)
- Git
- Optional: SQL Server (LocalDB, Express or full) if you want to run against a real database instead of the in-memory one

### Run locally

```bash
git clone https://github.com/malakhossam627-del/Roshetta.git
cd Roshetta
dotnet run --project Roshetta.PL
```

Then open **http://localhost:5292** (HTTPS profile: **https://localhost:7135**).

No database setup is required. By default the app uses the EF Core in-memory provider, creates the schema on startup and seeds demo data, so the first run works on Windows, macOS and Linux.

### First account

The seeded shared demo customer can sign in with:

- Email: `customer@roshetta.local`
- Password: `Roshetta#2026`

You can also register your own account at `/Account/Register` with any email and a password of at least 8 characters.
2. The new account gets the `Customer` role and is signed in automatically.
3. Use that account for the cart, plans, notifications and the assistant.

## Configuration

| Key | File or source | Default | What it does |
|---|---|---|---|
| `ConnectionStrings:DefaultConnection` | `Roshetta.PL/appsettings.json` | `Data Source=.;Initial Catalog=RoshettaDB;Integrated Security=True;Trust Server Certificate=True;` | SQL Server connection used when SQL Server is switched on. |
| `ForceSqlServer` | `Roshetta.PL/appsettings.json` | `false` | `true` uses SQL Server instead of the in-memory provider. |
| `FORCE_SQL_SERVER` | environment variable | unset | Same switch as `ForceSqlServer`, for containers and CI. |
| `ASPNETCORE_ENVIRONMENT` | `Properties/launchSettings.json` | `Development` | In Development, the safety module's staff screens stay open when nobody is signed in (see `Roshetta.PL/Services/SafetyAccess.cs`). In any other environment they need the `Pharmacist` or `Admin` role. |
| `Gemini:Enabled` | `Roshetta.PL/appsettings.json` | `true` | `false` turns the model off and the assistant answers from the reviewed template composer only. |
| `Gemini:Model` | `Roshetta.PL/appsettings.json` | `gemini-3.5-flash-lite` | Gemini model id used by the assistant. `gemini-3.5-flash` answers in more detail but takes a few seconds longer. |
| `Gemini:TimeoutSeconds` | `Roshetta.PL/appsettings.json` | `20` | How long to wait for the model before falling back to the template answer. |
| `GEMINI_API_KEY` | environment variable (also `Gemini__ApiKey`, or user-secrets) | unset | API key for the assistant. Without it the assistant still answers, from the reviewed template composer. |

`appsettings.json` holds no secrets. The default connection string uses Windows integrated security, the in-memory provider is used unless SQL Server is switched on explicitly, and the Gemini key is supplied by `GEMINI_API_KEY` or user-secrets and never written to a tracked file.

## Database

- 41 tables, grouped by domain: `APP_USER`, `APP_ROLE`, `USER_ROLE`, `ADDRESS`, `CONSENT_RECORD`, `AUDIT_LOG` (core), `MEDICINE`, `INGREDIENT`, `MEDICINE_INGREDIENT`, `PRODUCT` (catalogue), `CART`, `CART_ITEM` (cart), `CUSTOMER_ORDER`, `ORDER_ITEM`, `ORDER_STATUS_HISTORY`, `PAYMENT`, `RX_UPLOAD` (orders), `PHARMACY`, `PHARMACY_STAFF`, `INVENTORY` (pharmacy), `MEDICATION_PLAN`, `PLAN_ITEM`, `MEDICATION_SCHEDULE`, `SCHEDULE_TIME`, `SCHEDULE_WEEKDAY`, `DOSE_EVENT`, `REFILL_ALERT`, `NOTIFICATION` (plans and reminders), `CONVERSATION`, `MESSAGE`, `MESSAGE_CITATION`, `MESSAGE_FEEDBACK`, `KB_DOCUMENT`, `KB_CHUNK`, `INTERACTION_RULESET`, `INTERACTION`, `INTERACTION_CHECK`, `INTERACTION_CHECK_ITEM`, `CHECK_ITEM_INGREDIENT`, `INTERACTION_CHECK_RESULT`, `SAFETY_FLAG` (assistant and safety).
- Three migrations: `CreateDB`, `AddPasswordHashToAppUser`, `AddProductImageUrl`.
- Startup calls `Database.EnsureCreated()` and then the seeders, so migrations are not applied automatically. The migrations are kept for reference and for teams that prefer `dotnet ef database update` on SQL Server.
- To run on SQL Server: set `ForceSqlServer` to `true` (or `FORCE_SQL_SERVER=true`) and adjust `ConnectionStrings:DefaultConnection`. The schema and the demo data are created on the first start.

## Demo data

Seeded on startup, and only when the matching table is empty:

- one pharmacy (`Roshetta Central Pharmacy - Zamalek`), six medicines with products and inventory, a demo customer, and a default delivery address;
- catalogue demo data from `CatalogSeeder` if the medicine table is still empty;
- pharmacy module data (staff, extra inventory) from `PharmacyModuleSeeder`;
- published knowledge-base documents and the interaction ruleset from `SafetyModuleSeeder`;
- the three roles, one Admin (`admin@roshetta.local`), one Pharmacist (`pharmacist@roshetta.local`) and a signable shared customer (`Demo Customer`, `customer@roshetta.local`), all with the password `Roshetta#2026`, from `AccessSeeder`.

All medical content in the seeders is demonstration data. It has not been clinically validated.

## Branches and pull requests

Work happens on feature branches and reaches `main` only through a pull request.

| Branch | Owner | Content |
|---|---|---|
| `main` | shared | Current integration point. |
| `feature/auth-module` | Malak Hossam | Account, profile, addresses, consent. Merged. |
| `feature/mahmoud-medicine-catalog` | Mahmoud Siam | Catalogue, medicine and product admin. Merged. |
| `nourhan-pharmacy` | Nourhan Gamal | Pharmacy dashboard, inventory, pharmacist orders, medicine review. Merged. |
| `Yahya-Elwakeel` | Yahya Elwakeel | Medication plans and reminders. Merged. |
| `feature/module6-ai-safety` | Fady Maged | AI assistant and medication safety. Merged. |
| `feature/roles-access-audit` | Fady Maged | Roles, access and audit log (module 1). Merged. |
| `feature/assistant-gemini` | Fady Maged | Gemini-backed assistant behind the safety screener (module 6). Merged. |
| `demo/modules-1-6` | Fady Maged | Both modules together, for the demo video. Not merged; kept for the presentation. |
| `landing-page` | Nourhan Gamal | Landing page, compact login and register, checkout and orders screens, real logout. Not merged yet. |
| `david` | David Salama | Sidebar links and the dynamic user name in the layout. Merged. |

## Team

| Member | GitHub | Module |
|---|---|---|
| Malak Hossam | [@malakhossam627-del](https://github.com/malakhossam627-del) | Authentication and user management |
| Mahmoud Siam | [@mahmoudsiam154](https://github.com/mahmoudsiam154) | Medicine catalogue and administration |
| David Salama | [@davidsamir22](https://github.com/davidsamir22) | Cart, checkout and customer orders |
| Nourhan Gamal | [@jumanagamal153-tech](https://github.com/jumanagamal153-tech) | Pharmacy dashboard, inventory and medicine review |
| Yahya Elwakeel | [@YahyaElwakeel](https://github.com/YahyaElwakeel) | Medication plans and reminders |
| Fady Maged | [@Fady-Maged-1](https://github.com/Fady-Maged-1) | AI assistant and medication safety |

## Known limitations

- The assistant's words come from the Gemini API. When a reviewed knowledge-base document matches the question the answer is grounded on that document and cited; when none matches, the model answers from general knowledge and the reply says so. Every answer is checked before it is shown. It is not clinically validated and not a medical device. Without an API key it falls back to the reviewed template answers.
- Knowledge-base retrieval is a word-overlap match, not a semantic search: a question that shares no word with a reviewed document gets the general-knowledge answer even when a document covers the topic.
- Medical content (knowledge base, interaction rules, seeded medicines) is demonstration data and has not been clinically validated.
- Reminders are in-app only. There is no background job, email or push delivery yet.
- Checkout and the customer order screens are still on the `landing-page` branch.
- The seeded demo accounts share one known password (`Roshetta#2026`). Change it before anything real is stored.
- There is no automated test project and no CI workflow yet.
- The data project is spelled `Rosetta.DAL` and `Entites`. The spelling is historical and is kept so existing namespaces and migrations stay valid.

## Disclaimer

Roshetta is an educational project. It does not provide medical advice, diagnosis or treatment. Always consult a licensed pharmacist or doctor, and call your local emergency number (Egypt: **123**) in an emergency.

## License

This repository does not include a license file yet. Until one is added, the code is shared for the DEPI program and the team's own review, and reuse outside it should be agreed with the authors.

---

<div align="center">

Built by the Roshetta team for the DEPI Full Stack .NET track

</div>
