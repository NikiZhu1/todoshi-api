# Todoshi API

Короткое описание REST API для пользователей, задач и планирования.

## Запуск

```bash
dotnet run --project .\WebApplication1\WebApplication1.csproj
```

Swagger в Development:
- `https://localhost:7022/swagger`
- `http://localhost:5166/swagger`

## Авторизация

1. `POST /api/user/register` или `POST /api/user/login`
2. Получить токен
3. Передавать в заголовке:
   - `Authorization: Bearer <jwt-token>`

Все методы с `[Authorize]` требуют токен.

## Основные значения

- `priority`: `0` высокий, `1` средний, `2` низкий
- `status`: `0` не запланировано, `1` запланировано, `2` выполнено

## Эндпоинты

### User
- `GET /api/user/{id}`
- `GET /api/user/by-username?username=...`
- `POST /api/user/register`
- `POST /api/user/login`
- `PUT /api/user/update?id={id}`
- `DELETE /api/user/{id}`

### User Calendar
- `GET /api/user-calendar/{id}`
- `GET /api/user-calendar/by-user/{userId}`
- `GET /api/user-calendar/get-ics?calendarId={id}`
- `POST /api/user-calendar`
- `PUT /api/user-calendar/{id}`
- `DELETE /api/user-calendar/{id}`

### Time Plan
- `GET /api/timeplan/{id}`
- `GET /api/timeplan/by-user/{userId}`
- `POST /api/timeplan`
- `PUT /api/timeplan/{id}`
- `DELETE /api/timeplan/{id}`

### Time Slot
- `GET /api/timeslot/by-timeplan/{timePlanId}`
- `POST /api/timeslot/{timePlanId}`
- `PUT /api/timeslot/{slotId}`
- `DELETE /api/timeslot/{slotId}`

### ToDo
- `GET /api/todo/{id}`
- `GET /api/todo/by-user/{userId}`
- `POST /api/todo`
- `PUT /api/todo/{id}`
- `DELETE /api/todo/{id}`
- `POST /api/todo/plan?timeZoneId={tz}`

### Scheduled Task
- `GET /api/scheduledtask/{id}`
- `GET /api/scheduledtask/by-task/{taskId}`
- `GET /api/scheduledtask/by-user/{userId}`
- `POST /api/scheduledtask`
- `PUT /api/scheduledtask/{id}`
- `DELETE /api/scheduledtask/{id}`

## Типовые коды ответов

- `200` успешно
- `400` ошибка входных данных
- `401` нет/невалидный токен
- `403` доступ к чужим данным
- `404` не найдено
- `409` конфликт
- `500` ошибка сервера
