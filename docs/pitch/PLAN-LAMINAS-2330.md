# Plan de ejecución por etapas · láminas, maqueta 3D y video · dom 06/12

Lo que Daniel decidió en el chat del XR + IA (sáb 05/12, 23:30 → dom 06/12, 00:10).
**No se ejecuta hasta que Daniel diga «ya».** Después, etapa por etapa, en este orden, y cada etapa se cierra con
su commit (kendal-dev, sin firmas de IA).
Este chat trabaja `docs/pitch/` desde ahora (Daniel, 05/12).

**Plazos:** código congelado domingo 12:00 · Demo Day 14:00 · pitch 3:00 + 2:00 de preguntas.

---

## Fuentes que mandan

| Para | Usar |
|---|---|
| El circuito y las piezas de la maqueta | **`docs/circuito/armado-por-etapas.html`**: la última versión de Daniel (bajada a las 23:59 del 05/12 y copiada al repo). Sin potenciómetro; ventilador con cargador de 12 V (la 9 V es solo repuesto) |
| Dibujo de la protoboard | `docs/circuito/conexion-completa.html` |
| Costos | `docs/finanzas/finanzas.html` |
| Lo que hace la IA de verdad | `ia/LEEME.md` (`prediccion.py`: HR del grano a 6 h · `ahorro_serie.py` · visión: solo frena) |
| Guion vigente (se reescribe en la etapa 3) | `docs/pitch/GUION-OFICIAL.md` |

---

## ETAPA 1 · Plan del video y los clips ✅ (hecho en el chat)

🔴 La placa mide la noche (22:00-06:00) para `ahorro_serie.py --anoche`: **no tocar los sensores, la puerta ni la
placa hasta las 06:00.**

**Se puede grabar ya, sin tocar la placa:**
- **C1** tablero web con datos en vivo y el «¿Por qué?» (grabar pantalla, Win+Alt+R).
- **C2** la IA corriendo por detrás: la ventana de `servidor_ia.py` y la predicción de 6 h en el tablero.
- **C3** Daniel poniéndose el Quest, sin cara (de espaldas o del cuello para abajo).
- **C4** primer plano de la LCD y la ESP32 con los valores reales.

**Con la maqueta armada, el Ctrl+Alt+4 hecho, después de las 06:00:**
- **C5** echar la soya al balde y cerrar la tapa.
- **C6** puerta: se abre, servo, LCD «PUERTA 0 %», LED rojo, buzzer, ventilador parado.
- **C7** puerta cerrada: LED verde, compuerta abre, ventilador gira.
- **C8** vista desde el Quest: rayos X del silo + los 3 valores (grabación interna del visor).
- **C9** muñequito dentro del balde con la cámara (si no se prende, solo la animación A4).

**Animaciones (las hace Claude en la etapa 3, con la maqueta 3D):**
A1 tablero dentro del modelo 3D (pantalla que cambia sola) · A2 operario simple poniéndose el Quest y su vista con
rayos X + 3 valores · A3 aire entrando por el piso perforado · A4 visión con IA: detecta a la persona, frena, alarma
· A5 predicción de humedad de 6 h dibujándose.

**Secuencia de la lámina 3 (~45 s, clips de 3-6 s sin transiciones), título por eje arriba:**
- **MONITOREO Y CONTROL DE PROCESOS:** C4 → A1 → C1 → C3 + A2 + C8
- **EFICIENCIA ENERGÉTICA:** C7 → A3 → C2 + A5
- **SEGURIDAD INDUSTRIAL:** C6 → A4 / C9

Graba y edita Daniel, esta noche, después de armar la maqueta.

---

## ETAPA 2 · Maqueta 3D súper detallada (`docs/maqueta/`)

- Igual a la maqueta real según `armado-por-etapas.html`: balde transparente, piso perforado (malla), ESP32,
  **3 DHT22** (abajo, arriba, afuera), **ventilador 12 V** con TIP31C, diodo y protoboard chica, **servo en la puerta
  del silo**, **LCD 16×2**, **LED rojo y LED verde** (indicadores), **buzzer** (alarma), jack DC del cargador 12 V.
- **Sin el potenciómetro.**
- Más color y más detalle. **Por etapas**, como el armado del circuito, para usarla al construir la maqueta real.
- Vista para las láminas: **explosión por capas** (además de la vista armada).
- Que sirva de base para las animaciones A1-A5 y la lámina 8.
- Reemplaza a `maqueta-3d-v2.html` como guía (la v2 se conserva con 🗄️).

---

## ETAPA 3 · Las láminas

| Lámina | Qué va |
|---|---|
| **1 · Gancho** | Nombre **Silo Inteligente** (solo en la lámina; repo, tablero y visor no cambian). Frase: **«Silo Inteligente: decide cuándo airear, a qué potencia, y te deja ver adentro sin entrar.»** Modelo 3D en mejor ángulo. |
| **2 · Problema** | El dolor real del operario, que vaya preparando la solución. Cifras que respalden el problema en los 3 ejes y en lo que resolvimos con IA y XR. **El año no se dice en voz**; la fuente con su año queda en chico. |
| **3 · Solución** | Demo en video: la secuencia de la etapa 1, con un título por eje arriba. Animaciones mejoradas de ventilar, visión con IA, rayos X en XR y predicción de humedad. |
| **4 · Beneficios** | 3 bloques: título = el eje, abajo 2 beneficios con su métrica de impacto. **Sin videos.** |
| **4b · Costos y negocio** | Lámina nueva, vistosa y simple, que hable de plata: costo de la maqueta, costo de implementación, modelo de negocio, cuánto ahorra y gana la empresa. |
| **5 · Competencia** | Lo que ya existe, mejor presentado (imagen de dominio público, fuente en chico). Lo nuestro: el cuadro de Silo Seguro con íconos, con lo más impactante. |
| **6 · Equipo** | Tarjetas al mismo peso (Daniel apenas más grande). **Solo título + cualidades con íconos, sin «aportes».** |
| **7 · Pedido** | **«Acceso a un silo real o a un banco de pruebas para medir el ahorro.»** (Daniel: el objetivo es ganar, no seguir el proyecto; nada de pilotos de 30 días ni Aceleratec.) Mejor diseño de «Hoy / Siguiente paso» con datos medidos. Frase final mejorada. |
| **8 · Bucle** | Se repite durante las preguntas, por partes: **Monitoreo** (los valores de cada sensor; clima húmedo afuera → no ventila; aire que seca → ventila) · **Energía** (no usa el 100 %; la IA analizando y prediciendo la humedad) · **Seguridad** (la puerta corta, alarma). Modelo 3D en explosión por capas. |

**Ejes:** 01 Monitoreo y control de procesos · 03 Seguridad industrial inteligente · 04 Eficiencia energética en planta.

### Lámina 6 · equipo (borrador)

| | Quién | Título | Cualidades |
|---|---|---|---|
| 🥽 | **Daniel Lozano** | Integración de IA y realidad mixta | 🧠 IA aplicada · 🥽 Apps inmersivas · 🔗 Integra todo el sistema |
| ⚡ | **Denzel** | Electrónica, firmware y modelo de negocio | 🔌 Circuitos · 💾 Firmware · 💰 Números del negocio |
| 💻 | **José Miguel** | Desarrollador full stack | 🗄️ Backend y datos · 📊 Dashboards · 🎨 Diseño y maqueta |
| 🔎 | **Orlando** | Investigación y validación | 🌾 Conoce el acopio · 🤝 Contacto con el campo · ✅ Valida datos y pruebas |

⚠️ El modelo de negocio lo armó el chat; Daniel pidió atribuirlo a Denzel. Recomendación: que Denzel lo lea y ajuste
10 min antes del Demo Day para poder defenderlo en las preguntas.

### Frase final (propuesta, falta el OK)

«El silo decide. El operario lo ve. El grano se salva.»

---

## Criterios por defecto (decididos al guardar este plan)

1. **La IA no decide la potencia.** La placa calcula y decide la ventilación; la IA predice la humedad del grano a
   6 h y solo puede frenar. «No usa el 100 %»: si el firmware no elige solo una potencia menor, va como simulado.
2. **Costos que faltan** (servo, LCD, LEDs, balde, malla…): precio de la investigación − 15 %, marcado «estimado».
3. **Ventilador con el cargador de 12 V** (como el armado nuevo); la 9 V es repuesto. **Sin potenciómetro.**
   ⬜ La tabla de `finanzas.html` todavía dice «Batería 9 V alimenta el ventilador» y lista el potenciómetro:
   corregirla en la etapa 3.
4. **Toda métrica que no se mida va marcada como simulada o estimada.** No se inventan cifras.
