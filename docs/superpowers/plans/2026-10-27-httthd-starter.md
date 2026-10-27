# HTTTHD Starter Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [x]`) syntax for tracking.

**Goal:** Deliver a runnable domain-neutral ASP.NET Core/PostgreSQL/AI Agent starter with GitLab CI and design references.

**Architecture:** Minimal API calls a conversation service. EF Core stores history, while an HTTP-backed Agent client generates replies. Documentation and CI live at the repository root.

**Tech Stack:** .NET 10, C#, ASP.NET Core, EF Core/Npgsql, PostgreSQL, xUnit, Docker Compose, Mermaid, GitLab CI.

**Spec:** `docs/superpowers/specs/2026-10-27-httthd-starter-design.md`

## Global Constraints

- Keep the solution independent of any unchosen business domain.
- Keep API keys out of tracked files.
- Figma is documentation only; do not create a Figma file.

## Review Focus

- Empty or whitespace messages return a client error.
- Unknown conversation IDs return 404 without invoking the provider.
- Provider failure stores no partial exchange.
- A first message creates a conversation with two ordered messages.
- Existing history is passed to the provider in chronological order.

---

### Task 1: Project and conversation behavior

**Files:** `src/HTTTHD.Api/**`, `tests/HTTTHD.Tests/**`, `HTTTHD.slnx`

**Interfaces:** `IConversationRepository`, `IAgentClient`, `ConversationService.ChatAsync`.

- [x] Create solution and test project.
- [x] Write conversation service tests and run them to observe failure.
- [x] Implement the service and domain types; run tests to green.

### Task 2: HTTP, PostgreSQL, and provider integration

**Files:** API endpoints, EF context/repository/migration, provider client, Docker files.

**Interfaces:** `POST /api/agent/chat`, `GET /api/conversations/{id}`.

- [x] Write failing provider response tests and smoke-check API validation over HTTP.
- [x] Implement HTTP and persistence adapters and migration.
- [x] Build and run all tests; check the local container configuration.

### Task 3: Project delivery artifacts

**Files:** `.gitlab-ci.yml`, `README.md`, `docs/uml/**`, `docs/ui/**`, `.gitignore`, `.env.example`.

- [x] Document setup and configuration.
- [x] Add GitLab pipeline and three UML diagrams.
- [x] Add Figma UI/prototype principles and verify all requested items are present.
