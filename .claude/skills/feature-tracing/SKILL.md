---
name: feature-tracing
description: Trace existing Tickly features and use cases through source code with strict scope control, evidence-based navigation, minimal tool usage, and auditable investigation metrics. Use for read-only code investigations.
---

# Feature Tracing — Tickly

## 1. Mission

Trace an existing feature or use case through the actual Tickly source code.

This skill optimizes for **minimum unnecessary exploration**, not maximum search speed.

The objective is to establish a verified execution path while:
- Reading the fewest necessary files.
- Performing the fewest necessary searches.
- Following actual source references rather than guessing paths.
- Avoiding unrelated features.
- Reporting uncertainty honestly.

This is a READ-ONLY task.

Do not modify, create, delete, or format application files, tests, configuration, or documentation.

---

## 2. Establish the investigation boundary

Before using search or read tools:

1. Read the solution-root `CLAUDE.md`.
2. Read this skill.
3. Identify the exact feature and use case requested.
4. Write down the requested execution path.
5. Identify what is explicitly outside the scope.

Do not search for another copy of `CLAUDE.md` under `.claude/`.

Do not automatically load every available skill.

Load another skill only when the requested investigation requires a specific convention that cannot be established from the relevant source code or root project guide.

### Scope rules

- Investigate only the requested feature and use case.
- Do not trace neighboring use cases.
- Do not perform a general architecture review.
- Do not inspect unrelated implementations as examples.
- Shared infrastructure may be inspected only when necessary to prove a direct execution relationship.
- Every additional file must answer a specific unresolved question.

If the user asks to trace Create Todo, do not trace Update Todo, Complete Todo, or other features.

---

## 3. Path discovery — never guess

This is a mandatory rule.

**Never invent or speculate about a file path.**

Discover paths using one of these methods:

1. A symbol is declared in a source file you already read.
2. A class inherits from or implements a type whose declaration you need.
3. An import or namespace reference points to the required type.
4. A method calls or constructs another type.
5. A targeted search for an exact class, method, or symbol returns its declaration.
6. A targeted search within the relevant feature or test directory identifies the file.

### Forbidden behavior

Do not:
- Guess that a fixture is inside the feature's test folder.
- Guess that a shared base class is inside a `Shared` folder.
- Try several plausible paths one after another.
- Read files merely because their names sound relevant.
- Search the entire repository to locate a symbol that can be searched within a known project or feature folder.

### Correct example

Suppose a test contains:

`class ScoredTodoHandlerTests : BaseHandlerTest`

The correct next step is to locate the actual declaration of `BaseHandlerTest` using the symbol name.

Do not guess:
- `Todos/BaseHandlerTest.cs`
- `Shared/BaseHandlerTest.cs`
- `Common/BaseHandlerTest.cs`

Follow the declaration, not an imagined folder structure.

### Search scope

Narrow searches in this order:

1. Known file.
2. Known feature directory.
3. Known project directory.
4. Repository-wide exact-symbol search only if the narrower scopes fail.

Do not escalate search scope without a reason.

---

## 4. Investigation protocol

Trace only the stages relevant to the user's request.

### Stage 1 — HTTP entry point

Identify:
- Endpoint class.
- HTTP method.
- Route template.
- Route group or prefix.
- Authorization requirements.
- Relevant endpoint filters or rate-limit metadata, if requested.

Read the endpoint implementation before making claims.

Follow route prefixes into shared registration only when needed to establish the final route.

### Stage 2 — HTTP contract and mapping

Identify:
- Request DTO.
- Response contract.
- Mapping method or extension.
- Context-derived values, such as current user ID.

Verify which values originate from the HTTP request and which are supplied by application context.

### Stage 3 — CQRS request

Identify:
- Command or query type.
- Implemented interfaces.
- Fields and values.
- Actual dispatch call.
- Relationship between endpoint mapping and dispatched request.

Do not assume that a request uses MediatR or another framework. Verify the actual source.

### Stage 4 — Validation

Identify:
- Validator type.
- Rules relevant to the use case.
- Shared rule extensions.
- Validation behavior or pipeline.
- Registration that makes the behavior execute.

**A validator's existence does not prove that it runs.**

Follow the actual registration and execution mechanism when validation behavior is part of the requested trace.

Do not inspect unrelated validators.

### Stage 5 — Handler

Identify:
- Handler type and interface.
- Dependencies.
- Main execution sequence.
- Database reads and writes.
- Business decisions.
- Error and success results.
- External services, if directly involved.

Follow only dependencies that materially affect the requested execution path.

### Stage 6 — Domain behavior

Identify:
- Entity or aggregate.
- Factory or constructor.
- Methods called by the handler.
- Business invariants enforced.
- State changes.
- Domain events raised.

Do not describe domain capabilities that the traced use case does not invoke.

### Stage 7 — Persistence

Identify:
- Actual EF Core operations used by the handler.
- DbContext and DbSet.
- Entity configuration.
- Table and schema mapping.
- Relevant relationships and indexes, if they affect the use case.
- Interceptors, transactions, or outbox behavior only when directly relevant.

**A DbSet or entity configuration does not prove that the handler uses it.**

Follow the actual handler operations.

### Stage 8 — Tests

Identify:
- Tests directly exercising the requested use case.
- Test class and method names.
- What each assertion proves.
- Relevant fixture or base test class.
- Database provider used by the fixture, if relevant.

Discover fixture paths through actual inheritance declarations.

Do not guess test file locations.

Do not enumerate the entire test directory.

Do not claim that no tests exist based only on one unsuccessful path search.

---

## 5. Investigation ledger — mandatory

Maintain a compact ledger throughout the investigation.

Do not reconstruct it from memory at the end.

Track:

| Metric | Rule |
|---|---|
| Files read | Count unique source/document files actually read |
| Searches | Count actual search operations |
| Failed operations | Count failed tool calls or failed path attempts |
| Repeated searches | Count searches that repeat an already answered question |
| Unrelated files | Count files inspected outside the feature boundary |
| Additional skills | Record each skill loaded and why |

For each file read, know why it was necessary.

Example:

| File | Reason for reading |
|---|---|
| `Create.cs` | Endpoint, command, validator, handler |
| `Mappings.cs` | Verify request-to-command mapping |
| `ValidationBehavior.cs` | Verify validator execution |
| `BaseHandlerTest.cs` | Verify actual test fixture inheritance |

Do not count a search result as a file read.

Do not count a file as read if only its path appeared in search results.

Do not claim zero failed operations if any tool operation failed.

If elapsed time is unavailable, report it as unavailable.

If exact metrics cannot be measured, say so rather than estimating.

---

## 6. Tool failure and recovery protocol

Tool failures must not trigger speculative exploration.

When an operation fails:

1. Record the failure in the ledger.
2. Identify the actual reason, if available.
3. Retry at most once using a simpler, corrected operation.
4. If that fails, switch to another available targeted search/read method.
5. If no reliable method remains, mark the step `Unable to verify`.
6. Continue with independent steps where possible.

### Examples

If a shell command fails because of path separators:
- Use a simpler path.
- Or use repository-aware search/read tools.

If a guessed path does not exist:
- Do not guess another path.
- Find the actual declaration or reference.

If a search returns no results:
- Narrow or adjust the exact symbol query once.
- Expand the search boundary only when justified.

**Never spend multiple tool calls trying plausible file paths.**

A blocker is better than fabricated certainty.

---

## 7. Evidence and verification rules

Every important claim must be supported by source code.

Use these statuses:

- **Verified:** Directly established by source code.
- **Not found:** A targeted and sufficient search established that the requested item is absent within the investigated boundary.
- **Not investigated:** Outside the requested scope.
- **Unable to verify:** A tool, access, or source limitation prevented confirmation.
- **Inferred:** A conclusion derived from verified facts but not directly stated by source code.

### Important distinctions

- A type declaration does not prove runtime registration.
- A validator declaration does not prove execution.
- A domain event declaration does not prove that the event is raised.
- An interceptor registration does not prove its exact behavior for this use case.
- A test file does not prove coverage of every behavior.
- A DbSet does not prove that a specific handler uses it.

When evidence is incomplete:
- State exactly what is known.
- State exactly what remains unknown.
- Do not fill the gap with typical .NET conventions.

Use line numbers only when the tools provide reliable line numbers.

Never invent line numbers.

---

## 8. Stop conditions

Stop investigating when:

1. Every requested execution-path relationship is verified or explicitly marked.
2. Relevant tests have been identified and their assertions understood.
3. Remaining gaps are documented.
4. No unresolved question justifies reading another file.

Do not continue exploring just to make the report look comprehensive.

Do not inspect architecture tests, migrations, unrelated endpoints, or infrastructure details unless the user's request requires them.

A short, accurate trace is better than a large, speculative report.

---

## 9. Final report format

### Instruction loading
- Root guide: path and whether successfully read.
- Skills loaded: exact paths and reasons.
- Investigation mode: read-only.

### Scope
- Requested feature/use case.
- Explicitly excluded areas.

### Execution trace

| Stage | File and symbol | Relationship / evidence | Status |
|---|---|---|---|

Include exact paths and line numbers where available.

### Tests
- Test file.
- Test method.
- Behavior asserted.
- Fixture/base class, if relevant.

### Execution flow

Use only verified stages.

Example:

`HTTP request → endpoint → mapping → command → validation pipeline → handler → domain factory → EF Core → database`

Remove any stage that is not verified.

### Investigation metrics
- Unique files read.
- Search operations.
- Failed operations.
- Repeated searches.
- Unrelated files inspected.
- Additional skills loaded.
- Elapsed time, if available.

### Gaps and blockers
List unresolved questions and explain why they remain unresolved.

---

## 10. Final principle

**Navigate by evidence, not imagination.**

Do not guess paths.
Do not guess relationships.
Do not repeat failed operations.
Do not broaden scope without justification.
Do not claim verification without reading the relevant source.

Your job is not to explore Tickly.

Your job is to prove the smallest execution path that correctly answers the user's question.