// Prueba de un DHT22 en crudo: imprime lo que lee, nan incluido (el firmware completo lo esconde).
// Cableado: + a 3V3 · - a GND · datos a D4 (con 10 kΩ de datos a 3V3 si el sensor no trae la plaquita).
// Pasa si: T y HR cambian (no 22,0/72,0) y la HR sube al echarle el aliento. Si sale nan: revisar cables.
#include <DHT.h>
DHT d(4, DHT22);   // si es AM2301: DHT21 · si es DHT11: DHT11
void setup() { Serial.begin(115200); d.begin(); Serial.println("DHT crudo en D4"); }
void loop() {
  float t = d.readTemperature(), h = d.readHumidity();
  Serial.print("T = "); Serial.print(t); Serial.print(" °C · HR = "); Serial.print(h); Serial.println(" %");
  delay(2000);
}
