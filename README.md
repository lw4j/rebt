# Library API System

An HTTP API that answers librarians' questions about inventory and borrowing patterns. It is split into an HTTP
gateway and a gRPC service layer backed by PostgreSQL.

## Architecture

Clients call `Library.Api` over HTTP/JSON. The API forwards each request over gRPC (HTTP/2 without TLS) to
`Library.Service`, which queries PostgreSQL through EF Core. Before the service starts, `Library.Provisioning` runs
once to apply the database migrations and seed demo data.

| Project | Responsibility |
|---|---|
| `src/Library.Api` | Minimal API gateway: binds and validates HTTP input, calls the service over gRPC, maps gRPC errors to ProblemDetails. |
| `src/Library.Service` | gRPC server with the business logic and read-only EF Core queries. Refuses to start if the schema has pending migrations. |
| `src/Library.Contracts` | Shared `.proto` contract (`protos/library/v1/library_insights_service.proto`); client and server code is generated from it. |
| `src/Library.Data` | `DbContext`, entities, configurations and migrations, shared by the service, provisioning and tests. |
| `src/Library.Provisioning` | Run-once job: applies migrations, seeds demo data into an empty database, then exits. |
| `misc/WarmupExercises` | Warm-up exercises with their own tests. |

## Running

Prerequisites: Docker. To build and test outside containers, you also need the .NET 10 SDK.

```bash
docker compose up
```

- **Startup order:** `postgres` (healthy) => `provisioning` (must exit `0`) => `service` (healthy) => `api`. If provisioning
  fails, the workloads are not started and `docker compose up` reports the failure.
- **Service health:** the service image runs
  [`grpc_health_probe`](https://github.com/grpc-ecosystem/grpc-health-probe) (pinned version, checksum-verified) as
  its `HEALTHCHECK` against the standard gRPC health endpoint, which reports `NOT_SERVING` while the database is
  unreachable.
- **Images:** the app images are rebuilt on every `up` (`pull_policy: build`), so they always match the source.
- **Exposed ports:** the API is published on port `8080`. Override it with e.g. `API_PORT=9090 docker compose up`.
  The gRPC service stays on the internal compose network.
- **Database access for testing:** Postgres is published on `localhost:5433` (override with `POSTGRES_PORT`), so
  tools like pgAdmin or psql can inspect the data: database `library`, user `library`.
- **Data:** stored in the `postgres-data` volume. Run `docker compose down -v` to start from an empty database (for
  example, after the migration changes).
- **Database password:** defaults to `library`. Override it with `POSTGRES_PASSWORD`.

### Example requests (demo data)

```bash
curl "http://localhost:8080/api/books/most-borrowed?top=5"
curl "http://localhost:8080/api/users/top-borrowers?from=2026-01-01&to=2026-02-01"
curl "http://localhost:8080/api/users/1/books/1/reading-pace"
curl "http://localhost:8080/api/books/1/also-borrowed"
```

Swagger UI is at `http://localhost:8080/swagger`, the OpenAPI document is at `http://localhost:8080/openapi/v1.json`,
and the health endpoint is at `http://localhost:8080/health`.

## HTTP API

| Endpoint | Description |
|---|---|
| `GET /api/books/most-borrowed?top=` | Books ranked by number of loans across all their copies. |
| `GET /api/users/top-borrowers?from=&to=&top=` | Users ranked by loans started within `[from, to)`. |
| `GET /api/users/{userId}/books/{bookId}/reading-pace` | Pages per day for the user's latest returned loan of the book. |
| `GET /api/books/{bookId}/also-borrowed?top=` | Other books borrowed by readers of this book, ranked by how often those readers borrowed them. |

**Parameters**
- **`top`:** optional. `1`–`100`; if omitted (or `0`), the default is `10`.
- **`from` / `to`:** required, in ISO-8601. Values without an offset are treated as UTC; values with an offset are
  converted to UTC. `from` must be earlier than `to`. URL-encode a `+` offset as `%2B`
  (e.g. `from=2026-01-01T00:00:00%2B01:00`); an unencoded `+` is decoded as a space and the request is rejected.

**Ordering and ties**
- **Book rankings:** ties are broken by book ID.
- **Top borrowers:** ties are broken by name, then user ID.

**Errors** are returned as `application/problem+json` (RFC 9457) with a fixed public message. The service's own
error text is only logged. gRPC statuses map to HTTP as follows:

| gRPC status | HTTP status |
|---|---|
| `InvalidArgument`, `OutOfRange`, `FailedPrecondition` | 400 |
| `NotFound` | 404 |
| `Cancelled` | 499 |
| `Unavailable` | 503 |
| `DeadlineExceeded` | 504 |
| anything else | 502 |

## Configuration

Settings use the standard ASP.NET Core configuration sources. In environment variables, use `__` as the separator,
e.g. `ConnectionStrings__Library`.

| Setting | Used by | Default |
|---|---|---|
| `ConnectionStrings:Library` | Service, Provisioning | `appsettings.Development.json`: `localhost:5433/library` |
| `LibraryService:Address` | Api | `http://localhost:5101` |
| `LibraryService:UpstreamCallTimeout` | Api | `00:00:05` (gRPC deadline per call) |
| `Serilog:*` | all | compact JSON to the console |

## Running locally without containers

1. Start Postgres from compose. It's published on `localhost:5433`, which matches the connection strings in the
   `appsettings.Development.json` files:
   ```bash
   docker compose up -d postgres
   ```
2. Run the projects in order (`dotnet run` uses each project's `Development` launch profile):
   ```bash
   dotnet run --project src/Library.Provisioning   # migrate + seed, then exits
   dotnet run --project src/Library.Service        # gRPC on http://localhost:5101 (HTTP/2 only)
   dotnet run --project src/Library.Api            # HTTP on http://localhost:5100
   ```

## Database and migrations

**Tables:**
- `users`
- `books`
- `book_copies`: one row per physical copy of a book.
- `borrowed_books`: one row per loan of a copy.

All timestamps are `timestamptz` in UTC.

**Constraints:**
- `email` is unique.
- `page_count` must be greater than 0; book `title` and user `name` and `email` must not be blank.
- `returned_at` must be later than `borrowed_at`.
- Foreign keys use cascading deletes.
- An exclusion constraint prevents overlapping loans of the same copy.

Migrations live in `src/Library.Data/Migrations` and use the repo-local `dotnet-ef` tool:

```bash
dotnet tool restore
dotnet ef migrations add <Name> --project src/Library.Data --startup-project src/Library.Provisioning --output-dir Migrations
```

> **Note:** the overlap exclusion constraint (`ex_borrowed_books_no_overlapping_loans`, using `btree_gist`) can't be
> expressed in the EF model. It is added as raw SQL at the end of `InitialCreate.Up()`. If you regenerate that
> migration, add the SQL back; the integration tests in `SchemaTests` fail if it's missing.

## Tests

```bash
dotnet test TestAssignment.slnx                                   # everything (Docker required)
dotnet test TestAssignment.slnx --filter "Category!=System"       # skip the system tests
```

| Project | Scope |
|---|---|
| `tests/Library.UnitTests` | Pure logic: validation, the pace calculation, gRPC service mapping (domain service mocked with Moq). |
| `tests/Library.FunctionalTests` | API through `WebApplicationFactory` with a mocked gRPC client: binding, mapping, error handling. |
| `tests/Library.IntegrationTests` | Queries, schema constraints and provisioning against real Postgres (Testcontainers). |
| `tests/Library.SystemTests` | End-to-end HTTP flows against the full stack, built from the Dockerfiles and run with Testcontainers. |
| `misc/WarmupExercises.Tests` | Warm-up exercises. |

- **Testing a running stack:** to run the system tests against an already running stack (e.g. `docker compose up`), set
  `SYSTEM_TESTS_BASE_URL=http://localhost:8080`.
- **Shared helpers:** `tests/Library.Testing` holds the Postgres fixture and the `LibraryDataBuilder` test-data
  builder.

## Decisions and assumptions

### Questions clarified up front

These questions were answered before implementation by the author and are best effort assumptions.

| Question | Decision |
|---|---|
| Should the warm-up tasks apply sane limits to inputs? | Yes: `null` and empty strings are handled explicitly, and titles are capped at 1000 characters. |
| Does "SQL" mean any SQL database? | Yes; PostgreSQL was chosen. |
| Should "most borrowed books" be limited or paginated? | A simple `top` limit (default 10, max 100), no pagination. |
| Should "most active users" be limited or paginated? | Same `top` limit (default 10, max 100). |
| How is reading pace calculated for loans shorter than a day? | They count as one full day. |
| Should "also borrowed" results be limited? | Same `top` limit (default 10, max 100). |
| Are enumeration attacks a concern, or are simple IDs fine? | Sequential IDs are fine for users and books. |

### Decisions made during implementation

**Domain semantics**
- **Time frame:** a loan belongs to `[from, to)` if it *started* in that range (half-open, UTC).
- **Reading pace:** based on the user's latest **returned** loan of the book: `page_count / loan duration in days`
  (fractional), assuming continuous reading. Loans shorter than a day count as one day.
- **Also borrowed:** books borrowed by anyone who ever borrowed the given book, excluding the book itself. Counts are
  per book (all copies), computed in a single SQL statement.
- **Most borrowed:** counted per book, summed across all its copies.

**Data model**
- **Surrogate keys:** book copies and loans use identity surrogate keys (`instance_id`, `borrow_event_id`).
  Copies reference their book through a foreign key.
- **Data integrity is enforced in the database:** the check constraints, the unique email and the overlap exclusion
  constraint all live in the schema. The open loan (`returned_at IS NULL`) is treated as running indefinitely.
- **Read-only access:** the API exposes reads only. EF Core runs with `NoTracking`, and queries project directly to
  result records, so no entities are loaded.

**Errors**
- **Empty results are `NOT_FOUND`:** reading pace and also-borrowed return 404 when nothing matches. Unknown users
  and books are not checked separately, which keeps each insight to a single, consistent query.
- **Error messages stay internal:** the API returns fixed messages and keeps internal error text in the logs.

**Infrastructure**
- **Provisioning is a separate run-once job.** Migrations and seeding are not part of service startup, so replicas
  never race to migrate. The service only checks that the schema is current and exits if it isn't.
- **Resilience:** API => service calls have a default deadline (5 s) and retry on `Unavailable` (3 attempts with
  backoff). This is safe because every RPC is a read-only query.
- **gRPC over h2c:** the service listens on HTTP/2 without TLS and is reachable only on the internal network.
  The API is internal and has no authentication.
- **Logging and packages:** structured JSON logs go to the console through Serilog. NuGet versions are managed
  centrally in `Directory.Packages.props`. Nullable reference types are enabled and warnings are treated as errors.
