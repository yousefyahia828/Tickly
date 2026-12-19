<div align="center">

# Tickly

**Turn your to-do list into a game: earn points, level up, and stay focused with built-in Pomodoro sessions.**

A full-stack, real-time task manager built with **.NET 10**, **React 19**, **PostgreSQL** and **SignalR**.

[![Live Demo](https://img.shields.io/badge/Live%20Demo-tickly.up.railway.app-F5A623?style=for-the-badge)](https://tickly.up.railway.app/)

![.NET](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white)
![React](https://img.shields.io/badge/React-19-61DAFB?logo=react&logoColor=black)
![Vite](https://img.shields.io/badge/Vite-8-646CFF?logo=vite&logoColor=white)
![PostgreSQL](https://img.shields.io/badge/PostgreSQL-EF%20Core-4169E1?logo=postgresql&logoColor=white)
![SignalR](https://img.shields.io/badge/Realtime-SignalR-0078D4)
![Docker](https://img.shields.io/badge/Docker-ready-2496ED?logo=docker&logoColor=white)
![Tests](https://img.shields.io/badge/tests-300%2B-brightgreen)

[**Live demo**](https://tickly.up.railway.app/) · [Screenshots](#screenshots) · [Features](#features) · [Architecture](#architecture) · [Getting started](#getting-started)

</div>

---

## Table of contents

- [Overview](#overview)
- [Screenshots](#screenshots)
- [Features](#features)
- [Scoring and levels](#scoring-and-levels)
- [Tech stack](#tech-stack)
- [Architecture](#architecture)
- [Project structure](#project-structure)
- [API overview](#api-overview)
- [Getting started](#getting-started)
- [Configuration](#configuration)
- [Testing](#testing)
- [CI and deployment](#ci-and-deployment)
- [Authors](#authors)

---

## Overview

Tickly is a multi-user to-do application that turns task management into a small game. Every user keeps a private list of todos with a priority and a due date. Todos can be **scored**: finishing them on time earns points, finishing them early earns a bonus, and letting them slip costs points. Points unlock levels, and each level raises the number of active todos a user can hold.

Around that core, Tickly adds reminders (in-app, real-time and by email), a Pomodoro focus timer tied to a specific todo, a points history, and a complete account system with email verification, password recovery and a devices and sessions page.

**Highlights**

- **Gamified todos.** Opt-in scored todos with points, early bonuses, overdue penalties, five levels and a daily limit against farming.
- **Pomodoro focus.** Start a focus session on any todo, with enforced breaks and automatic cleanup of abandoned sessions.
- **Real-time reminders.** Due-soon and overdue alerts pushed live over SignalR, with email delivery through a transactional outbox.
- **Secure accounts.** Short-lived JWTs, an `HttpOnly` refresh cookie, email verification, and a page to review and sign out your devices.
- **Built to last.** CQRS, a rich domain model, domain events, cluster-safe background jobs, and architecture rules enforced by tests.

> **Try it live:** https://tickly.up.railway.app/

## Screenshots

<p align="center">
  <img src="docs/screenshots/dashboard.png" alt="Dashboard" width="900"/>
  <br/>
  <b>Dashboard</b> · <sub>Level, active slots and unread notifications at a glance, with todos grouped into Overdue, Due soon and Pending.</sub>
</p>

<table>
  <tr>
    <td width="50%" valign="top">
      <img src="docs/screenshots/todos.png" alt="Todos"/>
      <br/><b>Todos</b>
      <br/><sub>Search, filter, sort and manage every todo, with priority, status and scoring badges.</sub>
    </td>
    <td width="50%" valign="top">
      <img src="docs/screenshots/devices%26sessions.png" alt="Devices and sessions"/>
      <br/><b>Devices and sessions</b>
      <br/><sub>Every device that is signed in, with its operating system and browser. Sign out of one or all the others.</sub>
    </td>
  </tr>
  <tr>
    <td width="50%" valign="top">
      <img src="docs/screenshots/notifications.png" alt="Notifications"/>
      <br/><b>Notifications</b>
      <br/><sub>Live in-app notifications for level-ups and due-soon reminders.</sub>
    </td>
    <td width="50%" valign="top">
      <img src="docs/screenshots/history.png" alt="History"/>
      <br/><b>History</b>
      <br/><sub>A day-by-day record of every point earned or lost.</sub>
    </td>
  </tr>
</table>

## Features

**Todos**
- Create, edit, reschedule, re-prioritise, complete, reopen and delete todos.
- Three priorities: Low, Medium, High.
- Search, filter by status and priority, and sort. Quick views for All, Today, Next 7 days and Overdue.
- Bulk "Delete completed".
- A dashboard that groups todos into **Overdue**, **Due soon** and **Pending**.

**Gamification**
- Opt-in *scored* todos with points, early-completion bonuses and overdue penalties.
- Five levels, each with a higher cap on active todos.
- A full points history with the option to clear single entries, selected entries, a whole day, or everything.

**Pomodoro**
- Start a focus session (default 25 minutes, configurable from 1 to 180) on any active todo.
- A short break follows every completed session, and the next session cannot start before it ends.
- Sessions can be cancelled. Forgotten sessions are detected and marked as abandoned by a background job.
- Session history.

**Reminders and notifications**
- A *due soon* reminder fires once, after 80% of the time between creation and the due date has passed.
- *Overdue* reminders repeat on an interval until the todo is handled.
- In-app notifications are pushed live over SignalR, with an unread counter, mark as read, mark all as read, dismiss and clear.
- Email delivery runs through the transactional outbox, so a mail failure never blocks the in-app notification.

**Accounts and security**
- Registration, login, logout and silent token refresh.
- Email verification, forgot and reset password, change password.
- Email change with confirmation and cancellation, username change, and account deletion.
- **Devices and sessions.** One entry per browser or device, shown with its operating system and browser logo and when it was last active. Sign out of a single device or of every other device at once, and optionally sign out the others when changing your password.
- Short-lived JWT access tokens with the refresh token kept in an `HttpOnly`, `Secure` cookie.
- Fixed-window rate limiting, with a stricter policy on authentication endpoints.
- Verified-email authorization policy on the main endpoints.

**Frontend experience**
- Responsive dark UI with an animated landing page, count-up stats and toast feedback.
- **Server-synced clock.** The API stamps every response with its time (`X-Server-Time`), and the UI computes countdowns, due labels and token expiry from it. A device with a wrong clock can no longer make reminders look early or late.
- Built-in mock API (`VITE_USE_MOCK=true`) so the UI can run without a backend.

## Scoring and levels

All values live in `appsettings.json` under `Scoring` and can be changed without touching the code.

| Rule | Value |
| --- | --- |
| Base points | Low **10** · Medium **20** · High **30** |
| Completed on time | Base points **plus** an early bonus of up to **+100%**, shrinking as the due date approaches |
| Completed late | **50%** of the base points |
| Becomes overdue (scored todo) | **-50%** of the base points |
| Minimum due window for a plain todo | **5 minutes** from now (30 seconds of grace) |
| Minimum due window for a scored todo | **6 hours** from now (5 minutes of grace) |
| Anti-abuse | Completing a scored todo within **60 minutes** of creating it earns nothing |

| Level | Points required | Max active todos |
| :---: | :---: | :---: |
| 1 | 0 | 10 |
| 2 | 100 | 20 |
| 3 | 300 | 35 |
| 4 | 700 | 60 |
| 5 | 1500 | 100 |

**Daily limit.** To keep a level a sign of real effort, the points of scored completions shrink as the day fills up. The day follows UTC, and clearing the history does not reset it.

| Scored completions earning points today | Points earned |
| :---: | :---: |
| 1st to 5th | 100% |
| 6th to 10th | 50% |
| 11th and after | 25% |

The tiers live in `Scoring:DailyReductionTiers` (an empty list switches the limit off). Overdue penalties are never reduced, and the dashboard shows how many full-point todos are left for the day.

Scored todos are locked while they are active, so points cannot be farmed by editing them. A todo never earns points twice, even if it is reopened.

## Tech stack

**Backend**

| Area | Technology |
| --- | --- |
| Runtime | .NET 10, ASP.NET Core Minimal APIs |
| Messaging / CQRS | [`Josephan.CQRS.FunctionalResults`](https://www.nuget.org/packages?q=Josephan.CQRS) (commands, queries, pipeline behaviors, Result pattern) |
| Persistence | PostgreSQL, EF Core with snake_case naming, Dapper for read-heavy background queries |
| Validation | FluentValidation, wired through a CQRS validation behavior |
| Background work | Quartz.NET with a persistent PostgreSQL job store |
| Real-time | SignalR |
| Auth | JWT bearer, refresh tokens, policy-based authorization |
| Email | FluentEmail with a Brevo HTTP API sender |
| Observability | OpenTelemetry (traces, metrics, logs) exported over OTLP |
| API docs | OpenAPI with Scalar UI (Development) |

**Frontend**

| Area | Technology |
| --- | --- |
| UI | React 19, Vite 8, React Router 7 |
| Styling | Sass |
| HTTP | Axios with automatic token refresh |
| Real-time | `@microsoft/signalr` |
| UX | GSAP animations, React Toastify |
| Serving | nginx, reverse-proxying `/api` and `/hubs` to the API |

**Tooling:** Docker and Docker Compose, GitHub Actions, Central Package Management, xUnit, NSubstitute, Shouldly, ArchUnitNET.

## Architecture

Tickly is a **modular monolith** organised as **vertical slices**: every business capability owns its entities, features, errors and domain events, and every use case is a single static feature class that contains its request, command or query, validator, handler and endpoint.

```mermaid
flowchart LR
    User([User]) --> Web["React SPA<br/>served by nginx"]
    Web -->|"REST /api"| API["ASP.NET Core API<br/>CQRS and domain events"]
    Web <-.->|"SignalR /hubs"| API
    API --> DB[("PostgreSQL")]
    API --> Jobs["Quartz jobs<br/>outbox, reminders"]
    Jobs --> DB
    Jobs -->|"email"| Brevo["Brevo"]
    API -.->|"telemetry"| Grafana["Grafana Cloud"]

    classDef accent fill:#ff9d2e,stroke:#b45f06,color:#1a0d00
    classDef store fill:#38bdf8,stroke:#0369a1,color:#04202b
    class User accent
    class DB store
```

**Key design decisions**

- **CQRS with the Result pattern.** Handlers return `Result<T>`, so failures are explicit values and never control-flow exceptions. A global exception handler converts anything unexpected into `ProblemDetails`.
- **Domain events and the transactional outbox.** Entities raise domain events. An EF Core `SaveChanges` interceptor converts them into outbox messages inside the same transaction, and a Quartz job processes them with retries. This is what makes reminder and email delivery reliable.
- **Rich domain model.** Business rules such as reminder calculation, completion, reopening and rescheduling live in the entities (`TodoItem`, `PomodoroSession`, `UserProgress`) rather than in handlers.
- **Per-device sessions.** A long-lived `device_id` cookie ties each browser to a single refresh-token row, so signing in again from the same browser reuses its session instead of adding a duplicate. Access tokens carry a session id, which is how the API knows which entry is "this device".
- **Cluster-safe background jobs.** Quartz uses a persistent PostgreSQL store, so a job runs on one node at a time. Jobs are registered and reconciled at startup, and their triggers are staggered.
- **Architecture as code.** ArchUnitNET tests enforce module boundaries, naming, visibility and the colocation of request, handler and validator types inside their feature class. For example, `Todos` and `Users` cannot depend on each other, and `Todos` cannot depend on `Scoring`.
- **Scalability notes.** The API is stateless. Running more than one instance requires a SignalR backplane, which is not included.

## Project structure

```text
Tickly/
├── src/
│   ├── Tickly.Api/                 # ASP.NET Core 10 API
│   │   ├── Todos/                  # Todo entity, rules, features
│   │   ├── Scoring/                # Points, levels, history, score service
│   │   ├── Pomodoro/               # Focus sessions and break rules
│   │   ├── Notifications/          # In-app notifications and realtime push
│   │   ├── Users/                  # Auth, profile, sessions, email flows
│   │   ├── Authentication/         # Tokens, cookies, password hashing, device info
│   │   ├── Authorization/          # Policies and requirements
│   │   ├── Outbox/                 # Domain event to outbox conversion
│   │   ├── BackgroundJobs/         # Quartz jobs and scheduler
│   │   ├── Database/               # DbContext, configurations, migrations
│   │   ├── Realtime/               # SignalR hubs
│   │   ├── Settings/               # Strongly typed app settings
│   │   └── Common/                 # Behaviors, endpoints, middleware, email, helpers
│   └── Tickly.Web/                 # React + Vite frontend
│       └── src/
│           ├── Pages/              # Home, Dashboard, Todos, History, Profile, Sessions, ...
│           ├── Components/         # UI building blocks
│           ├── context/            # Auth, app data, Pomodoro state
│           ├── hooks/              # Shared hooks (due countdown, cooldowns, ...)
│           └── api/                # Axios client, token refresh, mock API
├── tests/
│   ├── Tickly.UnitTests/           # Handler and domain tests (SQLite in-memory)
│   └── Tickly.ArchitectureTests/   # ArchUnitNET rules
├── docs/screenshots/               # Images used in this README
├── .github/workflows/              # CI
├── docker-compose.yml
└── Tickly.slnx
```

Inside each module, features are grouped under `Features/` (for example `Todos/Features/Create.cs`).

## API overview

All routes are served under `/api`. Interactive documentation is available through Scalar when the API runs in the `Development` environment.

<details>
<summary><b>Auth</b></summary>

| Method | Route |
| --- | --- |
| POST | `/auth/register` |
| POST | `/auth/login` |
| POST | `/auth/refresh` |
| POST | `/auth/logout` |
| GET | `/auth/verify-email/{userId}/{tokenId}` |
| POST | `/auth/request-email-verification` |
| POST | `/auth/forgot-password` |
| POST | `/auth/reset-password/{userId}/{tokenId}` |

</details>

<details>
<summary><b>Users and sessions</b></summary>

| Method | Route |
| --- | --- |
| GET | `/users/me` |
| PUT | `/users/change-username` |
| PUT | `/users/change-password` |
| POST | `/users/request-email-change` |
| POST | `/users/request-email-change-verification` |
| GET | `/users/verify-email-change/{userId}/{tokenId}` |
| POST | `/users/cancel-email-change` |
| POST | `/users/delete-account` |
| GET | `/users/sessions` |
| DELETE | `/users/sessions/{sessionId}` |
| POST | `/users/sessions/revoke-others` |

</details>

<details>
<summary><b>Todos</b></summary>

| Method | Route |
| --- | --- |
| POST | `/todos/create` |
| GET | `/todos` |
| GET | `/todos/dashboard` |
| GET | `/todos/{id}` |
| PUT | `/todos/{id}` |
| PUT | `/todos/{id}/priority` |
| PUT | `/todos/{id}/due-date` |
| POST | `/todos/{id}/complete` |
| POST | `/todos/{id}/reopen` |
| DELETE | `/todos/{id}` |
| POST | `/todos/clear-completed` |

</details>

<details>
<summary><b>Progress and history</b></summary>

| Method | Route |
| --- | --- |
| GET | `/progress` |
| GET | `/progress/history` |
| POST | `/progress/history/clear` |
| POST | `/progress/history/clear-by-day` |
| POST | `/progress/history/clear-selected` |

</details>

<details>
<summary><b>Pomodoro</b></summary>

| Method | Route |
| --- | --- |
| POST | `/pomodoro/sessions` |
| GET | `/pomodoro/sessions` |
| GET | `/pomodoro/current` |
| POST | `/pomodoro/sessions/{id}/complete` |
| POST | `/pomodoro/sessions/{id}/cancel` |

</details>

<details>
<summary><b>Notifications</b></summary>

| Method | Route |
| --- | --- |
| GET | `/notifications` |
| GET | `/notifications/unread-count` |
| POST | `/notifications/{id}/read` |
| POST | `/notifications/read-all` |
| DELETE | `/notifications/{id}` |
| POST | `/notifications/clear` |
| POST | `/notifications/clear-by-day` |
| POST | `/notifications/clear-selected` |

</details>

**SignalR hubs** (outside `/api`): `/hubs/notifications`, `/hubs/email-notification`, `/hubs/progress`.

## Getting started

### Prerequisites

- [.NET SDK 10](https://dotnet.microsoft.com/download) (the version is pinned in `global.json`)
- [Node.js 22+](https://nodejs.org/)
- PostgreSQL 16+ (local, or any hosted instance)
- Docker, optional

### 1. Clone

```bash
git clone https://github.com/yousefyahia828/Tickly.git
cd Tickly
```

### 2. Run the backend

The default connection string in `appsettings.json` points to a local PostgreSQL instance. Provide a JWT signing secret with user secrets, then start the API:

```bash
cd src/Tickly.Api
dotnet user-secrets set "Jwt:Secret" "<a-long-random-string-at-least-32-characters>"
dotnet run
```

In the `Development` environment the API applies EF Core migrations automatically on startup and serves the Scalar API reference.

### 3. Run the frontend

```bash
cd src/Tickly.Web
npm ci
npm run dev
```

The Vite dev server proxies `/api` and `/hubs` to `http://localhost:5000`. If your API listens on another port, change the `target` in `vite.config.js`.

> **No backend?** Run `VITE_USE_MOCK=true npm run dev` to explore the UI against the built-in mock API.

### Run everything with Docker Compose

Create a `.env` file at the repository root (see [Configuration](#configuration)) and run:

```bash
docker compose up --build
```

| Service | URL |
| --- | --- |
| Web (nginx) | http://localhost:3000 |
| API | http://localhost:5000 |

The compose file expects an external PostgreSQL instance through the `POSTGRES_*` variables. A ready-to-use `tickly.database` service is included in `docker-compose.yml` as a commented block. Uncomment it, and the `depends_on` section of the API, to run PostgreSQL locally.

## Configuration

Configuration is read from `appsettings.json` and overridden by environment variables (`__` replaces `:`).

| Variable | Purpose |
| --- | --- |
| `POSTGRES_HOST`, `POSTGRES_DB`, `POSTGRES_USER`, `POSTGRES_PASSWORD` | Database connection |
| `JWT_SECRET` | Signing key for access tokens |
| `BASE_URL` | Public URL of the API, used to build email links |
| `FRONTEND_URL` | Public URL of the frontend, used for redirects |
| `BREVO_API_KEY` | API key used to send transactional email |
| `EMAIL_USERNAME`, `EMAIL_PASSWORD` | Optional SMTP credentials |
| `GRAFANA_ACCESS_TOKEN` | Optional, for exporting telemetry to Grafana Cloud |

Business rules are tunable through the `Scoring`, `Pomodoro`, `Todos`, `Identity`, `Outbox`, `RateLimiting` and `Refresh` sections of `appsettings.json`.

> **Never commit real secrets.** `.env` is git-ignored. Use environment variables or your hosting provider's secret store.

## Testing

```bash
dotnet test Tickly.slnx
```

- **Unit tests:** more than 300 handler and domain test cases that run against SQLite in-memory with NSubstitute and Shouldly. They cover authentication flows, sessions, todos, scoring, Pomodoro rules and notifications.
- **Architecture tests:** ArchUnitNET rules for module dependencies, naming conventions, visibility, design and feature colocation.

Frontend checks:

```bash
cd src/Tickly.Web
npm run lint
npm run build
```

## CI and deployment

A GitHub Actions workflow (`.github/workflows/build.yml`) runs on every push to `main`. It restores, builds and tests the .NET solution, then installs dependencies and builds the frontend.

Both services ship as multi-stage Docker images: the API on the ASP.NET 10 runtime image running as a non-root user, and the web app as static files served by nginx. The production deployment runs on **Railway**.

## Authors

| Role | Name |
| --- | --- |
| Backend | [**Yousef Yahia**](https://www.linkedin.com/in/yousef-yahia-b36248391/) |
| Frontend | [**Youssef Elshahawy**](https://www.linkedin.com/in/youssef-elshahawy-a9643b348/) |

---

<div align="center">

If you like Tickly, consider giving it a star.

</div>