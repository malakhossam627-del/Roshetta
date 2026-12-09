# Roshetta API documentation

Roshetta is an ASP.NET Core MVC application (.NET 10) with three projects: `Roshetta.PL` (controllers and Razor views), `Roshetta.BLL` (services, DTOs and view models) and `Rosetta.DAL` (EF Core entities and `RoshettaDbContext`).

There is no separate REST or JSON API layer in this project. Every user-facing endpoint is an MVC action that renders a Razor view, and a small number of actions additionally return JSON to the page's own JavaScript. This document describes the application as it is built: the routes, the parameters, what each action returns, and which ones need a signed-in user or a role.

The second half covers the one external API the project consumes: the Gemini call behind the AI assistant.

Written from the source on `main` at commit `e56dada76e9debf302c00e4cec54dad2854dc79a`. Where the code does not settle a question, the text says so instead of guessing.

---

## Contents

1. [Request routing and endpoint styles](#1-request-routing-and-endpoint-styles)
2. [Conventions: authentication, authorization, antiforgery, errors](#2-conventions-authentication-authorization-antiforgery-errors)
3. [Endpoint reference by module](#3-endpoint-reference-by-module)
4. [Actions that return JSON](#4-actions-that-return-json)
5. [External API: the Gemini assistant integration](#5-external-api-the-gemini-assistant-integration)
6. [Notes, gaps and known inconsistencies](#6-notes-gaps-and-known-inconsistencies)

---

## 1. Request routing and endpoint styles

Routing is registered in `Roshetta.PL/Program.cs`:

```csharp
builder.Services.AddControllersWithViews();
...
app.UseHttpsRedirection();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.MapStaticAssets();
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");
```

So a request maps to `{controller}/{action}` with an optional `id`, and `/` alone runs `Home/Index`.

Points that matter when reading the tables in section 3:

- **One attribute-routed controller.** `PharmacyDashboardController` carries `[Route("Admin")]` and `[Route("PharmacyDashboard")]`, with `[HttpGet("")]` and `[HttpGet("Index")]` on its single action. It is reachable at `/Admin`, `/Admin/Index`, `/PharmacyDashboard` and `/PharmacyDashboard/Index`. Every other controller uses the conventional route.
- **No API surface.** There is no `[ApiController]`, no `MapControllers`, no Swagger/OpenAPI registration and no CORS policy anywhere in the solution.
- **Verbs.** Actions are annotated `[HttpGet]` or `[HttpPost]` where the verb matters. Several read-only actions carry no attribute at all (`HomeController.Index`, `CatalogController.Index`, the medication-plan list screens), so they answer any verb. The tables below list the verb the views actually use.
- **Local URLs.** `Properties/launchSettings.json` serves `http://localhost:5292` and `https://localhost:7135`.
- **Rendering.** Success returns a Razor view with a DTO or view model; `NotFound()` is used when a record is missing or not owned by the caller; form workflows follow POST-redirect-GET with `TempData["SuccessMessage"]` / `TempData["ErrorMessage"]` carrying the result message across the redirect.

---

## 2. Conventions: authentication, authorization, antiforgery, errors

### 2.1 How a caller is authenticated

Authentication is cookie-based, configured in `Program.cs`:

```csharp
builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.LogoutPath = "/Account/Logout";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.ExpireTimeSpan = TimeSpan.FromDays(14);
        options.SlidingExpiration = true;
        options.Events = new ActiveUserCookieEvents();
    });
```

- **Sign in:** `POST /Account/Login` or `POST /Account/Register`. Both call `HttpContext.SignInAsync` and set the authentication cookie.
- **Claims written into the cookie:** `ClaimTypes.NameIdentifier` (the numeric user id), `ClaimTypes.Name` (full name), `ClaimTypes.Email`, plus one `ClaimTypes.Role` claim per role the user holds.
- **Cookie lifetime:** 14 days, sliding. `IsPersistent` is set from the login form's `RememberMe` checkbox, so an unchecked box gives a session cookie with the same 14-day sliding window.
- **Sign out:** `POST /Account/Logout` only. There is no GET logout.
- **Deactivation takes effect immediately.** `Roshetta.PL/Services/ActiveUserCookieEvents.cs` overrides `ValidatePrincipal` and re-reads `AppUser.IsActive` on every request that carries a cookie. If the account is inactive, the principal is rejected and the cookie is signed out, so a deactivated user does not keep browsing until the cookie expires.
- **There are no bearer tokens, API keys or JSON login endpoints.** A caller that wants to act as a user has to post the login form and keep the cookie.

### 2.2 Who is "the current user"

Two different mechanisms exist, and they behave differently:

| Mechanism | Where it is used | Behaviour when nobody is signed in |
|---|---|---|
| `ClaimTypes.NameIdentifier` read directly in the controller (`ProfileController`, `AddressController`, `ConsentController`, `MedicationControllerBase`) | Screens marked `[Authorize]` | Cannot happen: `[Authorize]` redirects to the login page first. `MedicationControllerBase` returns `0` if the claim is unparsable, and its comment says this is deliberate: there is no anonymous fallback. |
| `ICurrentUserService` (`Roshetta.PL/Services/CurrentUserService.cs`) | Home, Cart, Checkout, Orders, Assistant, Interaction, the staff screens | Falls back to **demo user id `1`** and the name `"Nourhan Gamal"`. Those screens therefore work, and write data, against the seeded demo customer for an anonymous visitor. |

That fallback is why several customer screens carry no `[Authorize]` attribute: they were built for the demo, where the seeded customer is user 1.

### 2.3 Roles and authorization levels

The three roles are declared in `Roshetta.BLL/DTOs/Access/AccessDtos.cs` (`AccessRoles`): `Customer`, `Pharmacist`, `Admin`. Role names are also the claim values in the cookie.

| Level | How it is enforced | Controllers |
|---|---|---|
| Anonymous | No attribute | `Home`, `Catalog`, `Cart`, `Checkout`, `Orders`, `Account` (Register/Login/AccessDenied), `Assistant`, `Interaction`, `MedicineAdmin`, `ProductAdmin` |
| Signed in, any role | `[Authorize]` | `Profile`, `Address`, `Consent`, and the five medication controllers through `MedicationControllerBase` (`MedicationPlans`, `MedicationSchedules`, `DoseEvents`, `RefillAlerts`, `Notifications`) |
| `Pharmacist` or `Admin` | `[Authorize(Roles = "Pharmacist,Admin")]` | `Inventory`, `PharmacyDashboard`, `PharmacistOrders`, `MedicineReview`, `KnowledgeBase`, `SafetyFlags` |
| `Admin` only | `[Authorize(Roles = AccessRoles.Admin)]` | `UserAdmin`, `AuditLog` |

Two of the staff controllers (`KnowledgeBase`, `SafetyFlags`) also inherit `StaffControllerBase`, which re-checks `SafetyAccess.IsStaff(User)` in `OnActionExecutionAsync` and redirects to `Home/Index` with an error message if the caller is not staff. That is defence in depth on top of the role attribute, not a different rule: `IsStaff` is `IsInRole("Pharmacist") || IsInRole("Admin")`.

`MedicineAdminController` and `ProductAdminController` have their `[Authorize(Roles = "Admin")]` line **commented out**, with a TODO saying to enable it after an Admin user is confirmed. They are open to anonymous callers in the current code. See section 6.

### 2.4 Antiforgery tokens

Razor form tag helpers inject `__RequestVerificationToken` into every `<form method="post">`. Server-side validation is `[ValidateAntiForgeryToken]`, and it is present on **every POST action except the four `CartController` writes** (`Add`, `UpdateQuantity`, `Remove`, `Clear`). Those four were written for AJAX and skip the check. `Views/Cart/Index.cshtml` still sends a `RequestVerificationToken` header on its `UpdateQuantity` call, but the action does not validate it.

A caller driving these endpoints without the page therefore needs the cookie **and** a valid antiforgery token for every POST outside the cart, obtained from the token input on the page that hosts the form.

### 2.5 Error behaviour

| Situation | Response |
|---|---|
| Model validation fails | HTTP 200, the same view re-rendered with `ModelState` errors. `Account` and `KnowledgeBase` add errors with `ModelState.AddModelError`; nothing is redirected. |
| Business rule fails (for example an empty cart at checkout) | Redirect to a list screen with `TempData["ErrorMessage"]`, or the view re-rendered with an error. Status code stays 200. |
| Record missing, or belongs to another user | `NotFound()` (HTTP 404) or a redirect with an error message, depending on the action. The tables mark which. |
| Unauthenticated request to an `[Authorize]` action | HTTP 302 to `/Account/Login?ReturnUrl=...`. |
| Authenticated but wrong role | HTTP 302 to `/Account/AccessDenied?returnUrl=...`. |
| Unhandled exception, non-Development | `app.UseExceptionHandler("/Home/Error")` runs `Home/Error`, which renders `Shared/Error.cshtml` with `ErrorViewModel { RequestId }` and `[ResponseCache(NoStore = true)]`. |
| Unhandled exception, Development | The framework's developer exception page; `UseExceptionHandler` is only registered when the environment is not Development. |
| Unknown route or `NotFound()` | A bare 404 status. There is no `UseStatusCodePages` call, so the body is empty rather than a custom page. |

HTTPS redirection (`app.UseHttpsRedirection()`) is always on, so plain-HTTP requests are redirected to the HTTPS endpoint.

---

## 3. Endpoint reference by module

Notation: `{id}` is a route value. "Token" means the POST validates an antiforgery token. "Demo user" means the action works without sign-in and falls back to user id 1.

### 3.1 Home (`HomeController`), anonymous

| Verb | Route | Parameters | Returns | Access |
|---|---|---|---|---|
| GET | `/`, `/Home/Index` | none | `Home/Index` view with `List<Inventory>` (4 items); `ViewBag.TotalOrdersCount`, `ActiveOrdersCount`, `MedicinesCount`, `UserName` | Anonymous, demo user |
| GET | `/Home/Pharmacy` | `category` (`All` default, or `Pain Relief`, `Antibiotics`, `Heart Health`, `Digestive`, `Supplements`) | `List<Inventory>` | Anonymous |
| GET | `/Home/Medications` | none | static view, `ViewBag.UserName` only | Anonymous |
| GET | `/Home/Landing` | none | `List<Inventory>` (6 items) | Anonymous |
| GET | `/Home/Privacy` | none | static view | Anonymous |
| GET | `/Home/Error` | none | `Shared/Error.cshtml` with `ErrorViewModel { RequestId }`, no-store | Anonymous |

The category filters are hardcoded string matches inside the action, not a category table: `Pain Relief` matches a brand or medicine name containing `Panadol`, `Heart Health` matches `Concor`, `Digestive` matches `Antinal`, `Supplements` matches `Limitless` or `Retard`, and `Antibiotics` matches `Augmentin` or any product whose medicine is prescription-only (`PrescriptionType == "Rx"`).

### 3.2 Account (`AccountController`), anonymous

| Verb | Route | Parameters | Returns | Access |
|---|---|---|---|---|
| GET | `/Account/Register` | none | `RegisterDto` form; redirects to `Home/Index` if already signed in | Anonymous |
| POST | `/Account/Register` | form `RegisterDto`: `FullName` (required, ≤100), `Email` (required, valid email), `Phone` (optional), `Password` (required, ≥8), `ConfirmPassword` (required, must match). Token | On success signs in, then redirects: `Admin` → `/UserAdmin`, `Pharmacist` → `/PharmacyDashboard`, otherwise `/Home`. On failure re-renders the form with the service error. | Anonymous |
| GET | `/Account/Login` | `returnUrl` (query, optional) | `LoginDto` form; redirects to `Home/Index` if already signed in | Anonymous |
| POST | `/Account/Login` | form `LoginDto`: `Email`, `Password`, `RememberMe` (bool); `returnUrl` (query). Token | On success signs in and redirects to a local `returnUrl` when one is supplied and local, otherwise by role as above. On failure re-renders with the error. | Anonymous |
| GET | `/Account/AccessDenied` | `returnUrl` (query, optional) | `AccessDenied` view | Anonymous |
| POST | `/Account/Logout` | none. Token | Signs out the cookie scheme and redirects to `/Home` | Anonymous |

### 3.3 Profile, addresses, consent

| Verb | Route | Parameters | Returns | Access |
|---|---|---|---|---|
| GET | `/Profile` | none | `ProfileDto` (`Id`, `FullName`, `Email`, `Phone`, `CreatedAt`, `IsActive`) plus `ViewBag.ImageUrl`. Signs the user out and redirects to login if the record no longer exists. | `[Authorize]` |
| GET | `/Profile/Edit` | none | `EditProfileDto` (`FullName`, `Phone`) form | `[Authorize]` |
| POST | `/Profile/Edit` | form `EditProfileDto` + optional `image` file (`jpg`, `jpeg`, `png`, `webp`, ≤2 MB). Token | Redirect to `/Profile` with a success message; validation errors re-render the form | `[Authorize]` |
| GET | `/Address` | none | `List<AddressDto>` | `[Authorize]` |
| GET | `/Address/Create` | none | `AddressFormDto` form | `[Authorize]` |
| POST | `/Address/Create` | form `AddressFormDto`: `Governorate`, `City`, `Street` (all required), `Building`, `IsDefault`. Token | Redirect to `/Address` | `[Authorize]` |
| GET | `/Address/Edit/{id}` | `id` | `AddressFormDto` form, 404 if not the caller's | `[Authorize]` |
| POST | `/Address/Edit/{id}` | `id` + `AddressFormDto`. Token | Redirect to `/Address`, 404 if not the caller's | `[Authorize]` |
| POST | `/Address/Delete/{id}` | `id`. Token | Redirect to `/Address` with a message; a missing row only changes the message | `[Authorize]` |
| GET | `/Consent` | none | `List<ConsentItemDto>` | `[Authorize]` |
| POST | `/Consent/Grant` | `purpose` (string). Token | Redirect to `/Consent`; an unknown purpose sets an error message | `[Authorize]` |
| POST | `/Consent/Withdraw` | `purpose` (string). Token | Redirect to `/Consent` | `[Authorize]` |

### 3.4 Catalogue (`CatalogController`), anonymous

| Verb | Route | Parameters | Returns | Access |
|---|---|---|---|---|
| GET | `/Catalog`, `/Catalog/Index` | none | `List<CatalogItemViewModel>` | Anonymous |
| GET | `/Catalog/Details/{id}` | `id` | `CatalogDetailsViewModel`, 404 when missing | Anonymous |
| GET | `/Catalog/Search` | `term` (string) | `List<CatalogItemViewModel>`, `ViewBag.Term` | Anonymous |

### 3.5 Cart (`CartController`), anonymous, demo user

| Verb | Route | Parameters | Returns | Access |
|---|---|---|---|---|
| GET | `/Cart`, `/Cart/Index` | none | `CartDto` | Anonymous, demo user |
| POST | `/Cart/Add` | form `inventoryId`, `quantity` (default 1). **No token** | JSON when the request is AJAX (see 4.1), otherwise redirect to `/Cart` | Anonymous, demo user |
| POST | `/Cart/UpdateQuantity` | form `cartItemId`, `quantity`. **No token** | JSON when AJAX, otherwise redirect to `/Cart` | Anonymous, demo user |
| POST | `/Cart/Remove` | form `cartItemId`. **No token** | JSON when AJAX, otherwise redirect to `/Cart` | Anonymous, demo user |
| POST | `/Cart/Clear` | none. **No token** | JSON when AJAX, otherwise redirect to `/Cart` | Anonymous, demo user |
| GET | `/Cart/Count` | none | Always JSON: `{ "count": <int> }` | Anonymous, demo user |

"AJAX" here means `X-Requested-With: XMLHttpRequest` **or** an `Accept` header containing `application/json`. The Assistant uses only the first test.

### 3.6 Checkout and orders, anonymous, demo user

| Verb | Route | Parameters | Returns | Access |
|---|---|---|---|---|
| GET | `/Checkout`, `/Checkout/Index` | none | `CheckoutDto` prefilled from the user's default address, or hardcoded defaults (`Phone = "01012345678"`, `Governorate = "Cairo"`, `City = "Zamalek"`, `Street = "26th of July St."`) when there is no address. Redirects to `/Cart` when the cart is empty. | Anonymous, demo user |
| POST | `/Checkout/PlaceOrder` | form `CheckoutDto`: `FullName`, `Phone`, `Governorate`, `City`, `Street`, `Building`, `PaymentMethod` (default `Cash on Delivery`), `DeliveryNotes`, `PromoCode`. Token | Redirect to `/Checkout/Confirmation?orderId=..&orderNumber=..` on success; re-renders the form with the error otherwise; redirect to `/Cart` if the cart is empty | Anonymous, demo user |
| GET | `/Checkout/Confirmation` | `orderId`, `orderNumber` (query) | `OrderConfirmationDto`, with `EstimatedDelivery` computed as order date + 2 hours and formatted in the action | Anonymous, demo user |
| GET | `/Orders`, `/Orders/Index` | `status` (`All` default, `Active`, `Delivered`, `Cancelled`; `Cancelled` includes rejected orders) | `List<OrderSummaryDto>`, `ViewBag.ActiveFilter` | Anonymous, demo user |
| GET | `/Orders/Details/{id}` | `id` | `OrderDetailsDto`, or redirect to `/Orders` with an error when the order is not the caller's | Anonymous, demo user |
| GET | `/Orders/Track/{id}` | `id` | `OrderTrackingDto` view, or redirect to `/Orders` | Anonymous, demo user |
| GET | `/Orders/TrackStatus/{id}` | `id` | **Always JSON** (see 4.2); 404 with no body when the order is not found | Anonymous, demo user |
| POST | `/Orders/Reorder/{id}` | `id`. Token | Redirect to `/Cart` on success, back to `/Orders/Details/{id}` with an error on failure | Anonymous, demo user |

`CheckoutController` sets `model.Cart` from the server-side cart before validating, so a posted `Cart` value is ignored.

### 3.7 Medication plans, schedules, doses, alerts, notifications

All five controllers inherit `MedicationControllerBase`, which is `[Authorize]` and reads the user id from the `NameIdentifier` claim only. There is no anonymous or demo fallback on these screens.

| Verb | Route | Parameters | Returns | Access |
|---|---|---|---|---|
| GET | `/MedicationPlans`, `/MedicationPlans/Index` | none | `List<PlanListItemVm>` | `[Authorize]` |
| GET | `/MedicationPlans/Details/{id}` | `id` | `PlanDetailsVm`, 404 if not the caller's | `[Authorize]` |
| GET | `/MedicationPlans/Create` | none | `PlanFormVm` form with `MedicineOptions` | `[Authorize]` |
| POST | `/MedicationPlans/Create` | form `PlanFormVm`: `MedicineName` (required), `DoseAmount`, `DoseUnit`, `StartDate` (required, date), `EndDate`, `Instructions`, `SupplyRemaining`, `RefillThreshold`. Token | Redirect to `/MedicationPlans` on success; re-renders with the service error otherwise | `[Authorize]` |
| GET | `/MedicationPlans/Edit/{id}` | `id` | `PlanFormVm`, 404 if not the caller's | `[Authorize]` |
| POST | `/MedicationPlans/Edit` | form `PlanFormVm` including `Id`. Token | Redirect to `/MedicationPlans/Details/{id}` on success; re-renders with the error otherwise | `[Authorize]` |
| POST | `/MedicationPlans/Deactivate/{id}` | `id`. Token | Redirect to `/MedicationPlans` | `[Authorize]` |
| GET | `/MedicationSchedules/Create` | `planId` (query) | `ScheduleFormVm`, 404 when the plan is not the caller's | `[Authorize]` |
| POST | `/MedicationSchedules/Create` | form `ScheduleFormVm`: `PlanId`, `TimeOfDay` (required, time), `Days` (default `Every day`). Token | Redirect to `/MedicationPlans/Details/{planId}` on success; re-renders with the error otherwise | `[Authorize]` |
| GET | `/MedicationSchedules/Edit/{id}` | `id` | `ScheduleFormVm`, 404 if not the caller's | `[Authorize]` |
| POST | `/MedicationSchedules/Edit` | form `ScheduleFormVm` including `Id`. Token | Redirect to `/MedicationPlans/Details/{planId}` | `[Authorize]` |
| POST | `/MedicationSchedules/Delete/{id}` | `id`. Token | Redirect to `/MedicationPlans/Details/{planId}`, 404 if not the caller's | `[Authorize]` |
| GET | `/DoseEvents/Today` | `date` (query, optional `DateTime`) | `TodayVm` | `[Authorize]` |
| GET | `/DoseEvents/History` | none | `List<DoseEventVm>` | `[Authorize]` |
| POST | `/DoseEvents/MarkTaken/{id}` | `id`. Token | Redirect to `/DoseEvents/Today` | `[Authorize]` |
| POST | `/DoseEvents/Skip/{id}` | `id`. Token | Redirect to `/DoseEvents/Today` | `[Authorize]` |
| POST | `/DoseEvents/Snooze/{id}` | `id`. Token | Redirect to `/DoseEvents/Today`; the snooze interval is fixed at 10 minutes in the action | `[Authorize]` |
| GET | `/RefillAlerts`, `/RefillAlerts/Index` | none | `List<RefillAlertVm>` (pending only) | `[Authorize]` |
| POST | `/RefillAlerts/Dismiss/{id}` | `id`. Token | Redirect to `/RefillAlerts` | `[Authorize]` |
| GET | `/Notifications`, `/Notifications/Index` | none | `List<NotificationVm>` | `[Authorize]` |
| POST | `/Notifications/MarkAsRead/{id}` | `id`. Token | Redirect to `/Notifications` | `[Authorize]` |

### 3.8 Pharmacy operations, `Pharmacist` or `Admin`

| Verb | Route | Parameters | Returns | Access |
|---|---|---|---|---|
| GET | `/Admin`, `/Admin/Index`, `/PharmacyDashboard`, `/PharmacyDashboard/Index` | none | `PharmacyDashboardDto`; redirects to `/Home` with an error when no active pharmacy is linked to the account | `Pharmacist, Admin` |
| GET | `/Inventory`, `/Inventory/Index` | `search`, `filter` (`All` default, `Low`, `Out`, `Rx`) | `InventoryListDto` with `TotalCount`, `LowCount`, `OutCount` and the filtered items | `Pharmacist, Admin` |
| GET | `/Inventory/LowStock` | none | `InventoryListDto` limited to the restock queue | `Pharmacist, Admin` |
| GET | `/Inventory/EditStock/{id}` | `id` | `InventoryItemDto`, or redirect to `/Inventory` when missing | `Pharmacist, Admin` |
| POST | `/Inventory/UpdateStock` | form `UpdateStockDto`: `InventoryId`, `StockQuantity` (0 to 100,000), optional `returnUrl`. Token | Redirect to `/Inventory/LowStock` when `returnUrl` contains `LowStock`, otherwise `/Inventory`; redirects to `/Inventory/EditStock/{id}` on failure | `Pharmacist, Admin` |
| POST | `/Inventory/UpdatePrice` | form `UpdatePriceDto`: `InventoryId`, `UnitPrice` (0.01 to 100,000). Token | Redirect to `/Inventory/EditStock/{id}` | `Pharmacist, Admin` |
| GET | `/PharmacistOrders`, `/PharmacistOrders/Index` | `filter` (`All` default, `Review`, `Active`, `Completed`, `Closed`), `search` (order number or customer name) | `List<PharmacistOrderSummaryDto>` | `Pharmacist, Admin` |
| GET | `/PharmacistOrders/Details/{id}` | `id` | `PharmacistOrderDetailsDto`, or redirect to the list | `Pharmacist, Admin` |
| GET | `/PharmacistOrders/Review/{id}` | `id` | `PharmacistOrderDetailsDto` for prescription review; redirects when the order does not need review | `Pharmacist, Admin` |
| POST | `/PharmacistOrders/Approve/{id}` | `id`. Token | Redirect to `/PharmacistOrders?filter=Review` on success, otherwise to the details screen | `Pharmacist, Admin` |
| POST | `/PharmacistOrders/Reject` | form `RejectOrderDto`: `OrderId`, `Reason` (5 to 500 characters). Token | Same redirect rules as Approve | `Pharmacist, Admin` |
| POST | `/PharmacistOrders/UpdateStatus` | form `id`, `newStatus` (string), `notes` (optional). Token | Redirect to `/PharmacistOrders/Details/{id}` | `Pharmacist, Admin` |
| GET | `/MedicineReview`, `/MedicineReview/Index` | `status` (`Pending` default, `Approved`, `Rejected`, `All`) | `List<MedicineReviewItemDto>` | `Pharmacist, Admin` |
| GET | `/MedicineReview/Details/{id}` | `id` | `MedicineReviewDetailsDto`, or redirect to the queue | `Pharmacist, Admin` |
| POST | `/MedicineReview/Approve/{id}` | `id`. Token | Redirect to the queue | `Pharmacist, Admin` |
| POST | `/MedicineReview/Reject/{id}` | `id`, `reason` (optional string). Token | Redirect to the queue | `Pharmacist, Admin` |

`newStatus` in `UpdateStatus` is not validated against a fixed list in the controller; the value is passed to `PharmacistOrderService.UpdateStatusAsync`, which decides whether it is acceptable and returns the message shown to the user. The set of statuses the service accepts is defined in that service, not in the controller.

### 3.9 Medicine and product administration, currently anonymous

| Verb | Route | Parameters | Returns | Access |
|---|---|---|---|---|
| GET | `/MedicineAdmin`, `/MedicineAdmin/Index` | `term` (search string) | `List<MedicineAdminListItemViewModel>` | **Anonymous** (attribute commented out) |
| GET | `/MedicineAdmin/Details/{id}` | `id` | `MedicineAdminDetailsViewModel`, 404 if missing | Anonymous |
| GET | `/MedicineAdmin/Create` | none | `MedicineCreateViewModel` form | Anonymous |
| POST | `/MedicineAdmin/Create` | form `MedicineCreateViewModel` + optional `imageFile`. Product fields are only saved when any of `SKU`, brand names, `Strength`, `DosageForm`, `PackSize`, `Price`, `StockQuantity` or an image is supplied; `SKU` then becomes required. Token | Redirect to the list on success, re-renders with the error otherwise | Anonymous |
| GET | `/MedicineAdmin/Edit/{id}` | `id` | `MedicineFormViewModel`, 404 if missing | Anonymous |
| POST | `/MedicineAdmin/Edit/{id}` | `id` + `MedicineFormViewModel` + optional `imageFile` + `removeImage`. Token | `400` when `id` does not match the model, redirect to the list on success | Anonymous |
| GET | `/MedicineAdmin/Delete/{id}` | `id` | `MedicineAdminDetailsViewModel` confirmation page | Anonymous |
| POST | `/MedicineAdmin/Delete/{id}` | `id`. Token (action name `DeleteConfirmed`) | Redirect to the list with a success or error message | Anonymous |
| GET | `/ProductAdmin`, `/ProductAdmin/Index` | `medicineId` (query) | `ProductAdminListViewModel`, 404 if the medicine has no products view | Anonymous |
| GET | `/ProductAdmin/Create` | `medicineId` (query) | `ProductFormViewModel`, 404 if missing | Anonymous |
| POST | `/ProductAdmin/Create` | form `ProductFormViewModel` + optional `imageFile`. Token | Redirect to the product list for the medicine | Anonymous |
| GET | `/ProductAdmin/Edit/{id}` | `id` | `ProductFormViewModel`, 404 if missing | Anonymous |
| POST | `/ProductAdmin/Edit/{id}` | `id` + `ProductFormViewModel` + optional `imageFile` + `removeImage`. Token | Redirect to the product list | Anonymous |
| GET | `/ProductAdmin/Delete/{id}` | `id` | `ProductFormViewModel` confirmation page | Anonymous |
| POST | `/ProductAdmin/Delete/{id}` | `id`. Token (action name `DeleteConfirmed`) | Redirect to the product list | Anonymous |

### 3.10 AI assistant and interaction checker, anonymous, demo user

Neither controller has an `[Authorize]` attribute; both derive from `SafetyControllerBase`, whose `CurrentUserId` comes from `ICurrentUserService` and therefore falls back to demo user 1.

| Verb | Route | Parameters | Returns | Access |
|---|---|---|---|---|
| GET | `/Assistant`, `/Assistant/Index` | `id` (conversation id, optional), `newChat` (bool, default false) | `AssistantChatDto { ConversationId, Messages }`; 404 when `id` names a conversation that is not the caller's | Anonymous, demo user |
| POST | `/Assistant/SendMessage` | form `SendMessageInput`: `ConversationId` (optional int), `Message` (required, ≤1000 characters). Token | AJAX: HTTP 200 with the `_ChatMessages` partial (HTML) and an `X-Conversation-Id` header, or HTTP 400 `{ "error": "..." }`. Non-AJAX: redirect to `/Assistant/Index?id={conversationId}` | Anonymous, demo user |
| GET | `/Assistant/History` | none | `IReadOnlyList<ConversationSummaryDto>` | Anonymous, demo user |
| GET | `/Interaction/Check` | none | `InteractionCheckPageModel` with the caller's plan items and the medicine list | Anonymous, demo user |
| POST | `/Interaction/Check` | form `InteractionCheckInput`: `PlanItemIds` (int list), `MedicineIds` (int list). Token | Redirect to `/Interaction/Result/{checkId}` on success; re-renders with the error when fewer than two medicines were selected or no approved ruleset exists | Anonymous, demo user |
| GET | `/Interaction/Result/{id}` | `id` | `InteractionResultDto`; 404 when the check is not the caller's (staff may read any) | Anonymous, demo user |
| GET | `/Interaction/History` | none | `IReadOnlyList<InteractionHistoryItemDto>` | Anonymous, demo user |

### 3.11 Knowledge base and safety flags, `Pharmacist` or `Admin`

| Verb | Route | Parameters | Returns | Access |
|---|---|---|---|---|
| GET | `/KnowledgeBase`, `/KnowledgeBase/Index` | `search`, `status` (`All` default, `Draft`, `Published`) | `IReadOnlyList<KbDocumentListItemDto>` | `Pharmacist, Admin` |
| GET | `/KnowledgeBase/Details/{id}` | `id` | `KbDocumentDetailDto`, 404 if missing | `Pharmacist, Admin` |
| GET | `/KnowledgeBase/Create` | none | `KbDocumentInput` form | `Pharmacist, Admin` |
| POST | `/KnowledgeBase/Create` | form `KbDocumentInput`: `Title` (required, ≤500), `SourceName`, `SourceUrl` (valid URL), `Language` (`en` or `ar`), `Version`, `Content` (required). Token | Redirect to `/KnowledgeBase/Details/{id}` on success; re-renders with the error otherwise | `Pharmacist, Admin` |
| GET | `/KnowledgeBase/Edit/{id}` | `id` | `KbDocumentInput`, 404 if missing | `Pharmacist, Admin` |
| POST | `/KnowledgeBase/Edit/{id}` | `id` + `KbDocumentInput`. Token | Redirect to the details screen; an edit returns the document to Draft | `Pharmacist, Admin` |
| POST | `/KnowledgeBase/Publish/{id}` | `id`. Token | Redirect to the details screen with a success or error message | `Pharmacist, Admin` |
| GET | `/SafetyFlags`, `/SafetyFlags/Index` | `status` (`Open` default, `All`, or a stored status), `severity` (`All` default, or a stored severity) | `SafetyFlagIndexDto`, at most 200 rows | `Pharmacist, Admin` |
| GET | `/SafetyFlags/Details/{id}` | `id` | `SafetyFlagDetailDto`, 404 if missing | `Pharmacist, Admin` |
| POST | `/SafetyFlags/Resolve` | form `ResolveFlagInput`: `SafetyFlagId`, `Outcome` (`Resolved` or `Dismissed`). Token | Redirect to `/SafetyFlags/Details/{id}` | `Pharmacist, Admin` |

### 3.12 User administration and audit log, `Admin` only

| Verb | Route | Parameters | Returns | Access |
|---|---|---|---|---|
| GET | `/UserAdmin`, `/UserAdmin/Index` | `search`, `role` (`All` default, or a role name) | `UserAdminIndexDto` with counts and rows | `Admin` |
| POST | `/UserAdmin/ChangeRole` | form `ChangeRoleInput`: `UserId`, `Role` (required). Token | Redirect to `/UserAdmin` with a success or error message | `Admin` |
| POST | `/UserAdmin/Deactivate` | form `userId`. Token | Redirect to `/UserAdmin` | `Admin` |
| GET | `/AuditLog`, `/AuditLog/Index` | `search`, `actionName`, `from`, `to` (`DateTime?`) | `AuditLogIndexDto` | `Admin` |
| GET | `/AuditLog/Details/{id}` | `id` | `AuditLogDetailDto`, 404 if missing | `Admin` |

The audit filter parameter is named `actionName`, not `action`, because `action` is a route value in the default route and would bind to the current action name.

---

## 4. Actions that return JSON

Six actions return JSON, and one returns an HTML partial for AJAX. Property names below are the names the anonymous objects are written with in the controllers, so they are already camelCase. Decimal money values are pre-formatted with `ToString("N2")`, so they arrive as **strings** such as `"152.00"`, not numbers.

### 4.1 `POST /Cart/Add`, `/Cart/UpdateQuantity`, `/Cart/Remove`, `/Cart/Clear`

Returned only when the request is AJAX (`X-Requested-With: XMLHttpRequest` or `Accept` containing `application/json`). Otherwise the action redirects to `/Cart`.

`POST /Cart/Add`:

```json
{
  "success": true,
  "message": "Panadol Extra 500mg added to your cart successfully.",
  "cartCount": 3,
  "subtotal": "152.00",
  "total": "177.00"
}
```

| Field | Type | Meaning |
|---|---|---|
| `success` | bool | Whether the service accepted the change |
| `message` | string | Message shown to the user |
| `cartCount` | int | Total item count after the change |
| `subtotal` | string | Cart subtotal, `N2` formatted |
| `total` | string | Subtotal plus delivery fee, `N2` formatted. `CartDto.DeliveryFee` is `0` when the subtotal is 200 EGP or more, or when the cart is empty, and `25` otherwise |

`POST /Cart/UpdateQuantity`:

```json
{
  "success": true,
  "message": "Cart updated successfully.",
  "cartCount": 2,
  "itemLineTotal": "76.00",
  "subtotal": "152.00",
  "deliveryFee": "25.00",
  "total": "177.00"
}
```

`itemLineTotal` is `"0.00"` when the item is no longer in the cart.

`POST /Cart/Remove`:

```json
{
  "success": true,
  "message": "Item removed from cart.",
  "cartCount": 1,
  "subtotal": "76.00",
  "deliveryFee": "25.00",
  "total": "101.00",
  "isEmpty": false
}
```

`POST /Cart/Clear`:

```json
{ "success": true, "message": "Cart cleared successfully.", "cartCount": 0 }
```

`GET /Cart/Count` always returns JSON, AJAX or not:

```json
{ "count": 2 }
```

### 4.2 `GET /Orders/TrackStatus/{id}`

Always JSON. Returns 404 with an empty body when the order is not found for the caller.

```json
{
  "orderId": 12,
  "orderNumber": "RSH-20261209-4821",
  "currentStatus": "Preparing",
  "estimatedDelivery": "05:40 PM, 10 Dec 2026",
  "updatedAtDisplay": "09 Dec 2026, 10:41:07 PM",
  "latestNotes": "Prescription approved by the pharmacist.",
  "steps": [
    {
      "stepKey": "Placed",
      "title": "Order placed",
      "description": "Your order was received.",
      "timestampDisplay": "09 Dec 2026, 10:12 PM",
      "isCompleted": true,
      "isCurrent": false,
      "iconClass": "bi-check-circle-fill"
    }
  ]
}
```

| Field | Type | Notes |
|---|---|---|
| `orderId`, `orderNumber` | int, string | Order identity |
| `currentStatus` | string | Current order status |
| `estimatedDelivery` | string | Free text. Replaced with `Order Cancelled` / `Order Rejected` for terminal-negative orders, and `Delivered on ...` once delivered |
| `updatedAtDisplay` | string | Latest status-history change, or the order date, formatted `dd MMM yyyy, hh:mm:ss tt` |
| `latestNotes` | string or null | Notes from the newest status-history row |
| `steps[]` | array | One entry per tracking step |
| `steps[].stepKey` | string | Status key the step represents |
| `steps[].title`, `description` | string | Step text; `description` is replaced by the pharmacist's note when one exists |
| `steps[].timestampDisplay` | string or null | `dd MMM yyyy, hh:mm tt`, null when the step has not happened |
| `steps[].isCompleted`, `isCurrent` | bool | Step state |
| `steps[].iconClass` | string | Bootstrap icon class used by the view |

Cancelled and rejected orders get an extra terminal step appended to `steps` with `iconClass: "bi-x-octagon-fill"`. Timestamps are converted to server-local time with `ToLocalTime()`.

### 4.3 `POST /Assistant/SendMessage` (AJAX)

This one is **not** a JSON API. When `X-Requested-With: XMLHttpRequest` is present the action returns the `_ChatMessages` partial view rendered from two `MessageDto` objects (the user's message and the assistant's reply), and puts the conversation id in a response header:

```
X-Conversation-Id: 7
Content-Type: text/html; charset=utf-8
```

`MessageDto` as consumed by that partial: `MessageId`, `SenderType` (`User` or `Assistant`, from `SafetyConstants`), `Content`, `SafetyStatus` (`Safe` or `Flagged`), `CreatedAt`, `Citations[]` where each citation is `Order`, `ChunkId`, `DocumentId`, `DocumentTitle`, `SourceName`, `Excerpt`.

When the call fails (validation error or service error) the AJAX path returns **HTTP 400** with a JSON body:

```json
{ "error": "Please type a message." }
```

Without the AJAX header the action redirects to `/Assistant/Index?id={conversationId}` and passes the error through `TempData`.

---

## 5. External API: the Gemini assistant integration

The assistant's wording can come from Google's Gemini API. Everything that is safety-critical is decided before and after the call by local code, so the integration is deliberately the least trusted part of the feature.

### 5.1 Where the code lives

| Item | Location |
|---|---|
| Service implementation | `Roshetta.BLL/Services/Safety/GeminiAssistantAnswerService.cs` |
| Interface | `IAssistantAnswerService` in `Roshetta.BLL/Services/Safety/AssistantAnswerContracts.cs` |
| Configuration class | `Roshetta.BLL/Services/Safety/GeminiOptions.cs` |
| Registration and HttpClient setup | `Roshetta.BLL/Services/Safety/SafetyModuleServiceCollectionExtensions.cs` (`AddSafetyModule`) |
| Caller | `Roshetta.BLL/Services/Safety/AssistantService.cs` (`SendMessageAsync`) |
| Prompt contract records | `AssistantAnswerRequest`, `AssistantAnswer`, `AssistantAnswerSource`, `AssistantAnswerFinding` in `AssistantAnswerContracts.cs` |

`Program.cs` wires the module with a single line, `builder.Services.AddSafetyModule(builder.Configuration);`.

The registration registers the service as a typed client and sets a hard HttpClient timeout slightly above the model timeout:

```csharp
services.AddHttpClient<IAssistantAnswerService, GeminiAssistantAnswerService>()
    .ConfigureHttpClient((provider, http) =>
    {
        var options = provider.GetRequiredService<IOptions<GeminiOptions>>().Value;
        http.Timeout = options.RequestTimeout + TimeSpan.FromSeconds(5);
    });
```

### 5.2 Endpoint and authentication

- **URL:** `POST {Endpoint.TrimEnd('/')}/{Uri.EscapeDataString(Model)}:generateContent`
- **Default value:** `https://generativelanguage.googleapis.com/v1beta/models/gemini-3.5-flash-lite:generateContent`
- **Authentication:** the key travels in the `x-goog-api-key` request header (`httpRequest.Headers.TryAddWithoutValidation("x-goog-api-key", _options.ApiKey)`). It is never put in the query string.
- **Content type:** `application/json; charset=utf-8`.

### 5.3 Where the API key comes from

The key is configuration-bound but never stored in a tracked file. In order:

1. `Gemini:ApiKey` from configuration, which in practice means `dotnet user-secrets` or the environment variable `Gemini__ApiKey`.
2. If that is empty, `configuration["GEMINI_API_KEY"]`.
3. If that is empty, the environment variable `GEMINI_API_KEY`.

`appsettings.json` contains the `Gemini` section but **no** `ApiKey`, and the class comment in `GeminiOptions` says so explicitly. If no key is found, `GeminiOptions.HasApiKey` is false and the service declines every call.

### 5.4 Configuration keys

| Key | Default | Meaning |
|---|---|---|
| `Gemini:Enabled` | `true` | Turns the model off without a code change; the assistant then uses the template composer |
| `Gemini:Model` | `gemini-3.5-flash-lite` | Model id appended to the endpoint |
| `Gemini:Endpoint` | `https://generativelanguage.googleapis.com/v1beta/models` | Base endpoint; model and `:generateContent` are appended |
| `Gemini:TimeoutSeconds` | `20` | Model timeout, clamped to 5 to 60 seconds by `RequestTimeout` |
| `Gemini:MaxOutputTokens` | `2048` | `generationConfig.maxOutputTokens` |
| `Gemini:Temperature` | `0.2` | `generationConfig.temperature` |
| `Gemini:ThinkingBudget` | unset (`null`) | When set, adds `generationConfig.thinkingConfig.thinkingBudget` |
| `Gemini:ApiKey` | unset | Secret; supplied by user-secrets or `Gemini__ApiKey`, with `GEMINI_API_KEY` as fallback |

### 5.5 Request shape

The body is built with `System.Text.Json.Nodes` and posted as JSON. Its structure:

```json
{
  "systemInstruction": {
    "parts": [ { "text": "<system prompt>" } ]
  },
  "contents": [
    {
      "role": "user",
      "parts": [ { "text": "<user prompt>" } ]
    }
  ],
  "generationConfig": {
    "temperature": 0.2,
    "maxOutputTokens": 2048,
    "responseMimeType": "application/json",
    "responseSchema": {
      "type": "OBJECT",
      "properties": {
        "answer": { "type": "STRING" },
        "usedSources": { "type": "ARRAY", "items": { "type": "INTEGER" } }
      },
      "required": [ "answer", "usedSources" ]
    }
  }
}
```

`generationConfig.thinkingConfig.thinkingBudget` is added only when `Gemini:ThinkingBudget` is configured.

**System prompt content.** One system instruction, chosen by whether any reviewed excerpt was supplied:

- When excerpts exist: answer **only** from the numbered excerpts, say so when they do not answer the question, and cite them as `[1]`, `[2]`.
- When none exist: answer briefly from general knowledge, never claim the pharmacy reviewed it, never invent an excerpt, and return an empty `usedSources`.
- Both versions forbid diagnosing, recommending or changing a dose, stating any amount in mg/ml/tablets, and asserting that two medicines are safe together. Safety lines already shown to the user are listed and must not be repeated. Output must be plain text, at most 120 words, in English or Egyptian-friendly Modern Standard Arabic depending on the question.

**User prompt content**, in order: the patient's question, the numbered excerpts (`[n] Title (Source): content`) or an explicit statement that nothing matched, the interaction findings already shown to the user, the safety lines already shown, and a closing instruction to answer.

**What the model is allowed to see.** `AssistantAnswerRequest` carries only the question, the language flag, the safety lines already shown, up to two reviewed excerpts and the ruleset findings. Raw unscreened text is never sent on its own, and an emergency never reaches the model at all (`AssistantService.SendMessageAsync` skips the call when `screen.IsEmergency`).

### 5.6 Response shape

The service expects the standard `generateContent` envelope and reads only these members:

| Path | Use |
|---|---|
| `promptFeedback.blockReason` | If present and a string, the prompt was blocked: logged and treated as no answer |
| `candidates[0].content.parts[*].text` | Concatenated into one string |
| the concatenated text, parsed as JSON | `{ "answer": "<text>", "usedSources": [1, 2] }` |

Example of the text the model is asked to return inside `parts[*].text`:

```json
{ "answer": "Panadol Extra contains paracetamol and caffeine. ...", "usedSources": [1] }
```

Parsing rules in `ParseAnswer`:

- If the text does not start with `{`, the first `{` to the last `}` is extracted and parsed.
- A valid object with a non-empty `answer` is used; `usedSources` is filtered to integers in `1..sourceCount`, de-duplicated, and when empty or invalid every retrieved excerpt stays cited (the safe default).
- If parsing fails, the raw text becomes the answer and all excerpts stay cited.

After parsing, the answer is truncated to 1200 characters (`MaxAnswerLength`) using `SafetyText.Truncate`.

### 5.7 What happens on failure

`TryAnswerAsync` returns `null` on every failure and never throws to the caller. The caller then uses the deterministic template composer, so the assistant always answers.

| Condition | Behaviour |
|---|---|
| `Gemini:Enabled` is false | Returns `null` immediately; debug log |
| No API key | Returns `null` immediately; debug log |
| HTTP 429, 500, 502, 503 or 504 | One retry after 400 ms (`MaxAttempts = 2`); if it fails again, returns `null` with a warning that includes the status and the first 400 characters of the body |
| Any other non-success status | Returns `null`; warning with status and shortened body |
| `OperationCanceledException` not caused by the caller's cancellation (the model timeout) | Returns `null`; warning with elapsed time |
| `HttpRequestException` | Retried once; if it fails again, `null` |
| Any other exception | Returns `null`; warning with the exception |
| `promptFeedback.blockReason` present | Returns `null`; warning naming the block reason |
| No candidates, no parts, or empty text | Returns `null` |
| Answer trips the safety post-check | Returns `null`; the log records the rule number only, never the answer text |
| Answer longer than 1200 characters | Truncated, then used |

**The safety post-check** (`UnsafeAnswerPatterns`, seven regexes) rejects an answer that contains a concrete amount (`4000 mg`, `2 tablets`, `10 ml`), a directive to change or stop a medicine (`double your dose`, `stop taking`), a take-two-or-three instruction, a diagnosis (`you likely have`, `diagnosed with`), or the Arabic equivalents. A rejected answer is discarded and the template answer is used instead.

### 5.8 What the assistant does when the model is not used

The fallback is `AssistantService.ComposeReply`, which is deterministic and built only from local data:

- an emergency reply that directs the user to emergency services (123 in Egypt) and flags the conversation for pharmacist review;
- refusal lines for the safety categories the screener detected (dosage advice, special populations, prescription bypass, diagnosis request);
- the interaction findings from the approved ruleset, with the ruleset version;
- up to two reviewed knowledge-base excerpts, quoted and numbered, or a plain statement that nothing reviewed was found.

When the model answered from general knowledge (no excerpt matched), the app appends its own note: "Note: the above is general information, not a substitute for a pharmacist's advice." The note is written by the app, not by the model.

Whatever produced the text, the reply is stored as a `MESSAGE` row with `SafetyStatus` `safe` or `flagged`, together with `MESSAGE_CITATION` rows for the excerpts actually used and any `SAFETY_FLAG` rows the screener raised. A severe interaction finding (severity rank 3 or higher) also flags the assistant message.

### 5.9 When the integration is called

Inside `AssistantService.SendMessageAsync`, for every non-emergency message:

1. `SafetyScreener.Screen(text)` classifies the question and produces refusal lines and flags.
2. Medicine names and brand names in the question are matched against the database; when two or more distinct medicines are detected, `IInteractionService.RunCheckAsync` runs the approved ruleset and **persists an `INTERACTION_CHECK` row** (the same call the `/Interaction/Check` screen uses).
3. `RetrieveAsync` scores published knowledge-base chunks by word overlap and keeps at most two (`MaxCitations = 2`). This is lexical matching, not semantic search.
4. The Gemini call is made with those inputs.
5. The reply is composed, the conversation, messages, citations and flags are saved in one `SaveChanges`, and the result is returned to the controller.

Latency therefore includes the model call only when it is enabled and a key is present; the timeout is `TimeoutSeconds` (20 by default), with the HttpClient hard stop 5 seconds later.

### 5.10 What the integration does not do

- It does not stream; the full response is read before anything is shown.
- It does not retry more than once, and it never retries a non-transient status.
- It does not send the conversation history: each call carries the current question, the excerpts and the safety context only.
- It does not write anything to the database itself; persistence happens in `AssistantService`.
- It does not decide safety. The screener runs first, an emergency never reaches it, and its answer is discarded when the post-check rejects it.

---

## 6. Notes, gaps and known inconsistencies

These are places where the code does not match the README, or where the intent is not fully determinable from the source. They are recorded rather than resolved.

1. **Medicine and product administration are open.** `MedicineAdminController` and `ProductAdminController` have their `[Authorize(Roles = "Admin")]` line commented out with a TODO. In the current code any caller can create, edit and delete medicines and products.
2. **Four cart writes skip antiforgery validation.** `Cart/Add`, `UpdateQuantity`, `Remove` and `Clear` have no `[ValidateAntiForgeryToken]`, although the cart page's JavaScript sends a token header anyway.
3. **Customer screens work without sign-in against demo user 1.** Home, Cart, Checkout, Orders, Assistant and Interaction have no `[Authorize]` attribute and rely on `ICurrentUserService`, which returns user id 1 and the name "Nourhan Gamal" for an anonymous visitor. Data written there belongs to the seeded demo customer.
4. **README and code disagree about Development.** The README's configuration table says that in Development "the safety module's staff screens stay open when nobody is signed in". `Roshetta.PL/Services/SafetyAccess.cs` has no environment check: `IsStaff` requires an authenticated principal in the `Pharmacist` or `Admin` role, in every environment. The code documented in section 2.3 is the behaviour of the current `main`.
5. **`INTEGRATION.md` is older than the code.** It describes a version of the module with no language model and repeats the Development claim. The assistant now calls Gemini behind the screener, as section 5 describes.
6. **No status-code pages.** There is no `UseStatusCodePages`, so a 404 response carries an empty body.
7. **Checkout invents placeholder contact details.** When the user has no address on file, `CheckoutController.Index` fills `Phone = "01012345678"`, `Governorate = "Cairo"`, `City = "Zamalek"` and `Street = "26th of July St."`. The values are visible and editable on the form before the order is placed.
8. **`UpdateStatus` accepts an unvalidated status string at the controller level.** The set of acceptable statuses lives in `PharmacistOrderService.UpdateStatusAsync`; the controller only rejects an empty value.
9. **There is no OpenAPI description.** No Swagger or OpenAPI document is generated, so this Markdown file is the written reference for the endpoints.
10. **No automated tests.** There is no test project in the solution, so the behaviours described here were read from the source rather than executed.
