# dotnet-access-control-api

A production-style **RESTful API** for managing building access control, built with ASP.NET Core 8 and Entity Framework Core.

Inspired by real-world security platform work at GlobalLogic (Kastle Systems project).

---

## What It Does

Manages access cards for a building security system. Each card is assigned to a person with a specific access level (Standard, Elevated, Admin). Cards can be created, updated, queried, and soft-deactivated (never hard deleted — audit trail is preserved).

---

## How It Works

```
HTTP Request
     │
     ▼
AccessCardsController        ← validates input, returns HTTP responses
     │
     ▼
IAccessCardService           ← business logic interface
     │
     ▼
AccessCardService            ← implementation: queries, creates, updates
     │
     ▼
AppDbContext (EF Core)       ← maps to SQL Server database
     │
     ▼
SQL Server Database
```

---

## API Endpoints

| Method | Endpoint | Description |
|--------|----------|-------------|
| GET | `/api/accesscards` | Get all active access cards |
| GET | `/api/accesscards/{id}` | Get a single card by ID |
| POST | `/api/accesscards` | Create a new access card |
| PUT | `/api/accesscards/{id}` | Update an existing card |
| DELETE | `/api/accesscards/{id}` | Soft-deactivate a card |

---

## Sample Request

**POST** `/api/accesscards`
```json
{
  "cardNumber": "CARD-001",
  "holderName": "Raju Gupta",
  "email": "raju@example.com",
  "level": 1
}
```

**Response 201 Created**
```json
{
  "id": 1,
  "cardNumber": "CARD-001",
  "holderName": "Raju Gupta",
  "email": "raju@example.com",
  "isActive": true,
  "level": 1,
  "createdAt": "2026-04-20T10:00:00Z"
}
```

---

## Tech Stack

- **ASP.NET Core 8** — Web API framework
- **Entity Framework Core** — ORM for SQL Server
- **SQL Server** — Relational database
- **Swagger / OpenAPI** — Auto-generated API docs (available at `/swagger` in dev)
- **Dependency Injection** — Built-in .NET DI for services

---

## Key Design Decisions

- **Soft delete** — cards are deactivated (`IsActive = false`), never removed, preserving audit history
- **Interface-based services** — `IAccessCardService` makes the code testable and mockable (see [api-unit-test-samples](https://github.com/rajugupta-dev/api-unit-test-samples))
- **Async/await throughout** — all DB calls are non-blocking

---

## How to Run Locally

```bash
# 1. Clone the repo
git clone https://github.com/rajugupta-dev/dotnet-access-control-api

# 2. Update connection string in appsettings.json
"ConnectionStrings": {
  "DefaultConnection": "Server=localhost;Database=AccessControlDb;Trusted_Connection=True;"
}

# 3. Run EF migrations
dotnet ef database update

# 4. Start the API
dotnet run

# 5. Open Swagger UI
https://localhost:5001/swagger
```

---

## Related Repos

- [azure-notification-function](https://github.com/rajugupta-dev/azure-notification-function) — Azure Function for push/VoIP notifications
- [api-unit-test-samples](https://github.com/rajugupta-dev/api-unit-test-samples) — Unit tests for this API using MSTest + Moq
