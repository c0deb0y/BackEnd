# Student Services API

## Authentication

`POST /api/v1/auth/login` accepts `{ "username": "admin", "password": "AdminTest!2026" }`.
Successful authentication returns `accessToken`, `expiresAt` (UTC), `username`, and `role`.
Send `Authorization: Bearer <accessToken>` on subsequent API requests.
Invalid credentials return 401. Authorization is configured on individual actions; only the login action allows anonymous access.
GET actions allow both `admin` and `user`. All other actions require `admin`, except the public login action.
The fallback policy requires admin for any endpoint without explicit authorization metadata.

Passwords are salted and hashed with ASP.NET Core Identity's `PasswordHasher<User>`.
The Users table enforces unique usernames and a single role (`admin` or `user`) per row.
JWTs use HS256 with issuer, audience, signature, and expiration validation, and expire after 30 minutes by default.

## Development setup

Configure `ConnectionStrings:StudentDatabase` and `Cors:AllowedOrigins` in local configuration or environment variables.
Apply migrations and create test accounts explicitly:

```sh
dotnet run --project StudentServices.Api -- --environment Development --seed-test-users
```

The command applies migrations, prints the credentials for newly created test accounts, then exits.
Existing accounts are left unchanged. Test-user seeding is only available in Development.

| Username | Password | Role |
| --- | --- | --- |
| admin | AdminTest!2026 | admin |
| user | UserTest!2026 | user |

Start the API with `dotnet run --project StudentServices.Api`.
Development uses a random signing key per process unless configured explicitly, so restarting invalidates existing tokens.
Outside Development, set a secret `Jwt:SigningKey` (environment variable `Jwt__SigningKey`) with at least 32 UTF-8 bytes.
Do not reuse the test accounts in production. Optional settings: `Jwt:Issuer`, `Jwt:Audience`, and `Jwt:LifetimeMinutes` (1–1440).

## Checks

```sh
dotnet test StudentServices.sln
```

Integration tests use the configured PostgreSQL database and roll back their users, students, and courses.
Apply migrations separately before running tests.
