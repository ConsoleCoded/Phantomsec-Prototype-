#ifndef MQTT_CLIENT_H
#define MQTT_CLIENT_H

#include <ArduinoMqttClient.h>
#include <WiFiS3.h>

extern WiFiClient wifiClient;
extern MqttClient mqttClient;

void connectMQTT(const String& jwt) {
  const char* broker = "192.168.100.47";  // Replace with your PC's IP address
  int port = 8883;  // Non-TLS port
  
  Serial.print("Connecting to MQTT broker at ");
  Serial.print(broker);
  Serial.print(":");
  Serial.println(port);
  
  // Updated credentials to match your mosquitto_sub test
  mqttClient.setUsernamePassword("UNOR4WIFI", "123456");
  
  Serial.println("Attempting connection...");
  if (!mqttClient.connect(broker, port)) {
    Serial.print("✗ MQTT connection failed! Error code: ");
    Serial.println(mqttClient.connectError());
    return;
  }
  
  Serial.println("✓ Connected to MQTT broker!");
  
  // Subscribe to test topic
  mqttClient.subscribe("test/topic");
  Serial.println("✓ Subscribed to test/topic");
}

#endif