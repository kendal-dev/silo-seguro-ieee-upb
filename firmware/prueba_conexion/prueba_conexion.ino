// Silo Seguro · PRUEBA DE CONEXIÓN (solo el ESP32 + su cable USB, sin sensores ni protoboard)
// El ESP32 arma su propia red WiFi «SiloSeguro» y siempre queda en ws://192.168.4.1:81.
// Manda el mismo JSON que el firmware real, con datos simulados (el guion de 40 s del servidor falso).
// El LED azul de la placa (GPIO 2) muestra el ventilador: brilla según el duty. Así se VE en el hardware
// cuando el slider del Quest o del tablero manda una orden.
// Librería: WebSockets (Markus Sattler). Placa: «ESP32 Dev Module».
#include <WiFi.h>
#include <WebSocketsServer.h>

const char* AP_RED   = "SiloSeguro";
const char* AP_CLAVE = "silo2026";     // WPA2: 8 caracteres o más
#define PIN_LED 2                      // LED azul de la placa (en algunas placas no existe: mirar el Serial)

WebSocketsServer ws(81);
int duty = 0, dutyManual = 60, paso = 0;
bool manual = false;
unsigned long manualHasta = 0, ultimo = 0;

struct Escena { float abT, abHR, arT, arHR, afT, afHR; int puerta; const char* estado; int duty; };
// 20 pasos de 2 s = 40 s: bloqueado → ventilando → puerta → estable (lo mismo que tools/servidor_falso.py)
Escena guion[4] = {
  {22.0, 74, 23.0, 72, 26.0, 77, 0, "bloqueado", 0},
  {22.5, 72, 23.5, 70, 22.0, 50, 0, "ventilando", 80},
  {22.5, 70, 23.0, 69, 22.0, 50, 1, "puerta", 0},
  {21.8, 60, 22.4, 61, 22.0, 50, 0, "estable", 0},
};

void ponerLed(int pct) {
#if ESP_ARDUINO_VERSION_MAJOR >= 3
  ledcWrite(PIN_LED, pct * 255 / 100);
#else
  ledcWrite(0, pct * 255 / 100);
#endif
}

void alRecibir(uint8_t n, WStype_t tipo, uint8_t* datos, size_t largo) {
  if (tipo == WStype_CONNECTED)    { Serial.printf("✅ Se conectó el cliente %u (%s)\n", n, ws.remoteIP(n).toString().c_str()); return; }
  if (tipo == WStype_DISCONNECTED) { Serial.printf("Se desconectó el cliente %u\n", n); return; }
  if (tipo != WStype_TEXT) return;
  String m = String((char*)datos).substring(0, largo);
  if (m.indexOf("\"auto\"") >= 0) manual = false;
  else if (m.indexOf("\"manual\"") >= 0) {
    int p = m.indexOf("\"duty\"");
    dutyManual = p >= 0 ? constrain(m.substring(m.indexOf(':', p) + 1).toInt(), 0, 100) : 60;
    manual = true; manualHasta = millis() + 120000UL;
  }
  Serial.println("📥 Orden recibida: " + m);
}

void setup() {
  Serial.begin(115200);
#if ESP_ARDUINO_VERSION_MAJOR >= 3
  ledcAttach(PIN_LED, 5000, 8);
#else
  ledcSetup(0, 5000, 8); ledcAttachPin(PIN_LED, 0);
#endif
  WiFi.mode(WIFI_AP);
  WiFi.softAP(AP_RED, AP_CLAVE);
  ws.begin(); ws.onEvent(alRecibir);
  Serial.println();
  Serial.println("=== PRUEBA DE CONEXIÓN · Silo Seguro ===");
  Serial.printf("Red WiFi: %s · clave: %s\n", AP_RED, AP_CLAVE);
  Serial.println("Dirección: ws://" + WiFi.softAPIP().toString() + ":81");
}

void loop() {
  ws.loop();
  if (millis() - ultimo < 2000) return;
  ultimo = millis();
  if (manual && millis() > manualHasta) manual = false;
  Escena& e = guion[(paso++ / 5) % 4];
  duty = manual ? dutyManual : e.duty;
  ponerLed(duty);
  char j[320];
  snprintf(j, sizeof j,
    "{\"abajo\":{\"T\":%.1f,\"HR\":%.1f},\"arriba\":{\"T\":%.1f,\"HR\":%.1f},\"afuera\":{\"T\":%.1f,\"HR\":%.1f},"
    "\"ds\":[%.2f,%.2f,%.2f,%.2f],\"duty\":%d,\"puerta\":%d,\"estado\":\"%s\",\"modo\":\"%s\"}",
    e.abT, e.abHR, e.arT, e.arHR, e.afT, e.afHR,
    e.abT, e.abT + 0.3f, e.arT - 0.3f, e.arT,
    duty, e.puerta, manual ? "manual" : e.estado, manual ? "manual" : "auto");
  ws.broadcastTXT(j);
  Serial.printf("clientes: %d · %s\n", WiFi.softAPgetStationNum(), j);
}
