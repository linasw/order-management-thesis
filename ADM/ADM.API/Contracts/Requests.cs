namespace ADM.API.Contracts;

public sealed record CreateOrderRequest(Guid CustomerId);
public sealed record AddItemRequest(Guid ProductId, decimal UnitPrice, int Quantity);
public sealed record ProcessPaymentRequest(Guid OrderId, decimal Amount);
public sealed record ApplyDiscountRequest(decimal Percentage);

public sealed record OrderItemResponse(Guid Id, Guid ProductId, decimal UnitPrice, int Quantity);

public sealed record OrderResponse(
    Guid Id,
    Guid CustomerId,
    string Status,
    decimal ItemTotal,
    decimal DiscountAmount,
    decimal TaxAmount,
    decimal Total,
    IReadOnlyCollection<OrderItemResponse> Items);

public sealed record PaymentResponse(Guid Id, Guid OrderId, decimal Amount);
public sealed record IssueRefundRequest(decimal Amount);
public sealed record RefundResponse(Guid Id, Guid OrderId, decimal Amount);
