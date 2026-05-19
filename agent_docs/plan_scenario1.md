# Plan: Discount System (Scenario 1)

## Context

Add a percentage-based discount to orders. The discount reduces the item total by the given percentage. Business rules:
1. Discount only applies in `Created` state.
2. A new discount replaces any existing one.
3. Percentage must be > 0 and ≤ 100.

Both solutions get the same controller endpoint. Internal implementation follows each solution's architecture.

---

## New API Endpoint (identical in both controllers)

```
PUT /api/orders/{id}/discount
Body: { "percentage": 10.0 }
Returns: 204 No Content
```

New contract (added to both `Requests.cs`):
```csharp
public sealed record ApplyDiscountRequest(decimal Percentage);
```

---

## RDM Changes

### 1. `RDM.Domain/Entities/Order.cs`
- Add `public decimal? DiscountPercentage { get; private set; }`
- Add method:
  ```csharp
  public void ApplyDiscount(decimal percentage)
  {
      if (Status != OrderStatus.Created)
          throw new InvalidOperationException("Discount can only be applied while the order is in Created state.");
      if (percentage <= 0 || percentage > 100)
          throw new ArgumentException("Discount percentage must be between 0 (exclusive) and 100 (inclusive).");
      DiscountPercentage = percentage;
  }
  ```
- Update `CalculateTotal()`:
  ```csharp
  public Money CalculateTotal()
  {
      var itemTotal = _items.Aggregate(Money.Zero, (acc, i) => acc.Add(i.LineTotal()));
      if (DiscountPercentage is null) return itemTotal;
      return new Money(itemTotal.Amount * (1 - DiscountPercentage.Value / 100));
  }
  ```

### 2. `RDM.Application/Services/OrderApplicationService.cs`
- Add:
  ```csharp
  public void ApplyDiscount(Guid orderId, decimal percentage)
  {
      var order = Load(orderId);
      order.ApplyDiscount(percentage);
      _orders.Save(order);
  }
  ```

### 3. `RDM.API/Controllers/OrderController.cs`
- Add endpoint:
  ```csharp
  [HttpPut("{id:guid}/discount")]
  public ActionResult ApplyDiscount(Guid id, ApplyDiscountRequest request)
  {
      _orders.ApplyDiscount(id, request.Percentage);
      return NoContent();
  }
  ```

### 4. `RDM.API/Contracts/Requests.cs`
- Add: `public sealed record ApplyDiscountRequest(decimal Percentage);`

### 5. `RDM.Tests/Domain/OrderTests.cs` — new tests
- `ApplyDiscount_InCreatedState_SetsDiscountPercentage`
- `ApplyDiscount_AfterPaid_Throws`
- `ApplyDiscount_ZeroPercentage_Throws`
- `ApplyDiscount_NegativePercentage_Throws`
- `ApplyDiscount_Over100_Throws`
- `ApplyDiscount_ReplacesExistingDiscount`
- `CalculateTotal_WithDiscount_ReducesTotal` (e.g. 2 items totaling 20, 10% → 18)

### 6. `RDM.Tests/Application/OrderApplicationServiceTests.cs` — new test
- `ApplyDiscount_PersistsDiscount` (apply discount, reload from repo, verify DiscountPercentage and CalculateTotal)

---

## ADM Changes

### 1. `ADM.Domain/Entities/Order.cs`
- Add: `public decimal? DiscountPercentage { get; set; }`

### 2. `ADM.Application/Services/OrderService.cs`
- Add method:
  ```csharp
  public void ApplyDiscount(Guid orderId, decimal percentage)
  {
      var order = Load(orderId);
      if (order.Status != OrderStatus.Created)
          throw new InvalidOperationException("Discount can only be applied while the order is in Created state.");
      if (percentage <= 0 || percentage > 100)
          throw new ArgumentException("Discount percentage must be between 0 (exclusive) and 100 (inclusive).");
      order.DiscountPercentage = percentage;
      order.Total = CalculateTotal(order);
      _orders.Save(order);
  }
  ```
- Update `CalculateTotal(Order order)`:
  ```csharp
  private static decimal CalculateTotal(Order order)
  {
      var itemTotal = order.Items.Sum(i => i.UnitPrice * i.Quantity);
      if (order.DiscountPercentage is null) return itemTotal;
      return itemTotal * (1 - order.DiscountPercentage.Value / 100);
  }
  ```

### 3. `ADM.API/Controllers/OrderController.cs`
- Add endpoint (identical to RDM):
  ```csharp
  [HttpPut("{id:guid}/discount")]
  public ActionResult ApplyDiscount(Guid id, ApplyDiscountRequest request)
  {
      _orders.ApplyDiscount(id, request.Percentage);
      return NoContent();
  }
  ```

### 4. `ADM.API/Contracts/Requests.cs`
- Add: `public sealed record ApplyDiscountRequest(decimal Percentage);`

### 5. `ADM.Tests/OrderServiceTests.cs` — new tests
- `ApplyDiscount_InCreatedState_SetsDiscountAndRecalculatesTotal` (e.g. 20 total, 10% → 18)
- `ApplyDiscount_AfterPaid_Throws`
- `ApplyDiscount_ZeroPercentage_Throws`
- `ApplyDiscount_NegativePercentage_Throws`
- `ApplyDiscount_Over100_Throws`
- `ApplyDiscount_ReplacesExistingDiscount`

---

## Verification

Run both test suites to confirm all new and existing tests pass:
```
dotnet test RDM/RDM.Tests
dotnet test ADM/ADM.Tests
```

All existing tests must continue to pass (no behavior change to payment, shipping, item add/remove). New discount tests must pass.