# Module 6 - AI Assistant & Medication Safety (integration notes)

Built on top of the current `main` (includes Malak's auth module, the sidebar layout, and the shared `ICurrentUserService`).

## What is in the zip
Only NEW files (no existing file is overwritten): `Roshetta.BLL/DTOs/Safety`, `Roshetta.BLL/Services/Safety`, 5 controllers
(`AssistantController`, `InteractionController`, `KnowledgeBaseController`, `SafetyFlagsController`, `SafetyControllerBase`),
`Roshetta.PL/Services/SafetyAccess.cs`, views under `Assistant/ Interaction/ KnowledgeBase/ SafetyFlags/`,
`Shared/_SafetyNav.cshtml`, `Shared/_SeverityBadge.cshtml`, and `wwwroot/css/safety-module.css`.

## 4 small edits to existing files (shared rule #4: agree with the team first)
1. `Roshetta.PL/Program.cs`
   - line 8: add `using Roshetta.BLL.Services.Safety;`
   - line 72 (after `AddScoped<IMedicineReviewService, MedicineReviewService>();`): add `builder.Services.AddSafetyModule();`
   - line 84 (after `PharmacyModuleSeeder.SeedAsync(...)`): add `SafetyModuleSeeder.SeedAsync(dbContext).GetAwaiter().GetResult();`
2. `Roshetta.PL/Views/Shared/_Layout.cshtml` - line 78: the "AI Assistant" sidebar link currently is
   `<a href="javascript:void(0);" onclick="alert('AI Assistant: ...');" class="sidebar-link">`.
   Replace that whole opening tag with:
   `<a asp-controller="Assistant" asp-action="Index" class="sidebar-link @(currentController == "Assistant" || currentController == "Interaction" || currentController == "KnowledgeBase" || currentController == "SafetyFlags" ? "active" : "")">`
3. `Rosetta.DAL/Entites/Interaction/InteractionCheckItem.cs`
   - line 13: `public int PlanItemId { get; set; }` -> `public int? PlanItemId { get; set; }`
   - line 18: `public virtual PlanItem PlanItem { get; set; } = null!;` -> `public virtual PlanItem? PlanItem { get; set; }`
   Why: checks on medicines that are not in a plan (and the assistant's "can I take A with B?") need it optional.
   Only if you run SQL Server: `dotnet ef migrations add MakeCheckItemPlanItemOptional --project Rosetta.DAL --startup-project Roshetta.PL`.

## Pages
- `/Assistant` (+ `/Assistant/History`) - chat with citations, safety flags, Arabic/English
- `/Interaction/Check`, `/Interaction/Result/{id}`, `/Interaction/History`
- `/KnowledgeBase` (+ Create, Edit, Details, Publish) - pharmacist/admin only
- `/SafetyFlags` (+ Details, Resolve) - pharmacist/admin only

## How the module behaves
- No LLM: answers are quoted only from published knowledge-base chunks and the approved interaction ruleset (with citations);
  risky questions (emergency, dosage changes, pregnancy/children, no-prescription, diagnosis) are refused and flagged for a pharmacist.
- User id comes from the shared `ICurrentUserService` (login claim, otherwise demo user 1). Staff screens need role `Pharmacist` or `Admin`;
  when nobody is logged in they are open in Development only (`SafetyAccess.cs`).
- Edited knowledge documents go back to Draft; text already cited by an answer is locked.
- Seeded interaction rules / KB texts are demo data and must be reviewed before real use.

## Verification status
No .NET SDK was available where this was written: all `.cs` files pass a C# syntax parse, Razor views were reviewed by hand.
Run `dotnet build` and fix whatever the compiler reports before opening the PR.
