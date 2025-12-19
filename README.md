# Employee Wellness API

A .NET 8 Web API for managing employee wellness challenges with role-based access control.

## Prerequisites

- .NET 8 SDK
- SQL Server (LocalDB or Express)
- Redis (optional - for caching)
- RabbitMQ (optional - for messaging)

## Getting Started

### 1. Clone and Setup

```bash
cd src/EmployeeWellness.API
dotnet restore
```

### 2. Update Connection String

Edit `appsettings.json`:
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=YOUR_SERVER;Database=EmployeeWellness;Trusted_Connection=True;TrustServerCertificate=True;"
  }
}
```

### 3. Run Migrations

```bash
dotnet ef database update --project ../EmployeeWellness.Infrastructure
```

### 4. Run the Application

```bash
dotnet run
```

Or run without debugging in Visual Studio: **Ctrl+F5**

### 5. Access Swagger UI

```
https://localhost:5001/swagger
```

---

## Database Setup

### Default Admin User
```
User ID: AAAAAAAA-AAAA-AAAA-AAAA-AAAAAAAAAAAA
Username: admin
Email: admin@wellness.com
Role: Admin
```

### Roles
| Role ID | Name | Description |
|---------|------|-------------|
| 11111111-1111-1111-1111-111111111111 | Admin | Full access to all features |
| 22222222-2222-2222-2222-222222222222 | User | Limited access |

---

## API Endpoints

### User Controller (`/api/users`)

#### 1. Get All Users
**Access:** Admin only

```http
GET /api/users?requestingUserId=AAAAAAAA-AAAA-AAAA-AAAA-AAAAAAAAAAAA
```

**Response (200):**
```json
{
  "success": true,
  "message": "Users retrieved successfully.",
  "data": [
    {
      "id": "guid",
      "username": "string",
      "email": "string",
      "firstName": "string",
      "lastName": "string",
      "isActive": true,
      "createdAt": "datetime",
      "roles": ["Admin"]
    }
  ]
}
```

#### 2. Create User
**Access:** Admin only

```http
POST /api/users
Content-Type: application/json
```

**Request Body:**
```json
{
  "adminUserId": "AAAAAAAA-AAAA-AAAA-AAAA-AAAAAAAAAAAA",
  "username": "john_doe",
  "email": "john@example.com",
  "password": "password123",
  "firstName": "John",
  "lastName": "Doe",
  "roleName": "User"
}
```

**Response (201):**
```json
{
  "success": true,
  "message": "User created successfully.",
  "data": {
    "id": "new-user-guid",
    "username": "john_doe",
    "email": "john@example.com",
    "firstName": "John",
    "lastName": "Doe",
    "isActive": true,
    "createdAt": "datetime",
    "roles": ["User"]
  }
}
```

---

### Challenge Controller (`/api/challenges`)

#### 1. Create Challenge
**Access:** Admin only

```http
POST /api/challenges
Content-Type: application/json
```

**Request Body:**
```json
{
  "requestingUserId": "AAAAAAAA-AAAA-AAAA-AAAA-AAAAAAAAAAAA",
  "name": "30-Day Fitness Challenge",
  "goal": "Complete 30 days of exercise",
  "startDate": "2024-12-01T00:00:00Z",
  "endDate": "2024-12-31T23:59:59Z"
}
```

**Response (201):**
```json
{
  "success": true,
  "message": "Challenge created successfully.",
  "data": {
    "id": "challenge-guid",
    "name": "30-Day Fitness Challenge",
    "goal": "Complete 30 days of exercise",
    "startDate": "datetime",
    "endDate": "datetime",
    "createdAt": "datetime",
    "isActive": true,
    "participantCount": 0
  }
}
```

#### 2. Enroll User to Challenge
**Access:** Admin only

```http
POST /api/challenges/enroll
Content-Type: application/json
```

**Request Body:**
```json
{
  "adminUserId": "AAAAAAAA-AAAA-AAAA-AAAA-AAAAAAAAAAAA",
  "userId": "user-guid",
  "challengeId": "challenge-guid"
}
```

**Response (201):**
```json
{
  "success": true,
  "message": "User enrolled in challenge successfully.",
  "data": {
    "id": "user-guid",
    "username": "john_doe",
    "participantId": "participant-guid",
    "challengeId": "challenge-guid",
    "challengeName": "30-Day Fitness Challenge"
  }
}
```

#### 3. Get Top 10 Leaderboard
**Access:** Admin and User

```http
GET /api/challenges/{challengeId}/leaderboard?userId={requestingUserId}
```

**Example:**
```
GET /api/challenges/abc123/leaderboard?userId=AAAAAAAA-AAAA-AAAA-AAAA-AAAAAAAAAAAA
```

**Response (200):**
```json
{
  "success": true,
  "message": "Top 10 leaderboard retrieved successfully.",
  "data": {
    "challengeId": "guid",
    "challengeName": "30-Day Fitness Challenge",
    "entries": [
      {
        "rank": 1,
        "userId": "guid",
        "totalProgress": 100.5
      }
    ],
    "generatedAt": "datetime"
  }
}
```

#### 4. Get Active Challenges for User
**Access:** Admin (any user) / User (own challenges only)

```http
GET /api/challenges/{userId}/active-challenges?requestingUserId={requestingUserId}
```

**Response (200):**
```json
{
  "success": true,
  "message": "Active challenges retrieved successfully.",
  "data": [
    {
      "challengeId": "guid",
      "challengeName": "30-Day Fitness Challenge",
      "goal": "Complete 30 days of exercise",
      "startDate": "datetime",
      "endDate": "datetime",
      "userProgress": 50.0,
      "userRank": 5
    }
  ]
}
```

#### 5. Submit Progress
**Access:** User only (own progress)

```http
POST /api/challenges/{challengeId}/progress
Content-Type: application/json
```

**Request Body:**
```json
{
  "userId": "user-guid",
  "value": 10.5,
  "timestamp": "2024-12-15T10:00:00Z"
}
```

**Response (202):**
```json
{
  "success": true,
  "message": "Progress submitted successfully.",
  "data": {
    "participantId": "guid",
    "challengeId": "guid",
    "newTotalProgress": 60.5,
    "submittedAt": "datetime"
  }
}
```

---

## Access Control Summary

| Endpoint | Admin | User |
|----------|-------|------|
| GET /api/users | Yes | No |
| POST /api/users | Yes | No |
| POST /api/challenges | Yes | No |
| POST /api/challenges/enroll | Yes | No |
| GET /api/challenges/{id}/leaderboard | Yes | Yes |
| GET /api/challenges/{userId}/active-challenges | Yes (any) | Yes (own only) |
| POST /api/challenges/{id}/progress | No | Yes (own only) |

---

## Error Responses

All errors return a consistent JSON format:

**400 Bad Request (Validation Error):**
```json
{
  "success": false,
  "message": "Username is required., Email is required.",
  "errors": [
    "Username is required.",
    "Email is required."
  ]
}
```

**403 Forbidden (Access Denied):**
```json
{
  "success": false,
  "message": "Access denied. Only Admin users can create challenges.",
  "errors": ["Access denied. Only Admin users can create challenges."]
}
```

**404 Not Found:**
```json
{
  "success": false,
  "message": "User with key 'xxx' was not found.",
  "errors": ["User with key 'xxx' was not found."]
}
```

**500 Internal Server Error:**
```json
{
  "success": false,
  "message": "An unexpected error occurred. Please try again later.",
  "errors": ["An unexpected error occurred. Please try again later."]
}
```

---

## Testing with Postman/Swagger

### Step 1: Create a User (as Admin)
```json
POST /api/users
{
  "adminUserId": "AAAAAAAA-AAAA-AAAA-AAAA-AAAAAAAAAAAA",
  "username": "testuser",
  "email": "test@example.com",
  "password": "Test123!",
  "firstName": "Test",
  "lastName": "User",
  "roleName": "User"
}
```

### Step 2: Create a Challenge (as Admin)
```json
POST /api/challenges
{
  "requestingUserId": "AAAAAAAA-AAAA-AAAA-AAAA-AAAAAAAAAAAA",
  "name": "Walking Challenge",
  "goal": "Walk 10000 steps daily",
  "startDate": "2024-12-01T00:00:00Z",
  "endDate": "2024-12-31T23:59:59Z"
}
```

### Step 3: Enroll User to Challenge (as Admin)
```json
POST /api/challenges/enroll
{
  "adminUserId": "AAAAAAAA-AAAA-AAAA-AAAA-AAAAAAAAAAAA",
  "userId": "{user-id-from-step-1}",
  "challengeId": "{challenge-id-from-step-2}"
}
```

### Step 4: Submit Progress (as User)
```json
POST /api/challenges/{challengeId}/progress
{
  "userId": "{user-id}",
  "value": 5000,
  "timestamp": "2024-12-18T10:00:00Z"
}
```

### Step 5: View Leaderboard
```
GET /api/challenges/{challengeId}/leaderboard?userId={any-user-id}
```

---

## Architecture

### Result Pattern for Error Handling

The API uses a **Result Pattern** instead of throwing exceptions. This approach:
- Prevents Visual Studio debugger from stopping on expected business errors
- Provides a consistent way to handle success/failure scenarios
- Makes error handling explicit and predictable

**How it works:**
- All commands and queries return `Result<T>` instead of direct response types
- `Result<T>` has `IsSuccess`, `IsFailure`, `Value`, and `Errors` properties
- Controllers check `result.IsFailure` and return appropriate HTTP responses

**Example:**
```csharp
// Handler returns Result<T>
public async Task<Result<UserResponse>> Handle(CreateUserCommand request, CancellationToken cancellationToken)
{
    if (!await _userRepository.IsUsernameUniqueAsync(request.Username))
    {
        return Result<UserResponse>.Failure("Username is already taken.");
    }
    // ... success path
    return Result<UserResponse>.Success(userResponse);
}

// Controller checks result
var result = await _mediator.Send(command);
if (result.IsFailure)
{
    return BadRequest(ApiResponse<object>.Fail(result.ErrorMessage));
}
return Ok(ApiResponse<UserResponse>.Ok(result.Value!, "User created successfully."));
```

### FluentValidation Integration

Validation errors are also handled through the Result pattern:
- `ValidationBehavior` intercepts requests before handlers
- If validation fails, it returns `Result<T>.Failure(errors)` instead of throwing
- No exceptions are thrown for validation errors

---

## Project Structure

```
src/
  EmployeeWellness.API/           # Web API Controllers, Middleware
  EmployeeWellness.Application/   # Commands, Queries, Behaviors, Validators
  EmployeeWellness.Domain/        # Entities, DTOs, Result Pattern, Exceptions
  EmployeeWellness.Infrastructure/# Database Context, Repositories, Migrations
  EmployeeWellness.Caching/       # Redis Caching Services
  EmployeeWellness.Messaging/     # RabbitMQ Messaging
tests/
  EmployeeWellness.UnitTests/
  EmployeeWellness.IntegrationTests/
```

### Key Files

| File | Description |
|------|-------------|
| `Domain/Common/Result.cs` | Result<T> wrapper for success/failure handling |
| `Application/Behaviors/ValidationBehavior.cs` | FluentValidation pipeline behavior |
| `API/Middleware/ExceptionHandlingMiddleware.cs` | Global exception handling (fallback) |
