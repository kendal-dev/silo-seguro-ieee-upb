// Top 5 · punto 1: un cartel por sensor, a la altura real donde está el DHT22 dentro del balde.
// Muestra °C, % y la tendencia (sube / baja / estable) comparando con hace ~30 s.
// Se pone en el MISMO objeto que RayosX: toma de ahí el radio y el alto del balde.
// Hecho en el evento (sáb 05/12).
using UnityEngine;

public class CartelesSensores : MonoBehaviour
{
    [Tooltip("Altura del DHT22 de abajo, como fracción del alto del grano (0 = fondo, 1 = arriba)")]
    [Range(0f, 1f)] public float alturaAbajo = 0.15f;
    [Range(0f, 1f)] public float alturaArriba = 0.85f;
    [Tooltip("Cuánto sobresale el cartel del borde del balde, en metros")]
    public float separacion = 0.06f;
    [Tooltip("Alto de la línea del valor, en metros (EstiloSilo.AltoValor = 3 cm, legible a ~1 m)")]
    public float altoValor = EstiloSilo.AltoValor;   // 🆕 05/12: reemplaza a «tamanoLetra» (otra unidad: el valor viejo guardado en la escena ya no se usa)
    [Tooltip("Segundos hacia atrás para decidir la flecha")]
    public float ventanaFlecha = 30f;
    [Tooltip("Cambio mínimo en °C para que la flecha deje de estar quieta")]
    public float umbralFlecha = 0.3f;

    Cartel abajo, arriba, afuera;
    [Tooltip("Segundos con arriba clavado en 23,0 °C / 70 % para mostrar «sin sensor» (es el relleno del puente)")]
    public float rellenoTras = 60f;
    float rellenoDesde = -1f;

    class Cartel
    {
        public PlacaTexto placa;
        float tAnterior = float.NaN, tiempoAnterior;

        // 🆕 05/12 (interfaz): valor grande (°C y %), nombre chico arriba, tendencia en palabras
        // («sube» / «baja» / «estable»: sin depender de que la fuente tenga flechas) y el borde del color
        // del estado del grano. Los strings se arman solo cuando llega una lectura, nunca por frame.
        public void Poner(string nombre, Aire a, float ventana, float umbral, string fuente = null)
        {
            if (a == null) { Gris(nombre, "sin dato"); return; }
            string tendencia = "estable";
            if (float.IsNaN(tAnterior)) { tAnterior = a.T; tiempoAnterior = Time.time; }
            float d = a.T - tAnterior;
            if (d > umbral) tendencia = "sube"; else if (d < -umbral) tendencia = "baja";
            if (Time.time - tiempoAnterior >= ventana) { tAnterior = a.T; tiempoAnterior = Time.time; }

            Color estado = EstiloSilo.EstadoGrano(a.T, a.HR);
            string extra = string.IsNullOrEmpty(fuente) ? "" : "\n<size=" + TamChico + "><color=" + EstiloSilo.HexGris + ">" + fuente + "</color></size>";
            placa.Poner(string.Format("<size={0}><color={1}>{2}</color></size>\n{3:0.0} °C <size={0}><color={1}>{4}</color></size>\n{5:0} %{6}",
                                      TamChico, EstiloSilo.HexGris, nombre, a.T, tendencia, a.HR, extra));
            placa.ColorTexto(EstiloSilo.Tinta);
            placa.ColorBorde(estado);
        }

        public void Gris(string nombre, string que)
        {
            placa.Poner("<size=" + TamChico + ">" + nombre + "</size>\n" + que);
            placa.ColorTexto(EstiloSilo.Gris);
            placa.ColorBorde(EstiloSilo.Gris);
        }
    }

    // el nombre y la tendencia, a tamaño «detalle» dentro de un texto de tamaño «valor»
    static readonly int TamChico = EstiloSilo.Tamano(EstiloSilo.AltoDetalle, EstiloSilo.AltoValor);

    void Start()
    {
        // 06/12 07:55 (Daniel, en el visor): los 3 medidores más chicos y más separados del balde (se pisaban
        // con la consola). Va acá y no en los campos porque la escena guarda los valores viejos.
        altoValor = 0.022f; separacion = 0.10f;
        var rx = GetComponent<RayosX>();
        float radio = rx ? rx.radio : 0.12f, alto = rx ? rx.alto : 0.30f;
        float x = radio + separacion;
        // 06/12 08:05 (Daniel): los de ADENTRO a la izquierda y abajo (uno sobre otro, pegados al balde);
        // el de AFUERA a la derecha y más alto (abajo a la derecha está la perilla del ventilador).
        // 08:15: 6 cm hacia adelante (hacia quien mira) para verlos mejor
        abajo  = Crear("Abajo",  new Vector3(-(x + 0.03f), 0.04f, -0.06f));
        arriba = Crear("Arriba", new Vector3(-(x + 0.03f), 0.15f, -0.06f));
        afuera = Crear("Afuera", new Vector3(x + 0.06f, alto * 0.65f, -0.06f));
        abajo.Gris("Abajo", "…"); arriba.Gris("Arriba", "…"); afuera.Gris("Afuera", "…");
    }

    Cartel Crear(string nombre, Vector3 pos)
    {
        // 🆕 05/12 (interfaz): texto nítido (fontSize 128) con placa oscura y borde de estado (EstiloSilo)
        var p = EstiloSilo.TextoConPlaca(transform, "Cartel " + nombre, pos, altoValor, TextAnchor.MiddleCenter, TextAlignment.Center);
        p.gameObject.AddComponent<MirarCamara>();
        return new Cartel { placa = p };
    }

    void OnEnable()  { SiloWebSocket.AlLlegar += AlLlegar; }
    void OnDisable() { SiloWebSocket.AlLlegar -= AlLlegar; }

    // Qué dice el cartel de afuera según "afFuente" del ESP32. Si no vino, nada extra.
    static string Fuente(string f)
    {
        switch (f)
        {
            case "clima": return "clima Santa Cruz";
            case "sensor": return "sensor";
            case "viejo": return "dato viejo";
            case "ninguno": return "sin fuente";
            default: return null;
        }
    }

    void AlLlegar(LecturaSilo l)
    {
        if (abajo == null) return;
        if (l.abOk == 0) abajo.Gris("Abajo", "sin dato");          // 🆕 05/12 15:30: lo dice el firmware
        else abajo.Poner("Abajo", l.abajo, ventanaFlecha, umbralFlecha);
        // 🆕 05/12: arriba no tiene sensor: el puente manda 23/70 fijos. Si se queda clavado ahí más de 1 min, se dice.
        bool relleno = !string.IsNullOrEmpty(l.afFuente) && l.arriba != null
                       && Mathf.Abs(l.arriba.T - 23f) < 0.001f && Mathf.Abs(l.arriba.HR - 70f) < 0.001f;
        if (!relleno) rellenoDesde = -1f; else if (rellenoDesde < 0f) rellenoDesde = Time.time;
        if (l.arOk == 0) arriba.Gris("Arriba", "sin dato");        // 🆕 05/12 15:30: lo dice el firmware, sin esperar 1 min
        else if (relleno && Time.time - rellenoDesde > rellenoTras) arriba.Gris("Arriba", "sin sensor");
        else arriba.Poner("Arriba", l.arriba, ventanaFlecha, umbralFlecha);
        afuera.Poner("Afuera", l.afuera, ventanaFlecha, umbralFlecha, Fuente(l.afFuente));
    }
}
