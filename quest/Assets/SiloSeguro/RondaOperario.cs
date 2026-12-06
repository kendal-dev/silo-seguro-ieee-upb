// 🆕 05/12 20:10 · TARJETA DE RONDA DEL OPERARIO (pedido del mentor de silos de soya: «los operarios hacen rondas
// 24/7 y ahí toman las medidas»). Aparece a la DERECHA de la consola.
// 🆕 05/12 (noche): ya NO sigue la vista. Se ubica una vez al arrancar y queda fija en el mundo; se mueve con la
// barra de abajo (grip o pellizco, AgarrarPanel). 🗄️ Decía: «Flota a la DERECHA de los botones de mano, siguiendo
// la vista igual que ellos» (se reacomodaba al girar la cabeza más de 40°).
//   · ESTADO del silo en una palabra: BIEN · VIGILAR · SECANDO · ALERTA · SIN DATO
//   · GRANO ABAJO y GRANO ARRIBA: T y HR, con la diferencia desde la RONDA ANTERIOR (+0,4 °C · −2 %)
//   · Desde la última ronda: cuántos minutos ventiló y cuántos minutos el aire de afuera de verdad secaba
//   · La varilla (DS18B20) si está conectada: cada sonda y la más caliente
//   · Botón REGISTRAR RONDA: guarda la hora y las lecturas en el visor (rondas.csv + PlayerPrefs) y reinicia la cuenta.
//     🆕 05/12 22:00: y la manda a la laptop por el 8082 (PanelDecisiones.EnviarRonda → ia/rondas.py), como dato.
//     🆕 05/12: «en la laptop» (verde) recién cuando la laptop la confirma con «ultima_ronda»; mientras, ámbar (Confirmar).
// No manda NINGUNA orden a la placa: solo lee. Arranca solo (RuntimeInitializeOnLoadMethod), sin tocar Silo.unity.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;

public class RondaOperario : MonoBehaviour
{
    [Tooltip("Grados a la derecha de donde mirás")] public float angulo = 56f;
    [Tooltip("Metros delante de los ojos")] public float distancia = 0.55f;
    [Tooltip("Metros por debajo de los ojos")] public float abajo = 0.05f;
    [Tooltip("Inclinación hacia atrás, en grados")] public float inclinacion = 12f;
    [Tooltip("Temperatura de alarma de la varilla, si la placa no la manda")] public float limSonda = 40f;

    const float Ancho = 0.46f, Alto = 0.31f;
    const string K = "silo_ronda_";

    class Tile { public TextMesh rotulo, valor, detalle; public Renderer barra; public MaterialPropertyBlock mpb; }

    SiloWebSocket silo; OVRCameraRig rig;
    Tile tEstado, tAbajo, tArriba;
    TextMesh enLinea, lineaDesde, lineaVarilla, pie, txtBoton;
    Renderer caraBoton, bordeBoton, bordePanel; MaterialPropertyBlock mpbCara, mpbBordeBoton, mpbPanel;
    Transform raizBoton;
    const float BX = 0f, BY = -0.098f, BW = 0.30f, BH = 0.05f;
    float empuje, ultimoToque = -9f;
    readonly int[] armado = { -1, -1, -1, -1 };
    readonly int[] estadoDedo = new int[4];
    SombrasPanel sombras;
    AgarrarPanel agarre;   // 🆕 05/12 (noche): la barra para moverla; mientras no está Fijo, se acomoda delante
    // 06/12 09:15 (Daniel: «solo 2 paneles flotantes»): la ronda va DENTRO de la consola, en su pestaña RONDA.
    // La consola llama a Acoplar(su transform, si la pestaña está elegida). Acoplada no flota, no se agarra y,
    // con otra pestaña, no se ve ni se aprieta (pero sigue contando los minutos desde la ronda).
    public static RondaOperario Instancia;
    Transform consola; bool verEnConsola, vistoAntes = true; Renderer[] propios;
    static readonly Vector3 EnConsola = new Vector3(0.070f, -0.043f, -0.006f); const float EscalaEnConsola = 0.70f;
    public void Acoplar(Transform c, bool ver) { consola = c; verEnConsola = ver; }
    void Awake() { Instancia = this; }
    float proxPropios;
    void Mostrar(bool ver)
    {
        if (propios == null || Time.time >= proxPropios) { propios = GetComponentsInChildren<Renderer>(true); proxPropios = Time.time + 1f; }
        // 06/12 10:20: con otra pestaña se apaga CADA frame (si InicioSilo la prende al mostrar, vuelve a apagarse)
        if (!ver) { foreach (var r in propios) if (r != null && r.enabled) r.enabled = false; vistoAntes = false; return; }
        if (vistoAntes) return;
        vistoAntes = true;
        foreach (var r in propios) if (r != null) r.enabled = true;
    }

    // lo de la ronda anterior
    bool hayRonda; DateTime rondaHora; float rAbT, rAbHR, rArT, rArHR; int nRondas;
    float segVentilo, segSecaba; float ultimoTick = -1f;
    string aviso; float avisoHasta;
    // 🆕 05/12: la ronda que espera que la laptop la confirme (Confirmar): número, grano de abajo tal como se mandó,
    // la ronda que la laptop ya tenía antes (PanelDecisiones.ClaveRonda) y hasta cuándo se espera
    bool esperando; float esperarHasta, espAbT, espAbHR; int espN; string espAntes = "", espTexto = "";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AutoArranque()
    {
        if (FindAnyObjectByType<RondaOperario>() != null) return;
        new GameObject("Ronda del operario").AddComponent<RondaOperario>();
    }

    void Start()
    {
        silo = FindAnyObjectByType<SiloWebSocket>();
        rig = FindAnyObjectByType<OVRCameraRig>();
        Cargar();
        Construir();
        sombras = new SombrasPanel(transform, Ancho * 0.5f, Alto * 0.5f);
        agarre = AgarrarPanel.Agregar(gameObject, Ancho, -(Alto * 0.5f + 0.004f));   // 🆕 05/12 (noche): debajo del marco
        Colocar();
    }

    // ───────────────────────────── se arma ─────────────────────────────

    Renderer Rect(string nombre, float x, float y, float w, float h, float z, Color c, MaterialPropertyBlock mpb, int orden, Transform padre = null)
    {
        var r = EstiloSilo.Quad(padre != null ? padre : transform, nombre, z, c, mpb, orden);
        if (r == null) return null;
        r.transform.localPosition = new Vector3(x, y, z);
        r.transform.localScale = new Vector3(w, h, 1f);
        return r;
    }

    TextMesh Txt(string nombre, float x, float y, float alto, TextAnchor a, string s, Color c, Transform padre = null)
    {
        var al = a == TextAnchor.MiddleCenter || a == TextAnchor.UpperCenter ? TextAlignment.Center
               : a == TextAnchor.MiddleRight || a == TextAnchor.UpperRight ? TextAlignment.Right : TextAlignment.Left;
        var t = EstiloSilo.Texto(padre != null ? padre : transform, nombre, new Vector3(x, y, 0f), alto, a, al);
        t.text = s; t.color = c;
        return t;
    }

    void Construir()
    {
        var tarjeta = new Color(0.10f, 0.22f, 0.30f, 0.92f);
        mpbPanel = new MaterialPropertyBlock();
        bordePanel = Rect("Borde", 0f, 0f, Ancho + 0.008f, Alto + 0.008f, 0.006f, EstiloSilo.Gris, mpbPanel, EstiloSilo.OrdenBorde);
        Rect("Fondo", 0f, 0f, Ancho, Alto, 0.005f, new Color(0.04f, 0.11f, 0.15f, 0.96f), new MaterialPropertyBlock(), EstiloSilo.OrdenBorde);
        Rect("Cabecera", 0f, 0.1345f, Ancho, 0.041f, 0.004f, new Color(0.07f, 0.16f, 0.22f, 0.95f), new MaterialPropertyBlock(), EstiloSilo.OrdenFondo);
        Rect("Raya", 0f, 0.1135f, Ancho, 0.002f, 0.003f, EstiloSilo.Cian, new MaterialPropertyBlock(), EstiloSilo.OrdenRaya);
        Txt("Titulo", -0.215f, 0.1345f, EstiloSilo.AltoMinimo, TextAnchor.MiddleLeft, "<b>RONDA DEL OPERARIO</b>  ·  SILO 1", EstiloSilo.Tinta);
        enLinea = Txt("En linea", 0.215f, 0.1345f, EstiloSilo.AltoMinimo, TextAnchor.MiddleRight, "", EstiloSilo.Gris);

        tEstado = NuevaTile("ESTADO", -0.150f, tarjeta);
        tAbajo  = NuevaTile("GRANO ABAJO", 0f, tarjeta);
        tArriba = NuevaTile("GRANO ARRIBA", 0.150f, tarjeta);

        lineaDesde   = Txt("Desde", -0.215f, 0.006f, EstiloSilo.AltoMinimo * 0.95f, TextAnchor.MiddleLeft, "", EstiloSilo.Tinta);
        lineaVarilla = Txt("Varilla", -0.215f, -0.030f, EstiloSilo.AltoMinimo * 0.95f, TextAnchor.MiddleLeft, "", EstiloSilo.Gris);

        mpbCara = new MaterialPropertyBlock(); mpbBordeBoton = new MaterialPropertyBlock();
        raizBoton = new GameObject("Boton ronda").transform;
        raizBoton.SetParent(transform, false);
        raizBoton.localPosition = new Vector3(BX, BY, 0f);
        bordeBoton = Rect("Borde", 0f, 0f, BW + 0.004f, BH + 0.004f, 0.0025f, EstiloSilo.Gris, mpbBordeBoton, EstiloSilo.OrdenFondo, raizBoton);
        caraBoton = Rect("Cara", 0f, 0f, BW, BH, 0.002f, new Color(0.12f, 0.42f, 0.28f, 1f), mpbCara, EstiloSilo.OrdenRaya, raizBoton);
        txtBoton = Txt("Texto", 0f, 0f, EstiloSilo.AltoMinimo * 1.15f, TextAnchor.MiddleCenter, "<b>REGISTRAR RONDA</b>", EstiloSilo.Tinta, raizBoton);

        pie = Txt("Pie", 0f, -0.140f, EstiloSilo.AltoMinimo * 0.9f, TextAnchor.MiddleCenter, "", EstiloSilo.Gris);
    }

    Tile NuevaTile(string rotulo, float x, Color fondo)
    {
        var t = new Tile { mpb = new MaterialPropertyBlock() };
        Rect("Tile " + rotulo, x, 0.065f, 0.142f, 0.075f, 0.004f, fondo, new MaterialPropertyBlock(), EstiloSilo.OrdenFondo);
        t.barra = Rect("Barra " + rotulo, x - 0.068f, 0.065f, 0.006f, 0.075f, 0.003f, EstiloSilo.Gris, t.mpb, EstiloSilo.OrdenRaya);
        t.rotulo = Txt("Rotulo " + rotulo, x - 0.058f, 0.091f, EstiloSilo.AltoMinimo * 0.85f, TextAnchor.MiddleLeft, rotulo, EstiloSilo.Gris);
        t.valor = Txt("Valor " + rotulo, x - 0.058f, 0.065f, EstiloSilo.AltoDetalle * 1.05f, TextAnchor.MiddleLeft, "—", EstiloSilo.Tinta);
        t.detalle = Txt("Detalle " + rotulo, x - 0.058f, 0.040f, EstiloSilo.AltoMinimo * 0.8f, TextAnchor.MiddleLeft, "", EstiloSilo.Gris);
        return t;
    }

    // ───────────────────────────── cada frame ─────────────────────────────

    LecturaSilo L => silo != null ? silo.ultima : null;
    bool Conectado => silo != null && silo.conectado && L != null;

    void Update()
    {
        if (silo == null) silo = FindAnyObjectByType<SiloWebSocket>();
        if (rig == null) rig = FindAnyObjectByType<OVRCameraRig>();
        Contar();
        Confirmar();   // 🆕 05/12
        Tocar();
        ClicMouse();
        Pintar();
    }

    void LateUpdate()
    {
        if (consola != null)
        {
            if (agarre != null && agarre.enabled) agarre.enabled = false;
            transform.SetPositionAndRotation(consola.TransformPoint(EnConsola), consola.rotation);
            transform.localScale = Vector3.one * EscalaEnConsola * consola.lossyScale.x;
            Mostrar(verEnConsola);
            if (verEnConsola) sombras?.Mostrar(estadoDedo);
            return;
        }
        if (agarre == null || !agarre.Fijo) Colocar();   // 🆕 05/12 (noche): solo al arrancar (1,5 s) o al recentrar
        sombras?.Mostrar(estadoDedo);
    }

    // A la derecha de la consola (angulo grados a la derecha de donde mirás).
    // 🆕 05/12 (noche): ya no sigue el giro de la cabeza; esto corre solo mientras AgarrarPanel no la dio por Fija.
    void Colocar()
    {
        var cam = Camera.main;
        if (cam == null) return;
        Vector3 mira = cam.transform.forward; mira.y = 0f;
        if (mira.sqrMagnitude < 1e-4f) mira = Vector3.forward;
        mira.Normalize();
        Vector3 hacia = Quaternion.Euler(0f, angulo, 0f) * mira;
        transform.position = cam.transform.position + hacia * distancia + Vector3.up * -abajo;
        transform.rotation = Quaternion.LookRotation(hacia, Vector3.up) * Quaternion.Euler(inclinacion, 0f, 0f);
    }

    // ───────────────────────────── la cuenta desde la ronda ─────────────────────────────

    static float Es(float T) => 6.112f * Mathf.Exp(17.67f * T / (T + 243.5f));
    static float AH(float T, float HR) => Es(T) * HR / 100f * 100f / (461.5f * (T + 273.15f)) * 1000f;   // g/m³, igual que el firmware
    static float Rocio(float T, float HR) { float g = Mathf.Log(Mathf.Max(HR, 1f) / 100f) + 17.67f * T / (243.5f + T); return 243.5f * g / (17.67f - g); }
    static bool Valido(Aire a) => a != null && !float.IsNaN(a.T) && !float.IsNaN(a.HR) && a.HR > 0f;

    bool AireSeca(LecturaSilo l)
    {
        if (l == null || !Valido(l.abajo) || !Valido(l.afuera) || l.abOk == 0) return false;
        if (l.afFuente == "viejo" || l.afFuente == "ninguno") return false;
        return AH(l.afuera.T, l.afuera.HR) < AH(l.abajo.T, l.abajo.HR) - 1f && l.abajo.T > Rocio(l.afuera.T, l.afuera.HR) + 2f;
    }

    void Contar()
    {
        float ahora = Time.unscaledTime;
        if (ultimoTick < 0f) { ultimoTick = ahora; return; }
        float dt = Mathf.Min(ahora - ultimoTick, 5f);   // si la app estuvo en pausa, no se inventa tiempo
        ultimoTick = ahora;
        if (!Conectado) return;
        var l = L;
        if (l.duty > 0) segVentilo += dt;
        if (AireSeca(l)) segSecaba += dt;
    }

    void Cargar()
    {
        hayRonda = PlayerPrefs.GetInt(K + "ok", 0) == 1;
        nRondas = PlayerPrefs.GetInt(K + "n", 0);
        if (!hayRonda) return;
        DateTime.TryParse(PlayerPrefs.GetString(K + "hora", ""), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out rondaHora);
        rAbT = PlayerPrefs.GetFloat(K + "abT"); rAbHR = PlayerPrefs.GetFloat(K + "abHR");
        rArT = PlayerPrefs.GetFloat(K + "arT"); rArHR = PlayerPrefs.GetFloat(K + "arHR");
    }

    void Registrar()
    {
        var l = L;
        if (!Conectado || !Valido(l.abajo)) { Avisar("Sin lectura de la placa: la ronda no se registró", EstiloSilo.Ambar); return; }
        // 🔧 05/12: con el DHT22 de abajo sin leer (abOk 0) la tarjeta muestra «sin dato»: no se guarda ese número viejo
        if (l.abOk == 0) { Avisar("El sensor de abajo no lee: la ronda no se registró", EstiloSilo.Ambar); return; }
        if (l.Marca != null) { Avisar(l.Marca + ": con datos que no son en vivo no se registra la ronda", EstiloSilo.Ambar); return; }
        var ahora = DateTime.Now;
        // 🔧 05/12: arriba y afuera valen lo mismo que en las tarjetas (arOk, y afuera ni «viejo» ni «ninguno»)
        bool arOk = Valido(l.arriba) && l.arOk != 0;
        bool afOk = Valido(l.afuera) && l.afFuente != "viejo" && l.afFuente != "ninguno";
        float arT = arOk ? l.arriba.T : float.NaN, arHR = arOk ? l.arriba.HR : float.NaN;
        nRondas++;

        // 🆕 05/12: los mismos textos van al CSV del visor y al JSON de la laptop (punto decimal: son datos, no pantalla)
        var ci = CultureInfo.InvariantCulture;
        string sHora = ahora.ToString("yyyy-MM-dd HH:mm:ss", ci), sEstado = EstadoPalabra(l).Item1.ToUpperInvariant();
        string sAbT = l.abajo.T.ToString("0.0", ci), sAbHR = l.abajo.HR.ToString("0", ci);
        string sArT = arOk ? arT.ToString("0.0", ci) : "", sArHR = arOk ? arHR.ToString("0", ci) : "";
        string sAfT = afOk ? l.afuera.T.ToString("0.0", ci) : "", sAfHR = afOk ? l.afuera.HR.ToString("0", ci) : "";
        string sVentilo = (segVentilo / 60f).ToString("0", ci), sSecaba = (segSecaba / 60f).ToString("0", ci);
        try
        {
            string ruta = Path.Combine(Application.persistentDataPath, "rondas.csv");
            bool nuevo = !File.Exists(ruta);
            string varilla = l.ds != null ? string.Join("|", Array.ConvertAll(l.ds, v => v.ToString("0.0", ci))) : "";
            using (var w = new StreamWriter(ruta, true))
            {
                if (nuevo) w.WriteLine("ronda,hora,estado,abT,abHR,arT,arHR,afT,afHR,duty,puerta,min_ventilo,min_aire_secaba,varilla");
                w.WriteLine(string.Join(",", new[] {
                    nRondas.ToString(ci), sHora, sEstado, sAbT, sAbHR, sArT, sArHR, sAfT, sAfHR,
                    l.duty.ToString(ci), l.puerta.ToString(ci), sVentilo, sSecaba, varilla }));
            }
            Debug.Log("Silo ronda: registrada " + nRondas + " en " + ruta);
        }
        catch (Exception e) { Debug.LogWarning("Silo ronda: no se pudo escribir rondas.csv · " + e.Message); }

        // 🆕 05/12 22:00: la ronda viaja a la laptop por el 8082 (PanelDecisiones → ia/rondas.py). Es un DATO, no una
        // orden: no toca el ventilador. Armado a mano porque JsonUtility no escribe los "" de un dato que falta.
        // Contrato (el mismo que valida ia/rondas.py):
        // {"tipo":"ronda","ronda":3,"hora":"2026-12-05 22:01:00","estado":"VIGILAR","abT":20.0,"abHR":71,"arT":20.4,
        //  "arHR":70,"afT":19.8,"afHR":72,"duty":0,"puerta":0,"min_ventilo":12,"min_aire_secaba":30}
        var j = new StringBuilder(260);
        j.Append("{\"tipo\":\"ronda\",\"ronda\":").Append(nRondas.ToString(ci))
         .Append(",\"hora\":\"").Append(sHora).Append("\",\"estado\":\"").Append(sEstado).Append('"')
         .Append(",\"abT\":").Append(sAbT).Append(",\"abHR\":").Append(sAbHR)
         .Append(",\"arT\":").Append(Num(sArT)).Append(",\"arHR\":").Append(Num(sArHR))
         .Append(",\"afT\":").Append(Num(sAfT)).Append(",\"afHR\":").Append(Num(sAfHR))
         .Append(",\"duty\":").Append(l.duty.ToString(ci)).Append(",\"puerta\":").Append(l.puerta.ToString(ci))
         .Append(",\"min_ventilo\":").Append(sVentilo).Append(",\"min_aire_secaba\":").Append(sSecaba).Append('}');
        // 🆕 05/12: true = salió con la conexión abierta, NO que la laptop la guardó. Eso lo dice Confirmar.
        string antes = PanelDecisiones.ClaveRonda;   // la ronda que la laptop ya tenía: no vale como confirmación
        bool salio = PanelDecisiones.EnviarRonda(j.ToString());

        hayRonda = true; rondaHora = ahora;
        rAbT = l.abajo.T; rAbHR = l.abajo.HR; rArT = float.IsNaN(arT) ? 0f : arT; rArHR = float.IsNaN(arHR) ? 0f : arHR;
        PlayerPrefs.SetInt(K + "ok", 1); PlayerPrefs.SetInt(K + "n", nRondas);
        PlayerPrefs.SetString(K + "hora", ahora.ToString("o", CultureInfo.InvariantCulture));
        PlayerPrefs.SetFloat(K + "abT", rAbT); PlayerPrefs.SetFloat(K + "abHR", rAbHR);
        PlayerPrefs.SetFloat(K + "arT", rArT); PlayerPrefs.SetFloat(K + "arHR", rArHR);
        PlayerPrefs.Save();
        segVentilo = 0f; segSecaba = 0f;
        // 🆕 05/12: «en la laptop» recién cuando la laptop confirma (Confirmar); mientras, «enviando…» en ámbar
        string texto = "Ronda " + nRondas + " registrada a las " + ahora.ToString("HH:mm", CultureInfo.InvariantCulture);
        esperando = salio;
        if (salio)
        {
            espN = nRondas; espAntes = antes ?? ""; espTexto = texto; esperarHasta = Time.time + 5f;
            if (!float.TryParse(sAbT, NumberStyles.Float, ci, out espAbT)) espAbT = float.NaN;     // NaN = no coincide nunca
            if (!float.TryParse(sAbHR, NumberStyles.Float, ci, out espAbHR)) espAbHR = float.NaN;
            Avisar(texto + " · en el visor · enviando a la laptop…", EstiloSilo.Ambar);
        }
        else Avisar(texto + " · en el visor (la laptop no confirmó)", EstiloSilo.Ambar);
    }

    // 🆕 05/12: la laptop confirma de hecho: cuando guarda una ronda válida, ia/servidor_ia.py (atender) manda a todos
    // el plan con «ultima_ronda» nueva; lo inválido lo ignora en silencio. Coincide = otra ronda que la que la laptop
    // ya tenía (ClaveRonda), con el mismo número (si viene) y el mismo grano de abajo (abT, abHR) que se mandó. No se
    // compara la «hora»: es la de la laptop al recibir (HH:mm, su reloj), no la del visor. Sin eso en 5 s: ámbar.
    void Confirmar()
    {
        if (!esperando) return;
        var u = PanelDecisiones.UltimaRonda;
        if (u != null && PanelDecisiones.ClaveRonda != espAntes
            && (u.ronda <= 0f || Mathf.Abs(u.ronda - espN) < 0.5f)
            && Mathf.Abs(u.abT - espAbT) < 0.06f && Mathf.Abs(u.abHR - espAbHR) < 0.06f)
        {
            esperando = false;
            Avisar(espTexto + " · en el visor y en la laptop", EstiloSilo.Verde);
        }
        else if (Time.time > esperarHasta)
        {
            esperando = false;
            Avisar(espTexto + " · en el visor (la laptop no confirmó)", EstiloSilo.Ambar);
        }
    }

    // 🆕 05/12: un número del JSON, o "" si ese dato no vino (así lo pide el contrato de ia/rondas.py)
    static string Num(string s) => s.Length > 0 ? s : "\"\"";

    // ───────────────────────────── apretar ─────────────────────────────

    bool EnBoton(Vector3 lp, float margen) => Mathf.Abs(lp.x - BX) <= BW * 0.5f + margen && Mathf.Abs(lp.y - BY) <= BH * 0.5f + margen;

    // Se arma con la punta DELANTE del botón (z < -2 cm) y se dispara al llegar a la cara (z > -0,4 cm).
    void Tocar()
    {
        if (InicioSilo.Oculto) { for (int i = 0; i < 4; i++) { armado[i] = -1; estadoDedo[i] = 0; } return; }   // 06/12 10:15
        if (consola != null && !verEnConsola) { for (int i = 0; i < 4; i++) { armado[i] = -1; estadoDedo[i] = 0; } return; }
        DedosSilo.Actualizar();
        // 🆕 05/12 (noche): mientras se arrastra un panel (y un instante después de soltarlo) no se aprieta nada
        if (AgarrarPanel.Ocupado)
        {
            for (int i = 0; i < 4; i++) { armado[i] = -1; estadoDedo[i] = 0; }
            DedosSilo.CortarVibracion();
            return;
        }
        for (int i = 0; i < 4; i++)
        {
            estadoDedo[i] = 0;
            if (!DedosSilo.Valido[i]) { armado[i] = -1; continue; }
            Vector3 lp = transform.InverseTransformPoint(DedosSilo.Punto[i]);
            if (!EnBoton(lp, 0.008f) || lp.z < -0.12f) { armado[i] = -1; continue; }
            estadoDedo[i] = lp.z > -0.006f ? 2 : 1;
            if (lp.z < -0.02f) { armado[i] = 1; continue; }
            if (armado[i] == 1 && lp.z > -0.004f) { armado[i] = -1; Apretar(); DedosSilo.Vibrar(i); }
        }
        DedosSilo.CortarVibracion();
    }

    void ClicMouse()
    {
        var m = Mouse.current;
        if (m == null || !m.leftButton.wasPressedThisFrame) return;
        if (InicioSilo.Oculto || (consola != null && !verEnConsola)) return;
        var cam = Camera.main;
        if (cam == null) return;
        var rayo = cam.ScreenPointToRay(m.position.ReadValue());
        var plano = new Plane(-transform.forward, transform.position);
        if (!plano.Raycast(rayo, out float d)) return;
        if (EnBoton(transform.InverseTransformPoint(rayo.GetPoint(d)), 0f)) Apretar();
    }

    void Apretar()
    {
        if (Time.time - ultimoToque < 0.6f) return;
        ultimoToque = Time.time; empuje = 1f;
        Registrar();
    }

    Color avisoColor = EstiloSilo.Gris;
    void Avisar(string s, Color c) { aviso = s; avisoColor = c; avisoHasta = Time.time + 5f; }

    // ───────────────────────────── se ve ─────────────────────────────

    static void Poner(TextMesh t, string s) { if (t != null && t.text != s) t.text = s; }

    void PintarTile(Tile t, string valor, string detalle, Color c)
    {
        Poner(t.valor, "<b>" + valor + "</b>"); t.valor.color = c;
        Poner(t.detalle, detalle);
        EstiloSilo.Pintar(t.barra, c, t.mpb);
    }

    float SondaMax(LecturaSilo l, out int idx)
    {
        idx = -1; float max = float.NegativeInfinity;
        if (l?.ds == null) return max;
        for (int i = 0; i < l.ds.Length; i++)
        {
            float v = l.ds[i];
            if (float.IsNaN(v) || v <= -100f || v == 85f) continue;
            if (v > max) { max = v; idx = i; }
        }
        return max;
    }

    (string, Color, string) EstadoPalabra(LecturaSilo l)
    {
        if (l == null) return ("SIN DATO", EstiloSilo.Gris, "no llega la placa");
        float lim = l.lim > 0f ? l.lim : limSonda;
        float smax = SondaMax(l, out int si);
        if (si >= 0 && smax > lim) return ("ALERTA", EstiloSilo.Rojo, "sonda T" + (si + 1) + " sobre " + lim.ToString("0") + " °C");
        if (l.puerta == 1) return ("PUERTA", EstiloSilo.Rojo, "abierta: todo frenado");
        if (!Valido(l.abajo) || l.abOk == 0) return ("SIN DATO", EstiloSilo.Gris, "el sensor de abajo no lee");
        if (l.duty > 0) return ("SECANDO", EstiloSilo.Cian, "ventilador al " + l.duty + " %");
        bool capas = Valido(l.arriba) && l.arOk != 0 && l.arriba.T - l.abajo.T > 4f;
        if (l.abajo.HR > 70f || capas) return ("VIGILAR", EstiloSilo.Ambar, capas ? "arriba más caliente" : "humedad alta abajo");
        return ("BIEN", EstiloSilo.Verde, "nada que hacer");
    }

    static string Delta(float ahora, float antes, string unidad, string fmt)
    {
        float d = ahora - antes;
        if (Mathf.Abs(d) < 0.05f) return "= igual";
        return (d > 0f ? "+" : "") + F(d, fmt) + unidad;
    }

    static string F(float v, string fmt) => v.ToString(fmt, CultureInfo.InvariantCulture).Replace('.', ',');

    void Pintar()
    {
        var l = L; bool con = Conectado;
        Poner(enLinea, con && L.Marca != null ? "<color=" + EstiloSilo.HexAmbar + ">• " + L.Marca + "</color>"
                     : con ? "<color=" + EstiloSilo.HexVerde + ">•</color> " + DateTime.Now.ToString("HH:mm") : "<color=" + EstiloSilo.HexRojo + ">•</color> SIN CONEXIÓN");

        var (palabra, color, porque) = EstadoPalabra(con ? l : null);
        PintarTile(tEstado, palabra, porque, color);

        string desde = hayRonda ? "desde la ronda" : "sin ronda previa";
        if (con && Valido(l.abajo) && l.abOk != 0)
            PintarTile(tAbajo, F(l.abajo.T, "0.0") + " °C · " + F(l.abajo.HR, "0") + " %",
                hayRonda ? Delta(l.abajo.T, rAbT, " °C", "0.0") + " · " + Delta(l.abajo.HR, rAbHR, " %", "0") : desde,
                EstiloSilo.EstadoGrano(l.abajo.T, l.abajo.HR));
        else PintarTile(tAbajo, "—", "sin dato", EstiloSilo.Gris);
        // 🔧 05/12: si la ronda anterior no tuvo arriba se guardó 0 (una HR válida nunca es 0): sin esto la
        // diferencia salía contra 0 (+20,4 °C), un número inventado
        if (con && Valido(l.arriba) && l.arOk != 0)
            PintarTile(tArriba, F(l.arriba.T, "0.0") + " °C · " + F(l.arriba.HR, "0") + " %",
                hayRonda && rArHR > 0f ? Delta(l.arriba.T, rArT, " °C", "0.0") + " · " + Delta(l.arriba.HR, rArHR, " %", "0")
                : hayRonda ? "sin dato previo" : desde,
                EstiloSilo.EstadoGrano(l.arriba.T, l.arriba.HR));
        else PintarTile(tArriba, "—", "sin dato", EstiloSilo.Gris);

        string hace = "";
        if (hayRonda && rondaHora != default)
        {
            var ts = DateTime.Now - rondaHora;
            hace = ts.TotalMinutes < 1 ? "recién" : ts.TotalHours < 1 ? "hace " + (int)ts.TotalMinutes + " min" : "hace " + (int)ts.TotalHours + " h " + ts.Minutes + " min";
        }
        int mv = Mathf.RoundToInt(segVentilo / 60f), ms = Mathf.RoundToInt(segSecaba / 60f);
        Poner(lineaDesde, (hayRonda ? "Desde la ronda " + nRondas + " (" + hace + "): " : "Desde que abriste la app: ")
            + "ventiló <b>" + mv + " min</b> · el aire de afuera secaba <b>" + ms + " min</b>");

        float smax = SondaMax(l, out int si);
        if (con && si >= 0)
        {
            var partes = new List<string>();
            for (int i = 0; i < l.ds.Length; i++)
            {
                float v = l.ds[i];
                bool ok = !(float.IsNaN(v) || v <= -100f || v == 85f);
                partes.Add("T" + (i + 1) + " " + (ok ? F(v, "0.0") : "—"));
            }
            Poner(lineaVarilla, "Varilla: " + string.Join(" · ", partes) + " °C   (más caliente: T" + (si + 1) + ")");
        }
        else Poner(lineaVarilla, "Varilla: sin sondas conectadas (D18 listo para 4 DS18B20)");

        // botón
        empuje = Mathf.MoveTowards(empuje, 0f, Time.deltaTime * 6f);
        raizBoton.localPosition = new Vector3(BX, BY, empuje * 0.006f);
        EstiloSilo.Pintar(caraBoton, con ? new Color(0.12f, 0.42f, 0.28f, 1f) : new Color(0.10f, 0.15f, 0.18f, 1f), mpbCara);
        EstiloSilo.Pintar(bordeBoton, con ? EstiloSilo.Tinta : EstiloSilo.Gris, mpbBordeBoton);
        txtBoton.color = con ? EstiloSilo.Tinta : new Color(0.45f, 0.52f, 0.56f, 1f);

        string s; Color cp;
        if (aviso != null && Time.time < avisoHasta) { s = aviso; cp = avisoColor; }
        else if (!con) { s = "Sin datos de la placa: revisá el puente USB o la WiFi SiloSeguro"; cp = EstiloSilo.Ambar; }
        else if (PanelDecisiones.Fresca && !string.IsNullOrEmpty(PanelDecisiones.Ultima.recomendacion))
        {   // 🆕 05/12 21:20: en la ronda, lo que aconseja la IA (o el punto caliente, primero)
            var d = PanelDecisiones.Ultima;
            bool pc = d.punto_caliente != null && d.punto_caliente.alerta && !string.IsNullOrEmpty(d.punto_caliente.accion);
            s = "IA: " + (pc ? d.punto_caliente.accion : d.recomendacion);
            if (s.Length > 92) s = s.Substring(0, 91).TrimEnd() + "…";
            cp = pc ? EstiloSilo.Rojo : EstiloSilo.Cian;
        }
        else if (hayRonda) { s = "Última ronda: " + rondaHora.ToString("HH:mm") + " · " + nRondas + " en total · se guardan en el visor"; cp = EstiloSilo.Gris; }
        else { s = "Tocá REGISTRAR RONDA con la punta del dedo al terminar de revisar el silo"; cp = EstiloSilo.Gris; }
        Poner(pie, s); pie.color = cp;
        EstiloSilo.Pintar(bordePanel, color, mpbPanel);
    }
}
