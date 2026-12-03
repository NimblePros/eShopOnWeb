# Issue #393: NDepend naming findings

Issue: https://github.com/NimblePros/eShopOnWeb/issues/393
Parent: #98 (Address Issues from NDepend Report)

## Current state of each finding

Checked against `main` as of 2026-12-02.

| Rule | Report location | Current state | Action |
|---|---|---|---|
| ND2003 abstract base class should end in `Base` | `BaseEntity`, `LookupData`, `BaseMessage` | All three still exist. `BaseMessage` also has abstract subclasses `BaseRequest` and `BaseResponse`, which follow the same `Base*` prefix and are used in about 38 files. The natural rename `EntityBase` would also duplicate `NimblePros.SharedKernel.EntityBase` (ApplicationCore references that package, though it imports the namespace in only one file today). `LookupData` has no prefix; it is a small BlazorShared DTO base for `CatalogBrand`/`CatalogType`. | Justify; no change. The `Base` prefix is this sample's consistent convention, and renaming the hierarchy would touch about 50 files for a style rule. `LookupData` is left as is to avoid churning the BlazorAdmin lookup services for a name-only change. |
| ND2014 type and namespace share a name | `Basket`, `Order` (entities vs. `Web.Pages.Basket` / `Web.Pages.Order`) | Razor Pages namespaces follow the `Pages/Basket` and `Pages/Order` folders, which set the `/Basket/*` and `/Order/*` URLs | Justify; no change. Razor Pages derives namespaces and routes from these folders. Renaming them, or adding explicit `@page` routes to keep the URLs, is churn with no behavior benefit. |
| ND2014 | `Constants` (`Web/Constants`, `BlazorShared/Authorization/Constants`) vs. the `ApplicationCore.Constants` namespace | The `Microsoft.eShopWeb.ApplicationCore.Constants` namespace holds only `AuthorizationConstants` | **Fix**: move `AuthorizationConstants` into the `Microsoft.eShopWeb.ApplicationCore` namespace and folder |
| ND2014 | `BasketComponent/Basket` view component | The class `Basket : ViewComponent` matches the `Basket` entity and the `Pages.Basket` namespace | **Fix**: rename it to `BasketViewComponent`. MVC drops the `ViewComponent` suffix, so the component is still named `"Basket"` and still uses `Components/Basket/Default.cshtml`. |
| ND2014 | `eShopWeb.AspireServiceDefaults/Extensions` | The class `Extensions` matches the `Microsoft.Extensions` namespace | **Fix**: rename it to `ServiceDefaultsExtensions`. All callers use its extension methods, so no call site changes. |
| ND2020 the same method name with different capitalization | `AuthenticateEndpoint.AuthenticateRequest` | `AuthenticateRequest.Username` / `AuthenticateResponse.Username` (`get_Username`) vs. Identity's `UserName` used everywhere else. `MyAccountModel.Username` has the same problem. | **Fix**: rename the properties to `UserName`. Keep the API wire name `username` with `[JsonPropertyName("username")]` so API clients don't break. Keep the MyAccount label text "Username" with `[Display(Name = "Username")]`. |

## Assumptions
- The public API JSON contract (`username` in the authenticate request and response) must not change.

## Phase 1: Changes
- [x] Move `AuthorizationConstants` to the `Microsoft.eShopWeb.ApplicationCore` namespace and update usings.
- [x] Rename the `Basket` view component to `BasketViewComponent`.
- [x] Rename the Aspire `Extensions` class to `ServiceDefaultsExtensions`.
- [x] Rename `Username` to `UserName` in `AuthenticateRequest`, `AuthenticateResponse`, and `MyAccountModel`, keeping the wire and display names.

## Phase 2: Automated tests
- [x] PublicApiIntegrationTests: the authenticate endpoint accepts a raw `{"username": ..., "password": ...}` body and returns `"username"` in the response JSON, which pins the wire contract.
- [x] Existing FunctionalTests that render the layout (which calls `Component.InvokeAsync("Basket")`) cover the view component rename.

## Phase 3: Review
- [x] A separate agent with fresh context reviews the full diff.
- [x] Address its significant findings.

## Phase 4: Verification
- [x] `dotnet ./BuildTestFormat.cs` passes (build, all tests, format).

## Review outcome
- Independent review found no blocking issues. Applied: the new test uses `Constants.DemoUsers.DEMO_USER`; the ND2003 and ND2014 justifications above are reworded.
- Left as is: the test folder/namespace `UnitTests.ApplicationCore.Constants` (test assemblies are not part of the NDepend analysis); the MyAccount label text is pinned by `[Display]` only, not by a test.

## Verification results
- `dotnet ./BuildTestFormat.cs`: build OK, all tests passing (AppHost 6, EndToEnd 2 + 1 skipped, Functional 87, Integration 20, PublicApiIntegration 159, Unit 189), format clean.
