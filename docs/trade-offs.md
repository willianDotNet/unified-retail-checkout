# Architectural Trade-offs

| Decision | Rejected Alternative | Reason for Choice | Accepted Trade-off |
| :--- | :--- | :--- | :--- |
| Server-side-only pricing rules (.NET) | Replicating rules in TypeScript in React and Express | Avoids rounding divergences and outdated rules across channels | Requires an HTTP call (`quote`) when changing the cart |
| Optional `channel-adapter` in Express | Mandatory BFF in front of the .NET API | Demonstrates *separation of concerns* without coupling modern Web and POS to an extra proxy | Legacy terminals go through 1 additional network hop |
| Optimistic concurrency (`[ConcurrencyCheck]` on `Version`) | Distributed locks in Redis | Lower operational complexity and direct alignment with EF Core/PostgreSQL's transactional model | Under high contention on the same SKU/store, the second buyer receives `409 Conflict` and must refresh |
| Configurable `InMemory` fallback | Requiring PostgreSQL always running | Facilitates automated tests (`dotnet test`) and quick evaluation without Docker | `InMemory` mode does not persist data after restart |
