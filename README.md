# LabFleet Control

LabFleet Control is the backend foundation for a Device Fleet Management System. The current setup includes architecture, API hosting, PostgreSQL connectivity, EF Core schema mapping, seed data, device management APIs, heartbeat monitoring, automatic offline detection, telemetry ingestion, telemetry history, remote command lifecycle management, device logs, audit trail queries, SignalR real-time updates, health checks, Swagger, Docker, and a local ESP32 Wokwi simulator.

A frontend dashboard and gRPC APIs are intentionally not implemented yet.

## Tech Stack

- ASP.NET Core Web API (.NET 8)
- Entity Framework Core
- PostgreSQL
- Swagger / OpenAPI
- Serilog
- Health Checks
- Docker and Docker Compose
- Wokwi + PlatformIO ESP32 simulator

## Architecture

The solution uses a clean layered structure under `src/`:

- `LabFleet.Api`: ASP.NET Core entry point. Owns HTTP controllers, middleware, Swagger, CORS, logging setup, and application composition.
- `LabFleet.Application`: Application layer for future use cases, service contracts, validation, and orchestration.
- `LabFleet.Domain`: Domain layer for future entities, value objects, enums, and domain rules.
- `LabFleet.Infrastructure`: Infrastructure layer for EF Core, PostgreSQL access, migrations, external integrations, and persistence wiring.

## ESP32 Simulator

The local ESP32 simulator lives in `simulator/esp32-wokwi`. It runs in Wokwi with PlatformIO, connects to the local API through `http://host.wokwi.internal:8080`, and continuously posts heartbeat and telemetry data for a seeded GUID device.

High-level simulator flow:

```mermaid
flowchart LR
    subgraph Wokwi["Wokwi ESP32 Simulator"]
        Esp32["ESP32 Arduino Firmware"]
        Serial["Serial Logs<br/>Wokwi Terminal / RFC2217 :4000"]
    end

    subgraph LocalHost["Developer Machine"]
        Api["LabFleet API<br/>localhost:8080"]
        Db["PostgreSQL"]
        SignalR["SignalR Test Client<br/>tools/signalr-test-client.html"]
    end

    Esp32 -->|"heartbeat + telemetry<br/>host.wokwi.internal:8080"| Api
    Esp32 --> Serial
    Api --> Db
    Api -->|"DeviceStatusChanged<br/>TelemetryReceived"| SignalR
```

Simulation proof:

![Wokwi simulator serial proof](asset/Screenshot%202026-04-30%20122716.png)

![SignalR telemetry proof](asset/Screenshot%202026-04-30%20124353.png)

## Configuration

The API reads configuration from `appsettings.json`, environment-specific appsettings files, and environment variables.

Database connection resolution order:

1. `LABFLEET_DB_CONNECTION`
2. `ConnectionStrings:DefaultConnection`

Default local connection string:

```text
Host=localhost;Port=5432;Database=labfleet;Username=labfleet;Password=labfleet
```

Fleet monitoring settings:

```json
{
  "FleetMonitoring": {
    "OfflineThresholdSeconds": 30,
    "CheckIntervalSeconds": 10
  }
}
```

## Database Schema

The initial fleet schema is managed by the `InitialFleetSchema` EF Core migration.

Tables:

- `Devices`: registered lab devices with unique serial numbers, type, status, firmware version, heartbeat timestamp, and creation timestamp.
- `DeviceTelemetries`: telemetry readings linked to devices.
- `DeviceCommands`: command records linked to devices.
- `DeviceLogs`: device log records linked to devices.
- `AuditEvents`: audit records for future system activity.

Relationships:

- `Devices` has many `DeviceTelemetries`
- `Devices` has many `DeviceCommands`
- `Devices` has many `DeviceLogs`

Constraints:

- `Devices.SerialNumber` is unique.
- Device type, device status, command type, command status, and log level are protected by PostgreSQL check constraints.
- Telemetry decimal values use `numeric(10,2)`.

## Seed Devices

The initial migration seeds these devices:

| Serial Number | Name | Type | Status | Firmware |
| --- | --- | --- | --- | --- |
| `ROBOT-ARM-001` | Alpha Robot Arm | `ROBOT_ARM` | `OFFLINE` | `1.0.0` |
| `LIQUID-HANDLER-001` | Liquid Handler Unit | `LIQUID_HANDLER` | `OFFLINE` | `1.0.0` |
| `IMAGER-001` | Imaging Station | `IMAGER` | `OFFLINE` | `1.0.0` |

## Run Locally

Start PostgreSQL locally with a database named `labfleet`, then run:

```powershell
dotnet restore
dotnet run --project src/LabFleet.Api
```

Swagger UI is available at:

```text
http://localhost:8080/swagger
```

Health endpoint:

```text
GET http://localhost:8080/health
```

Expected response:

```json
{
  "status": "healthy"
}
```

## Run With Docker

From the repository root:

```powershell
docker compose up
```

The compose stack starts:

- `api` on port `8080`
- `postgres` on port `5432`

Swagger UI:

```text
http://localhost:8080/swagger
```

Health endpoint:

```text
http://localhost:8080/health
```

If port `8080` is already used by another container or application, choose another host port while keeping the API container on port `8080`:

```powershell
$env:LABFLEET_API_PORT=8081
docker compose up --build
```

Then use:

```text
http://localhost:8081/swagger
http://localhost:8081/health
```

## Device Management API

The current API supports device creation and read-only lookup.

Endpoints:

- `POST /api/devices`: create a device.
- `GET /api/devices`: get all devices.
- `GET /api/devices?status=OFFLINE`: filter devices by status.
- `GET /api/devices?type=ROBOT_ARM`: filter devices by type.
- `GET /api/devices/{id}`: get one device by ID.
- `POST /api/devices/{id}/heartbeat`: record a device heartbeat.
- `POST /api/devices/{id}/telemetry`: submit device telemetry.
- `GET /api/devices/{id}/telemetry`: get device telemetry history.
- `POST /api/devices/{id}/commands`: create a command for a device.
- `GET /api/devices/{id}/commands`: get command history for a device.
- `POST /api/commands/{id}/ack`: acknowledge a command.
- `POST /api/commands/{id}/complete`: complete a command.
- `POST /api/commands/{id}/fail`: fail a command.
- `POST /api/devices/{id}/logs`: submit a device log.
- `GET /api/devices/{id}/logs`: get device logs.
- `GET /api/audit-events`: query audit events.

Allowed device types:

```text
ROBOT_ARM, LIQUID_HANDLER, IMAGER, INCUBATOR, SENSOR
```

New devices are created with:

- `Status = OFFLINE`
- `LastHeartbeatAt = null`
- `CreatedAt = UTC now`
- an `AuditEvent` with `EventType = DEVICE_CREATED`

Example create request:

```json
{
  "serialNumber": "ROBOT-ARM-002",
  "name": "Beta Robot Arm",
  "type": "ROBOT_ARM",
  "firmwareVersion": "1.0.0"
}
```

Example create response:

```json
{
  "id": "2768e020-b9a7-43ce-bdc5-873277adedea",
  "serialNumber": "ROBOT-ARM-002",
  "name": "Beta Robot Arm",
  "type": "ROBOT_ARM",
  "status": "OFFLINE",
  "firmwareVersion": "1.0.0",
  "lastHeartbeatAt": null,
  "createdAt": "2026-04-29T05:06:38.3269118Z"
}
```

Test with Swagger:

```text
http://localhost:8081/swagger
```

PowerShell curl examples:

```powershell
curl.exe http://localhost:8081/api/devices
curl.exe "http://localhost:8081/api/devices?status=OFFLINE"
curl.exe "http://localhost:8081/api/devices?type=ROBOT_ARM"
curl.exe -X POST http://localhost:8081/api/devices -H "Content-Type: application/json" -d "{\"serialNumber\":\"ROBOT-ARM-002\",\"name\":\"Beta Robot Arm\",\"type\":\"ROBOT_ARM\",\"firmwareVersion\":\"1.0.0\"}"
```

Git Bash curl examples:

```bash
curl http://localhost:8081/api/devices
curl "http://localhost:8081/api/devices?status=OFFLINE"
curl "http://localhost:8081/api/devices?type=ROBOT_ARM"
curl -X POST http://localhost:8081/api/devices \
  -H "Content-Type: application/json" \
  -d '{"serialNumber":"ROBOT-ARM-002","name":"Beta Robot Arm","type":"ROBOT_ARM","firmwareVersion":"1.0.0"}'
```

## Heartbeat And Offline Detection

Devices start as `OFFLINE`. A heartbeat records the current UTC time in `LastHeartbeatAt`.

Heartbeat behavior:

- `OFFLINE` devices become `ONLINE`.
- `MAINTENANCE` devices stay `MAINTENANCE`, but `LastHeartbeatAt` is still updated.
- When a device changes from `OFFLINE` to `ONLINE`, an audit event is created with `EventType = DEVICE_ONLINE`.

The `DeviceOfflineMonitorService` background worker checks every `10` seconds by default. Any `ONLINE` device whose `LastHeartbeatAt` is older than `30` seconds is marked `OFFLINE`, and an audit event is created with `EventType = DEVICE_OFFLINE`.

Send heartbeat:

```powershell
curl.exe -X POST http://localhost:8081/api/devices/{device-id}/heartbeat
```

## Telemetry

Telemetry records measurements reported by a device. Each telemetry submission is stored with a UTC `CreatedAt` timestamp.

Submit telemetry:

```http
POST /api/devices/{id}/telemetry
```

Example payload:

```json
{
  "temperature": 37.5,
  "motorSpeed": 1200,
  "voltage": 24.1,
  "errorCode": null
}
```

Validation:

- `temperature` must be between `-50` and `150`.
- `motorSpeed`, when provided, must be greater than or equal to `0`.
- `voltage`, when provided, must be greater than or equal to `0`.

When telemetry is submitted for an `OFFLINE` device, the device becomes `ONLINE` and `LastHeartbeatAt` is updated to UTC now.

If telemetry includes a non-empty `errorCode`, LabFleet creates an audit event:

```text
DEVICE_ERROR_REPORTED
```

Example audit message:

```text
Device ROBOT-ARM-001 reported error code MOTOR_OVERHEAT
```

Get telemetry history:

```http
GET /api/devices/{id}/telemetry?limit=20
```

History is returned newest first. The default limit is `50`, and the maximum limit is `200`.

PowerShell examples:

```powershell
$body = @{
  temperature = 37.5
  motorSpeed = 1200
  voltage = 24.1
  errorCode = $null
} | ConvertTo-Json -Compress

Invoke-RestMethod -Uri "http://localhost:8081/api/devices/33333333-3333-3333-3333-333333333333/telemetry" -Method Post -ContentType "application/json" -Body $body
curl.exe "http://localhost:8081/api/devices/33333333-3333-3333-3333-333333333333/telemetry?limit=20"
```

Git Bash examples:

```bash
curl -X POST http://localhost:8081/api/devices/33333333-3333-3333-3333-333333333333/telemetry \
  -H "Content-Type: application/json" \
  -d '{"temperature":37.5,"motorSpeed":1200,"voltage":24.1,"errorCode":null}'

curl "http://localhost:8081/api/devices/33333333-3333-3333-3333-333333333333/telemetry?limit=20"
```

## Remote Commands

Remote commands let an operator create work for a device, then let the device or a future simulator acknowledge, complete, or fail that work.

Allowed command types:

```text
RESTART, CALIBRATE, UPDATE_CONFIG, STOP, RUN_DIAGNOSTIC
```

Command statuses:

```text
PENDING, ACKED, COMPLETED, FAILED
```

Allowed transitions:

- `PENDING -> ACKED`
- `PENDING -> FAILED`
- `ACKED -> COMPLETED`
- `ACKED -> FAILED`

Invalid transitions return `400 Bad Request`, including `PENDING -> COMPLETED`, `COMPLETED -> anything`, and `FAILED -> anything`.

Create command:

```http
POST /api/devices/{id}/commands
```

Example payload:

```json
{
  "commandType": "CALIBRATE",
  "payload": "{\"speed\":1200,\"mode\":\"safe\"}"
}
```

Get device commands:

```http
GET /api/devices/{id}/commands?status=PENDING&limit=20
```

Lifecycle endpoints:

```http
POST /api/commands/{id}/ack
POST /api/commands/{id}/complete
POST /api/commands/{id}/fail
```

Fail payload:

```json
{
  "failureReason": "Motor calibration timeout"
}
```

Audit events are created for:

- `COMMAND_CREATED`
- `COMMAND_ACKED`
- `COMMAND_COMPLETED`
- `COMMAND_FAILED`

PowerShell example:

```powershell
$body = @{
  commandType = "CALIBRATE"
  payload = '{"speed":1200,"mode":"safe"}'
} | ConvertTo-Json -Compress

$command = Invoke-RestMethod -Uri "http://localhost:8080/api/devices/11111111-1111-1111-1111-111111111111/commands" -Method Post -ContentType "application/json" -Body $body
Invoke-RestMethod -Uri "http://localhost:8080/api/commands/$($command.id)/ack" -Method Post
Invoke-RestMethod -Uri "http://localhost:8080/api/commands/$($command.id)/complete" -Method Post
```

Git Bash example:

```bash
curl -X POST http://localhost:8080/api/devices/11111111-1111-1111-1111-111111111111/commands \
  -H "Content-Type: application/json" \
  -d '{"commandType":"CALIBRATE","payload":"{\"speed\":1200,\"mode\":\"safe\"}"}'
```

## Device Logs And Audit Trail

Device logs capture operational messages reported by lab devices. Logs are stored separately from audit events.

Allowed log levels:

```text
INFO, WARNING, ERROR
```

Submit a device log:

```http
POST /api/devices/{id}/logs
```

Example payload:

```json
{
  "level": "INFO",
  "message": "Motor initialized successfully"
}
```

Get device logs:

```http
GET /api/devices/{id}/logs?level=ERROR&limit=20
```

Logs are returned newest first. Default limit is `50`, and max limit is `200`.

Audit behavior:

- `INFO` logs create only a `DeviceLog`.
- `WARNING` logs create a `DeviceLog` and `DEVICE_WARNING_LOGGED`.
- `ERROR` logs create a `DeviceLog` and `DEVICE_ERROR_LOGGED`.

Example audit message:

```text
Device ROBOT-ARM-001 logged ERROR: Motor encoder failed
```

Audit trail query:

```http
GET /api/audit-events?eventType=COMMAND_FAILED&limit=20
GET /api/audit-events?entityType=Device&limit=20
GET /api/audit-events?entityId=11111111-1111-1111-1111-111111111111
```

Audit events are returned newest first. Default limit is `100`, and max limit is `500`.

Troubleshooting use case:

1. A device sends an `ERROR` log.
2. Operators query `GET /api/devices/{id}/logs?level=ERROR`.
3. Operators query `GET /api/audit-events?entityId={id}` to see the surrounding lifecycle events, such as heartbeats, offline transitions, command failures, and logged errors.

PowerShell examples:

```powershell
$infoLog = @{
  level = "INFO"
  message = "Motor initialized successfully"
} | ConvertTo-Json -Compress

Invoke-RestMethod -Uri "http://localhost:8080/api/devices/11111111-1111-1111-1111-111111111111/logs" -Method Post -ContentType "application/json" -Body $infoLog
curl.exe "http://localhost:8080/api/devices/11111111-1111-1111-1111-111111111111/logs?level=ERROR&limit=20"
curl.exe "http://localhost:8080/api/audit-events?eventType=DEVICE_ERROR_LOGGED&limit=20"
```

Git Bash examples:

```bash
curl -X POST http://localhost:8080/api/devices/11111111-1111-1111-1111-111111111111/logs \
  -H "Content-Type: application/json" \
  -d '{"level":"ERROR","message":"Motor encoder failed"}'

curl "http://localhost:8080/api/devices/11111111-1111-1111-1111-111111111111/logs?level=ERROR&limit=20"
curl "http://localhost:8080/api/audit-events?eventType=DEVICE_ERROR_LOGGED&limit=20"
```

## SignalR Realtime Updates

LabFleet exposes a SignalR hub for realtime fleet monitoring:

```text
http://localhost:8080/hubs/fleet
```

Connected clients receive these events:

- `DeviceStatusChanged`: emitted when a device becomes `ONLINE` from heartbeat/telemetry or `OFFLINE` from the background worker.
- `TelemetryReceived`: emitted when telemetry is submitted.
- `CommandStatusChanged`: emitted when a command is created, acknowledged, completed, or failed.
- `DeviceLogReceived`: emitted when a device log is submitted.

Payloads include the relevant IDs, serial number, status or measurement fields, and UTC timestamp.

Open the test client in a browser:

```text
tools/signalr-test-client.html
```

The test client connects to `http://localhost:8080/hubs/fleet` and prints incoming events to the page.

Demo flow:

1. Open `tools/signalr-test-client.html`.
2. Send a heartbeat.
3. Submit telemetry.
4. Create a command.
5. Acknowledge and complete the command.
6. Submit an error log.
7. Wait more than 30 seconds for the offline monitor.
8. Observe realtime events printed in the test client.

## Migrations

The API automatically applies pending migrations on startup in Development and Docker environments.

To add a future migration from the host:

```powershell
dotnet ef migrations add MigrationName --project src/LabFleet.Infrastructure --startup-project src/LabFleet.Api --output-dir Persistence/Migrations
```

If your host machine does not have the .NET 8 runtime installed, run EF tooling through Docker:

```powershell
docker run --rm -v "${PWD}:/work" -w /work mcr.microsoft.com/dotnet/sdk:8.0 sh -c "dotnet tool install --tool-path /tmp/tools dotnet-ef --version 8.0.0 && /tmp/tools/dotnet-ef migrations add MigrationName --project src/LabFleet.Infrastructure --startup-project src/LabFleet.Api --output-dir Persistence/Migrations"
```

To manually apply migrations:

```powershell
dotnet ef database update --project src/LabFleet.Infrastructure --startup-project src/LabFleet.Api
```

## Verify Database

List running services:

```powershell
docker compose ps
```

List database tables:

```powershell
docker exec labfleet-postgres psql -U labfleet -d labfleet -c "\dt"
```

Check applied migrations in PowerShell:

```powershell
"SELECT `"MigrationId`" FROM `"__EFMigrationsHistory`";" | docker exec -i labfleet-postgres psql -U labfleet -d labfleet
```

Check seed devices in PowerShell:

```powershell
"SELECT `"SerialNumber`", `"Name`", `"Type`", `"Status`", `"FirmwareVersion`" FROM `"Devices`" ORDER BY `"SerialNumber`";" | docker exec -i labfleet-postgres psql -U labfleet -d labfleet
```

Git Bash equivalents:

```bash
docker exec labfleet-postgres psql -U labfleet -d labfleet -c '\dt'
docker exec labfleet-postgres psql -U labfleet -d labfleet -c 'SELECT "MigrationId" FROM "__EFMigrationsHistory";'
docker exec labfleet-postgres psql -U labfleet -d labfleet -c 'SELECT "SerialNumber", "Name", "Type", "Status", "FirmwareVersion" FROM "Devices" ORDER BY "SerialNumber";'
```

## Reset Docker Database

This deletes the PostgreSQL volume and all local database data:

```powershell
docker compose down -v
docker compose up -d --build
```

If port `8080` is already used, run:

```powershell
$env:LABFLEET_API_PORT=8081
docker compose up -d --build
```

## Step 2 Verification

Use these commands after `docker compose up -d --build`:

```powershell
docker compose ps
docker compose logs api
curl.exe http://localhost:8081/health
curl.exe http://localhost:8081/swagger/v1/swagger.json
docker exec labfleet-postgres psql -U labfleet -d labfleet -c "\dt"
"SELECT `"MigrationId`" FROM `"__EFMigrationsHistory`";" | docker exec -i labfleet-postgres psql -U labfleet -d labfleet
"SELECT `"SerialNumber`", `"Name`", `"Type`", `"Status`", `"FirmwareVersion`" FROM `"Devices`" ORDER BY `"SerialNumber`";" | docker exec -i labfleet-postgres psql -U labfleet -d labfleet
```

## Step 3 Verification

The examples below assume the API is mapped to host port `8081`.

Start the stack:

```powershell
$env:LABFLEET_API_PORT=8081
docker compose up -d --build
```

Check Swagger and health:

```powershell
curl.exe http://localhost:8081/health
curl.exe http://localhost:8081/swagger/v1/swagger.json
```

Get all devices:

```powershell
curl.exe http://localhost:8081/api/devices
```

Create a device:

```powershell
curl.exe -X POST http://localhost:8081/api/devices -H "Content-Type: application/json" -d "{\"serialNumber\":\"ROBOT-ARM-002\",\"name\":\"Beta Robot Arm\",\"type\":\"ROBOT_ARM\",\"firmwareVersion\":\"1.0.0\"}"
```

Filter by status:

```powershell
curl.exe "http://localhost:8081/api/devices?status=OFFLINE"
```

Get by ID:

```powershell
curl.exe http://localhost:8081/api/devices/{device-id}
```

Confirm duplicate serial number returns `409 Conflict` by running the same create request again.

Check the audit event:

```powershell
"SELECT `"EventType`", `"EntityId`", `"Message`" FROM `"AuditEvents`" WHERE `"EventType`" = 'DEVICE_CREATED' ORDER BY `"CreatedAt`" DESC LIMIT 5;" | docker exec -i labfleet-postgres psql -U labfleet -d labfleet
```

Git Bash equivalents:

```bash
curl http://localhost:8081/api/devices
curl "http://localhost:8081/api/devices?status=OFFLINE"
curl -X POST http://localhost:8081/api/devices \
  -H "Content-Type: application/json" \
  -d '{"serialNumber":"ROBOT-ARM-002","name":"Beta Robot Arm","type":"ROBOT_ARM","firmwareVersion":"1.0.0"}'
docker exec labfleet-postgres psql -U labfleet -d labfleet -c 'SELECT "EventType", "EntityId", "Message" FROM "AuditEvents" WHERE "EventType" = '\''DEVICE_CREATED'\'' ORDER BY "CreatedAt" DESC LIMIT 5;'
```

## Step 4 Verification

The examples below assume the API is mapped to host port `8081`.

Start the stack:

```powershell
$env:LABFLEET_API_PORT=8081
docker compose up -d --build
```

Get devices:

```powershell
curl.exe http://localhost:8081/api/devices
```

Send heartbeat to a seed device:

```powershell
curl.exe -X POST http://localhost:8081/api/devices/11111111-1111-1111-1111-111111111111/heartbeat
```

Check status and `LastHeartbeatAt`:

```powershell
curl.exe http://localhost:8081/api/devices/11111111-1111-1111-1111-111111111111
```

Check heartbeat audit events:

```powershell
"SELECT `"EventType`", `"EntityId`", `"Message`" FROM `"AuditEvents`" WHERE `"EntityId`" = '11111111-1111-1111-1111-111111111111' ORDER BY `"CreatedAt`" DESC LIMIT 5;" | docker exec -i labfleet-postgres psql -U labfleet -d labfleet
```

Wait more than `30` seconds, then check status again. The background worker should mark the device back to `OFFLINE`.

```powershell
Start-Sleep -Seconds 42
curl.exe http://localhost:8081/api/devices/11111111-1111-1111-1111-111111111111
docker compose logs api --tail=80
```

To verify `MAINTENANCE` behavior manually:

```powershell
"UPDATE `"Devices`" SET `"Status`" = 'MAINTENANCE', `"LastHeartbeatAt`" = NULL WHERE `"Id`" = '22222222-2222-2222-2222-222222222222';" | docker exec -i labfleet-postgres psql -U labfleet -d labfleet
curl.exe -X POST http://localhost:8081/api/devices/22222222-2222-2222-2222-222222222222/heartbeat
curl.exe http://localhost:8081/api/devices/22222222-2222-2222-2222-222222222222
```

The response should still show `status` as `MAINTENANCE`.

## Step 5 Verification

The examples below assume the API is mapped to host port `8081`.

Start the stack:

```powershell
$env:LABFLEET_API_PORT=8081
docker compose up -d --build
```

Force a seed device offline for a clean telemetry test:

```powershell
"UPDATE `"Devices`" SET `"Status`" = 'OFFLINE', `"LastHeartbeatAt`" = NULL WHERE `"Id`" = '33333333-3333-3333-3333-333333333333';" | docker exec -i labfleet-postgres psql -U labfleet -d labfleet
```

Submit telemetry:

```powershell
$body = @{
  temperature = 37.5
  motorSpeed = 1200
  voltage = 24.1
  errorCode = $null
} | ConvertTo-Json -Compress

Invoke-RestMethod -Uri "http://localhost:8081/api/devices/33333333-3333-3333-3333-333333333333/telemetry" -Method Post -ContentType "application/json" -Body $body
```

Check that the device became `ONLINE`:

```powershell
curl.exe http://localhost:8081/api/devices/33333333-3333-3333-3333-333333333333
```

Get telemetry history:

```powershell
curl.exe "http://localhost:8081/api/devices/33333333-3333-3333-3333-333333333333/telemetry"
curl.exe "http://localhost:8081/api/devices/33333333-3333-3333-3333-333333333333/telemetry?limit=1"
```

Validate bad temperature handling:

```powershell
$badBody = @{
  temperature = 250
  motorSpeed = 1200
  voltage = 24.1
  errorCode = $null
} | ConvertTo-Json -Compress

Invoke-WebRequest -Uri "http://localhost:8081/api/devices/33333333-3333-3333-3333-333333333333/telemetry" -Method Post -ContentType "application/json" -Body $badBody
```

Submit telemetry with an error code:

```powershell
$errorBody = @{
  temperature = 88.2
  motorSpeed = 1350
  voltage = 24.4
  errorCode = "MOTOR_OVERHEAT"
} | ConvertTo-Json -Compress

Invoke-RestMethod -Uri "http://localhost:8081/api/devices/33333333-3333-3333-3333-333333333333/telemetry" -Method Post -ContentType "application/json" -Body $errorBody
```

Check the audit event:

```powershell
"SELECT `"EventType`", `"EntityId`", `"Message`" FROM `"AuditEvents`" WHERE `"EntityId`" = '33333333-3333-3333-3333-333333333333' ORDER BY `"CreatedAt`" DESC LIMIT 5;" | docker exec -i labfleet-postgres psql -U labfleet -d labfleet
```

## Step 6 Verification

The examples below assume the API is mapped to host port `8080`.

Start the stack:

```powershell
docker compose up -d --build
```

Create a command:

```powershell
$body = @{
  commandType = "CALIBRATE"
  payload = '{"speed":1200,"mode":"safe"}'
} | ConvertTo-Json -Compress

$command = Invoke-RestMethod -Uri "http://localhost:8080/api/devices/11111111-1111-1111-1111-111111111111/commands" -Method Post -ContentType "application/json" -Body $body
$command
```

Get commands for the device:

```powershell
curl.exe "http://localhost:8080/api/devices/11111111-1111-1111-1111-111111111111/commands?status=PENDING&limit=20"
```

Verify `PENDING -> COMPLETED` is rejected:

```powershell
Invoke-WebRequest -Uri "http://localhost:8080/api/commands/$($command.id)/complete" -Method Post
```

Acknowledge and complete:

```powershell
Invoke-RestMethod -Uri "http://localhost:8080/api/commands/$($command.id)/ack" -Method Post
Invoke-RestMethod -Uri "http://localhost:8080/api/commands/$($command.id)/complete" -Method Post
```

Verify completed commands cannot be failed:

```powershell
$failBody = @{
  failureReason = "Motor calibration timeout"
} | ConvertTo-Json -Compress

Invoke-WebRequest -Uri "http://localhost:8080/api/commands/$($command.id)/fail" -Method Post -ContentType "application/json" -Body $failBody
```

Create and fail a pending command:

```powershell
$pendingBody = @{
  commandType = "RUN_DIAGNOSTIC"
  payload = $null
} | ConvertTo-Json -Compress

$pendingCommand = Invoke-RestMethod -Uri "http://localhost:8080/api/devices/11111111-1111-1111-1111-111111111111/commands" -Method Post -ContentType "application/json" -Body $pendingBody
$failBody = @{
  failureReason = "Motor calibration timeout"
} | ConvertTo-Json -Compress

Invoke-RestMethod -Uri "http://localhost:8080/api/commands/$($pendingCommand.id)/fail" -Method Post -ContentType "application/json" -Body $failBody
```

Check command audit events:

```powershell
"SELECT `"EventType`", `"EntityId`", `"Message`" FROM `"AuditEvents`" WHERE `"EventType`" LIKE 'COMMAND_%' ORDER BY `"CreatedAt`" DESC LIMIT 10;" | docker exec -i labfleet-postgres psql -U labfleet -d labfleet
```

## Step 7 Verification

The examples below assume the API is mapped to host port `8080`.

Start the stack:

```powershell
docker compose up -d --build
```

Create an INFO log:

```powershell
$infoLog = @{
  level = "INFO"
  message = "Motor initialized successfully"
} | ConvertTo-Json -Compress

Invoke-RestMethod -Uri "http://localhost:8080/api/devices/11111111-1111-1111-1111-111111111111/logs" -Method Post -ContentType "application/json" -Body $infoLog
```

Create an ERROR log:

```powershell
$errorLog = @{
  level = "ERROR"
  message = "Motor encoder failed"
} | ConvertTo-Json -Compress

Invoke-RestMethod -Uri "http://localhost:8080/api/devices/11111111-1111-1111-1111-111111111111/logs" -Method Post -ContentType "application/json" -Body $errorLog
```

Get logs:

```powershell
curl.exe "http://localhost:8080/api/devices/11111111-1111-1111-1111-111111111111/logs?limit=10"
curl.exe "http://localhost:8080/api/devices/11111111-1111-1111-1111-111111111111/logs?level=ERROR&limit=20"
```

Get audit events:

```powershell
curl.exe "http://localhost:8080/api/audit-events?limit=10"
curl.exe "http://localhost:8080/api/audit-events?eventType=DEVICE_ERROR_LOGGED&limit=20"
curl.exe "http://localhost:8080/api/audit-events?entityType=Device&limit=20"
curl.exe "http://localhost:8080/api/audit-events?entityId=11111111-1111-1111-1111-111111111111&limit=20"
```

## Step 8 Verification

The examples below assume the API is mapped to host port `8080`.

Start the stack:

```powershell
docker compose up -d --build
```

Confirm Swagger and SignalR negotiate work:

```powershell
curl.exe http://localhost:8080/swagger/v1/swagger.json
Invoke-RestMethod -Uri "http://localhost:8080/hubs/fleet/negotiate?negotiateVersion=1" -Method Post
```

Open the test client:

```text
tools/signalr-test-client.html
```

Send heartbeat and expect `DeviceStatusChanged`:

```powershell
"UPDATE `"Devices`" SET `"Status`" = 'OFFLINE', `"LastHeartbeatAt`" = NULL WHERE `"Id`" = '11111111-1111-1111-1111-111111111111';" | docker exec -i labfleet-postgres psql -U labfleet -d labfleet
curl.exe -X POST http://localhost:8080/api/devices/11111111-1111-1111-1111-111111111111/heartbeat
```

Submit telemetry and expect `TelemetryReceived`:

```powershell
$telemetryBody = @{
  temperature = 38.1
  motorSpeed = 1210
  voltage = 24.2
  errorCode = $null
} | ConvertTo-Json -Compress

Invoke-RestMethod -Uri "http://localhost:8080/api/devices/11111111-1111-1111-1111-111111111111/telemetry" -Method Post -ContentType "application/json" -Body $telemetryBody
```

Create, ack, and complete a command. Expect `CommandStatusChanged` for each command state:

```powershell
$commandBody = @{
  commandType = "CALIBRATE"
  payload = '{"speed":1200,"mode":"safe"}'
} | ConvertTo-Json -Compress

$command = Invoke-RestMethod -Uri "http://localhost:8080/api/devices/11111111-1111-1111-1111-111111111111/commands" -Method Post -ContentType "application/json" -Body $commandBody
Invoke-RestMethod -Uri "http://localhost:8080/api/commands/$($command.id)/ack" -Method Post
Invoke-RestMethod -Uri "http://localhost:8080/api/commands/$($command.id)/complete" -Method Post
```

Submit an error log and expect `DeviceLogReceived`:

```powershell
$logBody = @{
  level = "ERROR"
  message = "Motor encoder failed"
} | ConvertTo-Json -Compress

Invoke-RestMethod -Uri "http://localhost:8080/api/devices/11111111-1111-1111-1111-111111111111/logs" -Method Post -ContentType "application/json" -Body $logBody
```

Wait more than 30 seconds and expect another `DeviceStatusChanged` with `status = OFFLINE` from the background worker.
