# Issue #418: NDepend ND1600 — add tests for ApplicationCore

Issue: https://github.com/NimblePros/eShopOnWeb/issues/418
Parent: #397 (NDepend ND1600 code should be tested, split per project)

## Current state

ApplicationCore line coverage is 98.3% on `main` @ aa7138a. Gaps named in the issue:

- `OrderCreatedHandler` has no tests.
- `DuplicateException`, `RoleStillAssignedException`, and the `EmptyBasketOnCheckoutException`
  overloads that take a message.
- `CatalogBrand` and `CatalogType` constructors.
- Private parameterless constructors that exist only for EF Core materialization
  (`BasketItem`, `Buyer`, `Address`, `CatalogItemOrdered`, `Order`, `OrderItem`).

## Assumptions

- The private EF constructors can't be called from tests without reflection, and calling
  them that way would assert nothing useful. Mark them
  `[ExcludeFromCodeCoverage(Justification = ...)]` instead. Coverlet and NDepend both
  honor the attribute. This is the "excluded with justification" option the issue allows.
- `OrderCreatedHandler` keeps its current behavior, including the placeholder recipient
  `to@test.com`. Tests pin down the current behavior and don't change it.

## Phase 1: Unit tests (tests/UnitTests)

- [x] `ApplicationCore/Entities/OrderTests/OrderCreatedHandlerHandle.cs`: sends one email
      with subject "Order Created" and a body that names the order id.
- [x] `ApplicationCore/Exceptions/*Constructor.cs`: each constructor overload of
      `DuplicateException`, `RoleStillAssignedException`, and `EmptyBasketOnCheckoutException`
      keeps its message (and inner exception).
- [x] `CatalogBrandTests/CatalogBrandConstructor.cs` and `CatalogTypeTests/CatalogTypeConstructor.cs`: the
      constructor sets the value.

## Phase 2: Exclusions

- [x] Add `[ExcludeFromCodeCoverage(Justification = "Used only by EF Core materialization.")]`
      to the six private EF constructors.

## Phase 3: Review

- [x] A separate agent with fresh context reviews the full diff.
- [x] Address all significant findings, or record why one is skipped.

## Phase 4: Verify

- [x] `dotnet ./BuildTestFormat.cs` runs clean.

## Review notes

- Tightened the log assertion so it matches the full formatted message, not just the order id.
- Kept the `to@test.com` recipient assertion on purpose. It pins current behavior, and the
  test should change when a real recipient is introduced.
- Mutation check: changing the email subject and removing the log call each fail the new tests.
