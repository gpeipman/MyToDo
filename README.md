# MyToDo

Simple MS To Do clone with not all bells and whistles. UI is web based and uses local user accounts. Intended for self-hosting. Implemented on .NET Core and Angular. Most things work, some things are on the way.

![MyToDo screenshot](mytodo.webp)

## Configuration

### Database

The API uses SQL Server and requires `ConnectionStrings:DefaultConnection`. The checked-in
`src/MyToDo.Api/appsettings.json` defaults to localdb (`MyToDoDev`). For a containerized
SQL Server, run `docker compose up -d` from the repository root and set, for example:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost,1433;Database=MyToDo;User Id=sa;Password=Your_passw0rd;TrustServerCertificate=True;MultipleActiveResultSets=true"
  }
}
```

`Database:AutoMigrate` (default `true`) applies EF Core migrations on startup.

### API settings

Settings can be provided through `appsettings.json`, `appsettings.Development.json`,
environment variables (`Section__Key`, e.g. `Jwt__Secret`), or .NET user secrets
(`UserSecretsId` is configured in `src/MyToDo.Api/MyToDo.Api.csproj`).

| Setting | Required | Default | Description |
| --- | --- | --- | --- |
| `Jwt:Secret` | Yes | — | HS256 signing key, at least 32 UTF-8 bytes. The API refuses to start without it. |
| `Jwt:Issuer` | No | `MyToDo` | Expected JWT issuer. |
| `Jwt:Audience` | No | `MyToDoClients` | Expected JWT audience. |
| `Jwt:ExpiryMinutes` | No | `720` | Access token lifetime; must be greater than zero. |
| `Cors:AllowedOrigins` | In production | — | Array of allowed frontend origins. In Development, `http://localhost:4200`, `https://localhost:4200`, and `http://localhost:4201` are allowed when this is unset. |
| `PasswordHashing:Iterations` | No | `600000` | PBKDF2 iteration count. |
| `Logging:LogLevel` | No | `Default: Information`, `Microsoft.AspNetCore: Warning` | Standard ASP.NET Core logging levels. |

Example using user secrets for local development:

```bash
cd src/MyToDo.Api
dotnet user-secrets set "Jwt:Secret" "replace-with-a-random-secret-at-least-32-bytes-long"
```

### Frontend settings

The Angular app reads `apiUrl` from `frontend/public/app-settings.json` at startup
(default `http://localhost:5088`). The file is served as a static asset, so it can be
updated after building without rebuilding the app. Set it to the API origin and make
sure that same origin is listed in `Cors:AllowedOrigins` when the frontend and API
are served from different origins.
