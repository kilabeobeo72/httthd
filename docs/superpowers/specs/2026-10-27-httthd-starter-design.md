# HTTTHD starter design

## Intent

Initialize a neutral, runnable foundation in the existing `HTTTHD` directory. `HTTTHD` is only the folder name; no business domain has been selected.

## Goals

- ASP.NET Core 10 Web API in C# with PostgreSQL persistence.
- A small AI Agent conversation flow with a configurable OpenAI-compatible chat endpoint.
- GitLab CI that restores, builds, and tests the solution.
- UML use case, class, and sequence diagrams stored as text.
- Figma UI and prototype principles documented for future design work; no Figma file is required.
- Local setup via Docker Compose and clear environment configuration.

## Scope and constraints

- Sample data is conversation and message history, not domain-specific records.
- Provider credentials are supplied via environment variables and never committed.
- A remote GitLab project and AI provider account are not supplied, so integration points are prepared locally.
- A starter API is delivered; authentication, domain rules, and production deployment remain future decisions.

## Approaches

1. Documentation-only skeleton: quickest, but does not prove API, database, or Agent integration.
2. Minimal runnable vertical slice: one chat workflow through API, Agent, and PostgreSQL, plus CI and design artifacts. **Selected** because it validates every requested technology without inventing a business domain.
3. Full multi-layer product template: more extension points, but substantial unused complexity before requirements exist.

## Design

- `POST /api/agent/chat` accepts a message and optional conversation ID. A new ID is created for a first message; an unknown ID is rejected.
- The application loads recent messages, sends context to the configured AI endpoint, and stores the user and assistant messages after a successful response.
- `GET /api/conversations/{id}` returns history; `/health` reports process liveness.
- EF Core with Npgsql maps conversations and messages. Checked-in migrations define the schema; explicit message positions preserve history order at PostgreSQL timestamp precision.
- The Agent client is behind an interface for tests and future provider changes. An unset API key yields a clear service-unavailable response.
- Mermaid diagrams document actor interaction, main classes, and request flow. Figma guidelines list frames, components, states, and prototype links for a future designer.

## Verification

- Unit tests cover new/existing conversation behavior, unknown IDs, input validation, and provider failure without partial writes.
- `dotnet test` and `dotnet build` must pass. Docker Compose configuration is checked; a live PostgreSQL smoke test is attempted if Docker is available.
