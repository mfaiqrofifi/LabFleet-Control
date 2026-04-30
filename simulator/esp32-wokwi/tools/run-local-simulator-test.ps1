param(
    [string]$ApiBaseUrl = "http://localhost:8080",
    [string]$DeviceId = "11111111-1111-1111-1111-111111111111",
    [int]$Cycles = 4
)

$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.Net.Http

function Invoke-JsonPost {
    param(
        [string]$Url,
        [string]$Body
    )

    $client = [System.Net.Http.HttpClient]::new()

    try {
        $content = [System.Net.Http.StringContent]::new($Body, [System.Text.Encoding]::UTF8, "application/json")
        $response = $client.PostAsync($Url, $content).GetAwaiter().GetResult()
        $responseBody = $response.Content.ReadAsStringAsync().GetAwaiter().GetResult()

        Write-Host "HTTP response code: $([int]$response.StatusCode)"
        Write-Host "Response body: $responseBody"

        if (-not $response.IsSuccessStatusCode) {
            throw "POST failed: $Url"
        }

        return $responseBody
    }
    finally {
        $client.Dispose()
    }
}

Write-Host ""
Write-Host "LabFleet ESP32 terminal simulator booting..."
Write-Host "API base URL: $ApiBaseUrl"
Write-Host "Device ID: $DeviceId"
Write-Host "WiFi connected"
Write-Host ""

$lastHeartbeat = [datetime]::MinValue

for ($cycle = 1; $cycle -le $Cycles; $cycle++) {
    $temperature = Get-Random -Minimum 30 -Maximum 91
    $motorSpeed = Get-Random -Minimum 800 -Maximum 1801
    $voltage = [math]::Round(24 + ((Get-Random -Minimum -20 -Maximum 21) / 100), 2)

    $telemetry = [ordered]@{
        temperature = $temperature
        motorSpeed = $motorSpeed
        voltage = $voltage
    }

    if ($temperature -gt 80) {
        $telemetry.errorCode = "MOTOR_OVERHEAT"
    }

    $telemetryBody = $telemetry | ConvertTo-Json -Compress
    $telemetryUrl = "$ApiBaseUrl/api/devices/$DeviceId/telemetry"

    Write-Host "POST telemetry => $telemetryUrl"
    Write-Host "Telemetry body: $telemetryBody"
    Invoke-JsonPost -Url $telemetryUrl -Body $telemetryBody | Out-Null
    Write-Host "telemetry sent"
    Write-Host ""

    if (((Get-Date) - $lastHeartbeat).TotalSeconds -ge 10 -or $lastHeartbeat -eq [datetime]::MinValue) {
        $heartbeatUrl = "$ApiBaseUrl/api/devices/$DeviceId/heartbeat"
        Write-Host "POST heartbeat => $heartbeatUrl"
        Invoke-JsonPost -Url $heartbeatUrl -Body "{}" | Out-Null
        Write-Host "heartbeat sent"
        Write-Host ""
        $lastHeartbeat = Get-Date
    }

    if ($cycle -lt $Cycles) {
        Start-Sleep -Seconds 5
    }
}

Write-Host "Verification: latest device status"
Invoke-RestMethod "$ApiBaseUrl/api/devices/$DeviceId" | ConvertTo-Json -Compress
Write-Host ""

Write-Host "Verification: latest telemetry"
Invoke-RestMethod "$ApiBaseUrl/api/devices/$DeviceId/telemetry?limit=3" | ConvertTo-Json -Compress
Write-Host ""
