# Boarding

Boarding is a sample ticket validation service for a city bus operator. The existing API handles single-use tickets. The assignment adds two fares and a small web interface for customer support. The sample data also includes 90-minute tickets and monthly passes for the new fares. All data is fictional.

## Running the service

Install the .NET 10 SDK. From the solution directory, run the following commands.

```sh
dotnet test Boarding.slnx
dotnet run --project src/Boarding.Api --no-launch-profile -- --urls http://127.0.0.1:5180
```

The service creates a local SQLite database on first use. Data persists across restarts. To start with fresh sample data, set `ConnectionStrings__Boarding` to a new database file, for example `Data Source=another.db`.

## Customer support web app

Open http://127.0.0.1:5180/ while the API is running. The starter serves a placeholder from `src/Boarding.Api/wwwroot/index.html`. Replace it with your own interface or use a separate web project. Choose any frontend stack. You can also use server-rendered pages.

The application should let support staff look up a ticket by code and review its validation history using the service. Document how to run both parts of your solution and which URL to open.

## Current HTTP interface

Readers send a JSON body to `POST /api/v1/validations` with the content type `application/json`.

```json
{"ticketCode":"J-01","vehicleCode":"17"}
```

The API returns a decision with HTTP 200. The reader uses `allowed` (a boolean) and `reason` (a string or null). Examples include `{"allowed":true,"reason":null}`, `{"allowed":false,"reason":"used"}` and `{"allowed":false,"reason":"unknown"}`. For new reasons, the reader can display any non-empty string. If either code is missing, the API returns HTTP 400.

Support staff use `GET /api/v1/validations/J-01`. The response is a JSON array of attempts for the requested ticket code, newest first. An empty array means there are no records. Each entry has the following format.

```json
{"vehicleCode":"17","atUtc":"2026-04-12T06:00:00Z","allowed":true,"reason":null}
```

## Sample tickets

| Ticket codes | Ticket type |
|---|---|
| J-01 to J-40 | Single-use tickets |
| V-01 and V-02 | 90-minute tickets |
| M-04 and M-12 | Monthly passes for April and December 2026 respectively |

The operator uses the `Europe/Zagreb` time zone. The service normally uses the system clock. For local demonstrations, set `Demo__ClockFile` to the absolute path of a text file containing one UTC timestamp, for example `2026-04-12T06:00:00Z`. The service reads the file on each validation. The updated service will be demonstrated using the same two settings and ticket codes.
