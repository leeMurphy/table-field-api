# Project Scope: TableFieldApi

## Problem

**Hands on Programming Challenge**

Create a Web API in C# for exposing tables and fields. The API should transmit data in JSON format.

Tables and fields are stored in the `tables.json` and `fields.json` files respectively.

### Data Model

Confirmed from the supplied data files (701 tables, 15,985 fields):

```jsonc
// Table
{ "id": "1002", "name": "Secretary", "isBasedOnCard": true }

// Field
{ "id": "1007001", "name": "Date of Death", "tableId": "137" }
```

- `id` on both tables and fields is a **string**, not an integer. Most look numeric (`"1002"`), but 166 field IDs are alphanumeric codes (e.g. `"2F14"`), so IDs must be treated as opaque strings everywhere (route params, lookups, generation) rather than parsed as numbers.
- Every field's `tableId` resolves to a real table in the source data (no orphans) — but this is a property of the current dataset, not a guarantee the API enforces on read.
- The dataset already contains duplicate table names (e.g. `"Deceased's Stockbroker"` appears twice under different IDs) and 11 tables with two fields sharing the same name. The API does not treat either as invalid.

The files as supplied are named `tables[69].json` and `fields[48].json` (kept as-is rather than renamed to the brief's plain names) — the file path is read from configuration rather than hardcoded, so the bracketed names have no effect on the API's behavior. They live under `TableFieldApi/Data/` as part of the API project (copied to the build output on every build), not at the repo root.

Implement the following features:

- Create an endpoint for getting a table by its ID
- Create an endpoint for getting a field by its ID
- Create an endpoint for getting a table with all its fields included
- Create an endpoint for searching a table by its name
- Create an endpoint for creating a field
- Create an endpoint for updating a field
- Create an endpoint for deleting a field

## Solution

Expose the table and field data through an ASP.NET Core 8 Web API (C#) that serves and manages the data as JSON over HTTP. The API loads both files into memory at startup and treats them as its working data store; reads are served from memory, and writes (create/update/delete on fields) are applied to the in-memory data under a lock and then persisted back to disk via an atomic file write, so the JSON files stay in sync with the API's state without risking a corrupted write mid-request. If either JSON file is missing or fails to parse at startup, the app fails fast rather than starting with an empty/partial store.

The solution follows a Controller → Service → Repository layering: controllers handle HTTP concerns and validation, services hold business rules (e.g. resolving a table's fields, validating a `tableId` reference on create), and repositories are the only layer that touches the in-memory collections and the underlying JSON files. This keeps the persistence mechanism swappable (e.g. to a real database later) without changing the API surface.

The API is self-documented via Swagger/OpenAPI, and core logic (repositories and services) is covered by xUnit unit tests (with Moq for mocking dependencies between layers), with a thinner layer of integration tests over the HTTP endpoints themselves. The solution is a single `TableFieldApi` Web API project plus a `TableFieldApi.Tests` project — no additional project-per-layer split, since that ceremony isn't warranted at this scope.

Errors are returned as RFC 7807 `ProblemDetails` bodies consistently across all endpoints (400s for validation failures, 404s for missing resources).

## Features

- **Get table by ID** — `GET /tables/{id}` returns a single table's details, or 404 if no table matches.
- **Get field by ID** — `GET /fields/{id}` returns a single field's details, or 404 if no field matches.
- **Get table with fields included** — `GET /tables/{id}/fields` (or equivalent) returns a table along with all fields whose `tableId` references it.
- **Search table by name** — `GET /tables/search?name={query}` returns tables matching the given name (case-insensitive, partial match). A missing/empty `name` query returns `400 Bad Request` rather than the full table list.
- **Create a field** — `POST /fields` accepts a name and a `tableId`, validates the referenced table exists, assigns a new field ID (a generated GUID string — the existing IDs mix numeric and alphanumeric formats, so there's no single sequence to extend), persists the new field, and returns `201 Created` with a `Location` header and the created resource. Field names are not required to be unique within a table (the source data already contains duplicates).
- **Update a field** — `PUT /fields/{id}` fully replaces an existing field's editable details (name), or 404 if it doesn't exist. `tableId` is immutable after creation — moving a field to a different table is not supported. Returns `204 No Content` on success.
- **Delete a field** — `DELETE /fields/{id}` removes a field, or 404 if it doesn't exist. Returns `204 No Content` on success.

## Out of Scope

- Authentication/authorization (not specified in the brief; noted as a future consideration).
- A real database backend (JSON files are the source of truth per the brief).
- Rate limiting, CORS, and other production-hardening concerns beyond basic input validation and safe error handling.
- Creating, updating, or deleting tables — tables are read-only through this API; only fields are mutable, per the brief.
- Enforcing name-uniqueness (on tables or fields) or referential cleanup (e.g. cascading field deletes if a table were ever removed) — not required by the brief and not a property of the existing dataset.
