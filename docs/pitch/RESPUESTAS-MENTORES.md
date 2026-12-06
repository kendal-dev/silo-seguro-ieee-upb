# Respuestas a los mentores (sáb 05/12, mañana)

Tres mentores preguntaron: (1) ¿ya existe en el mundo? (2) ¿el problema es real en Santa Cruz? (3) la IA está
sobredimensionada, «un cañón para matar una mosca». Todo dato de acá se verificó en la web el 05/12; lo que no se
pudo verificar está en la lista de «no decir».

## 1. ¿Ya existe? Sí. Decirlo antes que ellos.

> «Sí, ventilar según el aire de afuera ya existe: lo venden AGI, OPI y AgroLog, y hay patentes desde los años 70.
> No inventamos la física.»
>
> «Lo nuestro es llevar esa regla a un ESP32 que decide solo, sin internet ni suscripción, y que dice en pantalla
> por qué ventila o por qué no. Más la seguridad que los kits baratos no traen: la puerta corta el ventilador.»

- AGI BinManager, OPI Integris, AgroLog (incluso AgroLog Link, «para productores chicos»), Kepler Weber + Procer
  (Brasil, atiende Sudamérica). Patentes US 4.053.991 y US 4.522.335.
- Los trabajos con ESP32 que encontramos (MDPI 2025, Turquía 2021) **solo monitorean**: ninguno prende el ventilador.
- Ver el interior en 3D existe en pantalla plana; **en realidad mixta no encontramos nada**.
- 🔴 No decir: «el único para el chico», «nadie controla por el aire de afuera», «primera IA para silos».

## 2. ¿El problema existe en Santa Cruz?

> «Santa Cruz tiene el 85 % de la capacidad de silos de Bolivia: 381 silos, 3,67 millones de toneladas
> (Ministerio de Desarrollo Productivo). En 2025 se cosecharon 3,29 millones de toneladas de soya (ANAPO).»
>
> «Bolivia no publica cuánto se pierde dentro del silo. En Brasil, ESALQ-LOG midió que el almacenamiento es el
> 52 % de la pérdida poscosecha de soya. Si acá pasa lo mismo, son unas 20.000 toneladas por año: unos
> 11 millones de dólares.»

- Cuenta: 3,29 Mt × 1,17 % (pérdida poscosecha, Brasil 2020) × 52,3 % (parte del almacenamiento) ≈ 20.100 t ×
  USD 545/t (precio industria, MDPyEP feb 2025) ≈ **USD 11 M/año**. **Supuesto:** que Bolivia pierda como Brasil.
- Un silo de 5.000 t: ≈ 30 t ≈ **USD 16.700 por campaña**.
- Verano 2025-26: ANAPO bajó su proyección de 3 a 2,6 Mt por «factores climáticos adversos».
- Seguridad: Purdue, EE. UU. 2025: 21 atrapamientos en grano, 6 muertos. En la región: Palotina (Brasil, 2023,
  8 muertos por explosión), Itapúa y Loma Plata (Paraguay, 2026).
- 🔴 No decir (solo de una investigación preliminar, sin verificar): déficit de 848.604 t, «2 % de merma evitable», «80 % menos
  horas de ventilador», humedad de recibo boliviana del 13 %, accidentes en silos de Santa Cruz.

Fuentes: ANAPO en Correo del Sur (21/12/2025 y 27/03/2026) · MDPyEP/DGAPIEP, Programa de almacenamiento de
alimentos · ESALQ-LOG/USP en Agroanalysis (FGV) · MDPyEP, Complejo de oleaginosas, feb 2025 · Purdue, 2025 Summary
of Agricultural Confined Space-related Injuries and Fatalities (jul 2026).

## 3. ¿La IA está sobredimensionada? Sí, tienen razón.

> «Tiene razón: la decisión no es IA. Es una regla física de humedad del aire, la misma que usan los
> controladores comerciales. La elegimos a propósito: en un silo no queremos que nada adivine.»
>
> «Encima solo hay un aviso temprano: una tendencia que ve un punto que se calienta sin que el aire de afuera lo
> explique, antes del límite. El modelo de lenguaje lo sacamos: era un cañón para una mosca.»

**Viabilidad:**

> «Lo caro de un silo real no es la lógica: son los cables de sensores, el tablero eléctrico y la instalación.
> Un sistema comercial ronda los 10.000 dólares por silo. Nosotros apuntamos a la versión que un acopio mediano
> de Santa Cruz pueda pagar.»

- En un silo real, el controlador manda un **contactor o variador** del ventilador grande (varios HP, 220/380 V) y
  las sondas van en **cables colgados**. La regla no cambia.
- Inviable hoy: el DHT22 dentro del grano (polvo, condensación), 3 puntos de medición para un silo grande, el
  Quest como herramienta diaria del operador (sirve para capacitar y para mostrar al gerente).
- GSI GrainVue: unos USD 10.000 de equipo por silo + USD 200/año (Farm Progress).

## Lo que cambia si Daniel dice que sí

1. ✅ Hecho: la declaración ya no dice que corre Ollama (no corría).
2. ⬜ Guion lámina 5: «IA» → «aviso temprano». ~5 min + la lámina, ~10 min.
3. ⬜ Lámina de viabilidad: contactor + cables + «USD 10.000 por silo». ~10 min.
4. ⬜ Tablero: la palabra «IA» → «Aviso temprano». ~10 min.
5. ⬜ No pelear el premio «mejor IA»: pelear el eje 01 con «elegimos lo más simple que funciona».
6. ⬜ Con sensores reales: 10 pruebas con la mano para medir cuántos segundos antes avisa. Es el único número que
   se podría decir.
