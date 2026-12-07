# Student Fee & Due Ledger

A Dockerized student fee ledger for a multi-branch training institute. The application uses .NET 8, PostgreSQL, Redis, and React 18.

<img width="1466" height="1256" alt="image" src="https://github.com/user-attachments/assets/5e5041cb-4e61-418f-8984-e28cc3aedea0" />

## Requirements

- Docker Engine and the Docker Compose plugin
- Ports `3000` and `8080` available on the host

No local .NET or Node.js installation is required to run the application.

## Run the application

From the project root:

```bash
docker compose up
```

Open the React application at <http://localhost:3000>. The backend API is available at <http://localhost:8080>, and Swagger UI is at <http://localhost:8080/swagger>.

The first startup builds the containers, starts PostgreSQL and Redis, waits for the API health check, and creates the database schema. To force a rebuild after changing source files, use `docker compose up --build`. Use `Ctrl+C` to stop the foreground stack. To stop and remove containers while preserving database data, run:

```bash
docker compose down
```

To remove the database volume as well (this permanently deletes local ledger data), run:

```bash
docker compose down -v
```

## Main workflow

1. Choose the cashier's active branch from the branch selector in the header.
2. Open **Setup** to create branches and programs with their courses and fees.
3. Open **Admission** to register a student, choose one or more courses, and apply a discount.
4. Open **Students** to search by student name or mobile number and inspect each ledger.
5. On a student ledger, record a payment. The payment is recorded against the active cashier branch and receives a branch-prefixed receipt number.
6. Reverse an incorrect payment from the same ledger. A reason is required; payment and receipt history are retained.
7. Open **Daily collection** to reconcile payment receipts and reversals for a branch and Bangladesh calendar date.

There is no login, as requested in the assignment. The selected branch is a cashier context, not an authorization boundary.

## Tests

Backend unit tests:

```bash
dotnet test backend/StudentLedger.sln
```

The tests cover the fee/discount calculation and deterministic course-level discount allocation. They require the .NET 8 SDK. The normal Docker run does not require a local SDK.

## Configuration

Compose defaults are suitable for local evaluation. Copy `.env.example` to `.env` and change the values as needed, or override them through environment variables:

| Variable | Default | Purpose |
|---|---|---|
| `POSTGRES_DB` | `student_ledger` | PostgreSQL database |
| `POSTGRES_USER` | `ledger` | PostgreSQL user |
| `POSTGRES_PASSWORD` | `ledger_dev_password` | PostgreSQL password |
| `ConnectionStrings__DefaultConnection` | Compose PostgreSQL connection | API database connection |
| `Redis__ConnectionString` | `redis:6379` | Redis connection |
| `Cors__AllowedOrigins` | `http://localhost:3000` | Allowed browser origin(s), comma-separated |
| `API_BASE_URL` | `http://localhost:8080` | Backend URL injected into the frontend at container startup |

The backend listens on port `8080` inside the container and is published on host port `8080`. The frontend is published on host port `3000`.

## API overview

| Method | Path | Purpose |
|---|---|---|
| `GET` / `POST` | `/branches` | List/create branches |
| `GET` / `POST` | `/programs` | List/create programs with courses |
| `PATCH` | `/courses/{courseId}` | Change a course's current fee |
| `GET` / `POST` | `/students` | List/admit students |
| `GET` | `/students/{studentId}` | Student ledger and history |
| `POST` | `/students/{studentId}/payments` | Receive a payment |
| `POST` | `/payments/{paymentId}/reversal` | Reverse a payment once |
| `GET` | `/branches/{branchId}/collections?date=YYYY-MM-DD` | Daily branch collection |

## Data and correctness notes

- All monetary amounts are integer BDT.
- Admission records snapshot course names, fees, discounts, and payable amounts. Later course-fee edits affect new admissions only.
- The aggregate admission discount is rounded to the nearest whole BDT using midpoint-away-from-zero rounding. The total discount is then allocated to courses proportionally with a largest-remainder method, so the course rows always add up to the ledger total.
- PostgreSQL row locks serialize payment and reversal operations for a student across API instances. The due check and payment insert happen in the same transaction.
- Receipt counters are stored on the branch row and incremented in the same transaction as the payment insert. A rolled-back payment therefore does not consume a receipt number. The ten-digit receipt is a three-digit branch code followed by a seven-digit branch-local counter.
- A reversal is a separate, immutable record. It does not delete or edit the payment.
- Daily reports use `Asia/Dhaka` calendar boundaries. Payment receipts are attributed to their `receivedAt` date; reversals are attributed to their own reversal date and the original payment's receiving branch.
- Redis caches only branch/program read models. It is not used for balances, receipt counters, locking, or any correctness-critical operation. Cache failures fall back to PostgreSQL.

See [DECISIONS.md](DECISIONS.md) for assumptions and trade-offs, and [AI_USAGE.md](AI_USAGE.md) for the AI-use disclosure.
