#include <Arduino.h>
#include <HTTPClient.h>
#include <WiFi.h>

const char *WIFI_SSID = "Wokwi-GUEST";
const char *WIFI_PASSWORD = "";

const char *API_BASE_URL = "http://host.wokwi.internal:8080";
const char *DEVICE_ID = "11111111-1111-1111-1111-111111111111";

const unsigned long HEARTBEAT_INTERVAL_MS = 10000;
const unsigned long TELEMETRY_INTERVAL_MS = 5000;

unsigned long lastHeartbeatMs = 0;
unsigned long lastTelemetryMs = 0;

void connectToWiFi() {
  Serial.println("Connecting to WiFi...");
  WiFi.begin(WIFI_SSID, WIFI_PASSWORD);

  int attempt = 0;
  while (WiFi.status() != WL_CONNECTED) {
    delay(500);
    attempt++;
    Serial.print("WiFi status: ");
    Serial.print(WiFi.status());
    Serial.print(" attempt: ");
    Serial.println(attempt);

    if (attempt >= 60) {
      Serial.println("WiFi still not connected, restarting WiFi connection...");
      WiFi.disconnect();
      delay(500);
      WiFi.begin(WIFI_SSID, WIFI_PASSWORD);
      attempt = 0;
    }
  }

  Serial.print("WiFi connected, IP address: ");
  Serial.println(WiFi.localIP());
}

int postJson(const String &url, const String &body) {
  HTTPClient http;
  http.begin(url);
  http.addHeader("Content-Type", "application/json");

  int responseCode = http.POST(body);
  String responseBody = http.getString();

  Serial.print("HTTP response code: ");
  Serial.println(responseCode);
  Serial.print("Response body: ");
  Serial.println(responseBody);

  http.end();
  return responseCode;
}

void sendHeartbeat() {
  String url = String(API_BASE_URL) + "/api/devices/" + DEVICE_ID + "/heartbeat";
  String body = "{}";

  Serial.print("POST heartbeat => ");
  Serial.println(url);
  int responseCode = postJson(url, body);
  Serial.print("POST heartbeat => ");
  Serial.println(responseCode);
  Serial.println("heartbeat sent");
}

void sendTelemetry() {
  int temperature = random(30, 91);
  int motorSpeed = random(800, 1801);
  float voltage = 24.0 + (random(-20, 21) / 100.0);

  String body = "{";
  body += "\"temperature\":";
  body += temperature;
  body += ",\"motorSpeed\":";
  body += motorSpeed;
  body += ",\"voltage\":";
  body += String(voltage, 2);

  if (temperature > 80) {
    body += ",\"errorCode\":\"MOTOR_OVERHEAT\"";
  }

  body += "}";

  String url = String(API_BASE_URL) + "/api/devices/" + DEVICE_ID + "/telemetry";

  Serial.print("POST telemetry => ");
  Serial.println(url);
  Serial.print("Telemetry body: ");
  Serial.println(body);
  int responseCode = postJson(url, body);
  Serial.print("POST telemetry => ");
  Serial.println(responseCode);
  Serial.println("telemetry sent");
}

void setup() {
  Serial.begin(115200);
  delay(1000);

  Serial.println();
  Serial.println("LabFleet ESP32 simulator booting...");
  Serial.print("API base URL: ");
  Serial.println(API_BASE_URL);
  Serial.print("Device ID: ");
  Serial.println(DEVICE_ID);
  Serial.flush();

  randomSeed(esp_random());
  connectToWiFi();
}

void loop() {
  if (WiFi.status() != WL_CONNECTED) {
    Serial.println("WiFi disconnected, reconnecting...");
    connectToWiFi();
  }

  unsigned long now = millis();

  if (now - lastTelemetryMs >= TELEMETRY_INTERVAL_MS) {
    sendTelemetry();
    lastTelemetryMs = now;
  }

  if (now - lastHeartbeatMs >= HEARTBEAT_INTERVAL_MS) {
    sendHeartbeat();
    lastHeartbeatMs = now;
  }

  delay(100);
}
