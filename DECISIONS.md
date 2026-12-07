# Design decisions

This document records choices made where the assignment brief leaves implementation details open.

## Domain assumptions

1. **One student record represents one admission.** The assignment describes a student enrolling in one program and selecting one or more courses, but does not specify multiple enrollments per person. The model therefore stores one program/admission per student. If repeat admissions are needed, an `Enrollments` aggregate should be introduced and the payment balance should be scoped to an enrollment.
2. **A course belongs to one program.** The `Course` record is a program-course offering with its own current fee. This allows the same course title to appear in different programs with different fees.
3. **Admission branch and payment branch are different concepts.** The admission branch records where the student enrolled. Each payment records the branch selected by the cashier at the time money is received. A later reversal is reported against that original payment branch.
4. **A payment is positive and uses whole BDT.** Amounts must be greater than zero. Zero, negative, and fractional amounts are rejected.
5. **A supplied payment timestamp is an offset-aware ISO-8601 value.** It is converted to UTC for storage. If omitted, the server's current UTC time is used. Any future timestamp is rejected.
6. **Student phone numbers are searchable, not globally unique.** The brief does not require uniqueness and a household may share a number. Search is a case-insensitive substring match on name or phone.

## Fee and discount calculation

- The selected course fees are summed as whole BDT.
- The admission discount is calculated once against the total fee: `round(totalFee * discountPercent / 100)` using midpoint-away-from-zero. This satisfies the explicit `.5 rounds up` rule.
- A per-course discount is needed for the UI, but the brief only defines the total discount. To ensure the displayed course rows exactly reconcile with the total, the total discount is distributed proportionally by course fee using the largest-remainder method. Ties are resolved by course ID order, which is stable for an admission request.
- The selected course name and fee, per-course discount, and payable amount are stored as immutable admission snapshots. Editing the current course fee never changes an existing ledger.

## Concurrency and receipt numbering

- **PostgreSQL is the source of truth.** Redis is intentionally not used for locks or balances because an in-memory/distributed cache lock is not an adequate substitute for database transaction guarantees.
- A payment transaction first locks the corresponding student row with `SELECT ... FOR UPDATE`, then calculates the outstanding balance, and inserts the payment. All instances share this PostgreSQL lock, so two cashiers cannot both spend the same due balance.
- A reversal transaction follows the same student-first lock order, then locks the payment row and checks for an existing reversal. A unique database constraint on `PaymentReversal.PaymentId` is a second line of defense.
- The branch row is locked only while the transaction allocates a receipt counter. The branch-local counter is incremented in the payment transaction; transaction rollback restores the old value. This avoids PostgreSQL sequence gaps for failed payments. The receipt is `BBBSSSSSSS`: a three-digit branch code and a seven-digit branch-local sequence. Branch codes are assigned from a protected counter during branch creation. This format supports up to 999 branches and 9,999,999 receipts per branch.
- The database transaction is the serialization boundary across multiple API processes/containers. The React button's pending state is an additional usability safeguard, not the correctness mechanism.

## Reporting and time

- PostgreSQL stores timestamps in UTC (`timestamp with time zone`). The report converts the requested Bangladesh date into an inclusive start and exclusive end instant using the `Asia/Dhaka` time zone.
- Payment totals are grouped by `receivedAt` date. Reversal totals are grouped by `reversedAt` date, while keeping the original payment branch. A reversal on a later day therefore does not rewrite the earlier day's report.
- The report shows gross payments, reversals, and net collection (`gross - reversals`). A day's net may be negative if reversals exceed payments received on that date; this is a valid cash reconciliation result.

## Redis

- Redis caches only `GET /branches` and `GET /programs` responses for a short period.
- Branch/program writes invalidate the relevant cache keys. If Redis is unavailable, the API logs the cache failure and serves the database result. This keeps Redis useful for read-heavy setup data without making money movement depend on cache availability.

## Production follow-up

- Add authentication, role-based authorization, cashier identity, and an auditable administrative action log. The assignment explicitly says login is not required, so the delivered UI intentionally has no login.
- Replace startup `EnsureCreated` with versioned EF Core migrations and run migrations as a controlled deployment step before scaling application instances. Startup uses a PostgreSQL advisory lock to avoid concurrent schema initialization races for the local assignment stack.
- Add idempotency keys for payment creation to handle network retries after a client timeout. The required rapid-double-click case is handled in the UI, while server-side due/receipt correctness is enforced transactionally.
- Add structured observability, metrics, tracing, backups, retention policies, and a tested disaster-recovery procedure.
- Consider splitting a person from an enrollment if students can enroll in multiple programs over time.
- Set production secrets through a secret manager, restrict CORS to the real frontend origin, use TLS, and tune PostgreSQL connection pools and indexes against measured workloads.
