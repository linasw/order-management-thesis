# Plan: ADM and RDM scaffolding

## Context

Bachelor's thesis comparing Anemic Domain Model (ADM) and Rich Domain Model (RDM) on maintainability. Both implementations model the same order-management system and must remain functionally identical — only the internal domain-modeling approach differs. Currently `ADM/` and `RDM/` are empty. This plan creates a full working baseline for both, with **identical external API surface** so that downstream maintainability metrics reflect domain-modeling differences only, not API drift.

Reference docs read: `agent_docs/initial_structure.md`, `agent_docs/RDM_initial.md`, `agent_docs/ADM_initial.md`.

## Decisions (confirmed with user)

- **Same endpoints on both sides**, one endpoint per status transition. No generic `TransitionStatus` endpoint.
- **Full working baseline**: both solutions build, run, and have a few smoke tests.
- **One `.sln` per implementation** (`ADM/ADM.sln`, `RDM/RDM.sln`).
- **Payment rule**: a payment's `amount` must equal the order's current total exactly. No partial payments, no overpayments, no multiple payments per order. Mismatch → rejected. Applies identically to RDM and ADM.

## Shared API surface (identical in ADM and RDM)

| Method | Route                                  | Body                                       | Effect / Transition             |
|--------|----------------------------------------|--------------------------------------------|---------------------------------|
| POST   | `/api/orders`                          | `{ customerId }`                           | Create order (status = Created) |
| POST   | `/api/orders/{id}/items`               | `{ productId, unitPrice, quantity }`       | Add item (only in Created)      |
| DELETE | `/api/orders/{id}/items/{itemId}`      | —                                          | Remove item (only in Created)   |
| POST   | `/api/payments`                        | `{ orderId, amount }`                      | Pay → status = Paid (amount **must equal order total exactly**; partial/over payments rejected) |
| POST   | `/api/orders/{id}/ship`                | —                                          | Ship → status = Shipped         |
| POST   | `/api/orders/{id}/complete`            | —                                          | Complete → status = Completed   |

Request/response DTOs are identical strings/shapes on both sides (defined in each `.API/Contracts/`).

## Project layout (both follow identical 5-project structure)

```
<Name>/
├── <Name>.sln
├── <Name>.Domain/         (no project references)
├── <Name>.Application/    (→ Domain)
├── <Name>.Infrastructure/ (→ Domain, Application)
├── <Name>.API/            (→ Domain, Application, Infrastructure)
└── <Name>.Tests/          (→ all)
```

All `.csproj` target `net10.0`, `Nullable=enable`, `ImplicitUsings=enable`. Test project uses `xUnit` + `Microsoft.NET.Test.Sdk` + `xunit.runner.visualstudio`.

## RDM/ — Rich Domain Model

**RDM.Domain**
- `ValueObjects/Money.cs` — immutable record-struct; ctor enforces `amount >= 0`.
- `ValueObjects/OrderStatus.cs` — value object encoding the four states + `CanTransitionTo` rules; rejects backward/skip transitions.
- `Entities/OrderItem.cs` — entity owned by Order; internal setters; constructed only by `Order.AddItem`.
- `Entities/Order.cs` — aggregate root. Behavior methods: `AddItem`, `RemoveItem`, `CalculateTotal`, `Pay(Payment)`, `Ship()`, `Complete()`. All state mutations and invariant checks live here. `Items` exposed as `IReadOnlyCollection<OrderItem>`. `Pay` requires status == Created, ≥1 item, **`payment.Amount == CalculateTotal()` exactly**, and that no prior payment has been accepted.
- `Entities/Payment.cs` — entity; ctor validates `amount > 0` and binds to an `OrderId`.
- `Repositories/IOrderRepository.cs` — `GetById(Guid)`, `Save(Order)` (cascades items).
- `Repositories/IPaymentRepository.cs` — `GetByOrderId(Guid)`, `Save(Payment)`.
- **No** `IOrderItemRepository` (intentional — aggregate boundary).

**RDM.Application**
- `Services/OrderApplicationService.cs` — `PlaceOrder`, `AddItemToOrder`, `RemoveItemFromOrder`, `ShipOrder`, `CompleteOrder`. Each: load → call aggregate method → save. **Zero `if` business checks.**
- `Services/PaymentApplicationService.cs` — `ProcessPayment(orderId, amount)`: construct `Payment`, load order, call `order.Pay(payment)`, save both via their repositories.

**RDM.Infrastructure**
- `InMemoryOrderRepository.cs` and `InMemoryPaymentRepository.cs` — `Dictionary<Guid, T>` backing, no logic.

**RDM.API**
- `Program.cs` — minimal hosting; registers both repositories as singletons and both application services as scoped/singleton; maps controllers.
- `Controllers/OrderController.cs` — 5 actions matching the table above (create, add item, remove item, ship, complete). Thin: parse → call app service → return `Ok`/`NoContent`/problem.
- `Controllers/PaymentController.cs` — `ProcessPayment`.
- `Contracts/` — `CreateOrderRequest`, `AddItemRequest`, `ProcessPaymentRequest`, `OrderResponse` (id, customerId, status, items, total).

**RDM.Tests**
- `Domain/MoneyTests.cs` — rejects negative.
- `Domain/OrderStatusTests.cs` — rejects invalid transition.
- `Domain/OrderTests.cs` — AddItem only in Created; RemoveItem only in Created; Pay requires ≥1 item + valid payment; **Pay rejects amount ≠ total (under and over)**; Pay rejects second payment attempt; Ship requires Paid; Complete requires Shipped; total = Σ(unitPrice × qty).
- `Application/OrderApplicationServiceTests.cs` and `PaymentApplicationServiceTests.cs` — coordination smoke tests using in-memory repos directly.

## ADM/ — Anemic Domain Model

**ADM.Domain**
- `Enums/OrderStatus.cs` — plain `enum { Created, Paid, Shipped, Completed }`.
- `Entities/Order.cs` — POCO: `Id`, `CustomerId`, `Status`, `Items` (`List<OrderItem>`), `Total` (decimal). Public setters / get-init.
- `Entities/OrderItem.cs` — POCO: `Id`, `OrderId`, `ProductId`, `UnitPrice`, `Quantity`.
- `Entities/Payment.cs` — POCO: `Id`, `OrderId`, `Amount`.
- `Repositories/IOrderRepository.cs` — `GetById`, `Save`.
- `Repositories/IOrderItemRepository.cs` — `GetByOrderId`, `Save`.
- `Repositories/IPaymentRepository.cs` — `GetByOrderId`, `Save`.
- **No methods carrying business rules.**

**ADM.Application** — *all* business logic lives here
- `Services/OrderService.cs` — `CreateOrder`, `AddItem` (validates Created state + quantity, recalculates total), `RemoveItem` (validates Created state, recalculates total), `TransitionStatus(orderId, OrderStatus newStatus)` (explicit transition table in method body). `ShipOrder`/`CompleteOrder` are thin wrappers around `TransitionStatus` so the controller stays endpoint-per-status without leaking the generic op out.
- `Services/OrderItemService.cs` — validation helpers (positive quantity, order in Created); persistence via `IOrderItemRepository`.
- `Services/PaymentService.cs` — `ProcessPayment(orderId, amount)`: validates `order.Status == Created`, ≥1 item, no prior payment, and **`amount == order.Total` exactly**; creates `Payment`, sets `order.Status = Paid`, saves via `IPaymentRepository` and `IOrderRepository`.

**ADM.Infrastructure**
- `InMemoryOrderRepository.cs`, `InMemoryOrderItemRepository.cs`, `InMemoryPaymentRepository.cs` — `Dictionary<Guid, T>`, no logic.

**ADM.API** — identical external surface to RDM
- `Program.cs` — registers 3 repositories + 3 services.
- `Controllers/OrderController.cs` — same 5 actions and routes as RDM (`POST /api/orders`, `POST /api/orders/{id}/items`, `DELETE /api/orders/{id}/items/{itemId}`, `POST /api/orders/{id}/ship`, `POST /api/orders/{id}/complete`). Ship/Complete call `OrderService.ShipOrder` / `CompleteOrder` (which delegate to `TransitionStatus`).
- `Controllers/PaymentController.cs` — same route/payload as RDM.
- `Contracts/` — same DTO names and shapes as RDM.

**ADM.Tests**
- `OrderServiceTests.cs` — item rules, total calculation, transition rules.
- `OrderItemServiceTests.cs` — validation rules.
- `PaymentServiceTests.cs` — payment processing + state validation; **amount must equal total (rejects under and over)**; rejects second payment attempt.

## Critical files to create

RDM (paths under `RDM/`):
- `RDM.sln`
- `RDM.Domain/RDM.Domain.csproj` + `Entities/{Order,OrderItem,Payment}.cs`, `ValueObjects/{Money,OrderStatus}.cs`, `Repositories/{IOrderRepository,IPaymentRepository}.cs`
- `RDM.Application/RDM.Application.csproj` + `Services/{OrderApplicationService,PaymentApplicationService}.cs`
- `RDM.Infrastructure/RDM.Infrastructure.csproj` + `{InMemoryOrderRepository,InMemoryPaymentRepository}.cs`
- `RDM.API/RDM.API.csproj` + `Program.cs`, `Controllers/{OrderController,PaymentController}.cs`, `Contracts/Requests.cs`, `appsettings.json`
- `RDM.Tests/RDM.Tests.csproj` + test files listed above

ADM (paths under `ADM/`): mirror layout with three repositories instead of two and three application services instead of two; plain enum `OrderStatus`; POCO entities.

## Verification

1. `dotnet build` in `RDM/` and `ADM/` — both must build clean on .NET 10.
2. `dotnet test` in both — all smoke tests green.
3. `dotnet run --project RDM/RDM.API` (and the same for ADM) — manually drive the full lifecycle via curl:
   - `POST /api/orders` → returns id
   - `POST /api/orders/{id}/items` → 200/204
   - `POST /api/payments` with `{ orderId, amount }` → status becomes Paid
   - `POST /api/orders/{id}/ship` → status becomes Shipped
   - `POST /api/orders/{id}/complete` → status becomes Completed
4. Compare endpoint surfaces: routes, methods, request shapes, response shapes must be identical between RDM and ADM (diff `Contracts/` files and controller route attributes).
5. Negative checks (both implementations behave identically):
   - Adding items after Paid → rejected.
   - Shipping an unpaid order → rejected.
   - Negative `Money` / amount at construction → rejected.
   - Payment with `amount < order total` → rejected.
   - Payment with `amount > order total` → rejected.
   - Second payment on an already-Paid order → rejected.
