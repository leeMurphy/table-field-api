# Implementation Plan: TableFieldApi

Each step below is sized to be one commit. They're ordered so the solution builds and (from step 3 onward) is runnable/testable at every commit — no step depends on later work to compile.

Suggested commit message is given for each step; adjust wording as you like.

---

## 0. Repo & data setup

- `git init` at the repo root, add a `.gitignore` (Visual Studio/.NET template: `bin/`, `obj/`, `.vs/`, etc.).
- Keep the data files' supplied names as-is: `tables[69].json` and `fields[48].json`. The brackets are inert as far as .NET's file I/O is concerned (`File.ReadAllText`/`File.Exists` take the path as a literal string, no glob expansion) — the path just needs to be configured, not hardcoded inline everywhere (see step 2). The one thing to watch is tooling that *does* glob-expand `[...]` by default:
  - PowerShell cmdlets (`Test-Path`, `Get-ChildItem`, `Copy-Item`, etc.) treat `[48]` as a wildcard character class unless you pass `-LiteralPath` instead of `-Path`.
  - bash/zsh will glob-expand an unquoted `fields[48].json` — always quote it.
  - The project's `CopyToOutputDirectory` setup (step 1) copies via a directory-level glob (`Data/*.json`) rather than an `Include` with the literal bracketed name, so the brackets never appear inside a glob *pattern* — only inside the *matched* filename, where they're harmless.
- Commit `project-scope.md`, `implementation-plan.md`, `tables[69].json`, `fields[48].json`, `.gitignore`. (These root-level copies were later removed in favor of the copies under `TableFieldApi/Data/` added in step 1, once that became the single source the app actually reads from — see step 1.)

**Commit:** `Initialize repository and add scope/data files`

## 1. Solution & project scaffolding

- `dotnet new sln -n TableFieldApi`
- `dotnet new webapi -n TableFieldApi` (controller-based, not minimal APIs, to match the Controller → Service → Repository layering) and add to the solution.
- `dotnet new xunit -n TableFieldApi.Tests`, add Moq, add a project reference to `TableFieldApi`, add to the solution.
- Folders for `Services`, `Repositories`, `Models` (domain), `Contracts` (request/response DTOs), `Options` are created as their first files land in steps 2+ (git doesn't track empty directories, so there's nothing to scaffold here yet — `Controllers/` already exists from the template).
- Copy `tables[69].json`/`fields[48].json` into the API project (`TableFieldApi/Data/`) and remove the now-redundant root-level copies — `TableFieldApi/Data/` is the single source the app reads from. The .NET SDK's Web template auto-includes every file under the project directory as an implicit `Content` item, so declaring `<Content Include="Data\*.json" CopyToOutputDirectory="PreserveNewest" />` collides with that (`NETSDK1022: Duplicate 'Content' items`). Use `<Content Update="Data\*.json" CopyToOutputDirectory="PreserveNewest" />` instead — it attaches the copy metadata to the already-implicit items rather than redeclaring them. Verified this correctly copies both bracketed filenames to `bin/Debug/net8.0/Data/` on build.
- Confirm `dotnet build` and `dotnet test` (empty test project) both succeed.

**Commit:** `Scaffold Web API and test projects`

## 2. Domain models & configuration

- `Models/Table.cs`, `Models/Field.cs` — plain domain records matching the confirmed schema (`Table { string Id, string Name, bool IsBasedOnCard }`, `Field { string Id, string Name, string TableId }`).
- `Options/DataFileOptions.cs` — configurable paths for the tables/fields JSON files (bound from `appsettings.json`, defaulting to `Data/tables[69].json` and `Data/fields[48].json`), so the file location — brackets and all — is set once in config rather than repeated as a literal string through the codebase.
- Wire `DataFileOptions` into `appsettings.json` and `Program.cs` (`services.Configure<DataFileOptions>(...)`). Since these are plain string config values (not glob patterns), the brackets are inert here too.

**Commit:** `Add domain models and data file configuration`

## 3. Repository layer — read side

- `Repositories/ITableRepository.cs` / `TableRepository.cs`, `Repositories/IFieldRepository.cs` / `FieldRepository.cs`.
- On construction (or a startup hook), load both JSON files into in-memory collections keyed by `Id`. Throw on startup if a file is missing or fails to deserialize (fail-fast, per scope doc).
- Read methods: `GetById`, `GetAll`/`GetByTableId` (fields), `Search` (tables, case-insensitive substring match on name).
- Register both repositories as singletons in DI (they own the in-memory store).

**Commit:** `Add read-only table and field repositories`

## 4. Repository layer — write side

- Add `Add`, `Update`, `Delete` to `IFieldRepository`/`FieldRepository` only (tables stay read-only).
- Guard all mutations with a lock (`lock` or `SemaphoreSlim`) around both the in-memory collection and the file write.
- Persist via atomic write: serialize to a temp file in the same directory, then `File.Move(temp, target, overwrite: true)` — never write the target file in place.

**Commit:** `Add field mutation methods with atomic persistence`

## 5. Service layer

- `Services/ITableService.cs` / `TableService.cs` — `GetById`, `GetWithFields` (table + its fields), `Search`.
- `Services/IFieldService.cs` / `FieldService.cs` — `GetById`, `Create` (validates `tableId` exists, generates a new GUID id), `Update` (404 if missing; `tableId` is immutable and ignored/rejected if the request tries to change it), `Delete` (404 if missing).
- Introduce a small set of domain exceptions (e.g. `NotFoundException`, `ValidationException`) that the controllers/error-handling middleware will translate to HTTP status codes — keeps services free of HTTP concerns.
- Register services in DI.

**Commit:** `Add table and field services with business rules`

## 6. API contracts (DTOs)

- `Contracts/TableDto.cs`, `Contracts/FieldDto.cs`, `Contracts/TableWithFieldsDto.cs`, `Contracts/CreateFieldRequest.cs`, `Contracts/UpdateFieldRequest.cs`.
- Simple mapping (manual extension methods are fine at this size — no need for AutoMapper).
- Data annotations for request validation (`[Required]`, `[MaxLength]` on `name`, etc.) so ASP.NET Core's built-in model validation produces the 400s.

**Commit:** `Add request/response contracts`

## 7. Controllers

- `Controllers/TablesController.cs`: `GET /tables/{id}`, `GET /tables/{id}/fields`, `GET /tables/search?name=`.
- `Controllers/FieldsController.cs`: `GET /fields/{id}`, `POST /fields`, `PUT /fields/{id}`, `DELETE /fields/{id}`.
- Correct status codes per the scope doc: `201 Created` + `Location` header on create, `204 No Content` on update/delete, `404` via the domain exception translation, `400` on missing/empty search query or failed model validation.

**Commit:** `Add tables and fields controllers`

## 8. Global error handling

- Exception-handling middleware (or `IExceptionHandler` in .NET 8) that maps `NotFoundException` → 404, `ValidationException` → 400, and anything unhandled → 500, all as RFC 7807 `ProblemDetails`.
- Confirm ASP.NET Core's built-in model-validation `ProblemDetails` responses are enabled and consistent in shape with the custom ones.

**Commit:** `Add consistent ProblemDetails error handling`

## 9. Swagger/OpenAPI polish

- Confirm Swashbuckle is generating a complete spec (enable XML doc comments in the `.csproj`, add `<summary>` on controller actions, annotate response types with `[ProducesResponseType]`).
- Sanity-check the Swagger UI manually against all 7 endpoints.

**Commit:** `Complete Swagger/OpenAPI documentation`

## 10. Unit tests — repositories

- Use temp directories/files per test (never the real `tables.json`/`fields.json`) so tests are isolated and repeatable.
- Cover: load success, load failure (missing/malformed file) throwing at construction, `GetById` hit/miss, add/update/delete mutating both memory and disk, concurrent writes not corrupting the file.
- The concurrency test (50 parallel `Add` calls against one repository instance) surfaced a real, intermittent bug: `File.Move` in `Persist()` occasionally threw `UnauthorizedAccessException`/`IOException` on Windows — reproduced on 2 of 3 runs. This isn't a flaw in the locking (mutations are correctly serialized by the `lock`); it's something external (most likely Windows Defender's real-time scanning) transiently holding a handle on the freshly-written file right as the rename happens. Fixed by wrapping the move in a small bounded retry (`FieldRepository.MoveWithRetry`, 5 attempts with a short backoff) — confirmed clean across 10 repeated runs afterward.

**Commit:** `Add repository unit tests`

## 11. Unit tests — services

- Mock the repositories (Moq) and test business rules in isolation: `Create` rejects an unknown `tableId`, `Update`/`Delete` throw `NotFoundException` for a missing id, `GetWithFields` assembles the right subset.
- `TableService.Search` is a pure passthrough (per step 5's decision — case-insensitive/partial matching lives in and is tested by `TableRepository`, and "empty query rejected" is enforced by controller-level model validation, not the service). So its test only checks delegation (same query in, same result out), not matching behavior — re-testing repository logic against a mock would be meaningless since the mock doesn't implement real matching.
- Added a case for `FieldService.Update`'s race-safety: repository `GetById` finds the field, but repository `Update` still returns `false` (simulating a concurrent delete in between) — the service must still throw `NotFoundException` in that case, not blindly trust the earlier existence check.

**Commit:** `Add service unit tests`

## 12. Integration tests

- `WebApplicationFactory<Program>`-based tests pointed at a temp copy of the data files (override `DataFileOptions` in the test host).
- One happy-path test per endpoint (all 7), plus the key error cases (404s, 400 on create with bad `tableId`, 400 on empty search).
- `Program.cs` needed a trailing `public partial class Program { }` — the SDK's implicit top-level-statement `Program` class is `internal`, which `WebApplicationFactory<Program>` in the separate test assembly can't see otherwise.
- `TableFieldApiFactory : WebApplicationFactory<Program>` writes its own fixed tables/fields JSON to a `TempDataFiles` temp directory per instance and overrides `DataFiles:TablesFilePath`/`FieldsFilePath` via `ConfigureAppConfiguration` to point at absolute paths there — same real-data isolation as the repository/service unit tests, never the tracked `Data/*.json`.
- Each test constructs its own `TableFieldApiFactory` (rather than sharing one via `IClassFixture`) so mutation tests (create/update/delete) can't leak state into other tests — simplest way to keep tests independent given the repository's shared in-memory + on-disk state.
- Ended up with 13 tests (5 for `/tables/*`, 8 for `/fields/*`) — a couple more 404 cases than the "one plus key errors" minimum (e.g. both `GetById` and `GetWithFields` unknown-table cases) since they were cheap once the factory existed.

**Commit:** `Add HTTP integration tests`

## 13. README

- How to run (`dotnet run`), where Swagger UI lives, how to run tests (`dotnet test`), a one-paragraph summary of the layering/design decisions (can lift from `project-scope.md`).
- Include a known-limitations note about `FieldRepository.MoveWithRetry` — the intermittent Windows file-lock issue it works around (see step 10), so it reads as a deliberate, understood tradeoff rather than unexplained code.
- Also noted the single-process assumption (in-memory store + file persistence isn't safe across multiple running instances) alongside it, since it's the same class of "not addressed, and here's why that's fine at this scope" limitation.
- Verified live: ran `dotnet run --project TableFieldApi` and confirmed Swagger UI (`/swagger`) and a sample `GET /tables/{id}` both return `200`, matching the README's instructions, before killing the process. No tracked data files were touched (read-only requests only).

**Commit:** `Add README`

---

## Notes

- Steps 3–4 and 5 and 7 are the only ones with real design risk (locking strategy, exception-to-status-code mapping) — if something in there turns out awkward once you're in the code, it's worth pausing rather than pushing through, since later steps (tests) will bake in whatever shape you land on.
- Steps 10–12 (tests) are written after their corresponding production code here, but nothing stops you from writing a step's tests in the same commit as the code if you'd rather keep test+implementation together — split them out only because the prompt asked for small, separately-committable pieces.
