/* ARTISTIC RATIONALE
 * Gesture resonance becomes a bounded breath of air and light. EOL1 commands
 * control only low-voltage DC loads through suitable drivers, not GPIO loads.
 * Target: Arduino Uno R3 / classic Nano ATmega328P, PWM D5 fan / D6 LED.
 * No ArduinoJson dependency. No physical operation has been validated yet.
 */
#include <Arduino.h>
#include <stdio.h>
#include <string.h>
const byte FAN_PIN=5, LIGHT_PIN=6;
char line[80];byte used=0;bool overflow=false,leased=false;
unsigned long updated=0,leaseMs=0;
void off(){analogWrite(FAN_PIN,0);analogWrite(LIGHT_PIN,0);leased=false;}
void command(){
 if(strcmp(line,"HELLO")==0){Serial.println(F("EOL1 READY"));return;}
 unsigned long seq;int fan,light,ttl;char extra;
 const int fields=sscanf(line,"EOL1 SET %lu %d %d %d %c",&seq,&fan,&light,&ttl,&extra);
 if(fields!=4||fan<0||fan>160||light<0||light>220||ttl<100||ttl>1800){off();Serial.println(F("EOL1 ERR"));return;}
 analogWrite(FAN_PIN,fan);analogWrite(LIGHT_PIN,light);updated=millis();leaseMs=(unsigned long)ttl;leased=true;
 Serial.print(F("EOL1 ACK "));Serial.print(seq);Serial.print(' ');Serial.print(fan);Serial.print(' ');Serial.println(light);
}
void setup(){pinMode(FAN_PIN,OUTPUT);pinMode(LIGHT_PIN,OUTPUT);off();Serial.begin(115200);Serial.println(F("EOL1 READY"));}
void loop(){
 if(leased&&(unsigned long)(millis()-updated)>leaseMs)off();
 while(Serial.available()){
  const char c=(char)Serial.read();
  if(c=='\n'){if(overflow){off();Serial.println(F("EOL1 ERR"));}else{line[used]='\0';command();}used=0;overflow=false;}
  else if(c!='\r'){if(used<sizeof(line)-1&&!overflow)line[used++]=c;else overflow=true;}
 }
}
