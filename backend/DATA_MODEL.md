# Data Model

Entities, relationships, and persistence details for the RoomBooking backend. For the broader architecture, see the [root README](../README.md); for the request/response flow, see [doc/README.md](../doc/README.md).

## Entities

### `Room` — `RoomBooking.Domain.Entities.Room`

A meeting room. Not user-created — the five rooms required by the challenge are seeded directly by an EF Core migration (`RoomConfiguration.HasData`), not by application code.

| Field | Type | Notes |
|---|---|---|
| `Id` | `string` (PK, max 10 chars) | Natural key — `"A"`, `"B"`, `"C"`, `"D"`, `"E"` |
| `Capacity` | `int` | Max attendees; enforced in `Appointment.Create` |

### `Appointment` — `RoomBooking.Domain.Entities.Appointment`

A booking of a room for a time range by a user.

| Field | Type | Notes |
|---|---|---|
| `Id` | `Guid` (PK) | |
| `RoomId` | `string` (FK → `Room.Id`) | `DeleteBehavior.Restrict` |
| `UserId` | `Guid` (FK → `AspNetUsers.Id`) | `DeleteBehavior.Restrict` — see note on Identity below |
| `Title` | `string` (max 200 chars) | Required |
| `Range` | `TimeRange` (owned value object) | Mapped to `Start` / `End` columns on the same table — not a separate one |
| `AttendeeCount` | `int` | Must be `> 0` and `<= Room.Capacity` |
| `Status` | `AppointmentStatus` (int enum: `Confirmed = 0`, `Cancelled = 1`) | |
| `CreatedAtUtc` | `DateTime` | |

`Appointment` is an aggregate root with a private constructor — instances are only created via `Appointment.Create(...)`, which enforces the capacity and title rules, and cancelled via `Cancel()`, which rejects double-cancellation. No setter is public, so an `Appointment` can never exist in an invalid state.

### `TimeRange` — `RoomBooking.Domain.ValueObjects.TimeRange` (value object, not a table)

Owned by `Appointment` (EF Core `OwnsOne`), persisted as two columns (`Start`, `End`) on the `Appointments` table.

| Property | Type | Invariants (enforced in `Create`/`CreateQueryWindow`) |
|---|---|---|
| `Start` | `DateTime` (UTC) | Must be `DateTimeKind.Utc`; aligned to a 30-minute slot |
| `End` | `DateTime` (UTC) | Same as above, and `End > Start` |

Two construction paths, both private-constructor-guarded:
- `Create(start, end)` — used for actual bookings; additionally caps duration at 3 hours.
- `CreateQueryWindow(start, end)` — used for availability/schedule queries (`GET /api/rooms/available`, `GET /api/rooms/{id}/schedule`), where a wider window than 3 hours is legitimate.

`OverlapsWith(other)` is the single method used everywhere double-booking needs to be detected.

### `ChatMessage` — `RoomBooking.Domain.Entities.ChatMessage`

One turn of the chat conversation (either the user's message or the assistant's final reply — intermediate tool-calling steps are never persisted, see [doc/README.md](../doc/README.md#component-diagram)).

| Field | Type | Notes |
|---|---|---|
| `Id` | `Guid` (PK) | |
| `UserId` | `Guid` (FK → `AspNetUsers.Id`) | `DeleteBehavior.Restrict` |
| `Role` | `ChatMessageRole` (int enum: `User = 0`, `Assistant = 1`) | |
| `Content` | `string` | Required |
| `CreatedAtUtc` | `DateTime` | Indexed together with `UserId` (`HasIndex(m => new { m.UserId, m.CreatedAtUtc })`) — this is the query used to fetch the last N messages for a user |

### `ApplicationUser` — `RoomBooking.Infrastructure.Identity.ApplicationUser`

`ApplicationUser : IdentityUser<Guid>` — a plain ASP.NET Core Identity user, no custom fields added. Backs the two seeded accounts (`User1`, `User2`, password `TechnicalChallengePromtior`, see `IdentitySeeder`). Lives in the **Infrastructure** layer, not Domain — deliberately, so the Domain model has zero dependency on ASP.NET Core Identity. `Appointment.UserId` and `ChatMessage.UserId` are plain `Guid` properties in Domain; the foreign key to `AspNetUsers` is wired up only in the EF Core configuration classes (`AppointmentConfiguration`, `ChatMessageConfiguration`), which live in Infrastructure.

## Relationships

```mermaid
erDiagram
    ROOM ||--o{ APPOINTMENT : "booked in"
    APPLICATION_USER ||--o{ APPOINTMENT : "owns"
    APPLICATION_USER ||--o{ CHAT_MESSAGE : "writes"

    ROOM {
        string Id PK
        int Capacity
    }
    APPOINTMENT {
        guid Id PK
        string RoomId FK
        guid UserId FK
        string Title
        datetime Start
        datetime End
        int AttendeeCount
        int Status
        datetime CreatedAtUtc
    }
    CHAT_MESSAGE {
        guid Id PK
        guid UserId FK
        int Role
        string Content
        datetime CreatedAtUtc
    }
    APPLICATION_USER {
        guid Id PK
        string UserName
        string PasswordHash
    }
```

Notes:
- `APPLICATION_USER` here represents ASP.NET Core Identity's `AspNetUsers` table (plus the standard `AspNetRoles`, `AspNetUserRoles`, etc. tables, unused beyond login in this project — no custom roles are assigned).
- Both foreign keys to `AspNetUsers` use `DeleteBehavior.Restrict`: a user can't be deleted while they still have appointments or chat history. Irrelevant in practice today (no user-deletion feature exists), but a deliberate safety default.
- There is no relationship between `Room` and `ChatMessage`, or between `Appointment` and `ChatMessage` — the chatbot's tool calls reference rooms/appointments by id at request time, but nothing is persisted linking a specific chat turn to the appointment it may have created.

## Migrations

Applied in order (`RoomBooking.Infrastructure/Persistence/Migrations/`), and re-applied automatically on every application startup via `Database.MigrateAsync()` (see `Program.cs`):

1. `InitialIdentity` — ASP.NET Core Identity's standard schema (`AspNetUsers`, `AspNetRoles`, `AspNetUserRoles`, etc.).
2. `AddRoomsAndAppointments` — `Rooms` (with the five seeded rows), `Appointments`.
3. `AddChatMessages` — `ChatMessages`.
