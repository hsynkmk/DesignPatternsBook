# Samples

Tested code for the chapters 06 to 12 of [Modern & Enterprise](../04-Modern-and-Enterprise/README.md).
You need the .NET 10 SDK or later.

```bash
cd samples
dotnet test
```

| File | Chapter |
|------|---------|
| `Composition.cs` | [Composition Root](../04-Modern-and-Enterprise/06.Composition-Root.md) |
| `Lifetimes.cs` | [Object Lifetimes](../04-Modern-and-Enterprise/07.Object-Lifetimes.md) |
| `CrossCutting.cs` | [Cross-Cutting Concerns](../04-Modern-and-Enterprise/08.Cross-Cutting-Concerns.md) |
| `Options.cs` | [Options](../04-Modern-and-Enterprise/09.Options.md) |
| `Results.cs` | [Operation Result](../04-Modern-and-Enterprise/10.Operation-Result.md) |
| `Mapping.cs` | [Object Mapping](../04-Modern-and-Enterprise/11.Object-Mapping.md) |
| `Endpoints.cs` | [Request-Endpoint-Response](../04-Modern-and-Enterprise/12.Request-Endpoint-Response.md) |

The chapters show parts of these files. After a change, run `python -I scripts/sync_snippets.py` in the
root folder.
