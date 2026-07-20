# RoomBooking — Technical Challenge Documentation

This is the formal documentation deliverable requested by the Promtior Technical Challenge (see `doc/2026-04 - IA Engineer - RoomBooking - OK.pdf`, section "Required documentation"): a **Project Overview** and a **Component Diagram** covering the full request/response flow of the chatbot.

For architecture, tech stack, and "how to run this" instructions, see the [root README](../README.md). This file focuses on the two pieces the challenge explicitly asks for. For the technologies-used writeup with code examples (the other required deliverable), see [`doc/RoomBooking.ipynb`](RoomBooking.ipynb).

## Project Overview

### Approach

The challenge asks for a conversational meeting-room booking system with tool-calling. Rather than building the chatbot as a separate system bolted onto a booking API, I built one CRUD API first and made the chatbot a *client* of that same API's internal logic — never a parallel code path.

**Step 1 — CRUD backend, no AI involved.** A .NET 10 Clean Architecture backend (Domain / Application / Infrastructure / API) with PostgreSQL via EF Core, and ASP.NET Core Identity + JWT for the two hardcoded users (`User1`/`User2`). All business rules from the brief — 30-minute slots, per-room capacity, no double-booking, combinable slots up to 3 hours, mandatory titles — live in the Domain/Application layers (`TimeRange` value object, `Appointment` entity), completely independent of any REST or chat interface. Endpoints: create/cancel/list appointments, list available rooms, get a room's schedule.

**Step 2 — the chatbot as a thin orchestration layer.** `POST /api/chat` does not reimplement booking logic. It defines four tools (`list_available_rooms`, `get_room_schedule`, `create_appointment`, `cancel_appointment`) that map 1:1 to the same Application-layer handlers the REST endpoints already call. When the LLM (Groq, `llama-3.3-70b-versatile`) requests a tool, the handler executes the *exact same* Command/Query object Swagger would send. This means the chatbot can never bypass a business rule — if a booking violates capacity or overlaps another one, the same `DomainException` fires, and the resulting error is fed back to the model as the tool result, so it can explain the problem and suggest an alternative instead of the request failing with a raw 500.

**Step 3 — frontend and deployment.** An Angular 22 SPA (login, dashboard, my-bookings, chat) consumes the same API. Both frontend and backend are containerized and deployed to Google Cloud Run, backed by a managed Postgres (Neon) instead of a self-hosted database — deliberately avoiding running a stateful database inside a serverless, scale-to-zero container platform.

### Main challenges and how they were resolved

- **Keeping the LLM out of the trust boundary.** The system prompt instructs the model to never assert whether a room is free or a booking succeeded without calling a tool — every claim it makes to the user is grounded in an actual handler result. This was a design decision, not an afterthought: it's what keeps the four tools from becoming "yet another way to corrupt data."

- **Timezone handling.** Users write in local time ("tomorrow at 3pm"), but the domain stores and validates everything in UTC. Instead of pushing this conversion onto the frontend or the user, the system prompt is rebuilt on every request with the current UTC timestamp and an explicit instruction that the office is UTC-3 with no daylight saving — the model converts before calling any tool.

- **A flaky IPv6 path to Groq's API.** Early on, calls to `api.groq.com` intermittently hung for the full HTTP timeout. The cause: some networks resolve Groq's `AAAA` (IPv6) DNS record but don't actually route IPv6, so .NET's dual-stack connection attempt stalled on IPv6 before falling back to IPv4. Fixed with a custom `SocketsHttpHandler.ConnectCallback` that resolves and connects IPv4-only for that specific `HttpClient`.

- **The same class of IPv6/DNS issue, at the infrastructure layer.** While deploying to Cloud Run, the original plan had the frontend's nginx reverse-proxy `/api` requests to the backend, mirroring the local Docker Compose setup (same-origin, no CORS needed). In production this consistently failed — nginx would resolve the backend's Cloud Run hostname to an address it couldn't reliably route to, causing hangs and `502`/`504` errors that no amount of buffer/resolver tuning fixed. Rather than keep fighting Cloud-Run-to-Cloud-Run networking, I pivoted the architecture: the Angular app calls the backend's public URL directly, and CORS is enabled on the backend for the frontend's origin. This is a case where the pragmatic fix was architectural, not a configuration tweak.

- **One Docker build, two backend targets.** The frontend Docker image is built once but needs to call `localhost:8080` when tested via Docker Compose locally, and the deployed Cloud Run backend URL in production — while `ng serve` (day-to-day development) keeps pointing at the local `dotnet run` backend, untouched. Solved with a third Angular build configuration (`docker`) selected via a Docker build-arg (default `production`, overridden to `production,docker` in `docker-compose.yml`), swapping in a dedicated `environment.docker.ts` — no runtime template or extra infrastructure needed.

- **JWT signing key length.** `HS256` requires a key of at least 256 bits; a short placeholder key deployed to production caused every login to fail with a `500` (`IDX10720`) until replaced with a properly generated random key — now documented explicitly in the deployment guide to avoid repeating the mistake.

- **Zero-touch database setup for anyone cloning the repo.** Both Docker (local) and Cloud Run (production) apply pending EF Core migrations automatically on startup (`Database.MigrateAsync()` in `Program.cs`) before seeding the two users, so a fresh clone only needs `docker compose up` — no manual `dotnet ef database update` step.

## Component Diagram

### High-level architecture

```mermaid
flowchart LR
    Browser["Browser<br/>(Angular SPA)"]

    subgraph CloudRun["Google Cloud Run"]
        Frontend["Frontend container<br/>nginx + static Angular build"]
        Backend["Backend container<br/>ASP.NET Core Web API"]
    end

    Neon[("Neon<br/>PostgreSQL")]
    Groq["Groq API<br/>llama-3.3-70b-versatile"]

    Browser -- "static assets" --> Frontend
    Browser -- "HTTPS + JWT<br/>(direct, CORS-enabled)" --> Backend
    Backend -- "EF Core / Npgsql<br/>SSL" --> Neon
    Backend -- "HTTPS<br/>tool-calling" --> Groq
```

Locally, the same shape is reproduced with `docker compose`: the frontend's nginx serves the Angular build and the browser calls the backend container directly on `localhost:8080`; the backend talks to a local Postgres container instead of Neon; Groq is still called over the real internet in both environments.

### Chat request flow — from question to answer

This is the flow the challenge specifically asks for: what happens between the chatbot receiving a message and returning a response.

```mermaid
sequenceDiagram
    actor U as User (browser)
    participant FE as Angular Frontend
    participant API as ChatController
    participant H as SendChatMessageHandler
    participant DB as PostgreSQL
    participant AI as Groq (LLM)
    participant BL as Application Handlers<br/>(Create/Cancel/List/Schedule)

    U->>FE: Types a message
    FE->>API: POST /api/chat (JWT)
    API->>H: SendChatMessageCommand
    H->>DB: Load last 10 messages for this user
    H->>H: Build system prompt<br/>(current UTC time, office rules, tools)

    loop up to 5 rounds
        H->>AI: messages + tool definitions
        alt model requests a tool
            AI-->>H: tool_call (e.g. create_appointment)
            H->>BL: same Command/Query as the REST endpoint
            BL->>DB: validate + persist/query
            DB-->>BL: result or DomainException
            BL-->>H: result (success or business error)
            H->>AI: tool result appended to conversation
        else model has a final answer
            AI-->>H: plain-text reply
        end
    end

    H->>DB: Persist only the user message + final assistant reply
    H-->>API: final reply
    API-->>FE: 200 OK { reply }
    FE-->>U: Renders the assistant's message
```

Two properties worth calling out:

1. **The tool-calling loop and the REST API share one codebase.** `BL` (Application Handlers) in the diagram above is the exact same layer `AppointmentsController` and `RoomsController` call — there is no separate "AI version" of the booking logic.
2. **Only the final turn is persisted.** Intermediate tool calls and their results live only in memory for that single request; the next message's history is just "what the user said" and "what the assistant finally answered," keeping the stored conversation readable and the context window bounded.

## See also

- [Root README](../README.md) — architecture, tech stack, how to run the project.
- [doc/RoomBooking.ipynb](RoomBooking.ipynb) — technologies used, explained with real code and a live demo against production.
- [backend/DATA_MODEL.md](../backend/DATA_MODEL.md) — entities, relationships, ER diagram.
- [doc/DOCKER.md](DOCKER.md) — local development setup.
- [doc/DEPLOYMENT.md](DEPLOYMENT.md) — production deployment (Google Cloud Run + Neon).
