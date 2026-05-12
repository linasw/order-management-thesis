## This is the RDM implementation
Business logic lives inside domain objects using DDD tactical patterns.
The application layer is a thin coordination layer only — no business rules there.

## Domain project — aggregates, entities, value objects
This is the richest layer. All business rules and invariants enforced here.

Order (aggregate root)
- Exposes behaviour through methods, not settable properties:
    AddItem(productId, unitPrice, quantity)  — enforces Created state internally
    RemoveItem(itemId)                       — enforces Created state internally
    CalculateTotal()                         — recalculates from items
    Pay(payment)                             — enforces >= 1 item + valid payment,
                                               transitions status to Paid
    Ship()                                   — enforces Paid state, transitions to Shipped
    Complete()                               — enforces Shipped state, transitions to Completed
- State transitions are impossible to bypass from outside the aggregate
- OrderItem is an entity owned by Order; only accessible through Order

OrderItem (entity, owned by Order aggregate)
- Not accessible as a standalone aggregate
- No separate repository — persisted through IOrderRepository

Payment (entity)
- Represents the monetary transaction used to fulfil an Order
- Associated with an Order but not owned by it — has its own repository (IPaymentRepository)
- Created by PaymentApplicationService and passed into Order.Pay(payment),
  which validates it and transitions the Order to the Paid state
- Persisted independently via IPaymentRepository after the aggregate accepts it

Money (value object)
- Represents a monetary amount
- Immutable; enforces amount >= 0 at construction
- All monetary fields use Money, not raw decimal

OrderStatus (value object, not a plain enum)
- Carries valid transition rules
- Rejects invalid transitions at the type level

## Application project — coordination only, zero business logic
Two application service classes:

OrderApplicationService
- PlaceOrder(customerId): creates Order aggregate, saves
- AddItemToOrder(orderId, ...): loads Order, calls order.AddItem(...), saves
- RemoveItemFromOrder(orderId, itemId): loads Order, calls order.RemoveItem(...), saves

PaymentApplicationService
- ProcessPayment(orderId, amount): creates a Payment entity, loads Order,
  calls order.Pay(payment), saves Order and Payment via their respective repositories

If you find yourself writing an if-statement or business rule check in this layer,
stop — that logic belongs in the domain layer.

## Infrastructure project
Two repository interfaces defined in Domain, implemented here as in-memory:
- IOrderRepository   — GetById, Save (includes OrderItem children)
- IPaymentRepository — GetByOrderId, Save

No IOrderItemRepository — OrderItems are persisted through the Order aggregate.
This is intentional: a separate repository would break aggregate boundaries.

In-memory implementations use a Dictionary<Guid, T> as the backing store.
No business logic in this layer.

## API project
Two controllers:
- OrderController: endpoints for place order, add item, remove item
- PaymentController: endpoints for process payment

Program.cs registers:
- Both in-memory repository implementations as singletons
- Both application services

## Test project
Tests cover:
- Order aggregate: all behaviour methods (AddItem, RemoveItem, Pay, Ship, Complete)
- Order aggregate: invariant enforcement (state checks, transition rules, total calculation)
- Payment entity: construction and validation (e.g. invalid amount rejection)
- Money value object: immutability and negative amount rejection
- OrderStatus value object: invalid transition rejection
- OrderApplicationService and PaymentApplicationService: coordination behaviour
- At least one test per business rule defined in the thesis baseline requirements