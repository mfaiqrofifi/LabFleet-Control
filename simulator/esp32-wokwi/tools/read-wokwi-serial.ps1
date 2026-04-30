param(
    [int]$Seconds = 30,
    [int]$Port = 4000,
    [int]$Baud = 115200,
    [int]$ConnectWaitSeconds = 45
)

$ErrorActionPreference = "Stop"

$python = Join-Path $env:USERPROFILE ".platformio\penv\Scripts\python.exe"
if (-not (Test-Path $python)) {
    $python = "python"
}

$script = @'
import serial
import sys
import time

seconds = int(sys.argv[1])
port = int(sys.argv[2])
baud = int(sys.argv[3])
url = 'rfc2217://localhost:' + str(port)

print('Connecting to Wokwi serial: ' + url + ' baud=' + str(baud), flush=True)
connect_deadline = time.time() + int(sys.argv[4])
last_error = None
ser = None

while time.time() < connect_deadline:
    try:
        ser = serial.serial_for_url(url, baudrate=baud, timeout=0.2)
        break
    except Exception as exc:
        last_error = exc
        print('Waiting for Wokwi serial on localhost:' + str(port) + ' ...', flush=True)
        time.sleep(1)

if ser is None:
    print('FAILED: cannot connect to Wokwi serial on localhost:' + str(port), flush=True)
    print('Reason: ' + str(last_error), flush=True)
    print('Make sure Wokwi simulator is running. The big green play button means it is still stopped.', flush=True)
    raise SystemExit(1)

deadline = time.time() + seconds
print('Connected. Waiting for serial logs...', flush=True)

while time.time() < deadline:
    waiting = ser.in_waiting
    data = ser.read(waiting if waiting else 1)
    if data:
        print(data.decode(errors='replace'), end='', flush=True)

ser.close()
print('Done reading Wokwi serial.', flush=True)
'@

$arguments = @("-c", $script, $Seconds, $Port, $Baud, $ConnectWaitSeconds)
& $python @arguments
