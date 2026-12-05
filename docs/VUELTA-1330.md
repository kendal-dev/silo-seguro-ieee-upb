# Vuelta 13:30 · sáb 05/12 · qué pasó y qué sigue

Leer en 2 min. Nada commiteado.

## Qué se hizo (13:00-13:20)

- ✅ **Falsa alarma del punto caliente arreglada** (`ia/sensores.py`). Ahora exige que abajo suba de verdad (≥ 0,5 °C) y más que afuera. Serie de hoy: 0 alarmas. La mano sobre el sensor salta a los ~60 s. Tests pasan.
- ✅ **servidor_ia reiniciado** (13:18). El 8082 manda `decisiones` sin error, ya con el código nuevo. Punto caliente: no salta.
- ✅ **Validador de lugares**: si Ollama pega el número de abajo a «afuera», queda la plantilla.
- ✅ Arreglo chico: el riesgo decía «70 %, arriba del 70 %». Ahora dice «70.1 %».
- ✅ `ia/ahorro_serie.py` calcula el ahorro con lo que midió la placa.
- ⬜ **Ahorro: hoy NO hay cifra.** No hay datos de 22 a 06. Sale mañana a las 7.
- ✅ **Guion** reescrito: 339 palabras, 3:00. Cifras revisadas contra RESPUESTAS-MENTORES: todas están ahí o tienen ⬜.
- ✅ **Deck**: 5 láminas nuevas (ejes 01, 03, cámara, 04, XR). PDF y PPTX regenerados. ⬜ Fotos: hay recuadros «⬜ FOTO». ⬜ No se abrió en PowerPoint.
- ✅ **Video**: 6 tomas, 82 s, en `docs/pitch/VIDEO-DEMO.md`.
- ✅ **Preguntas del jurado**: 9 nuevas (#13-#21).
- ⬜ **APK del Quest sin recompilar.** Unity estaba abierto con cambios sin guardar. No se tocó.
- ⬜ Muñequito en el balde: nunca probado.

## Qué hacer AHORA, en orden

1. **Quest**: en Unity, Ctrl+S y menú **Silo → 4 · Compilar y correr en el Quest** (Quest por USB). Mirar en el visor el panel de decisiones y el aviso PERSONA DENTRO.
2. **Muñequito**: probar el balde con la cámara.
   `python herramientas\vision_persona.py`
   Si no corta, la toma 5 sale del video.
3. **Esta noche, dejar corriendo** `registrar.py`, el puente y la placa. Sin eso no hay ahorro mañana.
4. **Mañana a las 7**:
   `cd C:\Users\kevin\silo-seguro-ieee-upb\ia` y `python ahorro_serie.py`
   Copiar las horas y los kWh al guion (eje 04). Si no hay noche completa, usar la frase de repuesto.
5. **Confirmar el caso del eje 01** (mediodía, 71 %, no ventiló) en el historial del panel «Decisiones + Ahorro». Si el motivo fue otro, la frase de repuesto está en el guion.
6. **Deck**: llenar o sacar los `___` de la lámina «Qué hicimos acá» (13) y poner las fotos sin caras en los recuadros. Las notas del orador de la lámina 14 todavía dicen el cierre viejo: manda `GUION-3MIN.md`.

## Al próximo mentor (3 frases)

1. «La física decide: la placa ventila solo si el aire de afuera seca el grano, con la fórmula de Magnus, sin internet.»
2. «La IA solo ayuda: explica la decisión y, con una cámara local, puede frenar el ventilador si ve a una persona. Nunca lo prende.»
3. «Nos falta medir el ahorro contra un temporizador de 22 a 06: lo medimos esta noche. ¿Qué cifra le convencería a un acopio?»
