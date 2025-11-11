#include <WiFi.h>
#include <MQTT.h>

// Replace with your network credentials
const char* ssid     = "HUAWEI-2.4G-vZ8c";
const char* password = "Sanno@2008";

// MQTT Broker settings
const char* mqtt_server = "192.168.100.47"; // Replace with your backend IP
const int mqtt_port = 1883;                // No TLS
const char* deviceID = "UNOR4WIFI";        // Device ID / MQTT username
String jwtToken = "123456";        // JWT token issued by server

WiFiClient net;
MQTTClient mqttClient(256);

void connectWiFi() {
  Serial.print("Connecting to WiFi");
  WiFi.begin(ssid, password);
  while (WiFi.status() != WL_CONNECTED) {
    delay(500);
    Serial.print(".");
  }
  Serial.println("\nWiFi connected!");
  Serial.print("IP Address: ");
  Serial.println(WiFi.localIP());
}

void connectMQTT() {
  Serial.print("Connecting to MQTT broker...");
  while (!mqttClient.connect(deviceID, deviceID, jwtToken.c_str())) {
    Serial.print("✗");
    delay(2000);
  }
  Serial.println("\n✅ MQTT connected!");
  
  // Subscribe to topics
  mqttClient.subscribe("phantomsec/devices/" + String(deviceID) + "/#");
}

void setup() {
  Serial.begin(115200);
  delay(1000);
  
  connectWiFi();
  
  mqttClient.begin(mqtt_server, mqtt_port, net);
  connectMQTT();
}

void loop() {
  mqttClient.loop();
  
  // Reconnect if disconnected
  if (!mqttClient.connected()) {
    connectMQTT();
  }
  
  // Example: Publish heartbeat
  static unsigned long lastMillis = 0;
  if (millis() - lastMillis > 10000) {
    lastMillis = millis();
    String payload = "{\"status\":\"alive\"}";
    mqttClient.publish("phantomsec/devices/" + String(deviceID) + "/status", payload);
    Serial.println("📡 Heartbeat sent");
  }
}
