## This is the ADM implementation
All business logic lives in Application layer service classes.
Domain objects are passive data containers with no behaviour.

## Domain project — passive data classes only
Classes: Order, OrderItem, Payment, OrderStatus (enum)
- Properties and basic accessors only
- No methods that enforce business rules
- No validation logic
- No state transition logic
- OrderStatus is a plain enum: Created, Paid, Shipped, Completed

## Application project — all business logic lives here
Three service classes:

OrderService
- CreateOrder(customerId): creates Order in Created state
- AddItem(orderId, productId, unitPrice, quantity): validates order is in Created
  state, adds item, recalculates total
- RemoveItem(orderId, itemId): validates order is in Created state, removes item,
  recalculates total
- TransitionStatus(orderId, newStatus): validates transition rules explicitly in
  the method body before updating status

OrderItemService
- Handles item addition/removal validation (positive quantity, order in Created state)
- Delegates persistence to repository

PaymentService
- ProcessPayment(orderId, amount): validates order state, creates Payment, updates
  order status to Paid

## Infrastructure project
Three repository interfaces defined in Domain, implemented here as in-memory:
- IOrderRepository       — GetById, Save
- IOrderItemRepository   — GetByOrderId, Save
- IPaymentRepository     — GetByOrderId, Save

In-memory implementations use a Dictionary<Guid, T> as the backing store.
No business logic in this layer.

## API project
Two controllers:
- OrderController: endpoints for create order, add item, remove item, transition status
- PaymentController: endpoints for process payment

Program.cs registers:
- All three in-memory repository implementations as singletons
- All three application services

## Test project
Tests cover:
- OrderService: item management rules, total calculation, status transition rules
- OrderItemService: validation rules
- PaymentService: payment processing and state validation
- At least one test per business rule defined in the thesis baseline requirements
- Test class per service class (OrderServiceTests, PaymentServiceTests, etc.)