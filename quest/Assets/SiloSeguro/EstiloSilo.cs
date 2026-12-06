// Sistema visual único del visor: paleta, tamaños de letra y «texto con placa».
// La paleta es la del tablero en modo proyector (tablero/tablero.html, :root.proy): verde #45E08E,
// oro #FFC94D, rojo #FF5A6A, cian #4DE1FF, gris #9FC0CE, texto #EEF7FB sobre tarjeta #0B1F2B.
// Tamaños (guía de Meta, Typography + Eyes Best Practices): 14 dp mínimo, 18 dp cómodo, y 48 dp ≈ 3°
// → 18 dp ≈ 1,1° → a 1 m de distancia, ≈ 20 mm de alto de letra. Por eso «detalle» nunca baja de 20 mm
// y lo más chico (el pie) queda en 16 mm (≈ 14 dp a 1 m).
// Nitidez: fontSize alto (128) y characterSize chico para el mismo tamaño en el mundo: la textura de la
// letra se rasteriza a más resolución y no se ve borrosa en el visor.
// Placas: un quad creado por código con un material creado por código (Sprites/Default, que está en los
// «Always Included Shaders» del proyecto). NO hay .mat nuevo en disco. Si el shader no está, no hay placa
// y el texto se ve igual (nada deja de mostrarse). Hecho en el evento (sáb 05/12).
using UnityEngine;

public static class EstiloSilo
{
    // ───────── paleta (mismos valores que el tablero en modo proyector) ─────────
    public static readonly Color Verde = new Color(0x45 / 255f, 0xE0 / 255f, 0x8E / 255f);   // ok
    public static readonly Color Ambar = new Color(0xFF / 255f, 0xC9 / 255f, 0x4D / 255f);   // atento
    public static readonly Color Rojo  = new Color(0xFF / 255f, 0x5A / 255f, 0x6A / 255f);   // actuar
    public static readonly Color Cian  = new Color(0x4D / 255f, 0xE1 / 255f, 0xFF / 255f);   // manual
    public static readonly Color Gris  = new Color(0x9F / 255f, 0xC0 / 255f, 0xCE / 255f);   // sin dato
    public static readonly Color Agua  = new Color(0x5B / 255f, 0xB4 / 255f, 0xFF / 255f);   // luna / noche
    public static readonly Color Tinta = new Color(0xEE / 255f, 0xF7 / 255f, 0xFB / 255f);
    public static readonly Color Placa = new Color(0x0B / 255f, 0x1F / 255f, 0x2B / 255f, 0.86f);
    // los mismos, para texto enriquecido de TextMesh (<color=...>)
    public const string HexGris = "#9FC0CE", HexTexto = "#EEF7FB", HexVerde = "#45E08E",
                        HexAmbar = "#FFC94D", HexRojo = "#FF5A6A", HexCian = "#4DE1FF";

    // ───────── tamaños: alto de línea en el mundo, en metros (pensado para ~1 m de distancia) ─────────
    public const float AltoAlerta  = 0.045f;  // «PERSONA DENTRO»
    public const float AltoTitulo  = 0.040f;  // VERDE / AMARILLO / ROJO
    public const float AltoValor   = 0.030f;  // °C y %, ahorro, qué hacer
    public const float AltoDetalle = 0.020f;  // por qué, nombres, cámara
    public const float AltoMinimo  = 0.016f;  // pie y últimas (≈ 14 dp a 1 m: no bajar de acá)
    public const int FontSizeBase = 128;      // nitidez: siempre 128, el tamaño lo da characterSize
    public const float FactorLinea = 1.15f;   // alto de una línea de LegacyRuntime respecto del alto nominal
    // 🔧 05/12 (revisión): orden de dibujo de los transparentes. Sin esto, URP ordena por distancia al centro de
    // cada objeto y un texto en el borde del panel (más lejos que el centro del fondo) quedaba DEBAJO de la placa.
    public const int OrdenBorde = 1, OrdenFondo = 2, OrdenRaya = 3, OrdenTexto = 4;

    static Font fuente;
    static Material matPlaca;
    static bool matBuscado;
    static readonly int ColorId = Shader.PropertyToID("_Color");

    public static Font Fuente
    {
        get
        {
            // sin fuente asignada, un TextMesh creado por código no se ve
            if (fuente == null) fuente = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return fuente;
        }
    }

    // Tamaño en <size=N> de TextMesh para que un tramo mida «alto» metros dentro de un texto de altoBase.
    public static int Tamano(float alto, float altoBase) => Mathf.Max(8, Mathf.RoundToInt(FontSizeBase * alto / altoBase));

    // Un TextMesh nítido: fontSize 128 y characterSize para que una línea mida «alto» metros.
    public static TextMesh Texto(Transform padre, string nombre, Vector3 pos, float alto, TextAnchor anchor, TextAlignment alin)
    {
        var go = new GameObject(nombre);
        go.transform.SetParent(padre, false);
        go.transform.localPosition = pos;
        var t = go.AddComponent<TextMesh>();
        var f = Fuente;
        var mr = go.GetComponent<MeshRenderer>();
        if (f != null && mr != null) mr.sharedMaterial = f.material;
        if (f != null) t.font = f;
        if (mr != null) mr.sortingOrder = OrdenTexto;   // siempre encima de su placa
        t.fontSize = FontSizeBase;
        t.characterSize = alto * 10f / FontSizeBase;   // aprox. de TextMesh: alto ≈ characterSize · fontSize / 10
        t.anchor = anchor; t.alignment = alin;
        t.richText = true;
        t.color = Tinta;
        return t;
    }

    // Texto con placa de fondo que se ajusta sola al tamaño del texto (PlacaTexto).
    public static PlacaTexto TextoConPlaca(Transform padre, string nombre, Vector3 pos, float alto, TextAnchor anchor, TextAlignment alin)
    {
        var t = Texto(padre, nombre, pos, alto, anchor, alin);
        var p = t.gameObject.AddComponent<PlacaTexto>();
        p.Iniciar(t, alto * 0.45f);
        return p;
    }

    // El material de las placas: uno solo para todo el visor, el color va por MaterialPropertyBlock.
    public static Material MaterialPlaca
    {
        get
        {
            if (!matBuscado)
            {
                matBuscado = true;
                var sh = Shader.Find("Sprites/Default");
                if (sh == null) sh = Shader.Find("UI/Default");
                if (sh != null) matPlaca = new Material(sh) { name = "Placa (código)", color = Color.white };
            }
            return matPlaca;
        }
    }

    // Un quad sin collider, hijo de «padre», mirando igual que el texto (el texto se lee desde -Z).
    // Devuelve null si no hay shader: quien lo usa sigue sin placa.
    public static Renderer Quad(Transform padre, string nombre, float z, Color c, MaterialPropertyBlock mpb, int orden = OrdenFondo)
    {
        var m = MaterialPlaca;
        if (m == null) return null;
        var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
        var col = q.GetComponent<Collider>(); if (col != null) Object.Destroy(col);
        q.name = nombre;
        q.transform.SetParent(padre, false);
        q.transform.localPosition = new Vector3(0f, 0f, z);
        q.transform.localRotation = Quaternion.identity;
        var r = q.GetComponent<Renderer>();
        r.sharedMaterial = m;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        r.sortingOrder = orden;
        Pintar(r, c, mpb);
        return r;
    }

    public static void Pintar(Renderer r, Color c, MaterialPropertyBlock mpb)
    {
        if (r == null || mpb == null) return;
        mpb.SetColor(ColorId, c);
        r.SetPropertyBlock(mpb);
    }

    // Para primitivas 3D (CreatePrimitive): el material por defecto usa un shader que no entra al build de URP
    // y en el visor se ve MAGENTA (palanca y perilla, 06/12 04:40). Les pone el material de las placas y el color.
    static MaterialPropertyBlock mpbSolido;
    public static void Solido(Renderer r, Color c)
    {
        if (r == null) return;
        var m = MaterialPlaca;
        if (m != null) r.sharedMaterial = m;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        if (mpbSolido == null) mpbSolido = new MaterialPropertyBlock();
        c.a = 1f;
        mpbSolido.SetColor(ColorId, c);
        r.SetPropertyBlock(mpbSolido);
    }

    // Color del estado del grano: mismo puntaje que RayosX.Riesgo (humedad 75 %, temperatura 25 %), redondeado al color fijo más cercano.
    public static Color EstadoGrano(float t, float hr)
    {
        float r = Mathf.Clamp01((hr - 60f) / 30f) * 0.75f + Mathf.Clamp01((t - 24f) / 10f) * 0.25f;
        return r < 0.25f ? Verde : r < 0.75f ? Ambar : Rojo;   // el color más cercano del degradé de RayosX
    }

    // Cuenta líneas de un string que ya tenemos (no se lee TextMesh.text: eso crea un string nuevo).
    public static int Lineas(string s)
    {
        if (string.IsNullOrEmpty(s)) return 0;
        int n = 1; for (int i = 0; i < s.Length; i++) if (s[i] == '\n') n++;
        return n;
    }
}
