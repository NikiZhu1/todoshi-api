# Todoshi API

REST API for user management, tasks, time plans, slots, and automatic task scheduling.

## Tech Stack

- ASP.NET Core Web API
- JWT Bearer Authentication
- Swagger (Development only)
- Entity Framework Core

## Quick Start

1. Run:
   ```bash
   dotnet run --project .\WebApplication1\WebApplication1.csproj
   ```
2. Swagger (Development):
   - `https://localhost:7022/swagger`
   - `http://localhost:5166/swagger`

## Authentication

1. Register: `POST /api/user/register`
2. Or login: `POST /api/user/login`
3. Use the returned token in headers:
   - `Authorization: Bearer <jwt-token>`

Any endpoint marked with `[Authorize]` requires JWT.

## Date and Time Formats

The API accepts multiple date formats, including:

- `yyyy-MM-ddTHH:mm:ss`
- `yyyy-MM-ddTHH:mm:ss.fffK`
- `yyyy-MM-dd HH:mm:ss`
- `dd.MM.yyyy HH:mm:ss`

Recommended format: ISO-8601, for example `2026-03-24T10:30:00Z`.

## Core Enums

### Priority (`ToDoPriority`)

- `0` = `High`
- `1` = `Medium`
- `2` = `Low`

### Status (`ToDo.Status`)

- `0` = not scheduled
- `1` = scheduled
- `2` = completed

## Endpoints

### User

#### `GET /api/user/{id}`
- Auth: no
- Description: get user by id

#### `GET /api/user/by-username?username=<name>`
- Auth: no
- Description: get user by username

#### `POST /api/user/register`
- Auth: no
- Body:
  ```json
  {
    "username": "nikita",
    "password": "secret123"
  }
  ```
- Response: `{ "token": "..." }`

#### `POST /api/user/login`
- Auth: no
- Body:
  ```json
  {
    "username": "nikita",
    "password": "secret123"
  }
  ```
- Response: `{ "token": "..." }`

#### `PUT /api/user/update?id={id}`
- Auth: yes
- Description: update user profile (own profile only)
- Body:
  ```json
  {
    "name": "new_name",
    "oldPassword": "old123456",
    "password": "new123456"
  }
  ```

#### `DELETE /api/user/{id}`
- Auth: yes
- Description: delete user (self only)

---

### User Calendar

#### `GET /api/user-calendar/{id}`
- Auth: yes
- Description: get calendar by id (own calendar only)

#### `GET /api/user-calendar/by-user/{userId}`
- Auth: yes
- Description: get calendars for a user (own calendars only)

#### `GET /api/user-calendar/get-ics?calendarId={id}`
- Auth: no
- Description: fetch ICS content as `text/calendar`

#### `POST /api/user-calendar`
- Auth: yes
- Body:
  ```json
  {
    "title": "Work Calendar",
    "format": "ics",
    "link": "https://example.com/calendar.ics"
  }
  ```

#### `PUT /api/user-calendar/{id}`
- Auth: yes
- Description: update calendar (own only)
- Body:
  ```json
  {
    "title": "Updated Calendar",
    "format": "ics",
    "link": "https://example.com/new.ics"
  }
  ```

#### `DELETE /api/user-calendar/{id}`
- Auth: yes
- Description: delete calendar (own only)

---

### Time Plan

#### `GET /api/timeplan/{id}`
- Auth: yes
- Description: get time plan by id (with slots)

#### `GET /api/timeplan/by-user/{userId}`
- Auth: yes
- Description: get time plans for user

#### `POST /api/timeplan`
- Auth: yes
- Body:
  ```json
  {
    "name": "Default Plan",
    "isDefault": true
  }
  ```

#### `PUT /api/timeplan/{id}`
- Auth: yes
- Description: update time plan (own only)
- Body:
  ```json
  {
    "name": "Updated Plan",
    "isDefault": false
  }
  ```

#### `DELETE /api/timeplan/{id}`
- Auth: yes
- Description: delete time plan (own only)

---

### Time Slot

#### `GET /api/timeslot/by-timeplan/{timePlanId}`
- Auth: yes
- Description: get slots for a time plan (own only)

#### `POST /api/timeslot/{timePlanId}`
- Auth: yes
- Description: add slot to plan
- Validation:
  - `dayOfWeek` must be in `0..6`
  - `endTime > startTime`
- Body:
  ```json
  {
    "dayOfWeek": 1,
    "startTime": "09:00:00",
    "endTime": "18:00:00"
  }
  ```

#### `PUT /api/timeslot/{slotId}`
- Auth: yes
- Description: update slot
- Body:
  ```json
  {
    "dayOfWeek": 2,
    "startTime": "10:00:00",
    "endTime": "17:30:00"
  }
  ```

#### `DELETE /api/timeslot/{slotId}`
- Auth: yes
- Description: delete slot

---

### ToDo

#### `GET /api/todo/{id}`
- Auth: yes
- Description: get todo by id

#### `GET /api/todo/by-user/{userId}`
- Auth: yes
- Description: get todos by user

#### `POST /api/todo`
- Auth: yes
- Validation:
  - `priority` must be in `0..2`
  - if `timePlanId > 0`, the plan must exist and belong to the user
- Body:
  ```json
  {
    "timePlanId": 1,
    "title": "Prepare report",
    "notes": "Collect data",
    "estimatedDurationMinutes": 120,
    "earliestStart": "2026-03-24T09:00:00Z",
    "deadline": "2026-03-27T18:00:00Z",
    "isSplittable": true,
    "isPinned": false,
    "status": 0,
    "priority": 0,
    "color": "#4A90E2"
  }
  ```

#### `PUT /api/todo/{id}`
- Auth: yes
- Validation:
  - `timePlanId > 0`
  - `priority` must be in `0..2`
- Body: same as create

#### `DELETE /api/todo/{id}`
- Auth: yes
- Description: delete todo

#### `POST /api/todo/plan?timeZoneId={tz}`
- Auth: yes
- Description: run auto-scheduling for current user tasks
- `timeZoneId` is optional (default is `UTC`)
- Optional body (external busy events):
  ```json
  [
    {
      "title": "Meeting",
      "start": "2026-03-25T10:00:00Z",
      "end": "2026-03-25T11:00:00Z"
    }
  ]
  ```
- Response object (`ToDoPlanningResult`) includes:
  - `solverStatus`
  - `timeZoneId`
  - `horizonStartUtc`
  - `horizonEndUtc`
  - `consideredTasks`
  - `scheduledTasks`
  - `createdSegments`
  - `updatedStatuses`
  - `preservedSegments`

---

### Scheduled Task

#### `GET /api/scheduledtask/{id}`
- Auth: yes
- Description: get scheduled segment by id

#### `GET /api/scheduledtask/by-task/{taskId}`
- Auth: yes
- Description: get segments for a task

#### `GET /api/scheduledtask/by-user/{userId}`
- Auth: yes
- Description: get all segments for user tasks

#### `POST /api/scheduledtask`
- Auth: yes
- Validation:
  - `endTime > startTime`
  - `taskId` must belong to the current user
- Body:
  ```json
  {
    "taskId": 1,
    "startTime": "2026-03-24T10:00:00Z",
    "endTime": "2026-03-24T11:30:00Z"
  }
  ```

#### `PUT /api/scheduledtask/{id}`
- Auth: yes
- Validation:
  - `endTime > startTime`
  - `taskId` must belong to the current user
- Body:
  ```json
  {
    "taskId": 1,
    "startTime": "2026-03-24T12:00:00Z",
    "endTime": "2026-03-24T13:00:00Z"
  }
  ```

#### `DELETE /api/scheduledtask/{id}`
- Auth: yes
- Description: delete segment

## CORS

Allowed origins:

- `http://localhost:3000`
- `http://localhost:8080`

## Typical HTTP Status Codes

- `200 OK` - success
- `400 BadRequest` - validation/input error
- `401 Unauthorized` - missing/invalid token
- `403 Forbidden` - access to other user data
- `404 NotFound` - entity not found
- `409 Conflict` - data conflict (for example, username already used)
- `500` - internal persistence/update error
