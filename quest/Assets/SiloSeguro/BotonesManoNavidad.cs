// 🆕 04/12 noche: el botón NAVIDAD de BotonesMano (misma clase, otro archivo: partial).
// Tocarlo arranca ~23 s de show; tocarlo otra vez (o cualquier otro botón menos ACOMODAR) lo corta.
//  · En el visor: el estribillo de Jingle Bells ×2 sintetizado por código (campanitas con envolvente, bajo y
//    cascabeles; nada de assets), nieve alrededor tuyo, una guirnalda de focos que corre al compás alrededor
//    del panel y un «¡Feliz Navidad!» grande que flota. Final: arpegio, acorde, destello y fuegos de colores.
//  · En la placa: cada nota mueve los LEDs (una sola orden por nota, en código Gray: V → V+R → R → nada → V),
//    pitidos cortos SOLO en los tiempos fuertes (el buzzer es activo y suena fuerte), y en el acorde final los
//    dos LEDs prendidos + pitido largo. Nunca más de 8 órdenes por segundo.
//  · Las órdenes se programan contra el reloj del audio (AudioSettings.dspTime): van con la música aunque un frame tarde.
//  · Siempre termina con fin_prueba: al final, al cortarlo, al pausar la app y al destruir el objeto.
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

public partial class BotonesMano
{
    [Header("Navidad")]
    [Tooltip("Assets/SiloSeguro/Nieve.mat (URP/Particles/Unlit transparente). Lo asigna Silo → 4. Referenciado acá, su shader entra al APK")]
    public Material materialNieve;
    [Range(0f, 1f)] public float volumenNavidad = 0.9f;

    const double Negra = 0.30;           // segundos por tiempo (≈200 negras por minuto)
    const double InicioCancion = 0.40;   // primera nota
    const double Adelanto = 0.05;        // las órdenes salen 50 ms antes: lo que tarda el WiFi
    const int MaxOrdenesPorSegundo = 8;
    const int FsMusica = 32000;

    // El estribillo dos veces (Do mayor, octava 5). Nota + duración en tiempos; «!ms» = pitido en ese tiempo fuerte.
    // «Jingle bells, jingle bells, jingle all the way / Oh what fun it is to ride in a one-horse open sleigh, hey!» ×2
    const string Partitura =
        "E1!60 E1 E2 | E1!60 E1 E2 | E1 G1 C1.5 D.5 | E4!150 | " +
        "F1 F1 F1.5 F.5 | F1 E1 E1 E.5 E.5 | E1 D1 D1 E1 | D2 G2!250 | " +
        "E1!60 E1 E2 | E1!60 E1 E2 | E1 G1 C1.5 D.5 | E4!150 | " +
        "F1 F1 F1.5 F.5 | F1 E1 E1 E.5 E.5 | G1 G1 F1 D1 | C4!200";
    // Un acorde por compás (para el bajo: fundamental en el 1, quinta en el 3)
    static readonly string[] Acordes = { "C", "C", "C", "C", "F", "C", "D", "G", "C", "C", "C", "C", "F", "C", "G", "C" };

    struct NotaShow
    {
        public double t;      // segundos desde el arranque
        public float frec;
        public int pitido;    // ms; 0 = sin pitido
        public bool acorde;   // el acorde final
    }

    NotaShow[] notas;
    double tFinShow;
    Task<float[]> tareaMusica;
    AudioClip clipMusica;
    AudioSource fuenteMusica;
    bool musicaFallo;

    bool showActivo, esperandoMusica;
    double dspInicio, realInicio;
    int proxNota, paso;
    float ultimaNota = -10f, golpe, destello, destelloVel = 5f, inicioVisual, finalDesde = -1f;
    float visualesHasta = -1f, nieveApagarEn = -1f;
    int faseTexto;
    readonly Queue<float> envios = new Queue<float>();

    Transform guirnalda;
    Material[] matFocos;
    TextMesh textoNavidad;
    Vector3 posTextoNavidad = new Vector3(0f, 0.158f, -0.006f);
    ParticleSystem nieve;
    Texture2D texCopo;
    readonly StringBuilder sb = new StringBuilder(256);

    static readonly Color Blanco = new Color(1f, 0.97f, 0.90f);
    static readonly Color[] Paleta = { new Color(1f, 0.22f, 0.28f), new Color(0.20f, 0.95f, 0.40f), new Color(1f, 0.80f, 0.20f), new Color(0.35f, 0.60f, 1f), new Color(1f, 0.97f, 0.90f) };
    static readonly string[] PaletaHex = { "#FF4050", "#40F070", "#FFD040", "#FFFFFF" };
    const string FraseNavidad = "¡Feliz Navidad!";

    // ───────────────────────────── la música (se arma una vez, en otro hilo) ─────────────────────────────

    void PrepararMusica()
    {
        fuenteMusica = gameObject.AddComponent<AudioSource>();
        fuenteMusica.playOnAwake = false;
        fuenteMusica.spatialBlend = 0f;
        fuenteMusica.priority = 0;
        fuenteMusica.volume = volumenNavidad;
        notas = ArmarPartitura(out tFinShow);
        var copia = notas;
        double total = tFinShow + 0.3;
        tareaMusica = Task.Run(() => Sintetizar(copia, total, FsMusica));
    }

    static NotaShow[] ArmarPartitura(out double tFin)
    {
        var lista = new List<NotaShow>();
        double t = InicioCancion;
        foreach (var tok in Partitura.Split(' '))
        {
            if (tok.Length == 0 || tok == "|") continue;
            int bang = tok.IndexOf('!');
            string cuerpo = bang >= 0 ? tok.Substring(0, bang) : tok;
            int pit = bang >= 0 ? int.Parse(tok.Substring(bang + 1), CultureInfo.InvariantCulture) : 0;
            double tiempos = double.Parse(cuerpo.Substring(1), CultureInfo.InvariantCulture);
            lista.Add(new NotaShow { t = t, frec = Frec(cuerpo[0], 5), pitido = pit });
            t += tiempos * Negra;
        }
        // Final apoteósico: arpegio hacia arriba (Sol5 Do6 Mi6 Sol6) y el acorde de Do con todo
        float[] arpegio = { Frec('G', 5), Frec('C', 6), Frec('E', 6), Frec('G', 6) };
        foreach (var f in arpegio) { lista.Add(new NotaShow { t = t, frec = f }); t += 0.12; }
        lista.Add(new NotaShow { t = t, frec = Frec('C', 6), pitido = 700, acorde = true });
        tFin = t + 2.7;
        return lista.ToArray();
    }

    static float Frec(char nota, int octava)
    {
        int semi = nota == 'C' ? 0 : nota == 'D' ? 2 : nota == 'E' ? 4 : nota == 'F' ? 5 : nota == 'G' ? 7 : nota == 'A' ? 9 : 11;
        int midi = 12 * (octava + 1) + semi;
        return 440f * Mathf.Pow(2f, (midi - 69) / 12f);
    }

    // Corre fuera del hilo principal: solo matemática (System.Math), nada de la API de Unity.
    static float[] Sintetizar(NotaShow[] notas, double total, int fs)
    {
        var buf = new float[(int)(total * fs) + fs / 2];
        foreach (var n in notas)
        {
            if (!n.acorde) { Campana(buf, fs, n.t, n.frec, 0.55, 1.0); continue; }
            // Acorde final: Do5 Mi5 Sol5 Do6, campanas largas + bajo Do3
            foreach (var f in new[] { 523.25, 659.26, 783.99, 1046.50 }) Campana(buf, fs, n.t, f, 0.34, 3.2);
            Bajo(buf, fs, n.t, 130.81, 0.40, 2.4);
            // Lluvia de cascabeles que se apaga
            for (int k = 0; k < 30; k++) Cascabel(buf, fs, n.t + 0.03 + k * 0.055, 0.09 * (1.0 - k / 30.0), 1000 + k);
        }
        // Bajo «um-pa»: fundamental en el 1 y quinta en el 3 de cada compás
        for (int c = 0; c < Acordes.Length; c++)
        {
            double tc = InicioCancion + c * 4 * Negra;
            Raiz(Acordes[c], out double fund, out double quinta);
            Bajo(buf, fs, tc, fund, 0.30, 0.55);
            Bajo(buf, fs, tc + 2 * Negra, quinta, 0.24, 0.55);
        }
        // Cascabeles de trineo en cada corchea; más fuertes en el 2 y el 4
        int corcheas = Acordes.Length * 8;
        for (int k = 0; k < corcheas; k++)
        {
            double tk = InicioCancion + k * Negra * 0.5;
            bool contratiempo = k % 4 == 2;
            Cascabel(buf, fs, tk, contratiempo ? 0.075 : 0.035, k);
        }
        // Normaliza a 0,85 de pico
        float pico = 1e-6f;
        for (int i = 0; i < buf.Length; i++) { float a = buf[i] < 0 ? -buf[i] : buf[i]; if (a > pico) pico = a; }
        float g = 0.85f / pico;
        for (int i = 0; i < buf.Length; i++) buf[i] *= g;
        return buf;
    }

    static void Raiz(string acorde, out double fund, out double quinta)
    {
        switch (acorde)
        {
            case "F": fund = 174.61; quinta = 130.81; break;   // Fa3 / Do3
            case "D": fund = 146.83; quinta = 110.00; break;   // Re3 / La2
            case "G": fund = 98.00; quinta = 146.83; break;    // Sol2 / Re3
            default: fund = 130.81; quinta = 98.00; break;     // Do3 / Sol2
        }
    }

    // Campanita: ataque de 3 ms y parciales que se apagan a distinto ritmo (el 4,2× inarmónico da el «tin»)
    static void Campana(float[] buf, int fs, double t0, double f, double amp, double largo)
    {
        int i0 = (int)(t0 * fs);
        int len = (int)(1.5 * largo * fs);
        double w = 2 * System.Math.PI * f / fs;
        double k1 = 1.0 / (0.45 * largo * fs), k2 = 1.0 / (0.22 * largo * fs), k3 = 1.0 / (0.12 * largo * fs), k4 = 1.0 / (0.05 * fs);
        int ataque = (int)(0.003 * fs);
        for (int i = 0; i < len && i0 + i < buf.Length; i++)
        {
            double env = i < ataque ? i / (double)ataque : 1.0;
            double v = System.Math.Exp(-i * k1) * System.Math.Sin(w * i)
                     + 0.40 * System.Math.Exp(-i * k2) * System.Math.Sin(2 * w * i)
                     + 0.18 * System.Math.Exp(-i * k3) * System.Math.Sin(3 * w * i)
                     + 0.14 * System.Math.Exp(-i * k4) * System.Math.Sin(4.2 * w * i);
            buf[i0 + i] += (float)(amp * env * v);
        }
    }

    static void Bajo(float[] buf, int fs, double t0, double f, double amp, double largo)
    {
        int i0 = (int)(t0 * fs);
        int len = (int)(largo * fs);
        double w = 2 * System.Math.PI * f / fs;
        double k = 1.0 / (0.30 * largo * fs);
        int ataque = (int)(0.008 * fs);
        for (int i = 0; i < len && i0 + i < buf.Length; i++)
        {
            double env = (i < ataque ? i / (double)ataque : 1.0) * System.Math.Exp(-i * k);
            buf[i0 + i] += (float)(amp * env * (System.Math.Sin(w * i) + 0.35 * System.Math.Sin(2 * w * i)));
        }
    }

    // Cascabel: ruido brillante (derivada del ruido = pasa-altos) de 60 ms con caída rápida
    static void Cascabel(float[] buf, int fs, double t0, double amp, int semilla)
    {
        var rnd = new System.Random(semilla * 7919 + 13);
        int i0 = (int)(t0 * fs);
        int len = (int)(0.06 * fs);
        double k = 1.0 / (0.016 * fs);
        double prev = 0;
        for (int i = 0; i < len && i0 + i < buf.Length; i++)
        {
            double x = rnd.NextDouble() * 2 - 1;
            double y = x - prev; prev = x;
            double tremolo = 0.6 + 0.4 * System.Math.Sin(i * 2 * System.Math.PI * 38.0 / fs);   // el «chicchic»
            buf[i0 + i] += (float)(amp * System.Math.Exp(-i * k) * y * tremolo);
        }
    }

    void TomarMusicaSiLista()
    {
        if (clipMusica != null || musicaFallo || tareaMusica == null || !tareaMusica.IsCompleted) return;
        if (tareaMusica.IsFaulted || tareaMusica.Result == null)
        {
            musicaFallo = true;
            Debug.LogWarning("Silo navidad: no se pudo sintetizar la música · " + tareaMusica.Exception);
            return;
        }
        var datos = tareaMusica.Result;
        clipMusica = AudioClip.Create("jingle-bells", datos.Length, 1, FsMusica, false);
        clipMusica.SetData(datos, 0);
        tareaMusica = null;   // suelta el arreglo (≈3 MB)
    }

    // ───────────────────────────── arrancar y cortar ─────────────────────────────

    bool AlternarNavidad()
    {
        if (showActivo || esperandoMusica) { TerminarNavidad(true); return true; }
        EmpezarNavidad();
        return true;
    }

    void EmpezarNavidad()
    {
        TomarMusicaSiLista();
        if (clipMusica == null && !musicaFallo && tareaMusica != null)
        {
            esperandoMusica = true;   // arranca solo apenas termina de sintetizar (ActualizarNavidad)
            Avisar("Afinando las campanitas…", false);
            return;
        }
        esperandoMusica = false;
        CrearNavidadVisual();

        dspInicio = AudioSettings.dspTime + 0.12;
        realInicio = Time.realtimeSinceStartupAsDouble + 0.12;
        if (clipMusica != null)
        {
            fuenteMusica.volume = volumenNavidad;
            fuenteMusica.clip = clipMusica;
            fuenteMusica.PlayScheduled(dspInicio);
        }
        proxNota = 0; paso = 0; finalDesde = -1f; golpe = 0f; destello = 0f;
        showActivo = true;
        visualesHasta = -1f; nieveApagarEn = -1f;
        inicioVisual = Time.time;

        // La placa arranca en verde (estado conocido para el código Gray)
        bool conexion = silo != null && silo.conectado;
        if (conexion) { LedShow("verde", true); LedShow("rojo", false); }

        guirnalda.gameObject.SetActive(true);
        textoNavidad.gameObject.SetActive(true);
        ColorearTexto();
        ArrancarNieve();
        Avisar(conexion ? "♪ Jingle Bells · NAVIDAD otra vez = cortar"
                        : "♪ Jingle Bells solo en el visor (sin placa)", false);
    }

    void CortarNavidadSiHay()
    {
        if (showActivo || esperandoMusica) TerminarNavidad(true);
    }

    void TerminarNavidad(bool cortado)
    {
        bool estaba = showActivo;
        showActivo = false;
        esperandoMusica = false;
        if (fuenteMusica != null && (cortado || !estaba)) fuenteMusica.Stop();
        if (estaba)
        {
            // fin_prueba SIEMPRE (no pasa por el límite de 8/s): los LEDs vuelven a la regla del silo
            bool ok = silo != null && silo.FinPrueba();
            if (ok) pruebaHasta = 0f;
            if (cortado) Avisar(ok ? "Show cortado: los LEDs vuelven a la regla del silo" : "Show cortado (sin conexión con la placa)", false);
            else Avisar(ok ? "¡Feliz Navidad! Los LEDs vuelven a la regla del silo" : "¡Feliz Navidad!", false);
        }
        else if (cortado) Avisar("Navidad cancelada", false);

        if (cortado)
        {
            OcultarNavidad();
            if (nieve != null) { nieve.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); nieve.gameObject.SetActive(false); }
            destello = 0f;
            if (matPlaca != null) PintarMaterial(matPlaca, ColorPlaca);
        }
        else
        {
            visualesHasta = Time.time + 2.5f;   // el cartel queda un ratito
            if (nieve != null) nieve.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            nieveApagarEn = Time.time + 8.5f;   // la nieve que ya cayó termina de caer
        }
    }

    void OnApplicationPause(bool pausa)
    {
        if (pausa) CortarNavidadSiHay();   // se sacó el visor: corta y manda fin_prueba
    }

    void DestruirNavidad()
    {
        if (nieve != null) Destroy(nieve.gameObject);
        if (texCopo != null) Destroy(texCopo);
        if (clipMusica != null) Destroy(clipMusica);
    }

    // ───────────────────────────── cada frame ─────────────────────────────

    void ActualizarNavidad()
    {
        if (clipMusica == null) TomarMusicaSiLista();
        if (esperandoMusica && (clipMusica != null || musicaFallo)) EmpezarNavidad();

        if (showActivo)
        {
            // Reloj del audio; sin música (o si el audio no avanza) manda el reloj real
            double tReal = Time.realtimeSinceStartupAsDouble - realInicio;
            double t = clipMusica != null ? AudioSettings.dspTime - dspInicio : tReal;
            if (tReal - t > 0.5) t = tReal - 0.5;
            while (showActivo && proxNota < notas.Length && notas[proxNota].t - Adelanto <= t)
            {
                TocarNota(notas[proxNota]);
                proxNota++;
            }
            ultimoHasta = Time.time + 1f;   // el aviso del show queda escrito mientras suena
            if (t >= tFinShow) TerminarNavidad(false);
        }
        AnimarNavidad();
    }

    void TocarNota(NotaShow n)
    {
        paso++;
        ultimaNota = Time.time;
        if (n.acorde)
        {
            PitidoShow(n.pitido);
            if (!ledV) LedShow("verde", true);
            if (!ledR) LedShow("rojo", true);
            destello = 1f; destelloVel = 1.4f; golpe = 1f;
            finalDesde = Time.time;
            FuegosArtificiales();
        }
        else
        {
            PasoLeds();
            if (n.pitido > 0) { PitidoShow(n.pitido); destello = Mathf.Max(destello, 0.30f); destelloVel = 6f; }
            golpe = n.pitido > 0 ? 0.7f : 0.35f;
        }
        ColorearTexto();
    }

    // Una sola orden por nota: V → V+R → R → nada → V (código Gray, cambia un LED por vez)
    void PasoLeds()
    {
        bool v = ledV, r = ledR;
        if (v && !r) LedShow("rojo", true);
        else if (v) LedShow("verde", false);
        else if (r) LedShow("rojo", false);
        else LedShow("verde", true);
    }

    bool HayCupo()
    {
        float ahora = Time.unscaledTime;
        while (envios.Count > 0 && ahora - envios.Peek() >= 1f) envios.Dequeue();
        return envios.Count < MaxOrdenesPorSegundo;
    }

    bool LedShow(string color, bool on)
    {
        if (silo == null || !silo.conectado || !HayCupo()) return false;
        if (!silo.Led(color, on)) return false;
        envios.Enqueue(Time.unscaledTime);
        if (color == "verde") ledV = on; else ledR = on;
        pruebaHasta = Time.time + DuracionPrueba;   // el ESP32 renueva sus 30 s con cada orden de LED
        ultimaOrdenLed = Time.time;
        return true;
    }

    void PitidoShow(int ms)
    {
        if (ms <= 0 || silo == null || !silo.conectado || !HayCupo()) return;
        if (silo.Pitido(ms)) envios.Enqueue(Time.unscaledTime);
    }

    // ───────────────────────────── lo que se ve ─────────────────────────────

    void CrearNavidadVisual()
    {
        if (guirnalda != null) return;

        // Guirnalda: 24 focos alrededor de la placa
        guirnalda = new GameObject("Guirnalda").transform;
        guirnalda.SetParent(raiz, false);
        const int N = 24;
        matFocos = new Material[N];
        float hx = PlacaAncho * 0.5f + 0.008f, hy = PlacaAlto * 0.5f + 0.008f;
        float perimetro = 4f * (hx + hy);
        for (int i = 0; i < N; i++)
        {
            float s = (i + 0.5f) / N * perimetro;
            Vector2 p;
            if (s < 2f * hx) p = new Vector2(-hx + s, hy);                              // arriba, de izq. a der.
            else if ((s -= 2f * hx) < 2f * hy) p = new Vector2(hx, hy - s);             // derecha, hacia abajo
            else if ((s -= 2f * hy) < 2f * hx) p = new Vector2(hx - s, -hy);            // abajo, de der. a izq.
            else { s -= 2f * hx; p = new Vector2(-hx, -hy + s); }                       // izquierda, hacia arriba
            var foco = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            QuitarCollider(foco);
            foco.name = "Foco " + i;
            foco.transform.SetParent(guirnalda, false);
            foco.transform.localPosition = new Vector3(p.x, PlacaCentroY + p.y, 0.006f);
            foco.transform.localScale = Vector3.one * 0.014f;
            matFocos[i] = NuevoMaterial(Paleta[i % Paleta.Length]);
            foco.GetComponent<Renderer>().sharedMaterial = matFocos[i];
        }
        guirnalda.gameObject.SetActive(false);

        // El cartel grande, arriba del panel
        textoNavidad = NuevoTexto(raiz, "Feliz Navidad", posTextoNavidad, 0.0044f, TextAnchor.MiddleCenter, TextAlignment.Center);
        textoNavidad.richText = true;
        textoNavidad.gameObject.SetActive(false);

        if (nieve == null) CrearNieve();
    }

    void OcultarNavidad()
    {
        if (guirnalda != null) guirnalda.gameObject.SetActive(false);
        if (textoNavidad != null) textoNavidad.gameObject.SetActive(false);
        visualesHasta = -1f;
    }

    void ColorearTexto()
    {
        if (textoNavidad == null) return;
        sb.Length = 0;
        int k = 0;
        int fase = finalDesde >= 0f ? faseTexto : paso;
        foreach (char ch in FraseNavidad)
        {
            if (ch == ' ') { sb.Append(' '); continue; }
            string hex = finalDesde >= 0f ? PaletaHex[((k + fase) & 1) == 0 ? 3 : 2] : PaletaHex[(k + fase) % 3];
            sb.Append("<color=").Append(hex).Append('>').Append(ch).Append("</color>");
            k++;
        }
        textoNavidad.text = sb.ToString();
    }

    void AnimarNavidad()
    {
        float ahora = Time.time;
        float dt = Time.deltaTime;

        if (visualesHasta > 0f && ahora >= visualesHasta) OcultarNavidad();
        if (nieveApagarEn > 0f && ahora >= nieveApagarEn)
        {
            nieveApagarEn = -1f;
            if (nieve != null && !showActivo) nieve.gameObject.SetActive(false);
        }

        // Destello de la placa (pulso en los tiempos fuertes, fogonazo en el final)
        if (destello > 0.001f && matPlaca != null)
        {
            destello *= Mathf.Exp(-destelloVel * dt);
            if (destello <= 0.01f) destello = 0f;
            Color oro = finalDesde >= 0f ? new Color(1f, 0.96f, 0.80f) : new Color(0.55f, 0.42f, 0.10f);
            PintarMaterial(matPlaca, Color.Lerp(ColorPlaca, oro, destello));
        }

        bool visible = textoNavidad != null && textoNavidad.gameObject.activeSelf;
        if (!visible) return;

        golpe *= Mathf.Exp(-7f * dt);
        bool enFinal = finalDesde >= 0f;
        float tf = enFinal ? ahora - finalDesde : 0f;

        // Cartel: aparece con un «pop», flota, late con cada nota y en el final crece
        float pop = Mathf.Clamp01((ahora - inicioVisual) / 0.35f);
        pop = 1f - (1f - pop) * (1f - pop);
        float escala = pop * (1f + 0.10f * golpe + (enFinal ? 0.35f * Mathf.Clamp01(tf * 3f) : 0f));
        textoNavidad.transform.localScale = Vector3.one * escala;
        textoNavidad.transform.localPosition = posTextoNavidad + new Vector3(0f, 0.008f * Mathf.Sin(ahora * 2.4f) + (enFinal ? 0.02f * Mathf.Clamp01(tf * 3f) : 0f), 0f);
        if (enFinal && Mathf.FloorToInt(ahora * 10f) != faseTexto) { faseTexto = Mathf.FloorToInt(ahora * 10f); ColorearTexto(); }   // en el final titila oro/blanco

        // Focos: corren un color por nota y se apagan un poco entre notas; en el final, blanco y titilan
        if (matFocos == null || !guirnalda.gameObject.activeSelf) return;
        float brillo = 0.45f + 0.55f * Mathf.Exp(-(ahora - ultimaNota) * 5f);
        for (int i = 0; i < matFocos.Length; i++)
        {
            Color c;
            if (enFinal)
            {
                bool par = ((i + Mathf.FloorToInt(ahora * 12f)) & 1) == 0;
                c = tf < 0.35f ? Color.white : (par ? Blanco : Paleta[i % 3]) * Mathf.Lerp(1f, 0.6f, Mathf.Clamp01(tf / 2.5f));
            }
            else c = Paleta[(i + paso) % Paleta.Length] * (((i + paso) & 1) == 0 ? brillo : 0.25f + 0.5f * brillo);
            PintarMaterial(matFocos[i], c);
        }
    }

    void AnimarBotonNavidad(Boton b, bool flash)
    {
        Color c, ca;
        if (showActivo)
        {
            c = (paso & 1) == 0 ? Rojo : Verde;
            ca = Dorado;
        }
        else if (esperandoMusica)
        {
            c = Color.Lerp(Dorado * 0.45f, Dorado, Mathf.PingPong(Time.time * 3f, 1f));
            ca = Dorado * 0.3f;
        }
        else
        {
            c = flash ? Color.Lerp(Dorado, Color.white, 0.55f) : Color.Lerp(Dorado * 0.8f, Dorado, b.hundido);
            ca = (Mathf.Repeat(Time.time, 1f) < 0.5f ? Rojo : Verde) * 0.6f;   // aro rojo/verde: «tocame»
        }
        PintarMaterial(b.matDisco, c);
        PintarMaterial(b.matAro, ca);
        string txt = showActivo || esperandoMusica ? "PARAR" : "♪";
        if (b.cara.text != txt) b.cara.text = txt;
    }

    // ───────────────────────────── nieve ─────────────────────────────

    void CrearNieve()
    {
        var go = new GameObject("Nieve (navidad)");
        go.SetActive(false);
        nieve = go.AddComponent<ParticleSystem>();
        nieve.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = nieve.main;
        main.playOnAwake = false;
        main.loop = true;
        main.duration = 5f;
        main.startLifetime = 8f;
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.010f, 0.024f);
        main.startColor = new Color(1f, 1f, 1f, 0.9f);
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 360;   // ≈210 de nieve + 120 de fuegos en el final
        main.gravityModifier = 0f;

        var em = nieve.emission;
        em.rateOverTime = 26f;

        var sh = nieve.shape;
        sh.enabled = true;
        sh.shapeType = ParticleSystemShapeType.Box;
        sh.scale = new Vector3(3.5f, 0.1f, 3.5f);
        sh.position = new Vector3(0f, 1.3f, 0f);   // 1,3 m arriba de la cabeza

        var vel = nieve.velocityOverLifetime;
        vel.enabled = true;
        vel.space = ParticleSystemSimulationSpace.World;
        vel.x = new ParticleSystem.MinMaxCurve(-0.06f, 0.06f);
        vel.y = new ParticleSystem.MinMaxCurve(-0.32f, -0.22f);
        vel.z = new ParticleSystem.MinMaxCurve(-0.06f, 0.06f);

        var col = nieve.colorOverLifetime;
        col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.08f), new GradientAlphaKey(1f, 0.85f), new GradientAlphaKey(0f, 1f) });
        col.color = g;

        var r = go.GetComponent<ParticleSystemRenderer>();
        r.renderMode = ParticleSystemRenderMode.Billboard;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        r.minParticleSize = 0f;
        r.maxParticleSize = 0.03f;   // un copo pegado a la cara no tapa la vista
        var mNieve = MaterialNieveRuntime();
        if (mNieve == null) { Destroy(go); nieve = null; return; }   // sin material: el show sigue, sin nieve
        r.sharedMaterial = mNieve;
    }

    Material MaterialNieveRuntime()
    {
        Material m;
        if (materialNieve != null) m = new Material(materialNieve);
        else
        {
            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader != null) m = new Material(shader);
            else if (materialBase != null) m = new Material(materialBase);
            else
            {
                // 🔧 04/12: en un APK de URP «Sprites/Default» puede no estar; new Material(null) tira excepción
                var sp = Shader.Find("Sprites/Default");
                if (sp == null) { Debug.LogWarning("Silo navidad: sin material para la nieve; sale sin nieve"); return null; }
                m = new Material(sp);
            }
            Debug.LogWarning("Silo navidad: falta Nieve.mat (Silo → 4 lo asigna); uso " + m.shader.name);
        }
        // Transparente con mezcla alfa; el alfa del framebuffer queda bien para el passthrough
        m.SetFloat("_Surface", 1f);
        m.SetFloat("_Blend", 0f);
        m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
        m.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_ZWrite", 0f);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        if (m.HasProperty(ColorId)) m.SetColor(ColorId, Color.white);
        texCopo = CopoTextura();
        if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", texCopo);
        if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", texCopo);
        return m;
    }

    // Un punto blanco con borde suave, 32 × 32, hecho por código
    static Texture2D CopoTextura()
    {
        const int n = 32;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "copo" };
        var px = new Color32[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                a = Mathf.Pow(a, 0.8f);
                px[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        return tex;
    }

    void ArrancarNieve()
    {
        if (nieve == null) return;
        var cam = Camera.main;
        Vector3 centro = cam != null ? cam.transform.position : raiz.position;
        nieve.transform.position = centro;
        nieve.gameObject.SetActive(true);
        nieve.Clear(true);
        nieve.Play(true);
        // Arranca ya nevando: 150 copos repartidos en un cubo de 3,5 × 2,6 × 3,5 m, ninguno a menos de 60 cm de la cabeza
        var ep = new ParticleSystem.EmitParams();
        for (int i = 0, intentos = 0; i < 150 && intentos < 400; intentos++)
        {
            var p = centro + new Vector3(Random.Range(-1.75f, 1.75f), Random.Range(-1.3f, 1.3f), Random.Range(-1.75f, 1.75f));
            if ((p - centro).sqrMagnitude < 0.36f) continue;
            ep.position = p;
            ep.startLifetime = Random.Range(3f, 8f);
            ep.startSize = Random.Range(0.010f, 0.024f);
            ep.startColor = new Color32(255, 255, 255, 230);
            nieve.Emit(ep, 1);
            i++;
        }
    }

    // El final: 120 chispas de colores que salen del panel
    void FuegosArtificiales()
    {
        if (nieve == null || !nieve.gameObject.activeSelf) return;
        Vector3 origen = raiz.position + raiz.up * 0.12f - raiz.forward * 0.05f;
        var ep = new ParticleSystem.EmitParams();
        for (int i = 0; i < 120; i++)
        {
            Vector3 dir = Random.onUnitSphere; dir.y = Mathf.Abs(dir.y) * 0.8f + 0.2f;
            ep.position = origen;
            ep.velocity = dir.normalized * Random.Range(0.45f, 1.10f);
            ep.startLifetime = Random.Range(1.4f, 2.4f);
            ep.startSize = Random.Range(0.018f, 0.034f);
            Color c = Paleta[i % Paleta.Length];
            ep.startColor = new Color32((byte)(c.r * 255f), (byte)(c.g * 255f), (byte)(c.b * 255f), 255);
            nieve.Emit(ep, 1);
        }
    }
}
