// Silo Seguro · firmware del ESP32 (Nivel 1: decide solo, con o sin WiFi)
// Sensores: 3 DHT22 (abajo, arriba, afuera) + hasta 4 DS18B20 en un cable · ventilador por PWM · puerta (lectura).
// Manda un JSON cada 2 s por WebSocket (puerto 81) y por el Serial. Recibe {"cmd":"manual","duty":60} y {"cmd":"auto"}.
// Librerías: DHT sensor library (Adafruit) + Adafruit Unified Sensor · WebSockets (Markus Sattler) · OneWire · DallasTemperature
//
// 🆕 04/12 (noche) · PIEZAS NUEVAS, TODAS OPCIONALES: si no están conectadas, la placa hace EXACTAMENTE lo de antes.
//   Lado de ARRIBA de la placa (VIN, GND, D13, D12, D14, D27, D26, D25, D33, D32, D35, D34, VN, VP, EN):
//   · LED RGB cátodo común (pata larga = GND), 220 Ω en cada color: R = D25 · G = D26 · B = D27
//       muestra el estado respirando (verde estable · ámbar ventilando · rojo bloqueado/puerta/sonda · cian manual)
//       y destella AZUL 200 ms cada vez que llega una orden (el visor o el tablero «hablaron»).
//   · Buzzer PASIVO (hace tonos): D14 · el buzzer activo de D22 sigue igual.
//   · Perilla 10 k: extremos a 3V3 y GND, centro a D34 · regula el brillo del RGB. Sin perilla: brillo fijo 80 %.
//       Truco: un cable de D34 a 3V3 = brillo máximo fijo.
//   · Servo SG90 = COMPUERTA: señal D13 (⚠ NO D18: D18 es el cable de las DS18B20), rojo a VIN, marrón a GND.
//       0° cerrada · 90° abierta. Arranca recién a los 3 s (después de la WiFi) y suelta los pulsos 1 s después de
//       llegar: menos consumo. Si el ESP32 se reinicia al moverse: capacitor 470 µF entre VIN y GND, o servo a otra fuente
//       de 5 V con la GND unida.
//   · LCD 16x2 con módulo I2C (PCF8574, 0x27 o 0x3F): SDA = D32 · SCL = D33 · VCC a VIN · GND. Driver propio, sin librería.
//   · DHT11 de repuesto: en el lugar del DHT22 de AFUERA (D17). Si el DHT22 falla 3 veces seguidas, prueba leerlo como DHT11.
//   Órdenes nuevas: {"cmd":"rgb","r":0-255,"g":0-255,"b":0-255} · {"cmd":"tono","hz":100-4000,"ms":20-2000} · {"cmd":"servo","ang":0-180}
//   Campos nuevos al final del JSON: "perilla","hayPerilla","compuerta","af11","rgb":[r,g,b],"lcd"
// 🆕 05/12 · PERSONA DENTRO (visión por computadora, herramientas/vision_persona.py): {"cmd":"persona","on":1|0}.
//   on:1 → estado "persona" durante 8 s (cada orden lo renueva; si la cámara deja de avisar, se suelta sola).
//   on:0 → se suelta ya. Ventilador en 0, LED rojo, pitido largo al entrar. Prioridad: puerta → persona → sonda → manual → regla.
//   Regla del producto: la IA puede FRENAR el ventilador, nunca prenderlo. Campo nuevo al final del JSON: "persona":0|1
// 🆕 05/12 15:30 · LLEGAN LOS 2 DHT22 (arriba D16 y afuera D17, cada uno con su 10 kΩ de DATA a 3V3).
//   Antes, un DHT22 que no estaba (o que se soltaba) dejaba su ÚLTIMO valor para siempre: arriba mandaba el relleno
//   23,0 °C / 70 % como si fuera real y la regla lo usaba (arriba − abajo > 4 °C). Ahora cada DHT22 tiene hora de su
//   última lectura buena: si pasan 30 s sin una, queda «sin dato» y la regla no lo usa.
//   · Sin ABAJO la regla no ventila sola (no sabe cómo está el grano). Sin ARRIBA decide solo con la humedad de abajo.
//   · Afuera ya lo hacía (afFuente): cuando el DHT22 de afuera lee, manda el sensor y el clima queda de respaldo.
//   Campos nuevos al final del JSON: "abOk":0|1,"arOk":0|1 (1 = lectura buena en los últimos 30 s).
// 🆕 05/12 16:30 · PRUEBA DE LA PANTALLA: {"cmd":"lcd","txt":"HOLA IEEE"} → fila 2 de la pantalla durante 6 s.
#include <WiFi.h>
#include <Wire.h>
#include <WebSocketsServer.h>
#include <DHT.h>
#include <OneWire.h>
#include <DallasTemperature.h>
#include <math.h>

// ---- red propia: el ESP32 SIEMPRE arma la WiFi «SiloSeguro» y queda en ws://192.168.4.1:81 (dirección fija:
//      el Quest y el tablero no necesitan buscar la IP). Además intenta unirse a RED (opcional; vacío = no intenta).
//      En Wokwi: RED = "Wokwi-GUEST" sin clave. En el evento puede quedar vacío.
const char* AP_RED   = "SiloSeguro";
// 🆕 06/12 05:25: el repo es público y la clave de siempre está publicada: cualquiera en la sala podía entrar a la WiFi
//    y mandar órdenes. La clave del evento vive en clave_wifi.h (en esta carpeta, FUERA de Git, solo en la laptop de
//    Daniel). Sin ese archivo compila igual con la vieja.
#if __has_include("clave_wifi.h")
#include "clave_wifi.h"
const char* AP_CLAVE = AP_CLAVE_LOCAL;
#else
const char* AP_CLAVE = "silo2026";
#endif
const char* RED   = "";   // vacío en la placa real (con una red inexistente esperaba 10 s y reintentaba cada 15 s). En Wokwi: "Wokwi-GUEST"
const char* CLAVE = "";

// ---- pines (traspaso §9 bis)
#define PIN_DHT_AB 4
#define PIN_DHT_AR 16
#define PIN_DHT_AF 17
#define PIN_DS     5    // 🔧 06/12 07:15: D18 pasa al ventilador (el LED de D5 no prendía); las DS18B20 no están conectadas
// 🔧 04/12: todo pasó al MISMO LADO de la placa (3V3 … D23), porque el ESP32 tapa la otra fila de la protoboard 830.
//    Antes: FAN 25 · PUERTA 34 (analógica) · LED verde 26 · rojo 32 · buzzer 33.
#define PIN_FAN    18   // 🔧 06/12 07:15 (Daniel): antes D5 · PWM 25 kHz (220 Ω a la base del TIP31C · 10 kΩ de B a GND · C al negro del ventilador)
#define PIN_PUERTA 23   // DIGITAL: 12 V después de la puerta → divisor 33k/10k (≈ 2,8 V, lee HIGH). Prueba: pulsador a 3V3 + 10 kΩ a GND
#define PIN_LED_V  19
#define PIN_LED_R  21
#define PIN_BUZ    22
// 🆕 04/12 (noche): piezas opcionales, lado de arriba
// 🔧 PLAN B (verificación 04/12): la bitácora dice que el ESP32 TAPA el lado de arriba en la protoboard 830.
//    Si en la mesa no queda ningún agujero j libre arriba: PLAN_B 1 → el RGB sale del lado de ABAJO
//    (R = D15 · G = D2 · B = D18) y se apagan las DS18B20 (D18 queda para el azul; no hay sondas para el IEEE).
//    D2 tiene el LED azul de la placa: va a titilar con el verde del RGB (normal).
//    PLAN_B_BUZ_D5 1 (solo con PLAN_B): el buzzer pasivo va en D5, en el lugar del LED de la etapa 9; el PWM del
//    ventilador deja de salir (no hay ventilador para el IEEE: el % sigue en el tablero y en el JSON).
#define PLAN_B        0
// 🆕 06/12 (etapa 2b): POTENCIA_VARIABLE 1 → al ventilar, la potencia sube con cuánto seca el aire de afuera
//    (margen = agua del aire de adentro − agua del de afuera, en g/m³): 1 g/m³ → POT_MIN %, 4 g/m³ o más → 100 %,
//    en pasos de 10. 0 → como hasta el 05/12: siempre 80 %. Las paradas (puerta, persona, sonda) siguen ganando.
//    Si a POT_MIN el ventilador no arranca, subir POT_MIN. Sin probar en la placa al escribirlo (01:30 del 06/12).
#define POTENCIA_VARIABLE 1
// 🔧 06/12 06:15 (Daniel): POT_MIN 100 = al ventilar, SIEMPRE 100 %. El ventilador de 12 V no giraba con el TIP31C:
//    a 50-80 % le llega muy poca tensión para arrancar. La potencia variable queda escrita: para volver, POT_MIN 50.
#define POT_MIN       100
// 🆕 06/12 (madrugada): CALIBRACIÓN RELATIVA de los 3 DHT22. Se midieron juntos, en el mismo aire, y cada uno se
//    corrige hacia el promedio de los tres (no hay un instrumento patrón: los hace coincidir entre sí, no los hace
//    «exactos»). Se suma a cada lectura. HR en puntos de %. Los valores salen de ia/calibrar_sensores.py:
//    medidos el 06/12 de 04:18 a 04:28, los tres juntos y quietos (301 lecturas, promedio 24,65 °C · 77,3 %).
const float CAL_AB_T = -0.47f, CAL_AB_HR = 4.2f;   // abajo (D4)
const float CAL_AR_T = 0.17f, CAL_AR_HR = -4.0f;   // arriba (RX2)
const float CAL_AF_T = 0.29f, CAL_AF_HR = -0.1f;   // afuera (TX2), solo cuando lee el sensor (no el clima)
#define RGB_ANODO     0   // 1 = LED RGB de ÁNODO común (pata larga a 3V3): invierte los colores
#define PLAN_B_BUZ_D5 0
#if PLAN_B
#define PIN_RGB_R   15
#define PIN_RGB_G   2
#define PIN_RGB_B   18
#else
#define PIN_RGB_R   25
#define PIN_RGB_G   26
#define PIN_RGB_B   27
#endif
#if PLAN_B && PLAN_B_BUZ_D5
#define PIN_BUZ2    5    // buzzer PASIVO en D5 (plan B): el ventilador no sale por PWM
#define FAN_PWM     0
#else
#define PIN_BUZ2    14   // buzzer PASIVO (tonos)
#define FAN_PWM     1
#endif
#define PIN_PERILLA 34   // ADC1: sirve con la WiFi prendida
// 🆕 05/12 17:10 · a pedido de Daniel: servo y ventilador SEPARADOS. 0 = el servo solo se mueve con {"cmd":"servo"}
//    (pestaña Pruebas); el ventilador ya no lo abre. 1 = como antes: ventilador andando → compuerta a 90°.
//    La puerta abierta sigue cerrando la compuerta en los dos casos.
#define COMPUERTA_CON_VENTILADOR 0
#define PIN_SERVO   13   // la consigna decía D18, pero D18 es PIN_DS (OneWire): se cruzaban
#define PIN_SDA     32
#define PIN_SCL     33
// Canales LEDC fijos para que cada frecuencia tenga su propio timer (ventilador: canal 0 con ledcAttach, 25 kHz).
// Core 3/4: los canales que comparten frecuencia y resolución comparten timer; el resto toma un timer libre.
// Core 2: timer = (canal / 2) % 4 → 0 ventilador · 2,3,4 RGB · 6 servo · 8 buzzer (grupo de baja velocidad).
#define CH_RGB_R 2
#define CH_RGB_G 3
#define CH_RGB_B 4
#define CH_SERVO 6
#define CH_BUZ2  8

DHT dAb(PIN_DHT_AB, DHT22), dAr(PIN_DHT_AR, DHT22), dAf(PIN_DHT_AF, DHT22);
DHT dAf11(PIN_DHT_AF, DHT11);   // 🆕 el mismo pin, leído como DHT11 (repuesto)
OneWire ow(PIN_DS);
DallasTemperature ds(&ow);
WebSocketsServer ws(81);

struct Aire { float T, HR; };
struct Nota { uint16_t hz, ms; };   // 🆕 buzzer pasivo (acá arriba: el IDE genera los prototipos antes del resto)
Aire ab = {22, 72}, ar = {23, 70}, af = {26, 77};
float dsT[4] = {NAN, NAN, NAN, NAN};
int nDs = 0, duty = 0, dutyManual = 60;
bool puerta = false, puertaAntes = false, manual = false;
unsigned long manualHasta = 0, ultimo = 0, buzHasta = 0, ultimoWifi = 0;
const char* estado = "estable";
// 🆕 04/12: ALARMA POR SONDA (retos de bagazo o de tanques). Si una DS18B20 pasa el límite → estado "sonda":
//    ventilador apagado, LED rojo y pitido. Se apaga 1 °C por debajo. El límite es «solo demo» y se cambia desde el
//    tablero con {"cmd":"limite","max":40}. 40 °C por defecto: el ambiente de Santa Cruz en diciembre no lo dispara solo.
float limSonda = 40.0f;
int sondaAlta = -1;          // índice de la sonda en alarma (-1 = ninguna)
// 🆕 04/12: MODO PRUEBA de las salidas (desde el visor o el tablero). Mientras dura (30 s desde la última orden),
//    los LEDs los manda la prueba y no la regla. El ventilador y la puerta siguen igual (seguridad).
//    {"cmd":"led","color":"verde"|"rojo","on":1|0} · {"cmd":"pitido","ms":300} · {"cmd":"fin_prueba"}
bool prueba = false, pruebaV = false, pruebaR = false;
unsigned long pruebaHasta = 0;
// 🆕 05/12: PERSONA DENTRO (la cámara). Se suelta sola a los 8 s si no llega otra orden on:1.
bool personaOn = false, personaAntes = false;
unsigned long personaHasta = 0;
bool hayPersona() { return personaOn && (long)(personaHasta - millis()) > 0; }

float es(float T) { return 6.112f * expf(17.67f * T / (T + 243.5f)); }                          // hPa
float AH(float T, float HR) { return es(T) * HR / 100.0f * 100.0f / (461.5f * (T + 273.15f)) * 1000.0f; } // g/m³
float rocio(float T, float HR) { float g = logf(fmaxf(HR, 1) / 100.0f) + 17.67f * T / (243.5f + T); return 243.5f * g / (17.67f - g); }

void pwm(int pct) {
  int v = pct * 255 / 100;
#if !FAN_PWM
  (void)v;                              // plan B con buzzer en D5: D5 es del buzzer, no del ventilador
#elif ESP_ARDUINO_VERSION_MAJOR >= 3
  ledcWrite(PIN_FAN, v);
#else
  ledcWrite(0, v);
#endif
}

bool lecturaValida(float t, float h);
unsigned long abMs = 0, arMs = 0; bool abAlguna = false, arAlguna = false;   // 🆕 05/12: hora de la última lectura buena
bool dhtOk(bool alguna, unsigned long ms) { return alguna && millis() - ms < 30000UL; }
bool abOk() { return dhtOk(abAlguna, abMs); }
bool arOk() { return dhtOk(arAlguna, arMs); }
void leerDHT(DHT& d, Aire& a, unsigned long& ms, bool& alguna, float calT, float calHR) {   // si una lectura falla, se queda el valor anterior…
  float t = d.readTemperature(), h = d.readHumidity();
  if (lecturaValida(t, h)) { a.T = t + calT; a.HR = constrain(h + calHR, 0.0f, 100.0f); ms = millis(); alguna = true; }   // …pero a los 30 s deja de valer
}

// ======================= 🆕 04/12 (noche): piezas opcionales =======================
bool ordenWifi = false;                    // de dónde llegó la última orden: WebSocket (el visor) o Serial (el tablero)

// ---- salidas PWM, compatibles con core 2 y core 3/4
void salidaPWM(uint8_t pin, uint8_t ch, uint32_t f, uint8_t res) {
#if ESP_ARDUINO_VERSION_MAJOR >= 3
  ledcAttachChannel(pin, f, res, ch);
#else
  ledcSetup(ch, f, res); ledcAttachPin(pin, ch);
#endif
}
void escribirPWM(uint8_t pin, uint8_t ch, uint32_t v) {
#if ESP_ARDUINO_VERSION_MAJOR >= 3
  (void)ch; ledcWrite(pin, v);
#else
  (void)pin; ledcWrite(ch, v);
#endif
}
void escribirTono(uint32_t hz) {          // 0 = silencio
#if ESP_ARDUINO_VERSION_MAJOR >= 3
  if (hz) ledcWriteTone(PIN_BUZ2, hz); else ledcWrite(PIN_BUZ2, 0);
#else
  ledcWriteTone(CH_BUZ2, hz);
#endif
}

// ---- DHT de afuera con repuesto DHT11 (mismo pin)
int afFallas = 0;
bool af11 = false;
bool lecturaValida(float t, float h) { return !isnan(t) && !isnan(h) && h >= 0 && h <= 100 && t > -40 && t < 80; }
// 🔧 verificación 04/12: un DHT22 leído como DHT11 pasa el checksum y da basura «válida» (HR < 29 %, T < 3 °C:
//    p. ej. 26 °C/77 % → 1,4 °C/3,2 %). Con un cable flojo en el DHT22, el repuesto lo tomaba como DHT11 y la regla
//    veía aire de afuera seco → ventilaba mal. Un DHT11 real mide 20-90 % y, en la mesa, más de 5 °C.
bool valida11(float t, float h) { return lecturaValida(t, h) && h >= 20 && t >= 5; }
// 🆕 05/12: AFUERA CON EL CLIMA REAL. Si no hay sensor de afuera, la laptop manda la temperatura y la humedad de
//    Santa Cruz (Open-Meteo) con {"cmd":"afuera","T":31.2,"HR":48} cada minuto (herramientas/afuera_clima.py).
//    Orden de prioridad: sensor (leído en los últimos 30 s) → clima (llegado hace < 15 min) → nada.
//    Sin sensor ni clima la regla NO ventila sola (no sabe si el aire seca): antes usaba un relleno fijo de 26 °C/77 %.
//    En el JSON: "afFuente":"sensor"|"clima"|"viejo"|"ninguno".
unsigned long afSensorMs = 0, climaMs = 0; bool afSensorAlguna = false, climaAlguna = false;
float climaT = NAN, climaHR = NAN;
const char* afFuente = "ninguno";
void leerAfueraSensor();
void leerAfuera() {
  leerAfueraSensor();
  unsigned long t = millis();
  if (afSensorAlguna && t - afSensorMs < 30000UL)      afFuente = "sensor";
  else if (climaAlguna && t - climaMs < 900000UL)      { af.T = climaT; af.HR = climaHR; afFuente = "clima"; }
  else if (climaAlguna)                                afFuente = "viejo";
  else                                                 afFuente = "ninguno";
}
// 🆕 06/12 (auditoría, R-V1): además de la fuente, el dato tiene que ser posible. El 05/12 a las 16:25 llegó
//    afuera = 0,0 °C / 0,0 % y la placa lo tomó como aire seco y ventiló. Ahora eso cuenta como «sin dato».
bool afueraConfiable() {
  bool fuente = !strcmp(afFuente, "sensor") || !strcmp(afFuente, "clima");
  bool posible = !isnan(af.T) && !isnan(af.HR) && af.HR >= 1.0f && af.HR <= 100.0f && af.T > -10.0f && af.T < 60.0f
                 && !(af.T == 0.0f && af.HR == 0.0f);
  return fuente && posible;
}
void leerAfueraSensor() {
  if (!af11) {
    if (afFallas >= 3 && afFallas % 3 == 0) {                 // tras 3 fallas, ESTA vuelta prueba solo como DHT11 (~20 ms)
      float t2 = dAf11.readTemperature(), h2 = dAf11.readHumidity();   // (vuelta aparte: el sensor descansa 2 s entre lecturas)
      if (valida11(t2, h2)) { af.T = t2 + CAL_AF_T; af.HR = constrain(h2 + CAL_AF_HR, 0.0f, 100.0f); af11 = true; afFallas = 0; afSensorMs = millis(); afSensorAlguna = true; Serial.println("Afuera: leyendo como DHT11"); }
      else afFallas++;
      return;
    }
    float t = dAf.readTemperature(), h = dAf.readHumidity();
    if (lecturaValida(t, h)) { af.T = t + CAL_AF_T; af.HR = constrain(h + CAL_AF_HR, 0.0f, 100.0f); afFallas = 0; afSensorMs = millis(); afSensorAlguna = true; return; }
    afFallas++;
  } else {
    float t = dAf11.readTemperature(), h = dAf11.readHumidity();
    if (valida11(t, h)) { af.T = t + CAL_AF_T; af.HR = constrain(h + CAL_AF_HR, 0.0f, 100.0f); afFallas = 0; afSensorMs = millis(); afSensorAlguna = true; }
    else if (++afFallas >= 3) { af11 = false; afFallas = 0; Serial.println("Afuera: vuelve a probar DHT22"); }
  }
}

// ---- buzzer pasivo: secuencias cortas sin bloquear
Nota sec[6]; uint8_t secN = 0, secI = 0; bool secActiva = false; unsigned long notaHasta = 0;
unsigned long cantaHasta = 0;   // 🔧 mientras llegan órdenes "tono" (la Navidad canta), los chirridos no pisan la melodía
void tocar(const Nota* n, uint8_t cant) {
  if (cant > 6) cant = 6;
  for (uint8_t i = 0; i < cant; i++) sec[i] = n[i];
  secN = cant; secI = 0; secActiva = true; notaHasta = millis();   // arranca en el próximo buzTick
}
void buzTick() {
  if (!secActiva || (long)(millis() - notaHasta) < 0) return;
  if (secI < secN) { escribirTono(sec[secI].hz); notaHasta = millis() + sec[secI].ms; secI++; }
  else { escribirTono(0); secActiva = false; }
}
const Nota CH_VERDE[] = {{1200, 40}, {1800, 40}, {2400, 50}};     // agudo subiendo
const Nota CH_ROJO[]  = {{600, 60}, {450, 60}, {300, 80}};        // grave bajando
const Nota CH_PITIDO[] = {{880, 150}};                             // nota media
const Nota CH_FIN[]   = {{1320, 100}, {0, 30}, {880, 120}};       // dos notas
const Nota CH_OTRA[]  = {{1500, 30}, {2000, 40}};                  // cualquier otra orden
const Nota CH_BIEN[]  = {{1568, 60}};                              // cambio a estado bueno
const Nota CH_MAL[]   = {{523, 90}};                               // cambio a estado malo

// ---- LED RGB
unsigned long azulHasta = 0;
bool rgbOrden = false; uint8_t rgbO[3] = {0, 0, 0}, rgbAhora[3] = {0, 0, 0};
// ---- perilla
int perillaPct = 0; bool hayPerilla = false; int perEstable = 0, perRuido = 0, perAntes = -1000; float perFilt = 0;
// ---- servo (compuerta)
int compAng = 0, servoOrdenAng = -1; bool servoArranco = false, servoPulsos = false; unsigned long servoQuieto = 0;
// ---- LCD
uint8_t lcdDir = 0; int lcdErr = 0;
char lcdHay[2][16], lcdQuiero[2][16], lcdAviso[17] = ""; unsigned long lcdAvisoHasta = 0;

// Al llegar una orden reconocida: destello azul, chirrido y aviso en la pantalla.
void senal(const char* que, const Nota* ch, uint8_t cant) {
  azulHasta = millis() + 200;
  if (ch && (long)(cantaHasta - millis()) <= 0) tocar(ch, cant);
  snprintf(lcdAviso, sizeof lcdAviso, "%s %s", ordenWifi ? "WiFi:" : "USB:", que);
  lcdAvisoHasta = millis() + 1500;
}
long numCampo(const String& m, const char* clave, long def) {
  int p = m.indexOf(clave); return p >= 0 ? m.substring(m.indexOf(':', p) + 1).toInt() : def;
}

void rgbTick() {
  unsigned long t = millis();
  if (!prueba) rgbOrden = false;
  uint8_t c[3]; float per;
  if (!strcmp(estado, "estable"))         { c[0] = 0;   c[1] = 255; c[2] = 0;   per = 4000; }
  else if (!strcmp(estado, "ventilando")) { c[0] = 255; c[1] = 110; c[2] = 0;   per = 2000; }
  else if (!strcmp(estado, "manual"))     { c[0] = 0;   c[1] = 200; c[2] = 255; per = 3000; }
  else                                    { c[0] = 255; c[1] = 0;   c[2] = 0;   per = 1200; }   // bloqueado · puerta · persona · sonda
  float resp = 0.35f + 0.65f * (0.5f + 0.5f * sinf(6.2832f * (float)(t % (unsigned long)per) / per));
  if (rgbOrden) { c[0] = rgbO[0]; c[1] = rgbO[1]; c[2] = rgbO[2]; resp = 1; }
  for (int i = 0; i < 3; i++) rgbAhora[i] = c[i];
  if ((long)(azulHasta - t) > 0) { c[0] = 0; c[1] = 60; c[2] = 255; resp = 1; }
  float brillo = hayPerilla ? 0.2f + 0.8f * perillaPct / 100.0f : 0.8f;
  const uint8_t pin[3] = {PIN_RGB_R, PIN_RGB_G, PIN_RGB_B}, ch[3] = {CH_RGB_R, CH_RGB_G, CH_RGB_B};
  for (int i = 0; i < 3; i++) { float l = c[i] / 255.0f; uint32_t v = (uint32_t)(l * l * resp * brillo * 1023 + 0.5f); escribirPWM(pin[i], ch[i], RGB_ANODO ? 1023 - v : v); }
}

// Perilla en D34. D34 no tiene pull-up/down: suelto, «flota». Se toma 8 lecturas cada 100 ms; si varían menos de
// 160 cuentas y además el promedio no salta más de 150 entre ventanas durante 1 s → hay perilla. Si después queda
// ruidosa/saltando 3 s seguidos → no hay perilla (brillo fijo 80 %). Si D34 suelto se queda quieto (p. ej. en 0),
// se lo toma como perilla al mínimo: el brillo nunca baja del 20 %, así que el LED se ve igual.
void perillaTick() {
  int mn = 4095, mx = 0; long s = 0;
  for (int i = 0; i < 8; i++) { int v = analogRead(PIN_PERILLA); s += v; if (v < mn) mn = v; if (v > mx) mx = v; }
  int prom = s / 8;
  bool quieta = (mx - mn) < 160 && abs(prom - perAntes) < 150;
  perAntes = prom;
  if (quieta) { perRuido = 0; if (perEstable < 100) perEstable++; if (perEstable >= 10) hayPerilla = true; }
  else { perEstable = 0; if (perRuido < 100) perRuido++; if (perRuido >= 30) hayPerilla = false; }
  perFilt = perFilt * 0.6f + prom * 0.4f;
  perillaPct = constrain((int)(perFilt * 100.0f / 4095.0f + 0.5f), 0, 100);
}

// Servo = compuerta. 50 Hz, 14 bits (20 ms = 16384 cuentas). 544-2400 µs = 0-180°.
void servoEscribir(int ang) { escribirPWM(PIN_SERVO, CH_SERVO, (uint32_t)((544 + (long)ang * (2400 - 544) / 180) * 16384L / 20000L)); }
void servoTick() {
  if (!prueba) servoOrdenAng = -1;
  if (millis() < 3000) return;                                          // arranque suave: después de la WiFi
  int obj = servoOrdenAng >= 0 ? servoOrdenAng : ((COMPUERTA_CON_VENTILADOR && duty > 0) ? 90 : 0);
  if (puerta) obj = 0;                                                  // puerta abierta: compuerta cerrada, siempre
  if (!servoArranco) { servoArranco = true; compAng = 0; servoEscribir(0); servoPulsos = true; servoQuieto = millis(); }
  if (compAng != obj) {
    compAng += constrain(obj - compAng, -2, 2);                         // 2° cada 20 ms: 90° en ~0,9 s
    servoEscribir(compAng); servoPulsos = true; servoQuieto = millis();
  } else if (servoPulsos && millis() - servoQuieto > 1000) { escribirPWM(PIN_SERVO, CH_SERVO, 0); servoPulsos = false; }
}

// ---- LCD HD44780 por PCF8574: P0=RS P1=RW P2=EN P3=luz P4..P7=D4..D7
void lcdBytes(const uint8_t* b, int n) { Wire.beginTransmission(lcdDir); Wire.write(b, n); Wire.endTransmission(); }
int lcdPoner(uint8_t* b, int n, uint8_t v, uint8_t rs) {             // un byte = 2 nibbles = 4 escrituras con EN
  uint8_t hi = (v & 0xF0) | rs | 0x08, lo = ((v << 4) & 0xF0) | rs | 0x08;
  b[n++] = hi | 0x04; b[n++] = hi; b[n++] = lo | 0x04; b[n++] = lo; return n;
}
void lcdNibble(uint8_t v) { uint8_t b[2] = {(uint8_t)(v | 0x0C), (uint8_t)(v | 0x08)}; lcdBytes(b, 2); }
void lcdCmd(uint8_t v) { uint8_t b[4]; lcdBytes(b, lcdPoner(b, 0, v, 0)); }
void lcdLinea(int f, const char* s) { int n = strlen(s); for (int i = 0; i < 16; i++) lcdQuiero[f][i] = i < n ? s[i] : ' '; }
// 🆕 05/12 (evento): busca en todas las direcciones del PCF8574 (0x20-0x27) y del PCF8574A (0x38-0x3F),
// y si no hay pantalla la vuelve a buscar cada 5 s desde lcdTick(): se puede enchufar con la placa prendida.
bool lcdWire = false; unsigned long lcdBuscado = 0;
void lcdIniciar() {
  if (!lcdWire) { Wire.begin(PIN_SDA, PIN_SCL, 100000); Wire.setTimeOut(10); lcdWire = true; }   // el PCF8574 es de 100 kHz
  lcdBuscado = millis();
  for (uint8_t d = 0x20; d <= 0x3F && !lcdDir; d++) {
    if (d == 0x28) d = 0x38;   // salta el hueco entre las dos familias
    Wire.beginTransmission(d); if (Wire.endTransmission() == 0) lcdDir = d;
  }
  if (!lcdDir) { Serial.println("LCD: no hay (0x20-0x27 / 0x38-0x3F)"); return; }
  Serial.printf("LCD en 0x%02X\n", lcdDir);
  uint8_t b0 = 0x08; lcdBytes(&b0, 1); delay(50);
  lcdNibble(0x30); delay(5); lcdNibble(0x30); delay(1); lcdNibble(0x30); delay(1); lcdNibble(0x20); delay(1);
  lcdCmd(0x28); lcdCmd(0x0C); lcdCmd(0x06); lcdCmd(0x01); delay(2);
  memset(lcdHay, ' ', sizeof lcdHay);
  lcdLinea(0, "SILO SEGURO"); lcdLinea(1, "arrancando...");
}
void lcdComponer() {
  if (!lcdDir) return;
  const char* e = !strcmp(estado, "ventilando") ? "VENTILA" : !strcmp(estado, "estable") ? "ESTABLE" : !strcmp(estado, "bloqueado") ? "BLOQUEADO"
                : !strcmp(estado, "puerta") ? "PUERTA" : !strcmp(estado, "sonda") ? "SONDA" : !strcmp(estado, "manual") ? "MANUAL"
                : !strcmp(estado, "persona") ? "PERSONA" : estado;   // 🆕 05/12: entra en 11 chars; la fila 2 dice "PERSONA DENTRO" 4 s al entrar
  char l[24];
  snprintf(l, sizeof l, "%-11.11s%3d%%", e, duty); lcdLinea(0, l);
  if ((long)(lcdAvisoHasta - millis()) > 0) lcdLinea(1, lcdAviso);
  else if (!abOk()) { snprintf(l, sizeof l, "Ab --  Af %d%%", (int)lroundf(af.HR)); lcdLinea(1, l); }   // 🆕 sin DHT22 abajo
  else { snprintf(l, sizeof l, "Ab %d%% Af %d%%", (int)lroundf(ab.HR), (int)lroundf(af.HR)); lcdLinea(1, l); }
}
// Escribe a lo sumo un tramo de 8 caracteres que cambiaron: 1 transmisión de ≤36 bytes ≈ 3,5 ms a 100 kHz.
void lcdTick() {
  if (!lcdDir) { if (millis() - lcdBuscado >= 5000) lcdIniciar(); return; }
  for (int f = 0; f < 2; f++) for (int p = 0; p < 16; p++) {
    if (lcdQuiero[f][p] == lcdHay[f][p]) continue;
    int fin = min(p + 8, 16);
    uint8_t b[36]; int n = lcdPoner(b, 0, 0x80 | (f ? 0x40 : 0) | p, 0);
    for (int i = p; i < fin; i++) n = lcdPoner(b, n, (uint8_t)lcdQuiero[f][i], 1);
    Wire.beginTransmission(lcdDir); Wire.write(b, n);
    if (Wire.endTransmission() == 0) { lcdErr = 0; for (int i = p; i < fin; i++) lcdHay[f][i] = lcdQuiero[f][i]; }
    else if (++lcdErr > 50) { lcdDir = 0; Serial.println("LCD: dejó de responder, se apaga el driver"); }
    return;
  }
}
// ====================================================================================

void leer() {
  leerDHT(dAb, ab, abMs, abAlguna, CAL_AB_T, CAL_AB_HR); leerDHT(dAr, ar, arMs, arAlguna, CAL_AR_T, CAL_AR_HR); leerAfuera();                    // 🆕 afuera: con repuesto DHT11
#if !PLAN_B                                                   // plan B: D18 es el azul del RGB, sin sondas
  if (nDs == 0) { ds.begin(); nDs = ds.getDeviceCount(); }   // 🆕 04/12: si se enchufaron después del arranque, las encuentra igual
  if (nDs > 0) {
    ds.requestTemperatures();
    for (int i = 0; i < nDs && i < 4; i++) { float t = ds.getTempCByIndex(i); dsT[i] = (t <= -100 || t == 85.0f) ? NAN : t; }  // -127 = desconectada · 85,00 = lectura fallida al encender
  }
#endif
  puerta = digitalRead(PIN_PUERTA) == LOW;   // sin tensión después de la puerta = abierta
}

// 🆕 06/12: cuánta potencia usar cuando conviene ventilar (ver POTENCIA_VARIABLE arriba)
int potenciaVentilar() {
#if POTENCIA_VARIABLE
  float margen = AH(ab.T, ab.HR) - AH(af.T, af.HR);              // > 1 g/m³ si ya pasó «sirve»
  float p = POT_MIN + (margen - 1.0f) * (100.0f - POT_MIN) / 3.0f;
  int d = (int)(p / 10.0f + 0.5f) * 10;                          // pasos de 10 %
  return constrain(d, POT_MIN, 100);
#else
  return 80;
#endif
}

void decidir() {
  bool ventilaba = strcmp(estado, "ventilando") == 0;
  // 🆕 06/12 05:10: la histéresis vale también estando BLOQUEADO. Con abajo en 69,9-70,2 % la placa saltaba
  //    estable ↔ bloqueado cada 2-4 s (serie 04:39-04:55): LED verde/rojo parpadeando. Ahora sale recién con < 67 %.
  bool necesitaba = ventilaba || strcmp(estado, "bloqueado") == 0;
  // 🆕 05/12 15:30: solo con lecturas frescas. Sin abajo no ventila sola; sin arriba no usa la diferencia de capas.
  bool necesita = abOk() && (ab.HR > (necesitaba ? 67 : 70) || (arOk() && (ar.T - ab.T) > 4));   // histéresis de 3 puntos
  bool sirve = abOk() && afueraConfiable() && AH(af.T, af.HR) < AH(ab.T, ab.HR) - 1 && ab.T > rocio(af.T, af.HR) + 2;   // 🆕 05/12: sin dato de afuera, no
  if (manual && millis() > manualHasta) manual = false;                 // el manual vuelve solo a automático
  // alarma por sonda, con histéresis de 1 °C
  int antes = sondaAlta; sondaAlta = -1; float peor = -1000;
  for (int i = 0; i < nDs && i < 4; i++) {
    if (isnan(dsT[i])) continue;
    float lim = (antes == i) ? limSonda - 1 : limSonda;
    if (dsT[i] > lim && dsT[i] > peor) { peor = dsT[i]; sondaAlta = i; }
  }
  if (sondaAlta >= 0 && antes < 0) buzHasta = millis() + 600;          // pitido largo al entrar en alarma
  bool persona = hayPersona();
  if (!persona) personaOn = false;
  if (puerta)               { estado = "puerta";     duty = 0; }
  else if (persona)         { estado = "persona";    duty = 0; }   // 🆕 05/12: la cámara vio a alguien adentro
  else if (sondaAlta >= 0)  { estado = "sonda";      duty = 0; }
  else if (manual)          { estado = "manual";     duty = dutyManual; }
  else if (necesita && sirve){ estado = "ventilando"; duty = potenciaVentilar(); }
  else if (necesita)        { estado = "bloqueado";  duty = 0; }
  else                      { estado = "estable";    duty = 0; }
  pwm(duty);
  bool bien = !strcmp(estado, "ventilando") || !strcmp(estado, "estable") || !strcmp(estado, "manual");
  if (prueba && millis() > pruebaHasta) prueba = false;               // la prueba vuelve sola a la regla
  if (!prueba) { digitalWrite(PIN_LED_V, bien); digitalWrite(PIN_LED_R, !bien); }
  if (puerta && !puertaAntes) buzHasta = millis() + 300;               // pitido al abrir la puerta
  puertaAntes = puerta;
  // 🆕 05/12: al ENTRAR en persona (no en cada renovación): pitido largo, chirrido grave y aviso en la pantalla
  bool enPersona = !strcmp(estado, "persona");
  if (enPersona && !personaAntes) { buzHasta = millis() + 1500; senal("PERSONA", CH_ROJO, 3); snprintf(lcdAviso, sizeof lcdAviso, "PERSONA DENTRO"); lcdAvisoHasta = millis() + 4000; }
  personaAntes = enPersona;
}

void enviar() {
  char ds4[64] = "";
  for (int i = 0; i < nDs && i < 4; i++) { char b[12]; snprintf(b, sizeof b, "%s%.2f", i ? "," : "", isnan(dsT[i]) ? -127.0f : dsT[i]); strcat(ds4, b); }  // JSON no acepta nan
  char j[512];                          // 🆕 05/12: peor caso con "persona" ≈ 343 chars (4 sondas en -127.00): sobra
  snprintf(j, sizeof j,
    "{\"abajo\":{\"T\":%.1f,\"HR\":%.1f},\"arriba\":{\"T\":%.1f,\"HR\":%.1f},\"afuera\":{\"T\":%.1f,\"HR\":%.1f},"
    "\"ds\":[%s],\"duty\":%d,\"puerta\":%d,\"estado\":\"%s\",\"modo\":\"%s\",\"lim\":%.1f,\"sonda\":%d,\"prueba\":%d,"
    "\"perilla\":%d,\"hayPerilla\":%d,\"compuerta\":%d,\"af11\":%d,\"rgb\":[%d,%d,%d],\"lcd\":%d,\"afFuente\":\"%s\",\"persona\":%d,\"abOk\":%d,\"arOk\":%d}",   // 🆕 campos al final
    ab.T, ab.HR, ar.T, ar.HR, af.T, af.HR, ds4, duty, puerta ? 1 : 0, estado, manual ? "manual" : "auto", limSonda, sondaAlta, prueba ? 1 : 0,
    perillaPct, hayPerilla ? 1 : 0, compAng, af11 ? 1 : 0, rgbAhora[0], rgbAhora[1], rgbAhora[2], lcdDir ? 1 : 0, afFuente, hayPersona() ? 1 : 0, abOk() ? 1 : 0, arOk() ? 1 : 0);   // 🔧 05/12: lo que dice la cámara, aunque la puerta mande en "estado"
  Serial.println(j);
  ws.broadcastTXT(j);
}

void procesarOrden(const String& m);
void alRecibir(uint8_t n, WStype_t tipo, uint8_t* datos, size_t largo) {
  if (tipo != WStype_TEXT) return;
  ordenWifi = true;                                                     // 🆕 llegó por WiFi (el visor)
  procesarOrden(String((char*)datos).substring(0, largo));
}

// 🆕 04/12: las mismas órdenes llegan por WebSocket o por el cable USB (una línea JSON por orden)
void procesarOrden(const String& m) {
  // 🆕 05/12 16:30: PRUEBA DE LA PANTALLA. {"cmd":"lcd","txt":"HOLA IEEE"} → la fila 2 muestra el texto 6 s (16 letras
  //    como mucho, sin tildes: el LCD no las tiene). Va primero y corta acá, así un texto con «rojo» o «verde» no prende LEDs.
  if (m.indexOf("\"cmd\":\"lcd\"") >= 0 || m.indexOf("\"cmd\": \"lcd\"") >= 0) {
    int p = m.indexOf("\"txt\"");
    if (p >= 0) {
      int a = m.indexOf('"', m.indexOf(':', p) + 1), b = a >= 0 ? m.indexOf('"', a + 1) : -1;
      if (a >= 0 && b > a) {
        String t = m.substring(a + 1, b); t.toUpperCase();
        snprintf(lcdAviso, sizeof lcdAviso, "%-16s", t.substring(0, 16).c_str());
        lcdAvisoHasta = millis() + 6000;
      }
    }
    return;
  }
  if (m.indexOf("\"afuera\"") >= 0) {                                   // 🆕 05/12: {"cmd":"afuera","T":31.2,"HR":48} · en silencio
    int pt = m.indexOf("\"T\""), ph = m.indexOf("\"HR\"");
    if (pt >= 0 && ph >= 0) {
      float T = m.substring(m.indexOf(':', pt) + 1).toFloat(), HR = m.substring(m.indexOf(':', ph) + 1).toFloat();
      if (lecturaValida(T, HR) && HR >= 1) { climaT = T; climaHR = HR; climaMs = millis(); climaAlguna = true; }
    }
    return;                                                             // sin destello ni chirrido: llega cada minuto
  }
  if (m.indexOf("\"persona\"") >= 0) {                                 // 🆕 05/12: {"cmd":"persona","on":1|0} · la cámara
    bool on = m.indexOf("\"on\":1") >= 0 || m.indexOf("\"on\": 1") >= 0 || m.indexOf("\"on\":true") >= 0;
    if (on) { personaOn = true; personaHasta = millis() + 8000UL; }    // se renueva con cada orden; sola se suelta a los 8 s
    else    personaOn = false;                                          // on:0 → se suelta ya
    decidir();                                                          // corta el ventilador YA, sin esperar los 2 s
    return;                                                             // en silencio: el pitido lo da decidir() al ENTRAR
  }
  if (m.indexOf("\"led\"") >= 0) {                                      // 🆕 04/12: prueba de LEDs
    bool on = m.indexOf("\"on\":1") >= 0 || m.indexOf("\"on\": 1") >= 0 || m.indexOf("\"on\":true") >= 0;
    if (!prueba) { pruebaV = digitalRead(PIN_LED_V); pruebaR = digitalRead(PIN_LED_R); }
    if (m.indexOf("verde") >= 0) pruebaV = on; else if (m.indexOf("rojo") >= 0) pruebaR = on;
    prueba = true; pruebaHasta = millis() + 30000UL;
    digitalWrite(PIN_LED_V, pruebaV); digitalWrite(PIN_LED_R, pruebaR);
    bool v = m.indexOf("verde") >= 0;                                   // 🆕 señal: destello, chirrido y pantalla
    senal(v ? (on ? "VERDE" : "VERDE OFF") : (on ? "ROJO" : "ROJO OFF"), v ? CH_VERDE : CH_ROJO, 3);
  }
  else if (m.indexOf("\"pitido\"") >= 0) {                              // 🆕 04/12: pitido de prueba (máx. 2 s)
    int p = m.indexOf("\"ms\""); long ms = p >= 0 ? m.substring(m.indexOf(':', p) + 1).toInt() : 300;
    buzHasta = millis() + constrain(ms, 50, 2000);
    senal("PITIDO", CH_PITIDO, 1);
  }
  else if (m.indexOf("\"fin_prueba\"") >= 0) { prueba = false; senal("FIN PRUEBA", CH_FIN, 3); }
  else if (m.indexOf("\"limite\"") >= 0) {                                   // 🆕 04/12: {"cmd":"limite","max":40}
    int p = m.indexOf("\"max\""); if (p >= 0) limSonda = constrain(m.substring(m.indexOf(':', p) + 1).toFloat(), 0.0f, 120.0f);
    char t[16]; snprintf(t, sizeof t, "LIMITE %d", (int)lroundf(limSonda)); senal(t, CH_OTRA, 2);
  }
  else if (m.indexOf("\"auto\"") >= 0) { manual = false; senal("AUTO", CH_OTRA, 2); }
  else if (m.indexOf("\"manual\"") >= 0) {
    int p = m.indexOf("\"duty\""); dutyManual = p >= 0 ? constrain(m.substring(m.indexOf(':', p) + 1).toInt(), 0, 100) : 60;
    manual = true; manualHasta = millis() + 120000UL;                    // 2 min y vuelve solo
    char t[16]; snprintf(t, sizeof t, "MANUAL %d", dutyManual); senal(t, CH_OTRA, 2);
  }
  // 🆕 04/12 (noche): órdenes de las piezas nuevas
  else if (m.indexOf("\"rgb\"") >= 0) {                                 // {"cmd":"rgb","r":0-255,"g":0-255,"b":0-255} · modo prueba 30 s
    if (!prueba) { pruebaV = digitalRead(PIN_LED_V); pruebaR = digitalRead(PIN_LED_R); }
    rgbO[0] = constrain(numCampo(m, "\"r\"", 0), 0, 255);
    rgbO[1] = constrain(numCampo(m, "\"g\"", 0), 0, 255);
    rgbO[2] = constrain(numCampo(m, "\"b\"", 0), 0, 255);
    rgbOrden = true; prueba = true; pruebaHasta = millis() + 30000UL;
    senal("RGB", CH_OTRA, 2);
  }
  else if (m.indexOf("\"tono\"") >= 0) {                                // {"cmd":"tono","hz":100-4000,"ms":20-2000} · no entra en prueba
    Nota n = {(uint16_t)constrain(numCampo(m, "\"hz\"", 880), 100, 4000), (uint16_t)constrain(numCampo(m, "\"ms\"", 200), 20, 2000)};
    char t[16]; snprintf(t, sizeof t, "TONO %u", n.hz);
    senal(t, nullptr, 0); tocar(&n, 1);                                 // la nota pedida, sin chirrido encima
    cantaHasta = millis() + n.ms + 1500;                                // 🔧 los LEDs de la Navidad ya no chirrían encima
  }
  else if (m.indexOf("\"servo\"") >= 0) {                               // {"cmd":"servo","ang":0-180} · modo prueba 30 s
    if (!prueba) { pruebaV = digitalRead(PIN_LED_V); pruebaR = digitalRead(PIN_LED_R); }
    servoOrdenAng = constrain(numCampo(m, "\"ang\"", 90), 0, 180);
    prueba = true; pruebaHasta = millis() + 30000UL;
    char t[16]; snprintf(t, sizeof t, "COMP %d", servoOrdenAng); senal(t, CH_OTRA, 2);
  }
  Serial.println("Orden: " + m);
}

void setup() {
  Serial.begin(115200);
  pinMode(PIN_LED_V, OUTPUT); pinMode(PIN_LED_R, OUTPUT); pinMode(PIN_BUZ, OUTPUT); pinMode(PIN_PUERTA, INPUT);
#if !FAN_PWM
  // plan B con buzzer en D5: el ventilador no se engancha (D5 es del buzzer pasivo)
#elif ESP_ARDUINO_VERSION_MAJOR >= 3
  ledcAttach(PIN_FAN, 25000, 8);
#else
  ledcSetup(0, 25000, 8); ledcAttachPin(PIN_FAN, 0);
#endif
  // 🆕 04/12 (noche): piezas opcionales. Si no están, estas salidas quedan en 0 y nadie se entera.
  salidaPWM(PIN_RGB_R, CH_RGB_R, 5000, 10); salidaPWM(PIN_RGB_G, CH_RGB_G, 5000, 10); salidaPWM(PIN_RGB_B, CH_RGB_B, 5000, 10);
  salidaPWM(PIN_SERVO, CH_SERVO, 50, 14); escribirPWM(PIN_SERVO, CH_SERVO, 0);   // sin pulsos hasta los 3 s
  salidaPWM(PIN_BUZ2, CH_BUZ2, 1000, 10); escribirTono(0);
  lcdIniciar();
  dAb.begin(); dAr.begin(); dAf.begin(); dAf11.begin();
#if !PLAN_B
  ds.begin(); nDs = ds.getDeviceCount();
#endif
  Serial.printf("DS18B20 encontradas: %d\n", nDs);
  WiFi.mode(WIFI_AP_STA);
  WiFi.softAP(AP_RED, AP_CLAVE);
  Serial.println("Red propia: " + String(AP_RED) + " · ws://" + WiFi.softAPIP().toString() + ":81");
  if (strlen(RED) > 0) {
    WiFi.begin(RED, CLAVE);
    unsigned long t0 = millis();
    while (WiFi.status() != WL_CONNECTED && millis() - t0 < 10000) delay(250);
    if (WiFi.status() == WL_CONNECTED) Serial.println("También en " + String(RED) + " · ws://" + WiFi.localIP().toString() + ":81");
    else Serial.println("No entró a " + String(RED) + ": queda la red propia, y el silo sigue decidiendo solo");
  }
  ws.begin(); ws.onEvent(alRecibir);
}

void loop() {
  ws.loop();
  if (Serial.available()) { String l = Serial.readStringUntil('\n'); l.trim(); if (l.length()) { ordenWifi = false; procesarOrden(l); } }  // 🆕 ordenWifi: por cable (el tablero)
  // un solo intento cada 15 s (antes: muchos en la misma ventana de 20 ms → "sta is connecting, return error")
  if (strlen(RED) > 0 && WiFi.status() != WL_CONNECTED && millis() - ultimoWifi >= 15000) { ultimoWifi = millis(); WiFi.reconnect(); }
  if (millis() - ultimo >= 2000) { ultimo = millis(); leer(); decidir(); enviar(); }
  digitalWrite(PIN_BUZ, millis() < buzHasta);
  // 🆕 04/12 (noche): piezas opcionales, todo sin bloquear
  static const char* estadoAntes = nullptr;
  if (estadoAntes != estado) {                                          // notita al cambiar de estado
    bool bien = !strcmp(estado, "ventilando") || !strcmp(estado, "estable") || !strcmp(estado, "manual");
    if (estadoAntes && strcmp(estadoAntes, estado) && strcmp(estado, "persona") && (long)(cantaHasta - millis()) <= 0) tocar(bien ? CH_BIEN : CH_MAL, 1);   // 🆕 persona tiene su propio chirrido
    estadoAntes = estado;
  }
  static unsigned long tRapido = 0, tPerilla = 0, tLcd = 0;
  unsigned long ahora = millis();
  if (ahora - tRapido >= 20)   { tRapido = ahora; rgbTick(); servoTick(); }
  if (ahora - tPerilla >= 100) { tPerilla = ahora; perillaTick(); lcdComponer(); }
  if (ahora - tLcd >= 30)      { tLcd = ahora; lcdTick(); }
  buzTick();
}
