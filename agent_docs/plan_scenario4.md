# Plan: Scenario 4 — Tax Calculation (RDM + ADM)

## Context

Scenario 4 adds tax computation to the payment flow. Tax is calculated on the post-discount order total at payment time, stored separately on the order alongside the item total and discount amount so all four values (item total, discount amount, tax amount, final total) are individually visible. The tax rate is a system-level config value — not user-supplied. Refunds must cap at the post-tax final total, not the pre-tax total.

Both solutions receive identical changes to controller contracts and endpoint behavior. Internal implementation follows each solution's existing architecture (RDM: domain logic in entity; ADM: logic in service).

---

## Approach

### Tax Rate Configuration
Both API projects get a `TaxSettings` class and `"Tax": { "Rate": 10.0 }` in `appsettings.json`. The `TaxSettings` class lives in the Application project. Registered via `builder.Services.Configure<TaxSettings>(...)` in `Program.cs`. Injected into the payment service via `IOptions<TaxSettings>`.

### Response Shape (identical across both solutions)
`OrderResponse` gains a full breakdown (existing `Total` field is replaced):

```csharp
public sealed record OrderResponse(
    Guid Id, Guid CustomerId, string Status,
    decimal ItemTotal, decimal DiscountAmount, decimal TaxAmount, decimal Total,
    IReadOnlyCollection<OrderItemResponse> Items);
```

- `ItemTotal` = sum of line items (pre-discount)
- `DiscountAmount` = applied discount (0 if none)
- `TaxAmount` = tax applied (0 before payment)
- `Total` = `ItemTotal - DiscountAmount + TaxAmount`

`PaymentResponse` is unchanged — `Amount` already represents the final amount paid.

### Existing tests: pass `taxRate = 0` via `Build()` helpers so all 0% tax — existing assertions hold without modification.

---

## File-by-File Changes

### RDM

**`RDM.Domain/Entities/Order.cs`**
- Add `public decimal? TaxRate { get; private set; }` and `public decimal? TaxAmount { get; private set; }`
- Change `Pay(Payment payment)` → `Pay(Payment payment, decimal taxRate)`:
  - Compute `var postDiscountTotal = CalculateTotal().Amount`
  - Compute `var taxAmount = postDiscountTotal * taxRate / 100`
  - Validate `payment.Amount.Amount == postDiscountTotal + taxAmount`
  - Set `TaxRate = taxRate; TaxAmount = taxAmount;`
- Update `Refund()`: check `refund.Amount.Amount > CalculateTotal().Amount + (TaxAmount ?? 0)`

**`RDM.Application/Settings/TaxSettings.cs`** *(new)*
```csharp
namespace RDM.Application.Settings;
public sealed class TaxSettings { public decimal Rate { get; set; } }
```

**`RDM.Application/Services/PaymentApplicationService.cs`**
- Add `IOptions<TaxSettings>` constructor parameter; store `_taxRate`
- `ProcessPayment()`: call `order.Pay(payment, _taxRate)`

**`RDM.API/appsettings.json`** — add `"Tax": { "Rate": 10.0 }`

**`RDM.API/Program.cs`** — add `builder.Services.Configure<TaxSettings>(builder.Configuration.GetSection("Tax"))`

**`RDM.API/Contracts/Requests.cs`** — replace single `Total` in `OrderResponse` with the four-field breakdown above

**`RDM.API/Controllers/OrderController.cs`** — update `ToResponse()`:
```csharp
var itemTotal = order.Items.Sum(i => i.UnitPrice.Amount * i.Quantity);
var discountAmount = order.DiscountPercentage.HasValue ? itemTotal * order.DiscountPercentage.Value / 100 : 0;
var taxAmount = order.TaxAmount ?? 0;
return new OrderResponse(order.Id, order.CustomerId, order.Status.ToString(),
    itemTotal, discountAmount, taxAmount, itemTotal - discountAmount + taxAmount,
    order.Items.Select(...).ToList());
```

**`RDM.Tests/Domain/OrderTests.cs`**
- Update `NewPaidOrder()` helper: `order.Pay(new Payment(order.Id, new Money(20m)), 0m)` (0% tax → no change to existing assertions)
- New tests:
  - `Pay_WithTaxRate_StoresTaxAmountAndRate`
  - `Pay_WithDiscountAndTax_AppliesTaxOnPostDiscountTotal`
  - `Pay_WithAmountExcludingTax_Throws`
  - `Refund_WithTaxApplied_AllowsRefundUpToPostTaxTotal`
  - `Refund_WithTaxApplied_ExceedsPostTaxTotal_Throws`

**`RDM.Tests/Application/PaymentApplicationServiceTests.cs`**
- Update `Build()`: construct `PaymentApplicationService` with `Options.Create(new TaxSettings { Rate = 0 })`
- Update first test (not using `Build()`) to also pass 0% tax settings
- New tests:
  - `ProcessPayment_WithTaxRate_StoresTaxOnOrder`
  - `ProcessPayment_WithDiscountAndTax_UsesPostDiscountTotalAsTaxBase`
  - `IssueRefund_WithTaxApplied_AllowsRefundUpToFinalTotal`
  - `IssueRefund_WithTaxApplied_ExceedsFinalTotal_Throws`

---

### ADM

**`ADM.Domain/Entities/Order.cs`**
- Add `public decimal? TaxRate { get; set; }` and `public decimal? TaxAmount { get; set; }`

**`ADM.Application/Settings/TaxSettings.cs`** *(new)*
- Same structure as RDM, under `ADM.Application.Settings` namespace

**`ADM.Application/Services/PaymentService.cs`**
- Add `IOptions<TaxSettings>` constructor parameter; store `_taxRate`
- `ProcessPayment()`:
  - Compute `var taxAmount = order.Total * _taxRate / 100`
  - Compute `var finalTotal = order.Total + taxAmount`
  - Validate `amount == finalTotal` (replaces `amount != order.Total`)
  - Set `order.TaxRate = _taxRate; order.TaxAmount = taxAmount;`
- `IssueRefund()`: check `amount > order.Total + (order.TaxAmount ?? 0)`

**`ADM.API/appsettings.json`** — add `"Tax": { "Rate": 10.0 }`

**`ADM.API/Program.cs`** — add `builder.Services.Configure<TaxSettings>(...)`

**`ADM.API/Contracts/Requests.cs`** — same `OrderResponse` expansion as RDM

**`ADM.API/Controllers/OrderController.cs`** — update `ToResponse()`:
```csharp
var itemTotal = order.Items.Sum(i => i.UnitPrice * i.Quantity);
var discountAmount = order.DiscountPercentage.HasValue ? itemTotal * order.DiscountPercentage.Value / 100 : 0;
var taxAmount = order.TaxAmount ?? 0;
return new OrderResponse(order.Id, order.CustomerId, order.Status.ToString(),
    itemTotal, discountAmount, taxAmount, itemTotal - discountAmount + taxAmount,
    order.Items.Select(...).ToList());
```

**`ADM.Tests/PaymentServiceTests.cs`**
- Update `Build()`: construct `PaymentService` with `Options.Create(new TaxSettings { Rate = 0 })`
- New tests (mirror RDM application tests):
  - `ProcessPayment_WithTaxRate_StoresTaxOnOrder`
  - `ProcessPayment_WithDiscountAndTax_UsesPostDiscountTotalAsTaxBase`
  - `IssueRefund_WithTaxApplied_AllowsRefundUpToFinalTotal`
  - `IssueRefund_WithTaxApplied_ExceedsFinalTotal_Throws`

---

## Verification

```
dotnet test RDM/RDM.Tests/RDM.Tests.csproj
dotnet test ADM/ADM.Tests/ADM.Tests.csproj
```

All pre-existing tests must pass unchanged (ensured by 0% tax rate in `Build()` helpers). New tax tests cover: correct storage, post-discount basis, payment amount validation with tax, and refund cap at post-tax total.