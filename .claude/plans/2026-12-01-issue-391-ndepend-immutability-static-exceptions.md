# Issue #391: NDepend immutability, static design and exception-type findings

Issue: https://github.com/NimblePros/eShopOnWeb/issues/391
Parent: #98 (Address Issues from NDepend Report)

## Current state of each finding

The NDepend sample report was taken from an older snapshot. Each finding below was checked against `main` as of 2026-12-01.

| Rule | Report location | Current state | Action |
|---|---|---|---|
| ND1900 readonly fields | `Buyer._paymentMethods` "and others" | `IDE0044` finds `Buyer._paymentMethods` plus 8 test fields (`CreateCatalogItemEndpointTest`, `CreateRoleEndpointTest`, `CustomerOrdersWithItemsSpecification`) | **Make readonly**; raise `dotnet_style_readonly_field` to `warning` so `dotnet format --verify-no-changes` keeps it fixed |
| ND1902 mutable static field | `BlazorAdmin/Authorization/UserInfo.Anonymous` | A single shared, mutable instance returned by `GetCurrentUserEndpoint` | **Return a new instance per call** (static property) |
| ND1902 (same) | `PublicApi/AuthEndpoints/AuthenticateEndpoint.UserInfo.cs` | `UserInfo` and its `ClaimValue` are never referenced in PublicApi | **Delete both (dead code)** |
| ND1206 stateless class | `AuthorizationConstants` | Only constants | **Make `static`** |
| ND1207 uninstantiated | `PaymentMethod` | Part of the `Buyer` aggregate, which is a domain-model example and is not mapped in `CatalogContext`. Instances would come from EF materialization | Justify; no change |
| ND1207 | `BasketNotFoundException` | Never thrown or caught | **Delete**; update docs that name it as an example |
| ND1207 | `Cookies` (BlazorAdmin) | Never registered or used; its JS helpers `getCookie`/`deleteCookie` are only for it | **Delete class, its `JSInteropConstants`, and the JS helpers** |
| ND1207 | `FileItem` (Infrastructure) | Never referenced | **Delete** |
| ND1207 | `ClaimValue` (BlazorAdmin) | Instantiated by `GetCurrentUserEndpoint` and deserialized by BlazorAdmin | False positive (old snapshot); no change |
| ND1208 could be static | `HttpService` | `ToJson`, `FromHttpResponseMessage` use no instance state; options are rebuilt per call | **Make static**, cache `JsonSerializerOptions` |
| ND1208 | `OrderItemViewModel` | `Discount => 0` is never used | **Remove `Discount`** |
| ND2207 too-general exception | `DeleteRoleEndpoint` | `throw new System.Exception("Unknown role to delete")` → 500 | **`ThrowError` (400)**, matching `SaveRolesForUserEndpoint` |
| ND2207 | `SaveRolesForUserEndpoint` | Already uses `ThrowError` | None |
| ND2207 | `ManageController` (now `Pages/Manage/*`) | 9 `ApplicationException` throws in Disable2fa, ExternalLogins, GenerateRecoveryCodes, MyAccount; plus `EmailVerificationService` | **`InvalidOperationException`** (unexpected state / failed operation) |

## Phase 1: Immutability (ND1900, ND1902)
- [x] `Buyer._paymentMethods` readonly; test fields readonly.
- [x] `.editorconfig`: `dotnet_style_readonly_field = true:warning`.
- [x] BlazorAdmin `UserInfo.Anonymous` → `static UserInfo Anonymous => new();`.
- [x] Delete PublicApi `AuthenticateEndpoint.UserInfo.cs` and `AuthenticateEndpoint.ClaimValue.cs`.

## Phase 2: Static design / dead code (ND1206–ND1208)
- [x] `AuthorizationConstants` → `static class`.
- [x] Delete `BasketNotFoundException`; update `docs/getting-started-for-beginners.md`.
- [x] Delete `Cookies`, `JSInteropConstants.DeleteCookie/GetCookie`, and the `getCookie`/`deleteCookie` JS in `Pages/Admin/Index.cshtml`.
- [x] Delete `FileItem`.
- [x] `HttpService`: static `ToJson`/`FromHttpResponseMessage`, static readonly `JsonSerializerOptions`.
- [x] Remove `OrderItemViewModel.Discount`.

## Phase 3: Exception types (ND2207)
- [x] `DeleteRoleEndpoint`: `ThrowError(r => r.RoleId, ...)`; document 400 response.
- [x] `Pages/Manage/*` and `EmailVerificationService`: `ApplicationException` → `InvalidOperationException`.

## Automated tests
- [x] UnitTests: `UserInfo.Anonymous` returns a fresh unauthenticated instance each time, so mutating one does not leak into the next.
- [x] UnitTests: update `EmailVerificationService` test to expect `InvalidOperationException`.
- [x] Existing FunctionalTests (`GetCurrentUserEndpointTest`) and PublicApiIntegrationTests (`DeleteRoleEndpointTest`) still pass.
- Assumption: a role with an empty name cannot be created through `RoleManager`, so the `DeleteRoleEndpoint` 400 branch has no integration test.

## Phase 4: Independent review
- [x] Separate agent reviews the full diff with fresh context.
- [x] Address significant findings or record why not.

## Phase 5: Verification
- [x] `dotnet ./BuildTestFormat.cs` passes (build, all tests, format).

## Review findings
- Unused `using` added to `DeleteRoleEndpoint`: removed.
- `UpdateRoleEndpoint.BuiltInRoles` was a `static readonly string[]` (same ND1902 pattern): changed to `ImmutableArray<string>`. Not `FrozenSet`, because `Contains(null)` with `StringComparer.OrdinalIgnoreCase` would throw for a role with a null name.
- `HttpService._jsonOptions` is a static field of a mutable type: kept on purpose. Caching `JsonSerializerOptions` is the recommended pattern (CA1869), options become read-only after first use, and `ApplicationCore/Extensions/JsonExtensions.cs` already does the same. Justified in the PR.
- No test for the `DeleteRoleEndpoint` 400 branch: the PublicApi tests are all integration tests against a real `RoleManager`, which will not create a role with an empty name, and there is no endpoint unit-test harness. Left as is.
- `PaymentMethod` and BlazorAdmin `ClaimValue` justifications go in the PR body.
