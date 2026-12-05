// Top 5 · punto 1: un cartel por sensor, a la altura real donde está el DHT22 dentro del balde.
// Muestra °C, % y una flecha (sube / baja / quieto) comparando con hace ~30 s.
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
    public float tamanoLetra = 0.0045f;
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
        public TextMesh txt;
        float tAnterior = float.NaN, tiempoAnterior;

        public void Poner(string nombre, Aire a, float ventana, float umbral, string fuente = null)
        {
            if (a == null) { txt.text = nombre + "\n— sin dato —"; txt.color = Color.gray; return; }
            if (!string.IsNullOrEmpty(fuente)) nombre += "\n" + fuente;   // 🆕 05/12: de dónde sale el dato
            // flecha: compara con la lectura guardada hace ≥ ventana segundos
            string flecha = "=";
            if (float.IsNaN(tAnterior)) { tAnterior = a.T; tiempoAnterior = Time.time; }
            float d = a.T - tAnterior;
            if (d > umbral) flecha = "↑"; else if (d < -umbral) flecha = "↓";
            if (Time.time - tiempoAnterior >= ventana) { tAnterior = a.T; tiempoAnterior = Time.time; }

            txt.text = string.Format("{0}\n{1:0.0} °C {2}\n{3:0} %", nombre, a.T, flecha, a.HR);
            txt.color = RayosX.Riesgo(a.T, a.HR);
        }
    }

    void Start()
    {
        var rx = GetComponent<RayosX>();
        float radio = rx ? rx.radio : 0.12f, alto = rx ? rx.alto : 0.30f;
        float x = radio + separacion;
        abajo  = Crear("Abajo",  new Vector3(x, alto * alturaAbajo, 0f));
        arriba = Crear("Arriba", new Vector3(x, alto * alturaArriba, 0f));
        // afuera: del otro lado, a media altura y más lejos, porque es el aire exterior
        afuera = Crear("Afuera", new Vector3(-(x + separacion), alto * 0.5f, 0f));
        abajo.txt.text = arriba.txt.text = afuera.txt.text = "…";
    }

    Cartel Crear(string nombre, Vector3 pos)
    {
        var go = new GameObject("Cartel " + nombre);
        go.transform.SetParent(transform, false);
        go.transform.localPosition = pos;
        var t = go.AddComponent<TextMesh>();
        // sin fuente asignada, un TextMesh creado por código no se ve
        var fuente = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.font = fuente; go.GetComponent<MeshRenderer>().sharedMaterial = fuente.material;
        t.characterSize = tamanoLetra; t.fontSize = 64;
        t.anchor = TextAnchor.MiddleCenter; t.alignment = TextAlignment.Center;
        go.AddComponent<MirarCamara>();
        return new Cartel { txt = t };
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
        abajo.Poner("Abajo", l.abajo, ventanaFlecha, umbralFlecha);
        // 🆕 05/12: arriba no tiene sensor: el puente manda 23/70 fijos. Si se queda clavado ahí más de 1 min, se dice.
        bool relleno = !string.IsNullOrEmpty(l.afFuente) && l.arriba != null
                       && Mathf.Abs(l.arriba.T - 23f) < 0.001f && Mathf.Abs(l.arriba.HR - 70f) < 0.001f;
        if (!relleno) rellenoDesde = -1f; else if (rellenoDesde < 0f) rellenoDesde = Time.time;
        if (relleno && Time.time - rellenoDesde > rellenoTras) { arriba.txt.text = "Arriba\nsin sensor"; arriba.txt.color = Color.gray; }
        else arriba.Poner("Arriba", l.arriba, ventanaFlecha, umbralFlecha);
        afuera.Poner("Afuera", l.afuera, ventanaFlecha, umbralFlecha, Fuente(l.afFuente));
    }
}
