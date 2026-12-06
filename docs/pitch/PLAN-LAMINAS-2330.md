# Plan de ejecución por etapas · láminas, maqueta 3D y video · dom 06/12

Lo que Daniel decidió en el chat del XR + IA (sáb 05/12, 23:30 → dom 06/12, 00:10).
**No se ejecuta hasta que Daniel diga «ya».** Después, etapa por etapa, en este orden, y cada etapa se cierra con
su commit (kendal-dev, sin firmas de IA).
Este chat trabaja `docs/pitch/` desde ahora (Daniel, 05/12).

**Plazos:** código congelado domingo 12:00 · Demo Day 14:00 · pitch 3:00 + 2:00 de preguntas.
**Las láminas también se cierran a las 12:00.** Presenta solo Daniel; el video lo acompaña mientras habla.
**En voz también se dice «Silo Inteligente».**
**Formato:** se trabaja el HTML a fondo; el PDF se exporta recién al final (etapa 5).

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

Graba y edita Daniel, esta noche, después de armar la maqueta. Los clips van en `docs/pitch/video/` (fuera de
Git; índice en `video/LEEME-video.md`). C8 con la grabación interna del visor. C9: **se prende la cámara (8083)
después de las 06:00**, para no mandarle órdenes a la placa mientras mide la noche. La duración de la lámina 3 se
ajusta a lo que duren los clips; todo el pitch entra en 3:00.

---

## ETAPA 2 · Maqueta 3D súper detallada ✅ (`docs/maqueta/`)

✅ Hecha el 06/12 a las 01:00: `docs/maqueta/maqueta-3d-v3.html` (índice en `docs/maqueta/LEEME-maqueta.md`).
Para las láminas: `?vista=explosion&foto=1&etiq=0` · `?vista=terminada&estado=ventila&foto=1`.


- Igual a la maqueta real según `armado-por-etapas.html`: balde transparente, piso perforado (malla), ESP32,
  **3 DHT22** (abajo, arriba, afuera), **ventilador 12 V** con TIP31C, diodo y protoboard chica, **servo en la puerta
  del silo**, **LCD 16×2**, **LED rojo y LED verde** (indicadores), **buzzer** (alarma), jack DC del cargador 12 V.
- **Sin el potenciómetro.**
- Más color y más detalle, en balance (Daniel deja el estilo a criterio). **Por etapas**, como el armado del
  circuito: **es LA guía para armar la maqueta real** (las plantillas en PDF ya no se usan).
- Vista para las láminas: **explosión por capas** (además de la vista armada).
- Que sirva de base para las animaciones A1-A5 y la lámina 8.
- Reemplaza a `maqueta-3d-v2.html` como guía (la v2 se conserva con 🗄️).

---

## ETAPA 2b · Firmware: la potencia depende de cuánto seca el aire (Daniel eligió, 06/12) ✅ escrita

✅ 06/12, 01:30: `POTENCIA_VARIABLE 1`, 50-100 % en pasos de 10 (`POT_MIN` 50). Compila (80 % de la flash). 🔴 **Sin cargar**: Denzel la carga y prueba después de las 06:00. Si a 50 % no arranca, subir `POT_MIN`.

- Hoy (`firmware/silo_seguro/silo_seguro.ino`, línea 405) ventila **siempre al 80 %** o al 0 %. El gancho dice «a qué
  potencia»: hay que hacerlo verdad.
- Cambio: cuando `necesita && sirve`, la potencia sube con cuánto seca el aire de afuera (diferencia de humedad
  absoluta adentro − afuera): poco margen → potencia baja, mucho margen → alta. Con un piso para que el ventilador
  arranque y un techo. Las paradas (puerta, persona, sonda) siguen ganando y la IA sigue sin poder prender.
- Dueño: **Denzel** (firmware). Claude puede dejarle el cambio escrito y compilado para que lo revise.
- 🔴 **Se carga a la placa y se prueba recién después de las 06:00** (la placa mide la noche) y antes de las 12:00.
  Si no anda a tiempo, vuelve el firmware del 80 % y la frase se explica con «ventila al 80 %, no al 100 %».
- Lo que el visor, el tablero y la IA muestran del `duty` tiene que seguir funcionando con valores distintos de 80.

## ETAPA 3 · Investigación a fondo ✅

✅ 06/12: las cifras del problema ya estaban verificadas el 05/12 (`RESPUESTAS-MENTORES.md`, `finanzas.html`). Nuevo: 20-60 % menos horas de ventilador y energía con control automático (Clemson, extensión agrícola) y hasta 40 % menos energía que el control manual (HGCA, vía Farmers Weekly). Precios de AGI y OPI: no publicados (se cotizan); queda GSI GrainVue USD 10.000 + 200/año. Precios del servo y la LCD en Bolivia: no aparecen en la web; se dejaron como «prestados».

- Cifras con fuente del problema en los 3 ejes: pérdidas de grano en el almacenamiento, energía de la aireación,
  accidentes en silos (atrapamiento, gases). **El año no se dice en voz; la fuente con su año, en chico.**
- Competencia: las soluciones más impactantes que se puedan mostrar, con lo que hacen y lo que no.
- Precios que faltan en `finanzas.html` (investigación − 15 %, «estimado») y referencias del modelo de negocio.
- Sin fuente, la cifra no va.

## ETAPA 4 · Las láminas ✅ (primera versión)

✅ 06/12, 01:40: `pitch-v2.html` (se arma con `python -I generar-v2.py` desde `v2.plantilla.html`; guion en `GUION-V2.md`). 8 láminas en 3:00 + la 8 en bucle. Revisar todo sin esperar: `pitch-v2.html?todo=1`. Precio propuesto en la lámina de costos: < USD 3.000 de instalación y USD 25/mes (lo eligió Claude; Daniel puede cambiarlo).

| Lámina | Qué va |
|---|---|
| **1 · Gancho** | Nombre **Silo Inteligente** (solo en la lámina; repo, tablero y visor no cambian). Frase: **«Silo Inteligente: decide cuándo airear, a qué potencia, y te deja ver adentro sin entrar.»** Modelo 3D en mejor ángulo. |
| **2 · Problema** | El dolor real del operario, que vaya preparando la solución. Cifras que respalden el problema en los 3 ejes y en lo que resolvimos con IA y XR. **El año no se dice en voz**; la fuente con su año queda en chico. |
| **3 · Solución** | Demo en video: la secuencia de la etapa 1, con un título por eje arriba. Animaciones mejoradas de ventilar, visión con IA, rayos X en XR y predicción de humedad. |
| **4 · Beneficios** | 3 bloques: título = el eje, abajo 2 beneficios con su métrica de impacto. **Sin videos.** Los 6 los elige Claude: los más impactantes. |
| **4b · Costos y negocio** | Lámina nueva, vistosa y simple, que hable de plata: costo de la maqueta, costo de implementación, modelo de negocio, cuánto ahorra y gana la empresa. |
| **5 · Competencia** | Lo que ya existe, mejor presentado (imagen de dominio público, fuente en chico). Lo nuestro: el cuadro de Silo Seguro con íconos, con lo más impactante. |
| **6 · Equipo** | Tarjetas al mismo peso (Daniel apenas más grande). **Solo título + cualidades con íconos, sin «aportes».** Nombre del equipo: **SekaiXR Labs** (también en la lámina 1). |
| **7 · Pedido** | **«Acceso a un silo real o a un banco de pruebas para medir el ahorro.»** (Daniel: el objetivo es ganar, no seguir el proyecto; nada de pilotos de 30 días ni Aceleratec.) Mejor diseño de «Hoy / Siguiente paso» con datos medidos. Frase final mejorada. |
| **8 · Bucle** | **Fuera de los 3:00** (el pitch son las láminas 1 a 7). Queda en bucle mientras el jurado pregunta, por partes: **Monitoreo** (los valores de cada sensor; clima húmedo afuera → no ventila; aire que seca → ventila) · **Energía** (no usa el 100 %; la IA analizando y prediciendo la humedad) · **Seguridad** (la puerta corta, alarma). Modelo 3D en explosión por capas. |

**Ejes:** 01 Monitoreo y control de procesos · 03 Seguridad industrial inteligente · 04 Eficiencia energética en planta.

### Lámina 6 · equipo (borrador)

| | Quién | Título | Cualidades |
|---|---|---|---|
| 🥽 | **Daniel Lozano** | Integración de IA y realidad mixta | 🧠 IA aplicada · 🥽 Apps inmersivas · 🔗 Integra todo el sistema |
| ⚡ | **Denzel** | Electrónica, firmware y modelo de negocio | 🔌 Circuitos · 💾 Firmware · 💰 Números del negocio |
| 💻 | **José Miguel** | Desarrollador full stack | 🗄️ Backend y datos · 📊 Dashboards · 🎨 Diseño y maqueta |
| 🔎 | **Orlando** | Investigación y control de procesos | 🔍 Investigación del problema · ⚙️ Control de procesos · ✅ Validación de datos |

🗄️ Decía «🌾 Conoce el acopio · 🤝 Contacto con el campo»: Daniel aclaró que Orlando no conoce el acopio ni tiene
contacto con el campo (06/12).

⚠️ El modelo de negocio lo armó el chat; Daniel pidió atribuirlo a Denzel. Recomendación: que Denzel lo lea y ajuste
10 min antes del Demo Day para poder defenderlo en las preguntas.

### Frase final (elegida por Daniel, 06/12)

**«Menos rondas a ciegas, menos energía perdida, cero personas en riesgo.»** Nombra los 3 ejes en orden.
Daniel mantiene «cero»: el equipo lo va a perfeccionar. Si el jurado pregunta, lo que ya anda: la puerta corta y la
cámara frena si ve a alguien (firmware, línea 402).
🗄️ Propuesta anterior: «El silo decide. El operario lo ve. El grano se salva.»

### La carta de seguridad (Daniel: no la estábamos mostrando)

Lo de seguridad que ya existe va visible en las láminas 3, 4, 5 y 8, no solo como un clip: **la puerta corta la
orden al ventilador (medido: «PUERTA 0 %»)** · **la visión local detecta a una persona y solo puede frenar** · LED
rojo + buzzer de alarma · la IA nunca prende. En competencia, es la columna que nos diferencia.

### Modelo de negocio (elegido por Claude, a pedido de Daniel)

**Instalación por silo + suscripción mensual** (monitoreo, IA y vista XR). Ingreso recurrente y entrada baja para el
acopio: lo más viable para un jurado. Números de `finanzas.html` + la investigación de la etapa 3.

### Fotos

Daniel saca fotos especiales (sin caras) para las láminas; mientras tanto se usan las que hay.

---

## ETAPA 5 · Cierre

✅ 06/12, 01:20: PDF de respaldo `pitch-v2.pdf` (8 láminas, sin el bucle; el 3D va como foto) con `python -I exportar-v2.py`.
Placa midiendo sin cortes a las 01:14.

**Lo que queda, en orden y con dueño:**
1. ⬜ **Daniel, esta noche:** grabar los clips con los nombres de `video/LEEME-video.md` (C1, C2 y C4 ya se pueden; los que tocan la placa, después de las 06:00).
2. ⬜ **Denzel, después de las 06:00:** cargar el firmware de potencia variable y mirar que el ventilador arranque a 50 %. Si no anda, `POTENCIA_VARIABLE 0` y en la lámina 4 «50-100 %» pasa a «80 %».
3. ⬜ **07:00, desde `ia/`:** `python ahorro_serie.py --anoche`. Si dice al menos 432 de 480 minutos, el número va a la lámina 4 (Energía) como «medido en una noche». Si no, no se pone.
4. ⬜ **Daniel:** revisar el pitch (`pitch-v2.html?todo=1`) y el precio propuesto de la lámina 5. Con los clips puestos, ensayar los 3:00 y ajustar `DEMO` en `v2.plantilla.html` a lo que duren.
5. ⬜ Después de cualquier cambio: `python -I exportar-v2.py` (arma el HTML y el PDF) y commit. **Cierre a las 12:00.**

## Criterios por defecto (decididos al guardar este plan)

1. **La IA no decide la potencia.** La placa calcula y decide la ventilación; la IA predice la humedad del grano a
   6 h y solo puede frenar. «No usa el 100 %»: si el firmware no elige solo una potencia menor, va como simulado.
2. **Costos que faltan** (servo, LCD, LEDs, balde, malla…): precio de la investigación − 15 %, marcado «estimado».
3. **Ventilador con el cargador de 12 V** (como el armado nuevo); la 9 V es repuesto. **Sin potenciómetro.**
   ⬜ La tabla de `finanzas.html` todavía dice «Batería 9 V alimenta el ventilador» y lista el potenciómetro:
   corregirla en la etapa 4.
4. **Toda métrica que no se mida va marcada como simulada o estimada.** No se inventan cifras.
