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

[Serializable] public class HoraPlan { public string hora; public string sol_o_luna; public bool clima_seca; public bool sensores_seca; public string acuerdo; public float afuera_T = -99f; public float afuera_HR = -1f; }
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

    // 🆕 06/12 08:05 (Daniel: «más dinámico, con una animación según el clima»). Solo dibuja lo que manda la IA:
    //   · las bolitas ondulan como una ola y la de «ahora» late más grande;
    //   · a la izquierda del arco (la hora de ahora) el clima: sol con rayos que giran si el aire seca de día,
    //     luna si es de noche, y gotas que caen si el plan dice que el aire de afuera NO seca (aire húmedo,
    //     no lluvia: el texto dice «aire húmedo»);
    //   · la leyenda dice la temperatura y la humedad de afuera de ahora y desde qué hora seca.
    Transform[] astros = new Transform[24]; Vector3[] baseBolita = new Vector3[24];
    Transform clima, giroRayos; Renderer rAstroGrande;
    Renderer[] rRayos = new Renderer[8];
    Transform[] gotas = new Transform[14]; Renderer[] rGotas = new Renderer[14];
    bool humedoAhora, solAhora = true, hayPlan;
    string ultimaLeyenda;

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
            astros[i] = Esfera("Astro " + i, p + Vector3.down * (tamBolita * 1.6f), tamBolita * 0.45f, mat, out rAstro[i]);
            baseBolita[i] = p;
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
        ArmarClima(mat);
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

    void ArmarClima(Material mat)
    {
        clima = new GameObject("Clima ahora").transform;
        clima.SetParent(transform, false);
        clima.localPosition = new Vector3(-radioArco - 0.07f, alturaArco + 0.07f, 0.05f);
        clima.gameObject.AddComponent<MirarCamara>();
        var astro = Esfera("Astro grande", Vector3.zero, 0.045f, mat, out rAstroGrande);
        astro.SetParent(clima, false); astro.localPosition = Vector3.zero;
        giroRayos = new GameObject("Rayos").transform; giroRayos.SetParent(clima, false);
        for (int i = 0; i < 8; i++)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(go.GetComponent<Collider>());
            go.name = "Rayo " + i; go.transform.SetParent(giroRayos, false);
            float a = i * 45f;
            go.transform.localRotation = Quaternion.Euler(0f, 0f, a);
            go.transform.localPosition = Quaternion.Euler(0f, 0f, a) * new Vector3(0f, 0.04f, 0f);
            go.transform.localScale = new Vector3(0.005f, 0.016f, 0.005f);
            rRayos[i] = go.GetComponent<Renderer>(); if (mat) rRayos[i].sharedMaterial = mat;
        }
        for (int i = 0; i < gotas.Length; i++)
        {
            var g = Esfera("Gota " + i, Vector3.zero, 0.008f, mat, out rGotas[i]);
            g.SetParent(clima, false);
            g.localPosition = new Vector3(UnityEngine.Random.Range(-0.045f, 0.045f), -UnityEngine.Random.Range(0.03f, 0.14f), 0f);
            g.localScale = new Vector3(0.006f, 0.011f, 0.006f);
        }
        clima.gameObject.SetActive(false);   // aparece cuando llega el primer plan
    }

    void AnimarClima(float lat)
    {
        if (clima == null || !hayPlan) return;
        Color astro = solAhora ? Sol : Luna;
        Pintar(rAstroGrande, astro, humedoAhora ? 0.55f : 0.75f + 0.2f * lat);
        clima.GetChild(0).localScale = Vector3.one * (0.045f * (1f + 0.06f * lat));
        bool rayos = solAhora && !humedoAhora;
        giroRayos.gameObject.SetActive(rayos);
        if (rayos)
        {
            giroRayos.localRotation = Quaternion.Euler(0f, 0f, Time.time * 25f);
            for (int i = 0; i < 8; i++) Pintar(rRayos[i], Sol, 0.5f + 0.4f * lat);
        }
        for (int i = 0; i < gotas.Length; i++)
        {
            gotas[i].gameObject.SetActive(humedoAhora);
            if (!humedoAhora) continue;
            var p = gotas[i].localPosition;
            p.y -= (0.05f + 0.01f * (i % 3)) * Time.deltaTime;
            if (p.y < -0.15f) { p.y = -0.03f; p.x = UnityEngine.Random.Range(-0.045f, 0.045f); }
            gotas[i].localPosition = p;
            Pintar(rGotas[i], Luna, Mathf.Clamp01((p.y + 0.15f) / 0.06f) * 0.8f);   // se apagan al caer
        }
    }

    void Pintar(Renderer r, Color c, float alfa) { c.a = alfa; mpb.SetColor(ColorId, c); r.SetPropertyBlock(mpb); }

    string Url()
    {
        if (!string.IsNullOrEmpty(url)) return url;
        var s = FindAnyObjectByType<SiloWebSocket>();
        try { if (s) return "ws://" + s.HostLaptop() + ":8082"; } catch (Exception) { }
        return "ws://localhost:8082";
    }

    float inicioIA; volatile bool abierto; string pendiente;
    async void Conectar()
    {
        inicioIA = Time.time; abierto = false;
        var esta = new WebSocket(Url()); ws = esta;
        esta.OnOpen += () => { if (esta == ws) abierto = true; };
        esta.OnMessage += (data, off, len) => { if (esta == ws) cola.Enqueue(System.Text.Encoding.UTF8.GetString(data, off, len)); };
        esta.OnClose += (c) => { if (esta == ws) { abierto = false; reintento = Time.time + 5f; } };
        esta.OnError += (e) => { if (esta == ws) { abierto = false; reintento = Time.time + 5f; } };
        try { await esta.Connect(); } catch (Exception) { if (esta == ws) reintento = Time.time + 5f; }
    }

    void Update()
    {
        while (cola.TryDequeue(out var trozo))
        {
            var json = JuntarJson.Juntar(ref pendiente, trozo); if (json == null) continue;
            try { Aplicar(JsonUtility.FromJson<PlanIA>(json)); }
            catch (Exception e) { Debug.LogWarning("Plan IA: JSON raro " + e.Message); }
        }
        if (reintento > 0f && Time.time > reintento) { reintento = 0f; Conectar(); }
        // 06/12 08:15: conexión colgada 8 s = se suelta y se prueba de nuevo (igual que PanelDecisiones)
        if (!abierto && reintento == 0f && Time.time - inicioIA > 8f) { var w = ws; ws = null; try { if (w != null) _ = w.Close(); } catch (Exception) { } Conectar(); }

        // latido: las horas «punteado» y la mancha roja
        float lat = 0.5f + 0.5f * Mathf.Sin(Time.time * 4f);
        for (int i = 0; i < 24; i++)
        {
            if (acuerdo[i] == "punteado") Pintar(rBolitas[i], Verde, 0.2f + 0.5f * lat);
            // la ola: cada bolita sube y baja un poco, corrida respecto de la anterior
            Vector3 ola = Vector3.up * (0.006f * Mathf.Sin(Time.time * 2f - i * 0.45f));
            bolitas[i].localPosition = baseBolita[i] + ola;
            astros[i].localPosition = baseBolita[i] + ola + Vector3.down * (tamBolita * 1.6f);
        }
        bolitas[0].localScale = Vector3.one * tamBolita * (1.35f + 0.3f * lat);   // «ahora» late más grande
        AnimarClima(lat);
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
        if (p.horas != null && p.horas.Length > 0 && p.horas[0] != null)
        {
            var h0 = p.horas[0];
            hayPlan = true;
            solAhora = h0.sol_o_luna != "luna";
            humedoAhora = h0.acuerdo == "no";
            if (clima != null && !clima.gameObject.activeSelf) clima.gameObject.SetActive(true);
            string chico = "<size=" + EstiloSilo.Tamano(EstiloSilo.AltoMinimo, EstiloSilo.AltoDetalle) + ">";
            string ahora = h0.afuera_HR >= 0f
                ? string.Format("Afuera ahora: {0:0.0} °C · {1:0} %", h0.afuera_T, h0.afuera_HR)
                : "Afuera ahora";
            ahora += humedoAhora ? " · <color=" + EstiloSilo.HexGris + ">aire húmedo, no seca</color>"
                   : h0.acuerdo == "fuerte" ? " · <color=" + EstiloSilo.HexVerde + ">seca</color>" : " · seca a medias";
            string proxima = "en las próximas 24 h el aire no seca";
            for (int i = 0; i < p.horas.Length && i < 24; i++)
                if (p.horas[i] != null && p.horas[i].acuerdo == "fuerte" && p.horas[i].hora != null && p.horas[i].hora.Length >= 16)
                { proxima = i == 0 ? "ahora seca" : "seca desde las " + p.horas[i].hora.Substring(11, 5); break; }
            string s = "Plan de secado · próximas 24 h\n" + chico + ahora + "\n" + proxima + "\n<color=" + EstiloSilo.HexGris
                       + ">izquierda: ahora · derecha: +23 h · <color=" + EstiloSilo.HexVerde + ">verde</color> = seca · gris = no</color></size>";
            if (s != ultimaLeyenda) { ultimaLeyenda = s; leyenda.Poner(s); leyenda.ColorBorde(humedoAhora ? Gris : Verde); }
        }
        caliente = p.punto_caliente != null && p.punto_caliente.alerta;
        mancha.gameObject.SetActive(caliente);
    }

    void OnDestroy() { if (ws != null) { var w = ws; ws = null; _ = w.Close(); } }
}

// 06/12 08:45: el mensaje de la IA mide ~9 KB y esta copia de NativeWebSocket lo entrega en PEDAZOS (cada uno
// llega por OnMessage). Cada pedazo solo no es JSON: el panel decía «SIN CONEXIÓN» con la IA andando.
// Junta los pedazos hasta que las llaves cierran (contando fuera de las comillas) y recién ahí lo entrega.
public static class JuntarJson
{
    public static string Juntar(ref string pendiente, string trozo)
    {
        string s = string.IsNullOrEmpty(pendiente) ? trozo : pendiente + trozo;
        if (s.TrimStart().Length == 0 || s.TrimStart()[0] != '{') { pendiente = null; return null; }   // basura
        if (Completo(s)) { pendiente = null; return s; }
        pendiente = s.Length > 500000 ? null : s;
        return null;
    }

    static bool Completo(string s)
    {
        int d = 0; bool enTexto = false, escape = false, abrio = false;
        for (int i = 0; i < s.Length; i++)
        {
            char c = s[i];
            if (enTexto) { if (escape) escape = false; else if (c == '\\') escape = true; else if (c == '"') enTexto = false; continue; }
            if (c == '"') enTexto = true;
            else if (c == '{') { d++; abrio = true; }
            else if (c == '}') d--;
        }
        return abrio && d == 0 && !enTexto;
    }
}
