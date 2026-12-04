# Issue #426 — PublicApi: tidy remaining endpoint error-path inconsistencies

https://github.com/NimblePros/eShopOnWeb/issues/426 (follow-up from #422 / #425; relates to #397)

## Assumptions

- `UserManager.GetUsersInRoleAsync` and `GetRolesAsync` never return null with the EF Identity
  stores (unknown roles yield an empty list; the integration test
  `ReturnsEmptyListGivenInvalidName` already pins 200 + empty list). Removing the null branches
  changes no observable behavior, so the dead branches are removed rather than documented.
- `RoleMembershipGetByNameEndpoint` keeps returning 200 + empty list for unknown roles; turning that
  into a 404 would be a behavior change outside this issue's scope.

## Phase 1 — DeleteUserEndpoint consistent 400

- [x] Replace `TypedResults.BadRequest()` for the default admin with
      `ThrowError(r => r.UserId, "The default admin user cannot be deleted.")`.
- [x] Drop `BadRequest` from the result union.
- [x] Unit test: default admin delete throws `ValidationFailureException` with a `UserId` failure
      and never calls `DeleteAsync` (`tests/PublicApiUnitTests`).
- [x] Integration test: default admin delete still returns 400 and the body is a problem response
      naming `userId` (`tests/PublicApiIntegrationTests`).

## Phase 2 — Remove dead null branches

- [x] `RoleMembershipGetByNameEndpoint`: drop the `members is null` branch; result type becomes
      `Ok<GetRoleMembershipResponse>`.
- [x] `UserGetRolesByIdEndpoint`: drop the `rolesForUser is null` branch (keep user-not-found 404).
      Also fix its OpenAPI `Produces<GetUserResponse>` to `Produces<GetUserRolesResponse>` and
      declare the 404.
- [x] Replace the unit tests that pinned the null branches with tests of the real behavior
      (members/roles mapped into the response).

## Phase 3 — Independent review

- [x] Separate agent reviews the full diff (correctness, coverage, security, performance,
      accessibility).
- [x] Address significant findings. None were significant. Two nits were fixed: the integration
      test now checks that the error sits under the `userId` key, and a "user has no roles" unit
      test was added.
- Extra scope: removed `DeleteUserEndpoint`'s `Produces(409)`. Nothing returns 409; Identity
  failures go out as a 400 problem response since #425.

## Phase 4 — Verification

- [x] `dotnet ./BuildTestFormat.cs` passes after the last change.
