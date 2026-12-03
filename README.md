# GTM

Веб-система загрузки, визуализации, ретроспективы, прогноза и отчётов по геолого-техническим мероприятиям (ГТМ) нефтегазовых месторождений.

Стек: ASP.NET Core 8 (Razor Pages), Entity Framework Core, PostgreSQL 15, Leaflet, Chart.js.

## Что есть в интерфейсе

- Дашборд по выбранному месторождению: фонд, добыча, закачка, обводнённость, схема и графики.
- Каталог моделей и загрузка архива.
- Конструктор модели: скважины, пласты, замеры, мероприятия.
- Актуализация ГТМ и список мероприятий.
- Ретроспектива, прогноз и отчёты.

## База данных

Рабочая база `GtmDatabase` снята с локального контейнера `gtm-postgres` и лежит в `docker/postgres/init/01-gtm.sql`. Compose поднимает PostgreSQL 15.18 и на первом запуске загружает этот дамп: схема, история миграций EF и данные.

Пароль совпадает с `GTM/appsettings.Development.json`: пользователь `postgres`, пароль `12345`, порт `5432`.

Старый контейнер `gtm-postgres` занимает тот же порт. Перед запуском его нужно остановить. Его том Docker не удаляется.

```powershell
docker stop gtm-postgres
docker compose up -d
docker compose ps
```

Скрипт инициализации выполняется только на пустом томе. Чтобы заново залить дамп:

```powershell
docker compose down -v
docker compose up -d
```

## Приложение

Нужен [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0).

```powershell
dotnet run --project GTM/GTM.csproj --launch-profile http
```

Приложение открывается на http://localhost:5224. В режиме Development строка подключения берётся из `GTM/appsettings.Development.json` и указывает на `localhost:5432`.

Учётные записи, которые уже есть в дампе (пароль совпадает с логином):

| Логин | Роль |
| --- | --- |
| admin | Администратор |
| engineer | Инженер |
| geologist | Геолог |
| manager | Руководитель |

Если таблица пользователей пустая, те же четыре записи создаёт приложение при старте.

## Тесты

```powershell
dotnet test GTM.Tests/GTM.Tests.csproj
```
