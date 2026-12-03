# Issue #410: Remove duplicate user/role DTOs between BlazorAdmin and PublicApi

Issue: https://github.com/NimblePros/eShopOnWeb/issues/410
Parent: #394 (NDepend ND2012 duplicate type names), part of #98

## Current state

Checked against `main` as of 2026-12-03. All 16 names are defined in both
`src/BlazorAdmin/Models` and `src/PublicApi`.

## Decision: rename the BlazorAdmin copies, don't share them

The two sides don't have the same shape, so they can't share one definition:

- The PublicApi types inherit `BaseRequest`/`BaseResponse` and carry `RoleDto`/`UserDto`.
  Several requests are route-bound with `init` constructors.
- The BlazorAdmin types carry DataAnnotations validation (used by `EditForm`) and the client
  `User`/`Role` models.
- `GetRoleMembershipRequest` has different property names on each side (`Name` vs. `RoleName`).

Renaming the PublicApi side would change the Swagger schema names, which is a public
contract. Renaming the BlazorAdmin side changes no wire format, because System.Text.Json
binds by property name. So the BlazorAdmin copies get a consistent `Model` suffix, matching
their `BlazorAdmin.Models` namespace (for example, `CreateRoleRequest` becomes
`CreateRoleRequestModel`).

None of these types goes through the local-storage cache (`typeof(T).Name` keys), so no
cache keys change.

## Assumptions
- The JSON contract between BlazorAdmin and PublicApi must not change. Only C# type names
  change; property names stay the same.

## Phase 1: Rename
- [x] Rename the 16 types and their files in `src/BlazorAdmin/Models`, appending `Model`.
- [x] Update usages in the BlazorAdmin services, interfaces, and Razor pages.

## Phase 2: Automated tests
- [x] No behavior changes. The existing PublicApiIntegrationTests cover the endpoints (they
      use the PublicApi types, which are unchanged). The build checks every BlazorAdmin
      usage. Do not add tests that only exist to cover a rename.

## Phase 3: Review
- [x] A separate agent with fresh context reviews the full diff. It found no correctness,
      wire-contract, cache-key, security, performance, or accessibility problems, and agreed
      that renaming beats sharing here.
- [x] Address significant findings:
  - **Fixed:** `DeleteRoleRequest`, `DeleteUserRequest`, and `GetRoleMembershipRequest` were
    never used. The services put those ids and names in the URL. They were deleted instead
    of renamed.
  - **Out of scope, already tracked:** the catalog-model duplicates are covered by #411, and
    `IndexModel`, `InputModel`, `Constants`, and the extension classes by #412.
  - **Kept:** the reviewer noted the double suffix (`...RequestModel`). It is applied
    consistently and matches the namespace, so it stays.

## Phase 4: Verify
- [x] Re-run the duplicate-name scan: none of the 16 names is defined twice.
- [x] `dotnet ./BuildTestFormat.cs` passes.
