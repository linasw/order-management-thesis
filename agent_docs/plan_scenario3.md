# Scenario 3 – Refund Functionality

## Context

Adding a refund feature to both RDM and ADM solutions. A refund applies to orders already paid or completed, records the refund amount as a separate entity (preserving the original payment amount), transitions the order to a new `Refunded` terminal state, and blocks any further modifications. Both controllers must expose the same HTTP surface.

---

## Business Rules (recap)

1. Only `Paid` or `Completed` orders are refundable.
2. Refund amount ≤ discounted order total.
3. Refund amount must be positive.
4. Order transitions to `Refunded` upon success.
5. `Refunded` is a terminal state – no further modifications.
6. Refund is a separate entity from Payment (both amounts remain visible).

---

## Shared API Contract (identical in both solutions)

**New endpoint** (added to `OrderController`):
```
POST /api/orders/{id}/refund
Body: IssueRefundRequest(decimal Amount)
Response 200: RefundResponse(Guid Id, Guid OrderId, decimal Amount)
```

**New records** added to each solution's `Contracts/Requests.cs`:
```csharp
public sealed record IssueRefundRequest(decimal Amount);
public sealed record RefundResponse(Guid Id, Guid OrderId, decimal Amount);
```

Both controllers look structurally identical:
```csharp
[HttpPost("{id:guid}/refund")]
public ActionResult<RefundResponse> IssueRefund(Guid id, IssueRefundRequest request)
{
    var refund = _payments.IssueRefund(id, request.Amount);
    return Ok(new RefundResponse(refund.Id, refund.OrderId, refund.Amount/* .Amount in RDM */));
}
```
The only internal difference: RDM maps `refund.Amount.Amount` (Money → decimal); ADM maps `refund.Amount` (decimal).

---

## RDM Changes

### 1. `RDM.Domain/ValueObjects/OrderStatus.cs`
- Add `public static readonly OrderStatus Refunded = new("Refunded");`
- Extend `CanTransitionTo`: allow `Paid → Refunded` and `Completed → Refunded`.

### 2. `RDM.Domain/Entities/Refund.cs` *(new)*
```csharp
public sealed class Refund
{
    public Guid Id { get; }
    public Guid OrderId { get; }
    public Money Amount { get; }
    public Refund(Guid orderId, Money amount)
    {
        Id = Guid.NewGuid();
        OrderId = orderId;
        Amount = amount;
    }
}
```

### 3. `RDM.Domain/Repositories/IRefundRepository.cs` *(new)*
```csharp
public interface IRefundRepository
{
    Refund? GetByOrderId(Guid orderId);
    void Save(Refund refund);
}
```

### 4. `RDM.Domain/Entities/Order.cs`
- Add `public Guid? RefundId { get; private set; }`
- Add method:
```csharp
public void Refund(Refund refund)
{
    if (refund.Amount.Amount <= 0)
        throw new ArgumentException("Refund amount must be positive.");
    if (refund.Amount.Amount > CalculateTotal().Amount)
        throw new InvalidOperationException("Refund amount cannot exceed the order total.");
    Status = Status.TransitionTo(OrderStatus.Refunded);  // throws if not Paid/Completed
    RefundId = refund.Id;
}
```

### 5. `RDM.Infrastructure/InMemoryRefundRepository.cs` *(new)*
- Dictionary<Guid, Refund> keyed by `OrderId`; same upsert pattern as `InMemoryPaymentRepository`.

### 6. `RDM.Application/Services/PaymentApplicationService.cs`
- Add `IRefundRepository _refunds` dependency.
- Add:
```csharp
public Refund IssueRefund(Guid orderId, decimal amount)
{
    var order = Load(orderId);  // reuse private Load helper
    if (_refunds.GetByOrderId(orderId) is not null)
        throw new InvalidOperationException("Order already has a refund.");
    var refund = new Refund(orderId, new Money(amount));
    order.Refund(refund);       // domain validates rules + transitions state
    _refunds.Save(refund);
    _orders.Save(order);
    return refund;
}
```

### 7. `RDM.API/Contracts/Requests.cs`
- Add `IssueRefundRequest` and `RefundResponse` records.

### 8. `RDM.API/Controllers/OrderController.cs`
- Inject `PaymentApplicationService _payments` alongside existing `OrderApplicationService _orders`.
- Add `IssueRefund` endpoint (see shared contract above).

### 9. `RDM.API/Program.cs`
- Register `IRefundRepository → InMemoryRefundRepository` (Singleton).

---

## ADM Changes

### 1. `ADM.Domain/Enums/OrderStatus.cs`
- Add `Refunded` value.

### 2. `ADM.Domain/Entities/Refund.cs` *(new)*
```csharp
public sealed class Refund
{
    public Guid Id { get; set; }
    public Guid OrderId { get; set; }
    public decimal Amount { get; set; }
}
```

### 3. `ADM.Domain/Repositories/IRefundRepository.cs` *(new)*
```csharp
public interface IRefundRepository
{
    Refund? GetByOrderId(Guid orderId);
    void Save(Refund refund);
}
```

### 4. `ADM.Infrastructure/InMemoryRefundRepository.cs` *(new)*
- Same pattern as `InMemoryPaymentRepository` (keyed by OrderId).

### 5. `ADM.Application/Services/PaymentService.cs`
- Add `IRefundRepository _refunds` dependency.
- Add:
```csharp
public Refund IssueRefund(Guid orderId, decimal amount)
{
    if (amount <= 0)
        throw new ArgumentException("Refund amount must be positive.");
    var order = _orders.GetById(orderId)
        ?? throw new InvalidOperationException($"Order {orderId} not found.");
    if (order.Status != OrderStatus.Paid && order.Status != OrderStatus.Completed)
        throw new InvalidOperationException("A refund can only be issued for a Paid or Completed order.");
    if (_refunds.GetByOrderId(orderId) is not null)
        throw new InvalidOperationException("Order already has a refund.");
    if (amount > order.Total)
        throw new InvalidOperationException("Refund amount cannot exceed the order total.");
    var refund = new Refund { Id = Guid.NewGuid(), OrderId = orderId, Amount = amount };
    _refunds.Save(refund);
    order.Status = OrderStatus.Refunded;
    _orders.Save(order);
    return refund;
}
```
- Also extend `IsValidTransition` to allow `Paid → Refunded` and `Completed → Refunded`.

### 6. `ADM.API/Contracts/Requests.cs`
- Add `IssueRefundRequest` and `RefundResponse` records.

### 7. `ADM.API/Controllers/OrderController.cs`
- Inject `PaymentService _payments` alongside existing `OrderService _orders`.
- Add `IssueRefund` endpoint (see shared contract above).

### 8. `ADM.API/Program.cs`
- Register `IRefundRepository → InMemoryRefundRepository` (Singleton).

---

## Tests

### RDM Tests

**`RDM.Tests/Domain/OrderTests.cs`** – add:
- `Refund_InPaidState_SetsRefundedAndStoresId`
- `Refund_InCompletedState_Succeeds`
- `Refund_InCreatedState_Throws`
- `Refund_InCancelledState_Throws`
- `Refund_ZeroAmount_Throws`
- `Refund_NegativeAmount_Throws` (Money rejects it; surfaced as ArgumentException)
- `Refund_ExceedsTotal_Throws`
- `Refund_ExactlyTotal_Succeeds`
- `NoModificationAfterRefund_AddItemThrows`

**`RDM.Tests/Domain/OrderStatusTests.cs`** – add:
- `PaidToRefunded_IsAllowed`
- `CompletedToRefunded_IsAllowed`
- `RefundedToAnyOtherStatus_Throws`

**`RDM.Tests/Application/PaymentApplicationServiceTests.cs`** – add:
- `IssueRefund_PaidOrder_PersistsRefundAndTransitionsState`
- `IssueRefund_CompletedOrder_Succeeds`
- `IssueRefund_ZeroAmount_Throws`
- `IssueRefund_ExceedsTotal_Throws`
- `IssueRefund_OrderNotFound_Throws`
- `IssueRefund_AlreadyRefunded_Throws`

### ADM Tests

**`ADM.Tests/PaymentServiceTests.cs`** – add (same set):
- `IssueRefund_PaidOrder_PersistsRefundAndTransitionsState`
- `IssueRefund_CompletedOrder_Succeeds`
- `IssueRefund_ZeroAmount_Throws`
- `IssueRefund_ExceedsTotal_Throws`
- `IssueRefund_OrderNotFound_Throws`
- `IssueRefund_AlreadyRefunded_Throws`
- `IssueRefund_CreatedOrder_Throws`

---

## Critical Files to Read Before Implementing

| File | Why |
|------|-----|
| `RDM/RDM.Domain/ValueObjects/OrderStatus.cs` | Exact transition syntax to add Refunded |
| `RDM/RDM.Domain/Entities/Order.cs` | Add RefundId + Refund() method |
| `RDM/RDM.Domain/Entities/Payment.cs` | Mirror structure for Refund entity |
| `RDM/RDM.Infrastructure/InMemoryPaymentRepository.cs` | Mirror for InMemoryRefundRepository |
| `RDM/RDM.Application/Services/PaymentApplicationService.cs` | Add IRefundRepository + IssueRefund |
| `RDM/RDM.API/Controllers/OrderController.cs` | Add _payments field + endpoint |
| `RDM/RDM.API/Contracts/Requests.cs` | Add new records |
| `RDM/RDM.API/Program.cs` | Register new singleton |
| `RDM/RDM.Tests/Domain/OrderTests.cs` | Follow existing test patterns exactly |
| `RDM/RDM.Tests/Application/PaymentApplicationServiceTests.cs` | Follow existing test patterns exactly |
| `ADM/ADM.Domain/Enums/OrderStatus.cs` | Add Refunded value |
| `ADM/ADM.Domain/Entities/Order.cs` | Verify Total property name |
| `ADM/ADM.Infrastructure/InMemoryPaymentRepository.cs` | Mirror for InMemoryRefundRepository |
| `ADM/ADM.Application/Services/PaymentService.cs` | Add IRefundRepository + IssueRefund |
| `ADM/ADM.API/Controllers/OrderController.cs` | Add _payments field + endpoint |
| `ADM/ADM.Tests/PaymentServiceTests.cs` | Follow existing test patterns exactly |

---

## Verification

### 1. Unit + integration tests
```
dotnet test RDM/RDM.Tests
dotnet test ADM/ADM.Tests
```
All pre-existing tests must continue to pass. New tests cover all six business rules in both solutions.

### 2. Smoke test – RDM (start `dotnet run` in `RDM/RDM.API`)

```
# Create order
POST /api/orders  { "customerId": "<guid>" }

# Add item
POST /api/orders/{id}/items  { "productId": "<guid>", "unitPrice": 100, "quantity": 1 }

# Pay
POST /api/payments  { "orderId": "<id>", "amount": 100 }

# Refund (happy path)
POST /api/orders/{id}/refund  { "amount": 100 }
→ 200 OK with RefundResponse { id, orderId, amount: 100 }

# Confirm order is Refunded – attempt another refund
POST /api/orders/{id}/refund  { "amount": 50 }
→ 400 Bad Request "Order already has a refund."

# Attempt invalid refund (amount > total)
# (use a fresh paid order) POST /api/orders/{id}/refund  { "amount": 999 }
→ 400 Bad Request "Refund amount cannot exceed the order total."
```

Repeat the same sequence against `ADM/ADM.API` and confirm identical HTTP behaviour.