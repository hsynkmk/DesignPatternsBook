# Module 04 — Modern & Enterprise Patterns

> The patterns GoF (1994) didn't cover but that a senior developer uses **every day** in real
> applications — especially in web/back-end and .NET.

These build directly on the GoF foundations: Dependency Injection is "program to an interface"
taken to its conclusion; CQRS leans on Command and Mediator; Repository is a Facade over data.

## Contents

| # | Pattern | Intent |
|---|---------|--------|
| 01 | [Dependency Injection](01.Dependency-Injection.md) | Inject dependencies instead of newing them; Inversion of Control |
| 02 | [Repository & Unit of Work](02.Repository-and-Unit-of-Work.md) | Abstract data access; group writes into one transaction |
| 03 | [CQRS](03.CQRS.md) | Separate the write model from the read model |
| 04 | [Null Object](04.Null-Object.md) | A do-nothing object instead of `null` checks |
| 05 | [Specification](05.Specification.md) | Encapsulate business rules as composable objects |
| 06 | [Composition Root](06.Composition-Root.md) | Wire all classes in one place; shorten long constructors |
| 07 | [Object Lifetimes](07.Object-Lifetimes.md) | Transient, scoped, singleton; who disposes what |
| 08 | [Cross-Cutting Concerns](08.Cross-Cutting-Concerns.md) | Logging, permissions and retries in one place |
| 09 | [Options](09.Options.md) | Typed settings, checked at startup |
| 10 | [Operation Result](10.Operation-Result.md) | Expected failures as return values |
| 11 | [Object Mapping](11.Object-Mapping.md) | From entity to answer, without leaks |
| 12 | [Request-Endpoint-Response](12.Request-Endpoint-Response.md) | One file per API operation |

The code in 06–12 comes from the tested [samples](../samples/README.md).

## After this module you can

- Explain Inversion of Control and wire up the .NET DI container.
- Design a data layer with Repository + Unit of Work, and know its criticisms.
- Recognize when CQRS, Null Object, or Specification clean up real code.
- Choose lifetimes without captive dependencies, and let the container check them.
- Build an API endpoint with clear inputs, outputs and errors.

---
◀ Prev: [03 — Behavioral](../03-Behavioral/README.md) · ▲ [Course home](../README.md) · ▶ Next: [05 — Practice & Beyond](../05-Practice-and-Beyond/README.md)
