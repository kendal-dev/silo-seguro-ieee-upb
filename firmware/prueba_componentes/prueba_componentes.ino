// Prueba de los componentes nuevos (sáb 05/12, en el evento). NO es el firmware del silo: después se vuelve a cargar silo_seguro.
// Cada 8 s repite: busca la LCD por I2C (D32/D33 y también D21/D22), mueve el servo (D13), pasa el RGB (D25/26/27)
// y hace sonar el buzzer pasivo (D14). Todo se informa por el Monitor Serie a 115200.
#include <Wire.h>

#define PIN_SDA   32
#define PIN_SCL   33
#define PIN_SERVO 13
#define PIN_R     25
#define PIN_G     26
#define PIN_B     27
#define PIN_BUZ   14

int buscarI2C(int sda, int scl) {
  Wire.end();
  Wire.begin(sda, scl, 100000);
  Wire.setTimeOut(10);
  int hallados = 0;
  for (uint8_t d = 0x08; d < 0x78; d++) {
    Wire.beginTransmission(d);
    if (Wire.endTransmission() == 0) { Serial.printf("  I2C: algo contesta en 0x%02X (SDA=D%d SCL=D%d)\n", d, sda, scl); hallados++; }
  }
  if (!hallados) Serial.printf("  I2C: nada en SDA=D%d SCL=D%d\n", sda, scl);
  Wire.end();
  return hallados;
}

void servoA(int grados) {   // pulso de 0,5 a 2,4 ms cada 20 ms, a 50 Hz con 14 bits
  uint32_t us = 500 + (uint32_t)grados * 1900 / 180;
  ledcWrite(PIN_SERVO, us * 16384 / 20000);
}

void setup() {
  Serial.begin(115200);
  delay(500);
  Serial.println("\n=== PRUEBA DE COMPONENTES ===");
  ledcAttach(PIN_SERVO, 50, 14);
  ledcAttach(PIN_R, 5000, 8); ledcAttach(PIN_G, 5000, 8); ledcAttach(PIN_B, 5000, 8);
  ledcAttach(PIN_BUZ, 1000, 8);
}

void loop() {
  Serial.println("--- LCD ---");
  int a = buscarI2C(PIN_SDA, PIN_SCL);
  int b = buscarI2C(PIN_SCL, PIN_SDA);   // por si SDA y SCL quedaron cruzados
  int c = buscarI2C(21, 22);             // por si se enchufó en los pines I2C de fábrica
  if (!a && !b && !c) Serial.println("  => la LCD no contesta en ningun lado: revisar cables de datos");
  else if (!a && b) Serial.println("  => contesta con SDA y SCL CRUZADOS: intercambiar los dos cables");

  Serial.println("--- SERVO (D13): 0 -> 90 -> 180 -> 0 ---");
  servoA(0); delay(600); servoA(90); delay(600); servoA(180); delay(600); servoA(0); delay(600);

  Serial.println("--- RGB: rojo, verde, azul ---");
  int col[3][3] = {{255, 0, 0}, {0, 255, 0}, {0, 0, 255}};
  for (auto &k : col) { ledcWrite(PIN_R, k[0]); ledcWrite(PIN_G, k[1]); ledcWrite(PIN_B, k[2]); delay(500); }
  ledcWrite(PIN_R, 0); ledcWrite(PIN_G, 0); ledcWrite(PIN_B, 0);

  Serial.println("--- BUZZER (D14): 3 tonos ---");
  int tonos[3] = {523, 659, 784};
  for (int f : tonos) { ledcWriteTone(PIN_BUZ, f); delay(250); }
  ledcWriteTone(PIN_BUZ, 0);

  Serial.println("(repite en 4 s)\n");
  delay(4000);
}
