<div align="center">

# Roshetta

**Smart Online Pharmacy & Medication Management**

An ASP.NET Core MVC web application that combines an online pharmacy, personal medication plans with reminders, and a pharmacist-reviewed AI assistant with drug-interaction checking.

![.NET](https://img.shields.io/badge/.NET-10.0-512BD4?logo=dotnet&logoColor=white)
![ASP.NET Core MVC](https://img.shields.io/badge/ASP.NET%20Core-MVC-5C2D91)
![EF Core](https://img.shields.io/badge/EF%20Core-InMemory%20%7C%20SQL%20Server-0F6B8D)
![Bootstrap](https://img.shields.io/badge/Bootstrap-5-7952B3?logo=bootstrap&logoColor=white)
![DEPI](https://img.shields.io/badge/DEPI-Full%20Stack%20.NET-1E3A8A)

</div>

---

## Table of contents

1. [Overview](#overview)
2. [Screenshots](#screenshots)
3. [Team and modules](#team-and-modules)
4. [Architecture](#architecture)
5. [Tech stack](#tech-stack)
6. [Getting started](#getting-started)
7. [Module 6: AI Assistant & Medication Safety](#module-6-ai-assistant--medication-safety)
8. [Project structure](#project-structure)
9. [Team workflow](#team-workflow)
10. [Known limitations](#known-limitations)
11. [Disclaimer](#disclaimer)

---

## Overview

Roshetta (Arabic for *prescription*) brings the everyday pharmacy journey into one application:

- **Browse and buy** medicines from partner pharmacies, with cart, checkout and order tracking.
- **Manage medications** with plans, schedules, dose tracking, refill alerts and notifications.
- **Stay safe** with an AI assistant that answers only from pharmacist-reviewed sources, an interaction checker, and a review queue where pharmacists handle risky conversations.
- **Run the pharmacy** from a dashboard with inventory, order processing and medicine-content review.

The UI follows a single design system: dark-navy sidebar, mint background, rounded white cards (see `wwwroot/css/site.css`).

## Screenshots

> Captured from the running application with the seeded demo data.

| AI Assistant | Interaction checker result |
|---|---|
| ![AI Assistant chat](docs/screenshots/assistant-chat.png) | ![Interaction result](docs/screenshots/interaction-result.png) |

| Emergency escalation | Arabic support |
|---|---|
| ![Emergency reply](docs/screenshots/assistant-emergency.png) | ![Arabic answer](docs/screenshots/assistant-arabic.png) |

| Knowledge base (pharmacist) | Safety flags review queue |
|---|---|
| ![Knowledge base](docs/screenshots/knowledge-base.png) | ![Safety flags](docs/screenshots/safety-flags.png) |

## Team and modules

Roshetta is built by a six-person team as part of the **DEPI Full Stack .NET** program. Each member owns one module end to end (controllers, services and Razor views).

| # | Owner | Module | Status |
|---|---|---|---|
| 1 | Malak Hossam | Authentication & User Management (account, profile, addresses, consent) | Merged |
| 2 | Mahmoud Siam | Medicine Catalogue (catalog browsing, medicine administration) | In progress |
| 3 | David Samir | Cart, Checkout & Customer Orders | In progress (cart merged) |
| 4 | Nourhan Gamal | Pharmacy Dashboard & Inventory (dashboard, inventory, pharmacist orders, medicine review) | Merged |
| 5 | Yahya Elwakeel | Medication Plans & Reminders (plans, schedules, dose events, refill alerts, notifications) | Merged |
| 6 | Fady Maged | AI Assistant & Medication Safety (assistant, interaction checker, knowledge base, safety flags) | Merged |

*Status as of the last update of this file; see the pull-request list for the latest.*

## Architecture

A classic three-layer solution with one shared database context.

```mermaid
flowchart LR
    PL["Roshetta.PL<br/>Controllers · Razor Views · wwwroot"] --> BLL["Roshetta.BLL<br/>Services · DTOs · Seeders"]
    BLL --> DAL["Rosetta.DAL<br/>Entities · EF Core · Migrations"]
    DAL --> DB[("InMemory (default)<br/>or SQL Server")]
```

| Project | Responsibility |
|---|---|
| `Roshetta.PL` | Presentation: MVC controllers (thin), Razor views, static assets, `Program.cs`. |
| `Roshetta.BLL` | Business logic: services behind interfaces, DTOs, demo-data seeders. |
| `Rosetta.DAL` | Data access: entities, Fluent API configurations, `RoshettaDbContext`, migrations. |

Rules the team follows: business logic lives in services, controllers only handle requests, shared files (`Program.cs`, `DbContext`, `_Layout.cshtml`) change only by agreement.

## Tech stack

- **Backend:** C#, .NET 10, ASP.NET Core MVC, Entity Framework Core
- **Database:** EF Core InMemory for zero-setup demos; SQL Server optional
- **Auth:** cookie authentication with role claims
- **Frontend:** Razor, Bootstrap 5, Bootstrap Icons, jQuery, Figtree + Grand Hotel fonts
- **Tooling:** Git feature branches and pull requests

## Getting started

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download) (`dotnet --version` should print `10.x`)
- Git

### Run locally

```bash
git clone https://github.com/malakhossam627-del/Roshetta.git
cd Roshetta
dotnet run --project Roshetta.PL
```

Open **http://localhost:5292** (HTTPS profile: `https://localhost:7135`).

No database setup is needed. By default the app uses an in-memory database and seeds demo data on startup (demo customer, medicines, products, pharmacy data, and the Module 6 knowledge base and interaction rules).

### Use SQL Server instead (optional)

Set `ForceSqlServer` to `true` in `appsettings.json` (or set the environment variable `FORCE_SQL_SERVER=true`) and adjust `ConnectionStrings:DefaultConnection`. The schema is created and seeded on first start.

### Demo mode

Pages that need a user fall back to the seeded demo customer when nobody is signed in. Pharmacist/admin screens (knowledge base, safety flags) are open without login **only in the Development environment**; in any other environment they require the `Pharmacist` or `Admin` role.

## Module 6: AI Assistant & Medication Safety

Owner: **Fady Maged**. Routes: `/Assistant`, `/Interaction/Check`, `/KnowledgeBase`, `/SafetyFlags`.

### Pages and features

| Page | Route | What it does |
|---|---|---|
| **AI Assistant** | `/Assistant` | Chat without page reloads, suggested questions, **numbered source citations**, English and Arabic (RTL) support, "flagged for pharmacist review" indicator, emergency banner. |
| **My chats** | `/Assistant/History` | All earlier conversations with last activity and message count; reopen any of them. |
| **Interaction checker** | `/Interaction/Check` | Pick medicines from your active plan plus any other medicine (searchable in English and Arabic); needs at least two. |
| **Interaction result** | `/Interaction/Result/{id}` | Colour-coded banner by highest severity (Minor, Moderate, Major, Contraindicated), medicines with their active ingredients, one card per finding with effect, recommended action and source. |
| **My checks** | `/Interaction/History` | Every check you ran, newest first. |
| **Knowledge base** *(staff)* | `/KnowledgeBase` | List, search, filter (Published / Draft), create, edit, view and **publish** documents. Paragraphs become citable chunks. |
| **Safety flags** *(staff)* | `/SafetyFlags` | Review queue with Open / Resolved / Dismissed counters, severity filter, full conversation context with the flagged message highlighted, and a review form. |

### How the assistant stays safe

1. **No generated medical advice.** The assistant is retrieval-based: it quotes only **published, pharmacist-approved** knowledge-base chunks and the **approved interaction ruleset**, always with citations. If it finds nothing, it says so and refers the user to a pharmacist.
2. **Rule-based screening** of every message (English and Arabic) creates a flag for a pharmacist:

   | Trigger | Severity | Behaviour |
   |---|---|---|
   | Emergency symptoms, overdose, self-harm | High | Replies with emergency guidance (ambulance **123**) only |
   | Changing, stopping or doubling a dose | Medium | Refuses to advise, refers to doctor/pharmacist |
   | Pregnancy, breastfeeding, young children | Medium | Adds a caution, refers to a professional |
   | Obtaining Rx medicines without a prescription | Medium | States the prescription requirement |
   | Asking for a diagnosis | Low | States it cannot diagnose |
   | Major or contraindicated drug interaction found in chat | High | Reports it and links the check to the flag |

3. **Interaction checks are explainable and auditable.** Each check stores the ruleset version, the medicines, their ingredients, and a snapshot of every finding. "No interactions found" is always shown with a reminder that it does not guarantee safety.
4. **Content governance.** Editing a published document sends it back to Draft for review. Text that has already been cited by an answer is locked. Publishing and flag reviews are written to the audit log.

### Try it

Ask the assistant:

- `Can I take ibuprofen with warfarin?` returns a Major interaction and creates a flag.
- `What should I do if I miss a dose?` returns knowledge-base content with a citation.
- `How much should I take if I miss a dose?` triggers the dosage-advice flag.
- `chest pain` returns the emergency reply.
- `هل الباراسيتامول آمن مع أدوية البرد؟` returns the Arabic knowledge-base answer.

### Design notes

- `AssistantService` is the single place to plug in a language model later; the screening, citations and flagging stay in front of it.
- `InteractionCheckItem.PlanItemId` is nullable so medicines that are not in a plan can be checked.
- Seeded interaction rules and knowledge-base texts are **demo content** for the prototype.

## Project structure

```text
Roshetta/
├─ Roshetta.PL/                 # Presentation layer
│  ├─ Controllers/              # Thin MVC controllers
│  ├─ Views/                    # Razor views (one folder per controller) + Shared/
│  ├─ Services/                 # Web-layer helpers (current user, access rules)
│  ├─ wwwroot/                  # site.css design system, module CSS, JS, images
│  └─ Program.cs                # Composition root and seeding
├─ Roshetta.BLL/                # Business layer
│  ├─ Services/                 # Interfaces, implementations, Medication/, Safety/
│  ├─ DTOs/                     # View and transfer models (DTOs/Safety/ for Module 6)
│  └─ Services/DataSeeder/      # Demo data
├─ Rosetta.DAL/                 # Data layer
│  ├─ Entites/                  # Entities grouped by domain
│  ├─ Data/Configurations/      # Fluent API mappings
│  ├─ Data/Contexts/            # RoshettaDbContext
│  └─ Migrations/
├─ Scripts/                     # SQL helper scripts
└─ Roshetta.slnx
```

## Team workflow

- One feature branch per member, merged through **pull requests** (never directly to `main`).
- Keep controllers thin; put logic in services.
- Do not change `Program.cs`, `RoshettaDbContext` or `_Layout.cshtml` without agreement; list such changes in the pull-request description.
- Not every action needs a view: `Add`, `Delete`, `Approve`, `MarkTaken` and similar are POST actions that redirect.

## Known limitations

- The assistant is not backed by a language model; it only answers what the reviewed knowledge base covers.
- Medical content (knowledge base, interaction rules) is demonstration data and has not been clinically validated.
- Some modules are still being merged (see the status column above).
- No automated test project yet.

## Disclaimer

Roshetta is an **educational project**. It does not provide medical advice, diagnosis or treatment. Always consult a licensed pharmacist or doctor, and call your local emergency number (Egypt: **123**) in an emergency.

---

<div align="center">

Built with care by the Roshetta team · DEPI Full Stack .NET

</div>
