# ChatRoom Legacy Code Exam

**Никола Николов, 12. Г клас**

ASP.NET Core MVC application for creating chat rooms, managing their members, and exchanging messages. [Exam instructions](docs/05.Working-with-Legacy-Code-Exam.docx)

## Prerequisites

- .NET 10 LTS SDK. The solution was verified with SDK `10.0.401`.
- SQL Server Express LocalDB on Windows, or a SQL Server instance that the application can connect to.

## Local database

The default connection uses the `MSSQLLocalDB` instance and the `ChatRoom` database. Start LocalDB on Windows using the following command.

```powershell
sqllocaldb start MSSQLLocalDB
```

To use another SQL Server, set the connection string in development user secrets. The `ConnectionStrings__DefaultConnection` environment variable also works.

```powershell
dotnet user-secrets set 'ConnectionStrings:DefaultConnection' '<your SQL Server connection string>' --project ChatRoom.WebApp
```

The application initializes an empty database on startup. A new development database gets two example rooms and the following demo accounts.

| Username | Password |
| --- | --- |
| `guest` | `guest` |
| `guest2` | `guest2` |
| `maria` | `maria` |

## Restore, build, and test

Run these commands from the solution directory.

```powershell
dotnet restore ChatRoom.sln
dotnet build ChatRoom.sln
dotnet test ChatRoom.sln
```

The NUnit service tests use an isolated EF Core InMemory database per test. They run without SQL Server.

## Run locally

```powershell
dotnet dev-certs https --trust
dotnet run --project ChatRoom.WebApp
```

The launch profile uses `https://localhost:13369` and `http://localhost:13370`. Sign in as `guest` to open *Our Journey to London* and try adding or removing another member.

## Changes

- Upgraded all five projects to `net10.0`. Aligned EF Core, SQL Server, InMemory and ASP.NET Core Identity packages at `10.0.15`. Updated NUnit to `4.4.0`, its adapter to `5.2.0`, its analyzers to `4.11.2`, Microsoft.NET.Test.Sdk to `18.0.1`, and the coverage collector to `6.0.4`. Removed unused legacy packages.
- Moved room, message, and membership queries and writes into dependency-injected services. The controllers handle requests, validation, and responses. Database operations are asynchronous.
- Added owner-only membership management. The selection pages show eligible users and successful changes return to the refreshed room. Duplicate memberships are rejected and the owner stays in the room.
- Completed service tests for room operations, a user's room list, message creation, membership changes and authorization.

## Source

Based on the SoftUni Software Engineering exam skeleton. Third-party license files are in `ChatRoom.WebApp/wwwroot/lib`. [Original SoftUni project](https://github.com/SoftUni/ChatRoom)
