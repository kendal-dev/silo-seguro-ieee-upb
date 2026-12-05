// Aviso de persona dentro del silo: cuando el ESP32 manda "persona":1 (o "estado":"persona"),
// aparece un cartel rojo grande que late sobre el silo, el silo se tiñe de rojo y suena un pitido corto.
// Cuando vuelve a 0, desaparece. La visión por computadora (herramientas/vision_persona.py) le avisa
// al ESP32; acá solo se muestra lo que el ESP32 informa. La IA puede frenar el ventilador, nunca prenderlo.
// Arranca solo (RuntimeInitializeOnLoadMethod), sin tocar Silo.unity. Hecho en el evento (sáb 05/12).
using UnityEngine;

public class AvisoPersona : MonoBehaviour
{
    [Tooltip("Metros por encima del borde del silo")]
    public float sobreElSilo = 0.18f;
    [Tooltip("Alto de la línea grande, en metros (EstiloSilo.AltoAlerta)")]
    public float altoAlerta = EstiloSilo.AltoAlerta;   // 🆕 05/12: reemplaza a «tamanoLetra» (otra unidad)
    [Tooltip("Sin lecturas del silo durante esto (s), el aviso se esconde: no se muestra un dato viejo")]
    public float sinDatosTras = 10f;
    [Tooltip("Latidos por segundo")]
    public float latido = 2f;

    static readonly string Texto = "PERSONA DENTRO\n<size=" + EstiloSilo.Tamano(EstiloSilo.AltoValor, EstiloSilo.AltoAlerta) + ">ventilador cortado</size>";
    const string TextoEtiqueta = "Persona dentro: ventilador cortado";
    static readonly Color Rojo = EstiloSilo.Rojo;
    static readonly int ColorId = Shader.PropertyToID("_BaseColor");

    bool persona; float ultimaLectura = -999f; bool visible;
    int lecturas, lecturasPisadas = -1;
    RayosX rayos; SiloWebSocket silo; float proximaBusqueda;
    GameObject cartel; TextMesh txt; PlacaTexto placa;
    Renderer tinte; MaterialPropertyBlock mpb;
    AudioSource fuente; AudioClip pitido;

    // Si la escena ya lo trae (ArmarSilo), no se duplica.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AutoArranque()
    {
        if (FindAnyObjectByType<AvisoPersona>() != null) return;
        new GameObject("Aviso persona").AddComponent<AvisoPersona>();
    }

    void Awake()
    {
        mpb = new MaterialPropertyBlock();

        // 🆕 05/12 (interfaz): texto nítido con placa oscura y borde rojo (EstiloSilo / PlacaTexto)
        placa = EstiloSilo.TextoConPlaca(transform, "Cartel persona", Vector3.zero, altoAlerta, TextAnchor.LowerCenter, TextAlignment.Center);
        cartel = placa.gameObject; txt = placa.txt;
        txt.fontStyle = FontStyle.Bold;
        placa.Poner(Texto); placa.ColorTexto(Rojo); placa.ColorBorde(Rojo);
        cartel.AddComponent<MirarCamara>();
        cartel.SetActive(false);

        CrearPitido();
    }

    void OnEnable()  { SiloWebSocket.AlLlegar += AlLlegar; }
    void OnDisable() { SiloWebSocket.AlLlegar -= AlLlegar; }

    void AlLlegar(LecturaSilo l)
    {
        if (l == null) return;
        persona = l.persona == 1 || l.estado == "persona";
        ultimaLectura = Time.time;
        lecturas++;
    }

    void LateUpdate()
    {
        // se busca el silo y la conexión una vez por segundo como mucho (no recorrer la escena por frame)
        if ((rayos == null || silo == null) && Time.time >= proximaBusqueda)
        {
            proximaBusqueda = Time.time + 1f;
            if (rayos == null) { rayos = FindAnyObjectByType<RayosX>(); if (rayos != null) CrearTinte(); }
            if (silo == null) silo = FindAnyObjectByType<SiloWebSocket>();
        }
        // sin conexión o sin lecturas recientes, el aviso se suelta: no se muestra un dato viejo
        bool enLinea = silo == null || silo.conectado;
        bool mostrar = persona && enLinea && Time.time - ultimaLectura <= sinDatosTras;

        if (mostrar != visible)
        {
            visible = mostrar;
            cartel.SetActive(visible);
            if (tinte != null) tinte.enabled = visible;
            // se soltó sin una lectura nueva (corte o datos viejos): RayosX no va a reescribir la etiqueta,
            // así que no se deja «Persona dentro» pegado
            if (!visible && persona && lecturasPisadas >= 0 && rayos != null && rayos.etiqueta != null)
                rayos.etiqueta.text = "Sin datos del silo";
            if (!visible) persona = false;
            lecturasPisadas = -1;
            if (visible && fuente != null && pitido != null) fuente.PlayOneShot(pitido, 0.8f);
        }
        if (!visible) return;

        // dónde: arriba del silo (o delante de la cámara si todavía no hay silo)
        Vector3 pos;
        if (rayos != null) pos = rayos.transform.position + Vector3.up * (rayos.alto + sobreElSilo);
        else
        {
            var cam = Camera.main;
            pos = cam != null ? cam.transform.position + cam.transform.forward * 1.2f : new Vector3(0f, 1.4f, 1.2f);
        }
        transform.position = pos;

        // latido: escala y brillo (sin crear nada por frame)
        float k = 0.5f + 0.5f * Mathf.Sin(Time.time * latido * 2f * Mathf.PI);
        cartel.transform.localScale = Vector3.one * (1f + 0.12f * k);
        Color c = Rojo; c.a = 0.65f + 0.35f * k; txt.color = c;

        if (tinte != null)
        {
            Color t = Rojo; t.a = 0.25f + 0.25f * k;
            mpb.SetColor(ColorId, t); tinte.SetPropertyBlock(mpb);
        }

        // la etiqueta de estado de los rayos X no conoce «persona»: RayosX la reescribe con cada lectura,
        // así que se la pisa una vez por lectura nueva mientras dure el aviso (no por frame: leer .text crea un string)
        if (lecturas != lecturasPisadas && rayos != null && rayos.etiqueta != null)
        {
            lecturasPisadas = lecturas;
            rayos.etiqueta.text = TextoEtiqueta;
        }
    }

    // Tinte: una funda transparente apenas más ancha que las capas, con el mismo material de los rayos X.
    // Si no hay material, no hay tinte (queda solo el cartel).
    void CrearTinte()
    {
        if (tinte != null || rayos.materialCapa == null) return;
        var c = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        Destroy(c.GetComponent<Collider>());
        c.name = "Tinte persona";
        c.transform.SetParent(rayos.transform, false);
        // el cilindro de Unity mide 2 de alto
        c.transform.localScale = new Vector3(rayos.radio * 2.15f, rayos.alto * 0.51f, rayos.radio * 2.15f);
        c.transform.localPosition = new Vector3(0f, rayos.alto * 0.5f, 0f);
        tinte = c.GetComponent<Renderer>();
        tinte.sharedMaterial = rayos.materialCapa;
        tinte.enabled = visible;
    }

    // Dos pitidos agudos cortos (2 × 120 ms a 1,2 kHz), generados al arrancar.
    void CrearPitido()
    {
        fuente = gameObject.AddComponent<AudioSource>();
        fuente.playOnAwake = false;
        fuente.spatialBlend = 0f;
        int fs = AudioSettings.outputSampleRate > 0 ? AudioSettings.outputSampleRate : 48000;
        int n = Mathf.RoundToInt(fs * 0.30f);
        var datos = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)fs;
            float tt = t < 0.15f ? t : t - 0.18f;
            float env = tt < 0f || tt > 0.12f ? 0f : Mathf.Sin(Mathf.PI * tt / 0.12f);
            datos[i] = 0.5f * env * Mathf.Sin(2f * Mathf.PI * 1200f * t);
        }
        pitido = AudioClip.Create("persona", n, 1, fs, false);
        pitido.SetData(datos, 0);
    }
}
