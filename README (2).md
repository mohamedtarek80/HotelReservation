# Hotel Reservation API [![build](https://github.com/mohamedtarek80/HotelReservation/actions/workflows/build.yml/badge.svg?branch=master)](https://github.com/mohamedtarek80/HotelReservation/actions/workflows/build.yml)

A hotel reservation management system built with ASP.NET Core Web API and SQL Server. This project provides APIs for managing hotels, rooms, room types, users, and reservations.

It is a complete booking flow for a small hotel chain: an admin creates hotels, room types and rooms; a customer searches them, checks whether a room is free between two dates, books it, and gets a price calculated from the number of nights. Authentication is JWT-based with two roles, Admin and Customer, and passwords are stored with BCrypt.

**Stack:** C# · ASP.NET Core 8 Web API · Entity Framework Core 8 (SQL Server) · JWT bearer authentication · BCrypt · Swagger / OpenAPI · xUnit

## Try it in two minutes

```bash
git clone https://github.com/mohamedtarek80/HotelReservation.git
cd HotelReservation
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost;Database=HotelReservationDb;Trusted_Connection=True;TrustServerCertificate=True"
dotnet user-secrets set "Jwt:Key" "<a long random string, at least 32 characters>"
dotnet user-secrets set "AdminSetup:Password" "<the admin password you want>"
dotnet ef database update
dotnet run
```

Swagger opens at `http://localhost:5117/swagger`. Log in with the admin email and the password you just set, copy the token, press **Authorize**, and you can call every endpoint from the browser. Import `docs/HotelReservation.postman_collection.json` into Postman to run the same flow with saved variables.

## Technologies Used

- C#
- ASP.NET Core Web API
- Entity Framework Core
- SQL Server
- JWT Authentication and Authorization
- BCrypt password hashing
- Swagger / OpenAPI
- xUnit

## Features

### Authentication and Authorization
- User registration and login.
- JWT-based authentication.
- Role-based access control for Admin and Customer.
- Protected user profile endpoint.
- Forgot-password and reset-password functionality.

### Hotel Management
- Create, read, update, and delete hotels.
- Search hotels and filter by rating.
- Sort and paginate hotel results.

### Room Management
- Manage rooms and room types.
- Associate rooms with hotels and room types.
- Track room information and nightly prices.

### Reservation Management
- Create reservations.
- Check room availability for selected dates.
- Calculate the total reservation price.
- View personal reservations.
- Cancel reservations.
- Allow administrators to view reservations and update their statuses.
- Prevent overlapping reservations for the same room through availability checks.

## Project Structure

- `Controllers/` — API endpoints and request handling.
- `DTo/` — Data Transfer Objects for API requests and responses.
- `model/` — Entity models.
- `Services/` — Supporting services, including password-reset token generation.
- `Migrations/` — Entity Framework Core database migrations.
- `HotelReservation.Tests/` — xUnit tests for the reservation rules.
- `docs/` — Postman collection.
- `AppDbContext.cs` — Database context and entity configuration.
- `Program.cs` — Application configuration, dependency injection, authentication, and middleware.

## Getting Started

### Prerequisites

- Visual Studio 2022 or a compatible .NET development environment.
- The .NET SDK matching the project's target framework.
- SQL Server or SQL Server Express.
- Git.

### 1. Clone the Repository

```bash
git clone https://github.com/mohamedtarek80/HotelReservation.git
cd HotelReservation
```

Open the solution file in Visual Studio.

### 2. Configure User Secrets

Configure the following settings through ASP.NET Core User Secrets or environment variables:

- `ConnectionStrings:DefaultConnection`
- `Jwt:Key`
- `AdminSetup:Password`

Keep sensitive values out of source control.

The application also uses JWT settings such as `Jwt:Issuer`, `Jwt:Audience`, and `Jwt:DurationInMinutes`. Configure them consistently with the token-generation and validation code.

On first run the app creates one Admin account from `AdminSetup:Name`, `AdminSetup:Email` and `AdminSetup:Password` if that email does not exist yet. If `AdminSetup:Password` is missing, no admin is created and you will not be able to reach the admin-only endpoints.

### 3. Configure the Database

Set `ConnectionStrings:DefaultConnection` to your SQL Server connection string.

Apply the existing Entity Framework Core migrations from the project directory:

```bash
dotnet ef database update
```

If the EF Core command-line tool is not installed, install it according to the official EF Core documentation.

### 4. Run the Application

Run the project from Visual Studio or use:

```bash
dotnet run
```

When running in Development, Swagger UI is enabled for exploring and testing the API endpoints.

## API Overview

All routes are case-insensitive. The role names stored on the user are `Admin` and `customer`, exactly as the authorization attributes expect.

### Users — `/api/User`

| Method | Endpoint | Access |
|---|---|---|
| POST | `/api/User/Register` | Anonymous |
| POST | `/api/User/login` | Anonymous |
| POST | `/api/User/forgot-password` | Anonymous |
| POST | `/api/User/reset-password` | Anonymous |
| GET | `/api/User/profile` | Any signed-in user |
| GET | `/api/User` | Admin |
| GET | `/api/User/{id}` | Admin |
| PUT | `/api/User/{id}` | Admin |
| DELETE | `/api/User/{id}` | Admin |
| GET | `/api/User/admin-test` | Admin |

### Hotels — `/api/Hotel`

| Method | Endpoint | Access |
|---|---|---|
| GET | `/api/Hotel` | Anonymous |
| GET | `/api/Hotel/{id}` | Anonymous |
| POST | `/api/Hotel` | Admin |
| PUT | `/api/Hotel/{id}` | Admin |
| DELETE | `/api/Hotel/{id}` | Admin |

`GET /api/Hotel` accepts `search`, `minRating`, `sortBy` (`rating_desc` or `rating_asc`), `pageNumber` (default 1) and `pageSize` (default 10, maximum 100), and returns a paged envelope:

```json
{
  "data": [ { "id": 1, "name": "Nile Hotel", "description": "...", "address": "Cairo", "rating": 4.5 } ],
  "pageNumber": 1,
  "pageSize": 10,
  "totalCount": 1,
  "totalPages": 1,
  "hasPreviousPage": false,
  "hasNextPage": false
}
```

### Room types — `/api/RoomType`

| Method | Endpoint | Access |
|---|---|---|
| GET | `/api/RoomType` | Anonymous |
| GET | `/api/RoomType/{id}` | Anonymous |
| POST | `/api/RoomType` | Admin |
| PUT | `/api/RoomType/{id}` | Admin |
| DELETE | `/api/RoomType/{id}` | Admin |

### Rooms — `/api/Room`

| Method | Endpoint | Access |
|---|---|---|
| GET | `/api/Room` | Anonymous |
| GET | `/api/Room/{id}` | Anonymous |
| POST | `/api/Room` | Admin |
| PUT | `/api/Room/{id}` | Admin |
| DELETE | `/api/Room/{id}` | Admin |

### Reservations — `/api/Reservation`

| Method | Endpoint | Access |
|---|---|---|
| POST | `/api/Reservation` | Customer |
| GET | `/api/Reservation/my-reservations` | Customer |
| PUT | `/api/Reservation/{id}/cancel` | Customer |
| POST | `/api/Reservation/Check_Availability` | Anonymous |
| GET | `/api/Reservation/all` | Admin |
| GET | `/api/Reservation/{id}` | Admin |
| PUT | `/api/Reservation/{id}/update-status` | Admin |

Booking rules, all enforced in `ReservationController`:

- Check-out must be after check-in, and check-in cannot be in the past.
- A room cannot be double-booked: an overlapping reservation that is not `Cancelled` blocks the dates.
- `totalPrice` is the number of nights multiplied by the room's nightly price.
- A new reservation starts as `Pending`; an admin moves it to `Confirmed` or `Cancelled`.
- A customer can only cancel their own reservation.

## Authentication

1. Register a user or use a configured administrator account.
2. Log in through `POST /api/User/login`.
3. Copy the JWT returned by the API.
4. Use Swagger's **Authorize** feature to test protected endpoints.
5. Use an account with the appropriate role for role-restricted operations.

Tokens carry the user id, name, email and role, and expire after `Jwt:DurationInMinutes` minutes (60 by default).

## Postman

`docs/HotelReservation.postman_collection.json` mirrors every endpoint in this README.

1. Import the file into Postman.
2. Check `baseUrl` in the collection variables — it defaults to `http://localhost:5117`.
3. Run **0. Setup** in order: register a customer, log in as the customer, log in as the admin, then create a hotel, a room type and a room. Each request saves the token or id the next one needs.
4. Every other folder can then be run in any order.

Requests that need a signed-in user use the `token` variable (customer) or `adminToken` (admin); anonymous requests override the collection auth. Response bodies are camelCase, so scripts read `data.token` and `data.id`.

## Tests

```bash
dotnet test
```

`HotelReservation.Tests` uses xUnit with the EF Core in-memory provider, so no SQL Server is needed. It covers the reservation rules: price calculation from the number of nights, rejection of a check-out that is not after check-in, rejection of a check-in in the past, rejection of a room that does not exist, rejection of an overlapping booking, cancelling a reservation, refusing to cancel one twice, and refusing to cancel another user's reservation.

## Security Notes

- Passwords are hashed using BCrypt.
- JWT signing keys and database credentials must be stored outside source control.
- Password-reset tokens expire and are cleared after a successful reset.
- Returning password-reset tokens is intended only for local Development testing; production deployments should deliver reset instructions through a secure channel.
- Review authorization policies and reservation concurrency handling before deploying to production.

## Future Improvements

- Email delivery for password-reset links.
- More robust handling of concurrent reservations.
- Centralized exception handling and structured logging.
- Deployment to a cloud hosting platform.
- CI/CD automation.

## Author

**Mohamed Tarek**

GitHub: https://github.com/mohamedtarek80
