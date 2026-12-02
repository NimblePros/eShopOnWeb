# Issue #392: NDepend visibility and design findings

Issue: https://github.com/NimblePros/eShopOnWeb/issues/392
Parent: #98 (Address Issues from NDepend Report)

## Current state of each finding

The NDepend sample report was taken from an older snapshot. Each finding below was checked against `main` as of 2026-12-02.

| Rule | Report location | Current state | Action |
|---|---|---|---|
| ND1804 public const fields | `AuthorizationConstants`, `BlazorShared/Authorization/Constants`, both `BaseUrlConfiguration`, `AppIdentityDbContextSeed`, `JwtSettings`, `ConfigureCookieSettings`, `Web/Constants` | The rule guards against a library changing a `const` value while consumers keep the old value compiled in. Every assembly here is built and deployed from this one solution, so the values cannot drift. Several must be compile-time constants: `Constants.Roles.*` and `RoleCombinations.ADMIN_PORTAL_ROLES` are used in `[Authorize(Roles = ...)]` attributes, and `AuthorizationConstants.DEFAULT_ADMIN_USERNAME` and `ADMIN_PORTAL_ROLES` are built from other constants | Justify; no change |
| ND1306 visible nested types | `CatalogItem` | BlazorShared `CatalogItem` no longer has nested types | Already fixed; no change |
| ND1306 | `BlazorShared/Authorization/Constants` | `Constants.Roles`, `DemoUsers`, `RoleCombinations` are static classes of constants, used to group names (`Constants.Roles.ADMINISTRATORS`). Flattening them would change 30+ call sites for no behavior change | Justify; no change |
| ND1310 attribute not sealed | `EndpointAttribute` | Not sealed, no `AttributeUsage`; only applied to classes and read with `GetCustomAttribute<EndpointAttribute>()` | **Seal**; add `[AttributeUsage(AttributeTargets.Class)]` |
| ND1806 abstract class public ctor | `PublicApi/BaseResponse` | Two `public` constructors | **Make `protected`**; drop the redundant `: base()` / `base.` |
| ND1807 public members of non-public type | `RefreshBroadcast` | `internal sealed` class with `public` `Instance`, `RefreshRequested`, `CallRequestRefresh` | **Make members `internal`** |
| ND1212 empty interface | `IAggregateRoot` | Marker interface used as a generic constraint by `IRepository<T>`, `IReadRepository<T>`, `EfRepository<T>` so only aggregate roots get repositories | Justify; no change |
| ND1701 potentially dead methods | parameterless ctors of `Address`, `CatalogItemOrdered`, `Order`, `OrderItem` | `private` ctors that EF Core calls through reflection during materialization | False positive; no change |
| ND1001 too many methods | `ManageController` | Replaced by `Pages/Manage/*` Razor Pages (#308) | Already fixed; no change |

## Changes
- [x] `EndpointAttribute`: `sealed`, `[AttributeUsage(AttributeTargets.Class)]`.
- [x] `BaseResponse`: `protected` constructors.
- [x] `RefreshBroadcast`: `internal` members.

## Automated tests
- [x] UnitTests: `CatalogLookupDataService.List()` requests the endpoint named by `EndpointAttribute` for `CatalogBrand` and `CatalogType`. Nothing tested this reflection lookup before.
- `BaseResponse` and `RefreshBroadcast` changes are visibility-only and enforced by the compiler; PublicApi integration tests already construct every `BaseResponse` subclass.

## Verification
- [x] `dotnet ./BuildTestFormat.cs` passes (build, all tests, format): 468 tests across 6 projects, format clean.
