# Plan: Order Cancellation (Scenario 2)

## Context
Add order cancellation to both RDM and ADM solutions. Only orders in the `Created` state may be cancelled; all other states reject cancellation. Cancellation transitions the order to a new `Cancelled` state. Controllers in both solutions must look identical for this endpoint.

---

## RDM Changes

### 1. `RDM/RDM.Domain/ValueObjects/OrderStatus.cs`
- Add `public static readonly OrderStatus Cancelled = new("Cancelled");`
- Add transition rule in `CanTransitionTo`: `if (this == Created && next == Cancelled) return true;`

### 2. `RDM/RDM.Domain/Entities/Order.cs`
- Add method (mirrors `Ship()` / `Complete()` pattern):
  ```csharp
  public void Cancel() => Status = Status.TransitionTo(OrderStatus.Cancelled);
  ```

### 3. `RDM/RDM.Application/Services/OrderApplicationService.cs`
- Add (Load → Mutate → Save pattern):
  ```csharp
  public void CancelOrder(Guid orderId)
  {
      var order = Load(orderId);
      order.Cancel();
      _orders.Save(order);
  }
  ```

### 4. `RDM/RDM.API/Controllers/OrderController.cs`
- Add endpoint (matches ADM controller exactly):
  ```csharp
  [HttpPost("{id:guid}/cancel")]
  public ActionResult Cancel(Guid id)
  {
      _orders.CancelOrder(id);
      return NoContent();
  }
  ```

### 5. Tests

**`RDM/RDM.Tests/Domain/OrderStatusTests.cs`**
- `CanTransition_CreatedToCancelled_True`
- `CanTransition_PaidToCancelled_False`

**`RDM/RDM.Tests/Domain/OrderTests.cs`**
- `Cancel_InCreatedState_TransitionsToCancelled`
- `Cancel_AfterPaid_Throws`

**`RDM/RDM.Tests/Application/OrderApplicationServiceTests.cs`**
- `CancelOrder_InCreatedState_PersistsCancelledStatus`

---

## ADM Changes

### 1. `ADM/ADM.Domain/Enums/OrderStatus.cs`
- Add `Cancelled` to the enum.

### 2. `ADM/ADM.Application/Services/OrderService.cs`
- Add transition rule in `IsValidTransition`:
  ```csharp
  (OrderStatus.Created, OrderStatus.Cancelled) => true,
  ```
- Add convenience method (mirrors `ShipOrder` / `CompleteOrder` pattern):
  ```csharp
  public void CancelOrder(Guid orderId) => TransitionStatus(orderId, OrderStatus.Cancelled);
  ```

### 3. `ADM/ADM.API/Controllers/OrderController.cs`
- Add endpoint (identical to RDM controller):
  ```csharp
  [HttpPost("{id:guid}/cancel")]
  public ActionResult Cancel(Guid id)
  {
      _orders.CancelOrder(id);
      return NoContent();
  }
  ```

### 4. Tests

**`ADM/ADM.Tests/OrderServiceTests.cs`**
- `CancelOrder_InCreatedState_TransitionsToCancelled`
- `CancelOrder_AfterPaid_Throws`

---

## Verification
- Run `dotnet test RDM/RDM.Tests` — all existing tests pass, new cancel tests pass.
- Run `dotnet test ADM/ADM.Tests` — all existing tests pass, new cancel tests pass.
- Both controllers expose `POST api/orders/{id}/cancel` returning `204 No Content`.
- Attempting to cancel a Paid/Shipped/Completed order returns `400 Bad Request` (caught by existing exception middleware in both APIs).