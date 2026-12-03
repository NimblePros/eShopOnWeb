# Issue #393: NDepend naming findings

Issue: https://github.com/NimblePros/eShopOnWeb/issues/393
Parent: #98 (Address Issues from NDepend Report)

## Current state of each finding

Checked against `main` as of 2026-12-02.

| Rule | Report location | Current state | Action |
|---|---|---|---|
| ND2003 abstract base class should end in `Base` | `BaseEntity`, `LookupData`, `BaseMessage` | All three still exist. `BaseMessage` also has abstract subclasses `BaseRequest` and `BaseResponse`, which follow the same `Base*` prefix and are used in about 38 files. The natural rename `EntityBase` would match the name of `NimblePros.SharedKernel.EntityBase`, which ApplicationCore already references, so files that import both namespaces would hit an ambiguous reference. | Justify; no change. The `Base` prefix is this sample's consistent convention, and a rename would touch about 50 files and add a name clash just to satisfy a style rule. |
| ND2014 type and namespace share a name | `Basket`, `Order` (entities vs. `Web.Pages.Basket` / `Web.Pages.Order`) | Razor Pages namespaces follow the `Pages/Basket` and `Pages/Order` folders, which set the `/Basket/*` and `/Order/*` URLs | Justify; no change. Renaming the folders would change public URLs. |
| ND2014 | `Constants` (`Web/Constants`, `BlazorShared/Authorization/Constants`) vs. the `ApplicationCore.Constants` namespace | The `Microsoft.eShopWeb.ApplicationCore.Constants` namespace holds only `AuthorizationConstants` | **Fix**: move `AuthorizationConstants` into the `Microsoft.eShopWeb.ApplicationCore` namespace and folder |
| ND2014 | `BasketComponent/Basket` view component | The class `Basket : ViewComponent` matches the `Basket` entity and the `Pages.Basket` namespace | **Fix**: rename it to `BasketViewComponent`. MVC drops the `ViewComponent` suffix, so the component is still named `"Basket"` and still uses `Components/Basket/Default.cshtml`. |
| ND2014 | `eShopWeb.AspireServiceDefaults/Extensions` | The class `Extensions` matches the `Microsoft.Extensions` namespace | **Fix**: rename it to `ServiceDefaultsExtensions`. All callers use its extension methods, so no call site changes. |
| ND2020 the same method name with different capitalization | `AuthenticateEndpoint.AuthenticateRequest` | `AuthenticateRequest.Username` / `AuthenticateResponse.Username` (`get_Username`) vs. Identity's `UserName` used everywhere else. `MyAccountModel.Username` has the same problem. | **Fix**: rename the properties to `UserName`. Keep the API wire name `username` with `[JsonPropertyName("username")]` so API clients don't break. Keep the MyAccount label text "Username" with `[Display(Name = "Username")]`. |

## Assumptions
- The public API JSON contract (`username` in the authenticate request and response) must not change.

## Phase 1: Changes
- [ ] Move `AuthorizationConstants` to the `Microsoft.eShopWeb.ApplicationCore` namespace and update usings.
- [ ] Rename the `Basket` view component to `BasketViewComponent`.
- [ ] Rename the Aspire `Extensions` class to `ServiceDefaultsExtensions`.
- [ ] Rename `Username` to `UserName` in `AuthenticateRequest`, `AuthenticateResponse`, and `MyAccountModel`, keeping the wire and display names.

## Phase 2: Automated tests
- [ ] PublicApiIntegrationTests: the authenticate endpoint accepts a raw `{"username": ..., "password": ...}` body and returns `"username"` in the response JSON, which pins the wire contract.
- [ ] Existing FunctionalTests that render the layout (which calls `Component.InvokeAsync("Basket")`) cover the view component rename.

## Phase 3: Review
- [ ] A separate agent with fresh context reviews the full diff.
- [ ] Address its significant findings.

## Phase 4: Verification
- [ ] `dotnet ./BuildTestFormat.cs` passes (build, all tests, format).
