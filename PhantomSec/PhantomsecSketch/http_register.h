#ifndef HTTP_REGISTER_H
#define HTTP_REGISTER_H

#include <Arduino.h>
#include <WiFiS3.h>
#include <ArduinoJson.h>

String registerDevice(const char* deviceId, const String& ip) {
  WiFiClient client;
  const char* host = "192.168.1.5";   // your backend IP
  const int port = 5152;
  const char* path = "/api/auth/register";  // Example API route
  
  Serial.println("🌐 Connecting to backend for registration...");

  if (!client.connect(host, port)) {
    Serial.println("❌ Connection to backend failed.");
    return "";
  }

  // Create JSON body
  String jsonPayload = "{\"deviceId\":\"" + String(deviceId) + "\",\"ip\":\"" + ip + "\"}";

  // Send HTTP POST manually
  client.print(String("POST ") + path + " HTTP/1.1\r\n");
  client.print(String("Host: ") + host + "\r\n");
  client.println("Content-Type: application/json");
  client.print("Content-Length: ");
  client.println(jsonPayload.length());
  client.println("Connection: close");
  client.println();
  client.println(jsonPayload);

  unsigned long timeout = millis();
  while (client.available() == 0) {
    if (millis() - timeout > 5000) {
      Serial.println("⏰ Timeout waiting for response.");
      client.stop();
      return "";
    }
  }

  // Read response
  String response = "";
  while (client.available()) {
    response += client.readString();
  }

  client.stop();

  // Extract JSON part only (strip HTTP headers)
  int bodyStart = response.indexOf("\r\n\r\n");
  if (bodyStart > 0) {
    response = response.substring(bodyStart + 4);
  }

  Serial.println("📦 Backend response:");
  Serial.println(response);
  return response;
}

#endif
