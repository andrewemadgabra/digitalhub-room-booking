# Meeting Room Booking

A shared office schedule built with Angular 21, ASP.NET Core 10, EF Core and Microsoft SQL Server. Browse five rooms, pick a date, reserve a slot and cancel bookings from the schedule.

## Quick start

On a Linux x86-64 machine with Docker and Compose, copy `.env.example` to `.env` and set a strong SQL Server password for the local development database. The Compose stack starts SQL Server Developer Edition and serves Angular and the API from one origin.

```sh
cp .env.example .env
# Edit .env before starting the stack.
docker compose up --build
```

Open [the application](http://localhost:8080) or [Swagger](http://localhost:8080/swagger). Stop the stack with `docker compose down`. The named SQL volume retains the data. The SQL Server container targets Linux x86-64. On ARM hosts, use a reachable SQL Server instance and the native workflow below for reliable development.

## Native development

Install the .NET 10 SDK and Node.js 24. Supply a connection string for a dedicated SQL Server database. The API creates the schema and seed rooms on first start. Creating a database requires the appropriate SQL Server permissions.

Run the API from the repository root:

```sh
export ConnectionStrings__Bookings='<your SQL Server connection string>'
dotnet run --project backend/RoomBooking.Api --launch-profile http
```

You can also configure `ConnectionStrings:Bookings` in local appsettings. Use an environment variable or your deployment secret store for credentials so they stay out of Git. The production image reads the connection string from its environment.

In a second terminal:

```sh
cd frontend
npm ci
npm start
```

Open [Angular](http://localhost:4200). Its dev server proxies API traffic to port 5225. [Swagger](http://localhost:5225/swagger) is served by the API.

## Booking contract

| Method | Path | Success |
| --- | --- | --- |
| GET | `/api/rooms` | 200 with room data |
| GET | `/api/rooms/{id}/bookings?date=YYYY-MM-DD` | 200 with bookings ordered by start time |
| POST | `/api/bookings` | 201 with the created booking |
| DELETE | `/api/bookings/{id}` | 204 after cancellation |

Booking times are Cairo office wall time. Send ISO 8601 values such as `2030-06-15T09:00:00` with no offset. `createdAt` is returned in UTC. Bookings must start in the future, finish on the same day between 08:00 and 20:00, and last at most four hours. Adjacent reservations can share an endpoint. Validation errors return 400, missing records return 404, overlaps return 409, and lock timeouts return 503. Errors use Problem Details.

Controllers bind HTTP requests and delegate booking decisions to the service. Writes take a transaction-owned SQL Server application lock for the room before checking for overlaps and inserting the reservation. Requests for the same room serialize across API instances connected to the same database. Independent rooms can be booked concurrently. Schedule queries use an index on room and start time.

## Verification and delivery

```sh
cd frontend
npm test -- --watch=false
npm run build
```

Run `python3 tests/smoke.py http://localhost:8080` against a disposable Compose database. It exercises validation, interval boundaries, different rooms, simultaneous requests, result ordering and cancellation through HTTP.

GitHub Actions builds and starts the production container with SQL Server, runs both test suites and publishes the verified main-branch image to GitHub Container Registry tagged with its full commit SHA.

## Site4Now deployment

Enable Web Deploy for your Windows website in the SmarterASP.NET control panel. The site's Web Deploy settings provide the IIS application name, endpoint and login. The SQL Server host is separate from the website endpoint.

Set these GitHub Actions variables for the repository or the `production` environment:

| Variable | Value |
| --- | --- |
| `SITE4NOW_WEBDEPLOY_ENDPOINT` | HTTPS Web Deploy service URL from the hosting panel |
| `SITE4NOW_WEBDEPLOY_SITE` | IIS site or application name from the Web Deploy profile |
| `SITE4NOW_SITE_URL` | Public HTTPS application URL |

In the `production` environment, add `SITE4NOW_WEBDEPLOY_USERNAME`, `SITE4NOW_WEBDEPLOY_PASSWORD` and `SITE4NOW_SQL_CONNECTION` as secrets. Set the repository variable `SITE4NOW_DEPLOY_ENABLED=true` when the target is ready, then run **CI and delivery** on `main`. After tests pass, the deploy job builds IIS publish output, supplies the SQL connection on the runner, deploys and checks the public health endpoint.

## Scope and next steps

The assessment originally offered SQLite or the EF Core InMemory provider. This implementation uses SQL Server as requested for this submission, so native development requires a connection string or the Compose stack.

The app assumes a trusted office demo. Anyone who can reach it can view bookings and cancel them. Before opening it to real employees, add single sign-on, booking ownership, audit history and EF Core migrations for managed schema changes. A free-room search by capacity and time would be the next user-facing feature.
