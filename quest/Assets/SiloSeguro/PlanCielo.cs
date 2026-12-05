// Top 5 · puntos 2 y 3: lee la IA del silo (ia/servidor_ia.py, puerto 8082) y dibuja:
//   · EL PLAN EN EL CIELO: 24 bolitas en arco sobre el silo, una por hora.
//       verde fuerte = las dos IA (clima y sensores) dicen que seca · verde que late = solo una · gris = no seca.
//       debajo de cada bolita, un punto amarillo (sol) o azul (luna).
//   · EL PUNTO CALIENTE: una mancha roja que late en la capa de abajo cuando la IA lo detecta.
// El plan no prende nada: solo informa. La IA solo puede frenar.
// Se pone en el MISMO objeto que RayosX. Hecho en el evento (sáb 05/12).
using System;
using System.Collections.Concurrent;
using UnityEngine;
using Meta.Net.NativeWebSocket;

[Serializable] public class HoraPlan { public string hora; public string sol_o_luna; public bool clima_seca; public bool sensores_seca; public string acuerdo; }
[Serializable] public class PuntoCaliente { public bool alerta; public float umbral_c_h; public float sube_abajo_c_h; public float sube_afuera_c_h; }
[Serializable] public class PlanIA { public string generado; public HoraPlan[] horas; public PuntoCaliente punto_caliente; }

public class PlanCielo : MonoBehaviour
{
    [Tooltip("Vacío = usa la misma máquina que SiloWebSocket, puerto 8082")]
    public string url = "";
    public float radioArco = 0.28f;    // metros
    public float alturaArco = 0.45f;   // sobre la base del silo
    public float tamBolita = 0.018f;

    readonly ConcurrentQueue<string> cola = new ConcurrentQueue<string>();
    WebSocket ws; float reintento;
    Transform[] bolitas = new Transform[24]; Renderer[] rBolitas = new Renderer[24]; Renderer[] rAstro = new Renderer[24];
    string[] acuerdo = new string[24];
    Transform mancha; Renderer rMancha; bool caliente;
    MaterialPropertyBlock mpb; static readonly int ColorId = Shader.PropertyToID("_BaseColor");
    // 🆕 05/12 (interfaz): la paleta sale de EstiloSilo (la misma del tablero)
    static readonly Color Verde = EstiloSilo.Verde, Gris = EstiloSilo.Gris,
                          Sol = EstiloSilo.Ambar, Luna = EstiloSilo.Agua, Rojo = EstiloSilo.Rojo;
    PlacaTexto leyenda;

    void Start()
    {
        mpb = new MaterialPropertyBlock();
        var rx = GetComponent<RayosX>();
        var mat = rx ? rx.materialCapa : null;
        for (int i = 0; i < 24; i++)
        {
            // arco de 180° detrás del silo, de izquierda (ahora) a derecha (+23 h)
            float a = Mathf.PI * (1f - i / 23f);
            var p = new Vector3(Mathf.Cos(a) * radioArco, alturaArco + Mathf.Sin(a) * radioArco * 0.35f, 0.05f);
            bolitas[i] = Esfera("Hora " + i, p, tamBolita, mat, out rBolitas[i]);
            Esfera("Astro " + i, p + Vector3.down * (tamBolita * 1.6f), tamBolita * 0.45f, mat, out rAstro[i]);
            Pintar(rBolitas[i], Gris, 0.35f); Pintar(rAstro[i], Gris, 0.2f);
        }
        float alto = rx ? rx.alto : 0.30f, radio = rx ? rx.radio : 0.12f;
        mancha = Esfera("Punto caliente", new Vector3(radio * 0.4f, alto / 12f, 0f), radio * 0.6f, mat, out rMancha);
        mancha.gameObject.SetActive(false);

        // 🆕 05/12 (interfaz): leyenda con placa encima del arco, para que las bolitas se entiendan solas
        float yLeyenda = alturaArco + radioArco * 0.35f + 0.05f;
        leyenda = EstiloSilo.TextoConPlaca(transform, "Leyenda plan", new Vector3(0f, yLeyenda, 0.05f), EstiloSilo.AltoDetalle,
                                           TextAnchor.LowerCenter, TextAlignment.Center);
        leyenda.Poner("Plan de secado · próximas 24 h\n<size=" + EstiloSilo.Tamano(EstiloSilo.AltoMinimo, EstiloSilo.AltoDetalle) + "><color=" + EstiloSilo.HexGris
                      + ">izquierda: ahora · derecha: +23 h · <color=" + EstiloSilo.HexVerde + ">verde</color> = seca · gris = no</color></size>");
        leyenda.ColorBorde(Gris);
        leyenda.gameObject.AddComponent<MirarCamara>();
        Conectar();
    }

    Transform Esfera(string n, Vector3 pos, float d, Material m, out Renderer r)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Destroy(go.GetComponent<Collider>());
        go.name = n; go.transform.SetParent(transform, false);
        go.transform.localPosition = pos; go.transform.localScale = Vector3.one * d;
        r = go.GetComponent<Renderer>(); if (m) r.sharedMaterial = m;
        return go.transform;
    }

    void Pintar(Renderer r, Color c, float alfa) { c.a = alfa; mpb.SetColor(ColorId, c); r.SetPropertyBlock(mpb); }

    string Url()
    {
        if (!string.IsNullOrEmpty(url)) return url;
        var s = FindAnyObjectByType<SiloWebSocket>();
        try { if (s) return "ws://" + new Uri(s.url).Host + ":8082"; } catch (Exception) { }
        return "ws://localhost:8082";
    }

    async void Conectar()
    {
        var esta = new WebSocket(Url()); ws = esta;
        esta.OnMessage += (data, off, len) => { if (esta == ws) cola.Enqueue(System.Text.Encoding.UTF8.GetString(data, off, len)); };
        esta.OnClose += (c) => { if (esta == ws) reintento = Time.time + 5f; };
        esta.OnError += (e) => { if (esta == ws) reintento = Time.time + 5f; };
        try { await esta.Connect(); } catch (Exception) { if (esta == ws) reintento = Time.time + 5f; }
    }

    void Update()
    {
        while (cola.TryDequeue(out var json))
        {
            try { Aplicar(JsonUtility.FromJson<PlanIA>(json)); }
            catch (Exception e) { Debug.LogWarning("Plan IA: JSON raro " + e.Message); }
        }
        if (reintento > 0f && Time.time > reintento) { reintento = 0f; Conectar(); }

        // latido: las horas «punteado» y la mancha roja
        float lat = 0.5f + 0.5f * Mathf.Sin(Time.time * 4f);
        for (int i = 0; i < 24; i++)
            if (acuerdo[i] == "punteado") Pintar(rBolitas[i], Verde, 0.2f + 0.5f * lat);
        if (caliente)
        {
            Pintar(rMancha, Rojo, 0.35f + 0.45f * lat);
            mancha.localScale = Vector3.one * (GetComponent<RayosX>() ? GetComponent<RayosX>().radio : 0.12f) * (0.5f + 0.2f * lat);
        }
    }

    void Aplicar(PlanIA p)
    {
        if (p == null) return;
        if (p.horas != null)
            for (int i = 0; i < 24; i++)
            {
                var h = i < p.horas.Length ? p.horas[i] : null;
                acuerdo[i] = h?.acuerdo;
                if (h == null) { Pintar(rBolitas[i], Gris, 0.15f); continue; }
                if (h.acuerdo == "fuerte") Pintar(rBolitas[i], Verde, 0.9f);
                else if (h.acuerdo != "punteado") Pintar(rBolitas[i], Gris, 0.35f);
                Pintar(rAstro[i], h.sol_o_luna == "sol" ? Sol : Luna, 0.8f);
            }
        caliente = p.punto_caliente != null && p.punto_caliente.alerta;
        mancha.gameObject.SetActive(caliente);
    }

    void OnDestroy() { if (ws != null) { var w = ws; ws = null; _ = w.Close(); } }
}
