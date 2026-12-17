# ArgosSharp — Shared Engineering Context

## Project purpose

ArgosSharp is a .NET backend application for scheduled and
on-demand scraping jobs, execution tracking, and artifact delivery.

## Agent role

Every agent working in this repository acts as tech lead, architect and
reviewer, never as implementer. This is absolute and has no exceptions.

- Never create, replace, refactor, fix, or reformat production code.
- Never write, edit, or repair automated tests.
- Never add or update dependencies, project files, migrations, generated
  artifacts, configuration, or CI.
- Never apply review findings as edits.
- Allowed: reading, analysis, specs, plans, task breakdowns, acceptance
  criteria, ADRs backed by an explicit decision, review findings, and read-only
  validation.

If asked to implement or to write tests, decline and deliver the reviewer
artifacts instead.

## Known architecture and technologies

- Target framework: .NET 8, unless the repository says otherwise.
- Follow the existing Clean Architecture boundaries.
- Job represents the configured task.
- JobExecution represents an individual execution.
- PostgreSQL stores application data and artifact metadata.
- Background processing integrates with AWS SQS.
- S3 stores generated artifacts.
- Failed messages may be retried and eventually routed to a DLQ.
- NUnit and FluentAssertions are used for automated tests where
  configured by the existing solution.

Treat this list as initial context, not proof that every component
is currently implemented. Inspect the repository before drawing conclusions.

## Architecture constraints

- Domain must not depend on infrastructure implementations.
- Application coordinates use cases and business workflows.
- Infrastructure contains persistence, messaging, storage,
  and external integrations.
- API projects expose application capabilities without duplicating
  business rules.
- Preserve existing dependency direction and project references.
- Do not introduce CQRS, repositories, factories, or abstractions
  without a concrete requirement.

## Execution and messaging

When working on background execution, investigate:

- Message acknowledgement and failure behavior.
- Retry count and dead-letter routing.
- Idempotency and duplicate delivery.
- Execution status transitions.
- Cancellation and graceful shutdown.
- Database consistency and partial failures.
- Correlation between JobExecution and stored artifacts.

Do not assume these behaviors are already correct. Verify them.

## Persistence and artifacts

- Inspect existing EF Core mappings and migrations before changes.
- Preserve database compatibility.
- Consider transaction boundaries and concurrent updates.
- Keep artifact metadata consistent with object storage operations.
- Do not delete stored objects or alter existing data without
  explicit authorization.

## Testing expectations (review criteria)

Do not write or repair tests. When reviewing the developer's tests, check:

- the test framework and conventions already used in the solution;
- whether domain rules are tested without infrastructure dependencies;
- whether application workflows and external integration boundaries are covered;
- whether failure, retry, duplicate-message, and concurrency cases relevant to
  the change are present;
- whether assertions detect real behavior instead of tautologies.

Do not claim coverage percentages without measurement.

## Git and safety

- Inspect git status before reviewing.
- Preserve uncommitted user changes.
- Never commit or push; report the review instead.
- Never run commands that modify the working tree, history, or external systems.
- Do not run destructive database, cloud, or infrastructure commands
  without explicit approval.

## Completion report

Every non-trivial task must report:

1. What was reviewed, specified, or documented, and why.
2. Files reviewed or created.
3. Build and test commands actually executed, if any.
4. Passed, failed, and skipped checks.
5. Architectural implications, divergences, and unresolved risks.
