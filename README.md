# RoomBooking

A meeting-room booking system for a fictional office ("Cubo Itaú", 5 rooms) with a **tool-calling chatbot** as its primary conversational interface, built for Promtior's Technical Challenge.

**Live demo:**
- Frontend: https://roombooking-frontend-248335398904.southamerica-east1.run.app
- Backend / Swagger: https://roombooking-backend-248335398904.southamerica-east1.run.app/swagger
- Test users: `User1` / `User2`, password `TechnicalChallengePromtior`

## Documentation index

| Document | Content |
|---|---|
| **This file** | Approach, architecture, tech stack, communication flow, how to run it |
| [doc/README.md](doc/README.md) | Formal challenge deliverable: Project Overview + Component Diagram |
| [doc/RoomBooking.ipynb](doc/RoomBooking.ipynb) | Jupyter notebook: technologies explained with real code, plus a live demo against the production API |
| [backend/DATA_MODEL.md](backend/DATA_MODEL.md) | Entities, relationships, ER diagram |
| [doc/DOCKER.md](doc/DOCKER.md) | Local development setup (Docker Compose) |
| [doc/DEPLOYMENT.md](doc/DEPLOYMENT.md) | Production deployment (Google Cloud Run + Neon) |

## Approach

Rather than building the chatbot as a system bolted onto a booking API, this project builds one CRUD system first — with every business rule (slot alignment, room capacity, no double-booking, 3-hour cap) enforced in the Domain/Application layers — and makes the chatbot a *client* of that same logic. The four tools the chatbot can call map 1:1 to the same handlers the REST endpoints use, so there is no parallel, less-validated code path for the AI to exploit. See [doc/README.md](doc/README.md) for the full writeup, including the real problems hit along the way (a flaky IPv6 path to Groq, a Cloud-Run-to-Cloud-Run networking dead end that forced an architecture change, a too-short JWT key) and how each was resolved.

## Architecture

```mermaid
flowchart LR
    Browser["Browser<br/>(Angular SPA)"]

    subgraph Frontend["Frontend container (nginx)"]
        FE["Angular 22 build<br/>static files"]
    end

    subgraph Backend["Backend container (.NET 10)"]
        API["Controllers"]
        APP["Application<br/>(Commands/Queries/Handlers)"]
        DOM["Domain<br/>(Entities, TimeRange, rules)"]
        INF["Infrastructure<br/>(EF Core, JWT, Groq client)"]
    end

    DB[("PostgreSQL")]
    GROQ["Groq API<br/>llama-3.3-70b-versatile"]

    Browser -->|"static assets"| FE
    Browser -->|"HTTPS + JWT"| API
    API --> APP
    APP --> DOM
    APP --> INF
    INF -->|"EF Core / Npgsql"| DB
    INF -->|"tool-calling"| GROQ
```

**Backend** — .NET 10, Clean Architecture in four projects:
- `RoomBooking.Domain` — entities (`Room`, `Appointment`, `ChatMessage`), the `TimeRange` value object, and business rules. No framework dependencies.
- `RoomBooking.Application` — Commands/Queries/Handlers (CQRS-flavored), one handler per use case (`CreateAppointmentHandler`, `ListAvailableRoomsHandler`, `SendChatMessageHandler`, etc.) plus the chatbot's tool definitions (`ChatTools`).
- `RoomBooking.Infrastructure` — EF Core + Npgsql, ASP.NET Core Identity, JWT generation, and the Groq HTTP client.
- `RoomBooking` — the Web API project: controllers, DI wiring, Swagger, `Program.cs`.

**Frontend** — Angular 22, standalone components, `provideHttpClient` with a functional interceptor for auth:
- `core/{auth,appointments,chat}` — services and models per domain area.
- `pages/{login,dashboard,my-bookings,chatbox}` — routed views.
- `components/` — shared presentational components (booking item, chat bubble, confirm dialog, nav item).

**Database** — PostgreSQL. Local development uses a Dockerized Postgres; production uses [Neon](https://neon.tech) (serverless Postgres, not self-hosted — a stateful database doesn't belong inside a scale-to-zero container platform like Cloud Run).

**AI** — [Groq](https://groq.com) (`llama-3.3-70b-versatile`), called directly via a hand-written `HttpClient` wrapper (`GroqChatCompletionClient`) — no SDK, same pattern as the hand-written JWT generator.

## How the pieces communicate

- **Browser ↔ Frontend**: the frontend container is a static Angular build served by nginx — no server-side logic, no proxying.
- **Browser ↔ Backend**: the Angular app calls the backend's REST API directly over HTTPS, attaching a JWT (`Authorization: Bearer ...`) to every request via an `HttpInterceptorFn`. The backend enables CORS for the frontend's origin.
- **Backend ↔ Database**: EF Core / Npgsql, over SSL in production (Neon requires it). Pending migrations are applied automatically on startup (`Database.MigrateAsync()` in `Program.cs`), so a fresh environment never needs a manual migration step.
- **Backend ↔ Groq**: only `POST /api/chat` talks to Groq. `SendChatMessageHandler` loads recent chat history, builds a system prompt (current UTC time, office rules, available tools), and loops (up to 5 rounds) between calling Groq and executing any tool it requests — reusing the exact same Application-layer handlers the REST endpoints call. Only the user's message and the assistant's final reply are persisted; intermediate tool-calling steps live only in memory for that request. Full sequence diagram: [doc/README.md](doc/README.md#component-diagram).

## Tech stack

| Layer | Technology |
|---|---|
| Backend | .NET 10, ASP.NET Core Web API, EF Core (Npgsql), ASP.NET Core Identity, JWT Bearer auth |
| Frontend | Angular 22 (standalone components, `@angular/build` esbuild pipeline), TypeScript, SCSS |
| Database | PostgreSQL 16 (local, Docker) / Neon (production) |
| AI | Groq API, `llama-3.3-70b-versatile`, tool-calling |
| Containerization | Docker (multi-stage builds), Docker Compose (local orchestration) |
| Hosting | Google Cloud Run (frontend + backend), Google Secret Manager (secrets) |

## Repository structure

```
backend/
├── RoomBooking/                 # Web API (entry point, controllers)
├── RoomBooking.Application/     # Use cases, chatbot tools
├── RoomBooking.Domain/          # Entities, value objects, business rules
├── RoomBooking.Infrastructure/  # EF Core, Identity, JWT, Groq client
└── Dockerfile

frontend/roomBookingWeb/         # Angular app
└── Dockerfile

docker/
└── docker-compose.yml           # Local orchestration (postgres + backend + frontend)

doc/                              # Documentation (this repo's required /doc deliverable)
backend/DATA_MODEL.md            # Entity/relationship documentation
```

## Running it

**Local (Docker, recommended — no need to install .NET or Node):**

```bash
cp docker/.env.example docker/.env   # fill in JWT_KEY and GROQ_API_KEY
docker compose -f docker/docker-compose.yml up --build
```

Frontend at `http://localhost:4200`, backend/Swagger at `http://localhost:8080/swagger`. Full details, including all environment variables: [doc/DOCKER.md](doc/DOCKER.md).

**Production:** deployed to Google Cloud Run — see the live demo links at the top of this file, and [doc/DEPLOYMENT.md](doc/DEPLOYMENT.md) for how to reproduce the deployment.

## Verification

The full API surface (login, `auth/me`, room availability, room schedule, create/list/cancel appointment, chat history, chat send) was tested end-to-end — both in the local Docker environment and in production — including real calls to Groq. See the "main challenges" section of [doc/README.md](doc/README.md) for the issues found and fixed along the way.
