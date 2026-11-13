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

## AutoMapper

AutoMapper 17 is installed in the API and registered with dependency injection.
Request DTOs live in `StudentServices.Api/Contracts/Requests`; response DTOs live in
`StudentServices.Api/Contracts/Responses`. Database entities remain in `Models`.
Controllers accept request DTOs and return response DTOs. `StudentsService` and `CoursesService`
inject `AutoMapper.IMapper` and perform the conversions, preserving the existing JSON contract.

`StudentMappingProfile` demonstrates `CreateStudentRequest` → `Student` (including trimming),
and `Student` → `StudentResponse`. `CourseMappingProfile` maps `Course` → `CourseResponse`,
including nested courses in student responses. Request mappings ignore database IDs and navigation
properties; course lookup, validation, and relationship assignment remain explicit in the services.
Profiles in the API assembly are discovered automatically. Login request/response contracts are also
separate from entities; token creation stays in `TokenService`.

For classroom teaching and coursework, a free Community license is available:
[official licensing FAQ](https://luckypennysoftware.com/faq).
Development and test environments do not require a license key.
If you have a Community or commercial key, supply it through `AutoMapper:LicenseKey`
(environment variable `AutoMapper__LicenseKey`) or AutoMapper's standard `AUTOMAPPER_LICENSE_KEY` variable.

## Checks

```sh
dotnet test StudentServices.sln
```

Integration tests use the configured PostgreSQL database and roll back their users, students, and courses.
Apply migrations separately before running tests. Tests seed their own users; the development test accounts are not required.

The shared test fixture obtains a real JWT from the anonymous login endpoint and sends it as a bearer token.
Existing write/validation tests authenticate as admin. GET tests run for both admin and user, checking response data and missing records.
`RoleAuthorizationIntegrationTests` checks every student/course endpoint for admin, user, and anonymous access, including database checks that denied writes have no effect.
`AuthIntegrationTests` verifies login for both roles, invalid credentials, and rejection of tampered, expired, or otherwise invalid JWTs.

Run just the integration suite with `dotnet test StudentServices.Api.IntegrationTests`.
