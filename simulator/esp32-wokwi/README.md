# LabFleet Control ESP32 Wokwi Simulator

Local ESP32 simulator for LabFleet Control. It connects to the backend API running on the developer machine through Wokwi's host bridge at `http://host.wokwi.internal:8080`.

## High-Level Architecture

```mermaid
flowchart LR
    subgraph DeveloperMachine["Developer Machine"]
        Browser["SignalR Test Client<br/>tools/signalr-test-client.html"]
        Api["LabFleet API<br/>http://localhost:8080"]
        Db["PostgreSQL<br/>labfleet database"]
    end

    subgraph Wokwi["Wokwi Simulator"]
        Esp32["ESP32 Firmware<br/>src/main.cpp"]
        Serial["Serial Logs<br/>Wokwi Terminal / RFC2217 :4000"]
    end

    Esp32 -->|"POST /api/devices/{id}/heartbeat<br/>via host.wokwi.internal:8080"| Api
    Esp32 -->|"POST /api/devices/{id}/telemetry<br/>via host.wokwi.internal:8080"| Api
    Esp32 --> Serial
    Api --> Db
    Api -->|"DeviceStatusChanged<br/>TelemetryReceived"| Browser
```

## Simulation Proof

Wokwi simulator running with the forwarded serial reader attached:

![Wokwi simulator serial proof](../../asset/Screenshot%202026-04-30%20122716.png)

SignalR monitor receiving simulator telemetry and device status updates:

![SignalR telemetry proof](../../asset/Screenshot%202026-04-30%20124353.png)

## Setup

Install VS Code extensions:

- Wokwi Simulator
- PlatformIO

## Run Backend

Run the API locally:

```sh
dotnet run
```

Or:

```sh
docker compose up
```

The backend should be available at:

```text
http://localhost:8080
```

## Run Simulator

```sh
cd simulator/esp32-wokwi
pio run
```

Then start the simulator:

```text
Wokwi: Start Simulator
```

Click the green play button in the Wokwi simulator tab. When the simulator is running, the green play button changes to stop/pause controls and the timer starts counting.

## Configuration

Set `DEVICE_ID` in `src/main.cpp` before running:

```cpp
const char *DEVICE_ID = "11111111-1111-1111-1111-111111111111";
```

The backend route requires a GUID device ID. Seed devices include:

- `11111111-1111-1111-1111-111111111111` - Alpha Robot Arm
- `22222222-2222-2222-2222-222222222222` - Liquid Handler Unit
- `33333333-3333-3333-3333-333333333333` - Imaging Station

The simulator uses:

```cpp
const char *API_BASE_URL = "http://host.wokwi.internal:8080";
```

## SignalR Monitor

Open this file in a browser while the backend is running:

```text
tools/signalr-test-client.html
```

It connects to:

```text
http://localhost:8080/hubs/fleet
```

You should see `DeviceStatusChanged` when heartbeat brings an offline device online, and `TelemetryReceived` when telemetry is posted.

## Serial Logs

The built-in `Wokwi Terminal` should show `Serial.println` output while the simulator is running.

If the built-in terminal stays empty, connect to the forwarded Wokwi serial port:

```text
rfc2217://localhost:4000
baud: 115200
```

In VS Code, install the Microsoft `Serial Monitor` extension, select TCP mode, use `localhost`, port `4000`, and baud `115200`.

You can also read the forwarded serial logs from PowerShell:

```powershell
powershell -ExecutionPolicy Bypass -File .\tools\read-wokwi-serial.ps1 -Seconds 30
```

If this says `connection refused`, the Wokwi simulator is not running yet. Click the green play button in the Wokwi tab first.

## Local Terminal Proof Test

To prove the backend accepts the same heartbeat and telemetry traffic, run:

```powershell
powershell -ExecutionPolicy Bypass -File .\tools\run-local-simulator-test.ps1 -Cycles 3
```

This prints each POST URL, JSON body, HTTP response code, response body, latest device status, and latest telemetry. It uses `http://localhost:8080` because it runs outside Wokwi.

## Behavior

- Connects to WiFi using `Wokwi-GUEST`
- Sends `POST /api/devices/{deviceId}/heartbeat` every 10 seconds
- Sends `POST /api/devices/{deviceId}/telemetry` every 5 seconds
- Generates telemetry:
  - `temperature`: random value between 30 and 90
  - `motorSpeed`: random value between 800 and 1800
  - `voltage`: around 24
  - `errorCode`: `MOTOR_OVERHEAT` when temperature is greater than 80

## Verification

1. Run backend locally

2. Run simulator

3. Confirm Serial shows:

```text
WiFi connected
POST heartbeat => 200
POST telemetry => 200
```

4. Call:

```text
GET http://localhost:8080/api/devices
```

Device status should be `ONLINE`.

5. Call:

```text
GET http://localhost:8080/api/devices/{deviceId}/telemetry
```

Telemetry data should exist.

6. Stop simulator

7. Wait 30 seconds

8. Call devices again

Device should be `OFFLINE`.

## Self-Test Checklist

- [ ] WiFi connects successfully
- [ ] heartbeat interval ~10s
- [ ] telemetry interval ~5s
- [ ] temperature randomization works
- [ ] errorCode triggered when temperature >80
- [ ] API returns HTTP 200
- [ ] device becomes ONLINE
- [ ] device becomes OFFLINE after stopping simulator
