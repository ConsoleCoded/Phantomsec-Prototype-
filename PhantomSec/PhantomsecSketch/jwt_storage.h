#ifndef JWT_STORAGE_H
#define JWT_STORAGE_H

#include <EEPROM.h>
#include <Arduino.h>

#define JWT_ADDR 0
#define IP_ADDR 128
#define MAX_JWT_LENGTH 128
#define MAX_IP_LENGTH 32

// Store JWT
void storeJWT(const String& jwt) {
  for (int i = 0; i < MAX_JWT_LENGTH; i++) {
    if (i < jwt.length())
      EEPROM.write(JWT_ADDR + i, jwt[i]);
    else
      EEPROM.write(JWT_ADDR + i, 0);
  }
}

// Retrieve JWT
String readJWT() {
  String jwt;
  for (int i = 0; i < MAX_JWT_LENGTH; i++) {
    char c = EEPROM.read(JWT_ADDR + i);
    if (c == 0) break;
    jwt += c;
  }
  return jwt;
}

// Store IP
void storeIP(const String& ip) {
  for (int i = 0; i < MAX_IP_LENGTH; i++) {
    if (i < ip.length())
      EEPROM.write(IP_ADDR + i, ip[i]);
    else
      EEPROM.write(IP_ADDR + i, 0);
  }
}

// Retrieve IP
String readIP() {
  String ip;
  for (int i = 0; i < MAX_IP_LENGTH; i++) {
    char c = EEPROM.read(IP_ADDR + i);
    if (c == 0) break;
    ip += c;
  }
  return ip;
}

#endif
