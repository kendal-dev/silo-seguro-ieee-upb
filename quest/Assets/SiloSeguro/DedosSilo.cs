// 🆕 05/12 20:30 · Las puntas que pueden apretar paneles (dedo índice de cada mano y punta de cada control) y la
// SOMBRA del dedo sobre un panel, como en las apps de manos de Meta: al acercar el dedo aparece un círculo en la
// superficie que se achica y se pone firme a medida que llega, y cambia de color al tocar.
// Una sola lectura por frame para todos los paneles (DedosSilo.Actualizar es idempotente por frame).
using UnityEngine;

public static class DedosSilo
{
    // 0 control izq · 1 control der · 2 mano izq · 3 mano der
    public static readonly Vector3[] Punto = new Vector3[4];
    public static readonly bool[] Valido = new bool[4];
    static int frame = -1;
    static float proximaBusqueda;
    static OVRSkeleton[] esqueletos = new OVRSkeleton[0];
    static OVRCameraRig rig;

    public static void Actualizar()
    {
        if (frame == Time.frameCount) return;
        frame = Time.frameCount;
        for (int i = 0; i < 4; i++) Valido[i] = false;
        if (rig == null) rig = Object.FindAnyObjectByType<OVRCameraRig>();
        if (rig != null)
        {
            if (OVRInput.IsControllerConnected(OVRInput.Controller.LTouch) && rig.leftControllerAnchor != null)
            { Punto[0] = rig.leftControllerAnchor.position + rig.leftControllerAnchor.forward * 0.03f; Valido[0] = true; }
            if (OVRInput.IsControllerConnected(OVRInput.Controller.RTouch) && rig.rightControllerAnchor != null)
            { Punto[1] = rig.rightControllerAnchor.position + rig.rightControllerAnchor.forward * 0.03f; Valido[1] = true; }
        }
        if (Time.time >= proximaBusqueda) { esqueletos = Object.FindObjectsByType<OVRSkeleton>(); proximaBusqueda = Time.time + 2f; }
        foreach (var sk in esqueletos)
        {
            if (sk == null || !sk.isActiveAndEnabled || !sk.IsInitialized || !sk.IsDataValid || !sk.IsDataHighConfidence) continue;
            var tipo = sk.GetSkeletonType();
            int lado;
            OVRSkeleton.BoneId id;
            if (tipo == OVRSkeleton.SkeletonType.XRHandLeft) { lado = 2; id = OVRSkeleton.BoneId.XRHand_IndexTip; }
            else if (tipo == OVRSkeleton.SkeletonType.XRHandRight) { lado = 3; id = OVRSkeleton.BoneId.XRHand_IndexTip; }
            else if (tipo == OVRSkeleton.SkeletonType.HandLeft) { lado = 2; id = OVRSkeleton.BoneId.Hand_IndexTip; }
            else if (tipo == OVRSkeleton.SkeletonType.HandRight) { lado = 3; id = OVRSkeleton.BoneId.Hand_IndexTip; }
            else continue;
            var huesos = sk.Bones;
            if (huesos == null) continue;
            for (int i = 0; i < huesos.Count; i++)
                if (huesos[i] != null && huesos[i].Id == id && huesos[i].Transform != null) { Punto[lado] = huesos[i].Transform.position; Valido[lado] = true; break; }
        }
    }

    public static void Vibrar(int i)
    {
        if (i > 1) return;
        var c = i == 0 ? OVRInput.Controller.LTouch : OVRInput.Controller.RTouch;
        OVRInput.SetControllerVibration(0.5f, 0.5f, c);
        vibrarHasta = Time.time + 0.08f; vibrando = c;
    }
    static float vibrarHasta = -1f; static OVRInput.Controller vibrando;
    public static void CortarVibracion() { if (vibrarHasta > 0f && Time.time >= vibrarHasta) { OVRInput.SetControllerVibration(0f, 0f, vibrando); vibrarHasta = -1f; } }

    // ───── textura redonda compartida para las sombras ─────
    static Material matSombra;
    public static Material MaterialSombra
    {
        get
        {
            if (matSombra != null) return matSombra;
            var sh = Shader.Find("Sprites/Default");
            if (sh == null) return null;
            const int N = 64;
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float dx = (x + 0.5f) / N * 2f - 1f, dy = (y + 0.5f) / N * 2f - 1f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float aro = Mathf.Clamp01(1f - Mathf.Abs(r - 0.82f) / 0.12f);       // borde marcado
                    float relleno = r < 0.82f ? 0.35f : 0f;                              // centro suave
                    float a = Mathf.Clamp01(Mathf.Max(aro, relleno)) * Mathf.Clamp01((1f - r) / 0.06f);
                    px[y * N + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            tex.SetPixels32(px); tex.Apply();
            matSombra = new Material(sh) { name = "Sombra dedo (código)", mainTexture = tex, color = Color.white };
            return matSombra;
        }
    }
}

// La sombra de los dedos sobre UN panel (plano local z = 0, el texto se lee desde -Z).
public class SombrasPanel
{
    readonly Transform panel; readonly float mx, my;
    readonly Renderer[] disco = new Renderer[4];
    readonly MaterialPropertyBlock[] mpb = new MaterialPropertyBlock[4];
    static readonly int ColorId = Shader.PropertyToID("_Color");
    const float Lejos = 0.15f;   // desde esta distancia empieza a verse

    public SombrasPanel(Transform panel, float medioAncho, float medioAlto)
    {
        this.panel = panel; mx = medioAncho; my = medioAlto;
        var m = DedosSilo.MaterialSombra;
        if (m == null) return;
        for (int i = 0; i < 4; i++)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            var col = q.GetComponent<Collider>(); if (col != null) Object.Destroy(col);
            q.name = "Sombra dedo " + i;
            q.transform.SetParent(panel, false);
            var r = q.GetComponent<Renderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            r.sortingOrder = EstiloSilo.OrdenTexto + 1;
            mpb[i] = new MaterialPropertyBlock();
            disco[i] = r;
            q.SetActive(false);
        }
    }

    // estado por punta: 0 nada · 1 sobre un botón · 2 tocando
    public void Mostrar(int[] estado)
    {
        for (int i = 0; i < 4; i++)
        {
            var r = disco[i];
            if (r == null) continue;
            if (!DedosSilo.Valido[i]) { r.gameObject.SetActive(false); continue; }
            Vector3 lp = panel.InverseTransformPoint(DedosSilo.Punto[i]);
            float d = -lp.z;   // positivo = delante del panel
            bool dentro = Mathf.Abs(lp.x) <= mx + 0.02f && Mathf.Abs(lp.y) <= my + 0.02f;
            if (!dentro || d > Lejos || d < -0.03f) { r.gameObject.SetActive(false); continue; }
            r.gameObject.SetActive(true);
            float k = Mathf.Clamp01(Mathf.Max(d, 0f) / Lejos);              // 0 = pegado · 1 = lejos
            float tam = Mathf.Lerp(0.010f, 0.034f, k);
            r.transform.localPosition = new Vector3(lp.x, lp.y, -0.0015f);
            r.transform.localRotation = Quaternion.identity;
            r.transform.localScale = new Vector3(tam, tam, 1f);
            int e = estado != null ? estado[i] : 0;
            Color c = e == 2 ? EstiloSilo.Verde : e == 1 ? EstiloSilo.Cian : Color.white;
            c.a = Mathf.Lerp(0.95f, 0.25f, k);
            mpb[i].SetColor(ColorId, c);
            r.SetPropertyBlock(mpb[i]);
        }
    }
}
