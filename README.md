# Boarding

Boarding is a ticket validation service for a city bus operator. Readers on the buses send a ticket code and a vehicle code; the service decides whether the passenger may board and records every decision. This solution adds 90-minute tickets and monthly passes next to the existing single-use tickets, keeps a full validation history, and adds a web page where customer support looks up a ticket and reviews its taps. All data is fictional.

The solution has two parts:

| Part | Folder | Stack | Runs on |
|---|---|---|---|
| API | `src/`, tests in `tests/` | .NET 10, ASP.NET Core, EF Core, SQLite | http://localhost:5180 |
| Support page | `web/` | Vue 3, Vite, TypeScript, vue-router | http://localhost:5173 |

## Running it

### API

Install the .NET 10 SDK. From the solution directory:

```sh
dotnet test Boarding.slnx
dotnet run --project src/Boarding.Api
```

`dotnet run` uses the `http` profile in `src/Boarding.Api/Properties/launchSettings.json`: the API listens on http://localhost:5180 and the browser opens http://localhost:5180/health, which shows `Healthy`. The original command also still works:

```sh
dotnet run --project src/Boarding.Api --no-launch-profile -- --urls http://localhost:5180
```

On first start the service creates the SQLite file `boarding.db` next to the project and fills it with the sample tickets. Data persists across restarts.

### Support page

Install Node.js and pnpm (`npm install -g pnpm`). The project pins its pnpm version in `web/package.json` and pnpm switches to it by itself. On Windows, if PowerShell refuses to run `pnpm.ps1`, allow local scripts once with `Set-ExecutionPolicy RemoteSigned -Scope CurrentUser`.

With the API running, in a second terminal:

```sh
cd web
pnpm install
pnpm dev
```

Open http://localhost:5173/. The home page links to the validation history. A lookup keeps the ticket code in the address, for example http://localhost:5173/validation-history?ticket=J-01, so a link can be shared. Any other path shows `404 - Not Found`. The API's own address, http://localhost:5180/, shows a short page with links to the support page and to `/health`.

Other commands in `web/`: `pnpm test` and `pnpm build`

### Production build of the page

The page reads the API address from `VITE_API_URL` when it is built. `web/.env.development` and `web/.env.test` set it to `http://localhost:5180`. For any other environment, set it while building, for example `VITE_API_URL=https://api.example.com pnpm build`. A missing value stops the page at start with a clear message.

`web/dist` is a set of static files. The page has its own routes, so the static host must answer every unknown path with `index.html` (the usual single-page-app fallback); otherwise a shared link such as `/validation-history?ticket=J-01` returns the host's 404. The page's origin must also be added to the API's `SupportPage:Origins` (see below).

## Configuration

All settings live in `src/Boarding.Api/appsettings.json` and can be overridden with environment variables

| Setting | Default | Purpose |
|---|---|---|
| `ConnectionStrings__Boarding` | `Data Source=boarding.db` | SQLite file. A new file name gives fresh sample data. |
| `Demo__ClockFile` | not set | Absolute path to a text file with one UTC timestamp, for example `2026-04-12T06:00:00Z`. When set, the service reads its clock from the file on each validation. |
| `Operator__TimeZone` | `Europe/Zagreb` | The operator's time zone (IANA id). It decides which calendar month a monthly pass belongs to. The service does not start without it. |
| `SupportPage__Origins__0` | `http://localhost:5173` | Browser origins allowed to call the API (CORS). |

The time zone is read from the operating system's time zone data. Windows and most Linux machines have it; slim Linux container images may not, in which case install the `tzdata` package.

**After a change to the database model**, delete `boarding.db` or point `ConnectionStrings__Boarding` at a new file. The service creates the database only when the file does not exist yet (`EnsureCreated`); it never updates an existing file to a new schema, and it adds the sample tickets only to an empty database. A real deployment would use EF Core migrations instead.

## Sample tickets

| Ticket codes | Ticket type |
|---|---|
| J-01 to J-40 | Single-use tickets |
| V-01 and V-02 | 90-minute tickets |
| M-04 and M-12 | Monthly passes for April and December 2026 respectively |

### Demo history

`tools/seed-demo-history.ps1` plays about 80 taps through the real API so the support page has something realistic to show: retaps on a silent reader, a double read in one second, reused single tickets, 90-minute transfers and expiry, a month of commuting on M-04, monthly passes at the Zagreb month boundary, a lower-case code and a code that was never sold. Every decision comes from the real rules. Use a fresh database, then from the solution directory in PowerShell:

```powershell
$env:Demo__ClockFile = "$PWD\clock.txt"
dotnet run --project src/Boarding.Api
# in a second terminal:
./tools/seed-demo-history.ps1 -ClockFile "$PWD\clock.txt"
```

Afterwards restart the API without `Demo__ClockFile`, or new taps keep the last seeded time.

## HTTP interface

The interface described in the original README is unchanged; everything below is either the same or an optional addition.

### Validate a tap

Readers send `POST /api/v1/validations` with the content type `application/json`:

```json
{"ticketCode":"J-01","vehicleCode":"17"}
```

Every decision is HTTP 200 with `allowed` and `reason`, for example `{"allowed":true,"reason":null}` or `{"allowed":false,"reason":"used"}`. Every decision, allowed or declined, is saved to the history.

| Ticket type | Rule | Decline reasons |
|---|---|---|
| any | the code is not a sold ticket | `unknown` |
| Single-use | valid for one boarding | `used` |
| 90-minute | unlimited taps until 90 minutes after the first allowed tap; a tap at exactly 90:00 is declined | `expired` |
| Monthly | unlimited taps in the pass's calendar month, in the operator's time zone | `not_yet_valid`, `expired` |

Codes are matched exactly: `j-01` or `J-01 ` (with a space) is `unknown`, and the history keeps exactly what the reader sent.

HTTP 400 means the request itself is wrong: a missing ticket or vehicle code, or a ticket code longer than 12 characters (a letter, a dash and up to 10 digits). Nothing is decided or saved.

### Validation history

Support uses `GET /api/v1/validations/J-01`. The response is a JSON array of every attempt for that ticket code, newest first, `[]` when there are none:

```json
{"vehicleCode":"17","atUtc":"2026-04-12T06:00:00Z","allowed":true,"reason":null}
```

Paging is optional. Without parameters the whole history comes back, as before. With `?limit=20` the API returns at most 20 attempts (`limit` 1–200, otherwise 400) and, when older attempts exist, an `X-Next-Before` response header. Pass its value as `?limit=20&before=<value>` to get the next older page; the last page has no header. The cursor points at an attempt rather than at a row number, so taps that arrive while support is reading cannot shift or repeat a page. The support page loads 20 taps at a time with a "Load older taps" button.

The support page trims spaces and capitalises what staff type, checks the format (`^[A-Z]-\d{1,10}$`) before calling the API, and shows times in the operator's time zone.

### Errors and health

- An unexpected failure, such as an unreadable demo clock file or a locked database, is HTTP 500 with a JSON problem body, never a made-up decline: no decision was made and nothing was saved. The cause goes to the log only.
- Every error reply (400 and 500) carries a `traceId`. Every log line carries the same ID, so the ID from a reply leads straight to its log lines.
- Every request is logged once with its method, path, status code and duration. Bodies and headers are not logged.
- `GET /health` returns 200 `Healthy` when the service can reach its database and 503 `Unhealthy` when it cannot, for a load balancer or monitoring.

## Main decisions

- **The starter's bugs were fixed first, each proved with a failing test before the fix**, so the commit history shows the bug, the proof and the fix as separate steps:
  - declined attempts were never saved, so support could not see them;
  - history took the 20 newest taps of *all* tickets and then filtered, so most tickets showed few or no taps;
  - two readers tapping the same single-use ticket at once could both be allowed;
  - the ticket type was ignored, so every ticket behaved as single-use;
  - tests used the real clock, so time rules could not be tested; they now use a fake `TimeProvider`;
  - an unhandled error gave the reader an empty 500 with no way to find the cause;
  - a vulnerable SQLite native package (NU1903) came in through EF Core; updating EF Core to 10.0.16 brings the fixed version.
- **One rule class per ticket type** (`ITicketRule`: `SingleUseRule`, `TimedRule`, `MonthlyRule`). The handler picks the rule by the ticket's type; a new type is a new class and the handler does not change.
- **Simultaneous taps:** a ticket's first-use time is an EF Core concurrency token, so only one request can start a ticket. The other gets a concurrency error, reads the ticket again and decides once more. This works on any database and keeps the rule classes unaware of concurrency.
- **Time:** taps are stored and compared in UTC. The 90 minutes are measured in UTC, so a daylight-saving change does not stretch or shrink a ticket. The monthly pass uses the operator's local month, because at 23:30 UTC on 30 November it is already 1 December in Zagreb. The time zone is configuration, not code.
- **History order** is newest first by time and then by insert order, so taps with the same timestamp (a frozen demo clock, a double read) keep a stable order. An index on the ticket code, time and ID serves the lookup.
- **CORS** allows only the support page's origin and only `GET`, and exposes the `X-Next-Before` header to it.
- **No hand-written SQL.** EF Core sends every ticket code to the database as a parameter, and the page renders all values as text.
- **SQLite stays the database**, so the solution runs with no setup and the demo settings work as given.

### The passenger complaint

*"I tapped, nothing appeared on the reader; on the second try it said already used."*

Most likely the first tap reached the service and was allowed, but the reply never reached the reader (a network drop or a timeout). The ticket was used by then, so the second tap was correctly declined as `used`. In the starter, support could not see this, because declined attempts were not saved. Now the history shows both taps: an allowed tap on that bus, then a `used` decline a few seconds later on the same bus. That is the explanation support can give.

The behaviour itself was kept on purpose: the brief says a used single-use ticket cannot be used again. The operator could choose to treat a repeat tap of the same ticket on the same vehicle within a short window (say two minutes) as the same boarding and allow it again. The cost is a loophole: within that window the ticket can be passed back and a second person can board the same bus. A frozen demo clock would also show `allowed` twice. A safe fix needs a unique ID per tap from the reader, which today's readers do not send.

## How it was checked

- **C# tests (38):** `tests/Boarding.Application.Tests` (23) covers the rules for each ticket type, the Zagreb month edges, the 90-minute boundary across a daylight-saving change, saved declines, the history query, ordering of equal timestamps and two simultaneous taps on one ticket. `tests/Boarding.Api.Tests` (15) starts the real API in memory (`WebApplicationFactory`) and checks the HTTP contract, paging (with and without parameters), the length limit, error replies with a trace ID, request logging and `/health`. Run with `dotnet test Boarding.slnx`.
- **Web tests (31):** Vitest and Vue Test Utils cover the routes, trimming and capitalising, the format check, "no taps" versus a failed lookup, paging, and that HTML in input or data is shown as text. Run with `pnpm test` in `web/`.
- **By hand:** the seed script against the running API, then each sample ticket looked up on the page; a broken demo clock file and a database locked by another program, both giving a JSON 500 without using up the ticket.

## Known limitations

- **Lower-case codes from a faulty reader** are saved as sent (for example `j-07`, declined `unknown`) and cannot be found from the support page, which always searches in capitals. Readers must send the code as printed. A case-insensitive history was left out because it would need a new database file and a different approach on another database.
- **A locked SQLite file** makes a request wait up to 30 seconds before it fails with a 500. SQLite allows one writer at a time; a production database would not have this wait.
- **A retry after a lost reply** stays `used` (see the passenger complaint above). Allowing it safely needs a per-tap ID.
- **CORS only limits browser pages.** Non-browser clients such as curl, Postman or the readers ignore it. Blocking them would need authentication, which the fixed readers cannot send.
- **The vehicle code has no length limit**; only the ticket code does.
- **One operator time zone per deployment.** Per-line or per-ticket time zones would need the zone stored with the ticket.

## Going to production

Not built, but this is what would change:

- **Database:** PostgreSQL or similar instead of SQLite, for many readers writing at once; EF Core migrations instead of `EnsureCreated`; a short command timeout so a stuck database fails fast.
- **Monitoring through OpenTelemetry**, at an assumed ~10 million requests a day (about 115 a second on average, peaks several times that):
  - **Metrics** (Prometheus) from ASP.NET Core's built-in request metrics plus a counter of decisions by outcome and reason, for dashboards.
  - **Logs** (Loki) as structured JSON, sent in batches to a central store. Every 4xx and 5xx is kept; successful requests are sampled or kept only a few days. Every tap is already in the database, so sampling loses nothing a passenger or support needs.
  - **Traces** (Tempo) linked by the same trace ID the error replies already return; all errors and slow requests kept, a small share of the rest.
  - **Grafana** on top of all three, behind a login.
- **Alerts on metrics**, not on log text: the 5xx rate, p95 latency, `/health` failing, and a spike of 400s (a faulty reader or someone probing the API).

## Possible extensions

- **Sorting the history** by outcome, vehicle or time. Three ways: sort the loaded taps in the page (no API change, but only what is loaded), add `?sort=` to the API (a cursor per sort column), or load everything and sort.
- **Case-insensitive history lookups**, if faulty readers turn out to be common.
- **A retry window**, if the operator accepts its loophole, ideally with a per-tap ID from new readers.
