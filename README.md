# TableFieldApi

An ASP.NET Core 8 Web API exposing tables and fields data as JSON over HTTP, per `project-scope.md`.

## Running the API

```
dotnet run --project TableFieldApi
```

This launches on `http://localhost:5081` and opens Swagger UI at `http://localhost:5081/swagger`, which documents and lets you exercise all 7 endpoints directly from the browser. Swagger UI is only enabled in the `Development` environment (the default for `dotnet run`).

Table and field data lives in `TableFieldApi/Data/tables[69].json` and `TableFieldApi/Data/fields[48].json`. Field mutations (create/update/delete) are written back to `fields[48].json` on disk, so running the API mutates that file in place.

## Running the tests

```
dotnet test
```

Covers repository logic, service business rules (via mocked repositories), and HTTP integration tests against the full app (via `WebApplicationFactory`). All tests run against temporary copies of the data files and never touch the tracked files under `TableFieldApi/Data/`.

## Design summary

The API loads both JSON files into memory at startup and serves reads from memory; writes (create/update/delete on fields) are applied under a lock and persisted back to disk via an atomic file write, so the JSON files stay in sync with the API's state without risking a corrupted write mid-request. If either file is missing or fails to parse at startup, the app fails fast rather than starting with an empty or partial store. The solution follows a Controller → Service → Repository layering: controllers handle HTTP concerns and validation, services hold business rules, and repositories are the only layer that touches the in-memory collections and the underlying JSON files — keeping the persistence mechanism swappable without changing the API surface. Errors are returned as RFC 7807 `ProblemDetails` bodies consistently across all endpoints. See `project-scope.md` for the full feature list and scope decisions.

## Known limitations

- **Single-process only.** The in-memory store plus file persistence assumes one running instance of the API. Running multiple instances against the same data files would race on both the in-memory state and the on-disk file.
- **`FieldRepository.MoveWithRetry`**: on Windows, the atomic-write step (`File.Move` from a temp file onto `fields[48].json`) was observed to intermittently fail with `IOException`/`UnauthorizedAccessException` under concurrent writes — most likely real-time antivirus scanning briefly holding a handle on the freshly-written file right as the rename happens. This isn't a flaw in the locking (writes are correctly serialized); it's external, transient interference. Worked around with a small bounded retry (5 attempts, short backoff) rather than surfacing a spurious failure for an otherwise-correct write. Documented here as a deliberate, understood tradeoff rather than unexplained code.
