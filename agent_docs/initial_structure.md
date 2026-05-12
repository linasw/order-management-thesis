## Thesis context
Bachelor's thesis comparing Anemic Domain Model (ADM) vs Rich Domain Model (RDM)
in terms of software maintainability. Both implementations model the same order
management system and must remain functionally identical so that metric differences
can be attributed solely to the domain modeling approach.

## Repository structure
order-management-thesis/
├── ADM/    ← Anemic Domain Model solution
├── RDM/    ← Rich Domain Model solution
└── CLAUDE.md

## Shared project structure (applies to BOTH implementations)
Each solution contains five projects:

  <Name>.Domain         — no dependencies on other projects
  <Name>.Application    — references Domain only
  <Name>.Infrastructure — references Domain and Application
  <Name>.API            — references all three; entry point and composition root
  <Name>.Tests          — references all projects as needed; xUnit test project

Dependency direction: API → Infrastructure → Application → Domain
Domain must never reference any other project.
Application must never reference Infrastructure or API.

## Shared conventions
- Language: C#
- Target framework: .NET 10
- Test framework: xUnit
- One class per file, filename matches class name
- Entities: Order, OrderItem, Payment
- Enum/value: OrderStatus (Created, Paid, Shipped, Completed)
- Order lifecycle: Created → Paid → Shipped → Completed (no backward transitions)
- Transition to Paid requires at least one item and a valid payment
- Items may only be added/removed in the Created state
- Order total = sum of (unitPrice × quantity) for all items

## API project (shared pattern, both implementations)
- ASP.NET Core Web API
- Controllers for Order and Payment operations
- Program.cs handles DI registration and app configuration
- In-memory repository implementations registered here as singletons
- Controllers are thin: validate HTTP input, call application service, return result
- No business logic in controllers

## Test project (shared pattern, both implementations)
- xUnit
- Tests cover domain logic and application service behaviour
- In-memory repositories used directly (no mocking needed given simple infrastructure)