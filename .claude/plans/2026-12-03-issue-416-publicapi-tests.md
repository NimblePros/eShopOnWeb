# Issue #416: NDepend ND1600 — add tests for PublicApi

Issue: https://github.com/NimblePros/eShopOnWeb/issues/416
Parent: #397 (NDepend ND1600 code should be tested, split per project)

## Current state

Running PublicApiIntegrationTests alone with coverlet on this branch gives PublicApi 1024/1085
lines (the issue's 70.8% baseline was measured on an older commit). Uncovered lines that matter:

- `ImageValidators.cs`: every line. The class has no callers anywhere in the solution.
- `DeleteRoleEndpoint`: the success path (delete + 204) and the "role has no name" branch.
- `DeleteUserEndpoint`: the success path (delete + 204).
- `UpdateRoleEndpoint`: `RoleManager.UpdateAsync` failure branch.
- `SaveRolesForUserEndpoint`: user with no user name; `AddToRolesAsync` failure;
  `RemoveFromRolesAsync` failure with rollback of the added roles.
- `RoleMembershipGetByNameEndpoint` / `UserGetRolesByIdEndpoint`: null-result branches.

Other uncovered lines are closing braces after `ThrowError` (never reachable), unused
`(Guid correlationId)` response constructors, and the seed-failure log in
`WebApplicationExtensions`. Those are left alone.

## Assumptions / decisions

- Identity failure branches and empty-name entities can't be produced through the real
  host (Identity's validators and the endpoints' own pre-checks reject them first). They are
  tested as endpoint unit tests: FastEndpoints `Factory.Create<T>` with NSubstitute
  `UserManager`/`RoleManager`.
- Those unit tests need a project that references PublicApi. Adding PublicApi to UnitTests
  would put two web app projects (Web and PublicApi, each with `Program` and
  `appsettings.json`) into one output, so a new `tests/PublicApiUnitTests` project is added,
  mirroring UnitTests (xUnit v3, NSubstitute, coverlet.MTP). CI picks it up via the solution.
- `ImageValidators` is unused. It gets unit tests as the issue asks; whether to wire it up
  or delete it is filed as #423 rather than decided here.
- The null-result branches in the two GET endpoints are tested, pinning current behavior
  (404), even though Identity's stores never return null today.

## Phase 1: Integration tests (tests/PublicApiIntegrationTests)

- [x] `DeleteRoleEndpointTest`: deleting an unassigned role returns 204 and the role is gone.
- [x] `DeleteUserEndpointTest`: deleting a newly created user returns 204 and the user is gone.

## Phase 2: New unit test project (tests/PublicApiUnitTests)

- [x] Create the project, add it to `eShopOnWeb.slnx`.
- [x] `ImageValidatorsTests`: valid extensions (case-insensitive), invalid/missing extension,
      null, empty, exactly max size, one byte over max.
- [x] `DeleteRoleEndpoint`: role with no name → validation failure; delete not called.
- [x] `UpdateRoleEndpoint`: `UpdateAsync` failure → validation errors carry Identity errors.
- [x] `SaveRolesForUserEndpoint`: no user name → failure; add failure → Identity errors and
      no remove; remove failure → added roles rolled back and Identity errors reported;
      remove failure with nothing added → no rollback call.
- [x] `RoleMembershipGetByNameEndpoint` / `UserGetRolesByIdEndpoint`: null result → NotFound.

## Phase 3: Review

- [x] A separate agent with fresh context reviews the full diff.
- [x] Address all significant findings, or record why one is skipped.

## Phase 4: Verify

- [x] Re-run coverage and record the new PublicApi number.
- [x] `dotnet ./BuildTestFormat.cs` runs clean.

## Review notes

- Fixed (source change): `CreateRoleEndpoint` sent no response when `RoleManager.CreateAsync`
  failed, so the client got an empty success. It now reports Identity errors as a 400 like
  `UpdateRoleEndpoint`, and its OpenAPI description lists 201/400/409. New test
  `CreateRoleEndpointTests` fails on the old code.
- Added: `DeleteUserFromRoleEndpoint` role-with-no-name test; `SaveRolesForUser` no-user-name
  test now also asserts no remove.
- Filed #422: delete endpoints ignore a failed `IdentityResult` and still return 204 (also
  notes the dead null branches as an alternative to pinning them).
- Filed #423: `ImageValidators` has no callers.
- Skipped: CRLF finding. The new files were checked and contain no CR characters.
- Mutation check: removing the rollback, changing `<=` to `<` on the image size limit,
  removing the role-name guard, and dropping the Identity error code each fail a new test.

## Result

PublicApi line coverage (PublicApiIntegrationTests + PublicApiUnitTests): 1024/1085 (94.4%)
before, 1060/1085 (97.7%) after. Remaining misses are closing braces after `ThrowError`,
unused `(Guid correlationId)` response constructors, and the seed-failure log in
`WebApplicationExtensions`.
