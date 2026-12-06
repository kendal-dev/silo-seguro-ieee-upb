// 🆕 05/12 (noche) · LAS MANOS COMPLETAS en hand tracking. Daniel se puso el visor y pidió ver sus manos: los paneles
// virtuales tapan las manos reales del passthrough y hasta hoy solo se veía la sombra del dedo (DedosSilo), que SE QUEDA.
// Por qué no se veían: la escena tiene OVRHand + OVRSkeleton (los pone Silo → AgregarManos) pero ningún OVRMesh ni
// OVRMeshRenderer. Este script se los agrega en runtime al MISMO objeto del OVRHand/OVRSkeleton, como el OVRHandPrefab
// del SDK (doc «Hands Setup»: OVRMeshRenderer combina OVRSkeleton + OVRMesh y dibuja con un SkinnedMeshRenderer).
// Leído en el código del paquete v209 (com.meta.xr.sdk.core, Scripts/Util): OVRMesh.Awake toma el tipo de malla
// (XRHandLeft/XRHandRight con esqueleto OpenXR) del OVRHand del mismo objeto; OVRMeshRenderer.Awake toma OVRHand,
// OVRMesh y OVRSkeleton con GetComponent; en el visor OVRMeshRenderer se arma SOLO en su Start y no reintenta, por eso
// acá se llama ForceRebind() cuando malla y esqueleto ya están listos. La malla se muestra solo con datos válidos y de
// confianza alta (ToggleRenderer del SDK); con el control en la mano OVRHand (m_showState = ControllerNotInHand) da
// datos inválidos y la mano no se dibuja.
// Arranca solo (RuntimeInitializeOnLoadMethod), sin tocar Silo.unity.
using System.Collections.Generic;
using UnityEngine;

public class ManosVisibles : MonoBehaviour
{
    [Tooltip("Color de la mano (claro); el alfa la hace semitransparente para no tapar del todo la mano real")]
    public Color color = new Color(0.90f, 0.95f, 1f, 0.5f);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AutoArranque()
    {
        if (FindAnyObjectByType<ManosVisibles>() != null) return;
        new GameObject("Manos visibles").AddComponent<ManosVisibles>();
    }

    class Mano
    {
        public OVRHand hand; public OVRSkeleton esqueleto;
        public OVRMesh malla; public OVRMeshRenderer dibujo; public SkinnedMeshRenderer smr;
        public float desde, reintentar; public int intentos; public bool avisado;
    }

    readonly List<Mano> manos = new List<Mano>();
    readonly HashSet<OVRHand> vistas = new HashSet<OVRHand>();
    float proximaBusqueda;
    Material mat;
    bool sinMaterial;

    void Update()
    {
        if (Time.time >= proximaBusqueda) { Buscar(); proximaBusqueda = Time.time + 2f; }
        for (int i = 0; i < manos.Count; i++)
        {
            var m = manos[i];
            if (m.hand == null || m.esqueleto == null) continue;
            if (m.malla == null)
            {
                if (Time.time >= m.reintentar) Agregar(m);
                continue;
            }
            if (m.dibujo == null || m.dibujo.IsInitialized) continue;
            if (m.malla.IsInitialized && m.esqueleto.IsInitialized)
            {
                try
                {
                    m.dibujo.ForceRebind();      // público en OVRMeshRenderer: arma huesos y bindposes con el esqueleto ya listo
                    m.dibujo.SetMaterial(mat);
                    Debug.Log("Silo manos: malla de " + m.hand.name + " lista (" + m.dibujo.IsInitialized + ").");
                }
                catch (System.Exception e)
                {
                    // Una sola vez: sin malla para esta mano, la sombra del dedo sigue igual
                    Debug.LogWarning("Silo manos: no pude armar la malla de " + m.hand.name + ": " + e.Message);
                    Destroy(m.dibujo); m.dibujo = null;
                    m.smr.enabled = false;
                }
            }
            else if (!Application.isEditor && !m.malla.IsInitialized && Time.time - m.desde > 3f)
            {
                // En el visor OVRMesh carga la malla UNA vez, en su Awake; si el runtime no la dio, se saca y se vuelve a poner
                if (m.intentos >= 5)
                {
                    if (!m.avisado) { m.avisado = true; Debug.LogWarning("Silo manos: el runtime no dio la malla de " + m.hand.name + "; sigue solo la sombra del dedo."); }
                    continue;
                }
                m.intentos++;
                Destroy(m.dibujo); Destroy(m.malla);
                m.dibujo = null; m.malla = null;
                m.reintentar = Time.time + 0.5f;   // Destroy se aplica al final del frame: se vuelve a agregar después
            }
        }
    }

    // Después del Update del SDK (OVRMeshRenderer prende/apaga el renderer por confianza): acá se suma la regla del
    // control en la mano, por si alguien cambia m_showState del OVRHand. En esta escena las dos reglas coinciden.
    void LateUpdate()
    {
        for (int i = 0; i < manos.Count; i++)
        {
            var m = manos[i];
            if (m.smr == null) continue;
            bool ver = m.hand != null && m.esqueleto != null && m.dibujo != null && m.dibujo.IsInitialized
                       && m.hand.IsDataValid && m.hand.IsDataHighConfidence && m.esqueleto.IsDataValid
                       && OVRInput.GetControllerIsInHandState((OVRInput.Hand)(int)m.hand.GetHand()) != OVRInput.ControllerInHandState.ControllerInHand;
            if (m.smr.enabled != ver) m.smr.enabled = ver;
        }
    }

    void Buscar()
    {
        foreach (var h in FindObjectsByType<OVRHand>())
        {
            if (h == null || vistas.Contains(h)) continue;
            vistas.Add(h);
            var go = h.gameObject;
            var sk = go.GetComponent<OVRSkeleton>();
            // OVRMeshRenderer busca el esqueleto en el MISMO objeto; si está en otro, no se arma (no hay setter público)
            if (sk == null) { Debug.Log("Silo manos: " + h.name + " no tiene OVRSkeleton en el mismo objeto; no le pongo malla."); continue; }
            // Si ya trae su malla (por ejemplo un OVRHandPrefab), no se duplica
            if (go.GetComponent<OVRMesh>() != null || go.GetComponent<OVRMeshRenderer>() != null) continue;
            // Un objeto no puede tener dos Renderer: si ya tiene uno que no es Skinned, no se toca
            var otro = go.GetComponent<Renderer>();
            if (otro != null && !(otro is SkinnedMeshRenderer)) { Debug.Log("Silo manos: " + h.name + " ya tiene un " + otro.GetType().Name + "; no le pongo malla."); continue; }
            if (MaterialMano() == null) return;

            var smr = go.GetComponent<SkinnedMeshRenderer>();
            if (smr == null) smr = go.AddComponent<SkinnedMeshRenderer>();
            if (smr == null) continue;
            smr.sharedMaterial = mat;      // OVRMeshRenderer lo guarda como material original al armarse
            smr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            smr.receiveShadows = false;
            smr.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            smr.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            smr.skinnedMotionVectors = false;
            // Orden de dibujo entre transparentes: encima de placas y bordes de los paneles (1-3), a la par del texto
            // (gana el que está más cerca) y DEBAJO de la sombra del dedo (OrdenTexto + 1), que sigue siendo la ayuda.
            smr.sortingOrder = EstiloSilo.OrdenTexto;
            smr.enabled = false;           // hasta que el SDK diga que hay mano

            var m = new Mano { hand = h, esqueleto = sk, smr = smr };
            manos.Add(m);
            Agregar(m);
        }
    }

    void Agregar(Mano m)
    {
        var go = m.hand.gameObject;
        m.malla = go.AddComponent<OVRMesh>();           // Awake: tipo de malla del OVRHand y carga desde el runtime
        m.dibujo = go.AddComponent<OVRMeshRenderer>();  // Awake: proveedor (OVRHand), OVRMesh y OVRSkeleton del objeto
        if (m.dibujo != null) m.dibujo.SetMaterial(mat);
        m.desde = Time.time;
        Debug.Log("Silo manos: agregué OVRMesh + OVRMeshRenderer a " + go.name + " (malla cargada: " + (m.malla != null && m.malla.IsInitialized) + ").");
    }

    // Material hecho por código, como BotonesMano.NuevoMaterial: URP/Unlit (lo usan CapaRayosX.mat y PanelFondo.mat de la
    // escena, así que está en el APK) en modo transparente igual que CapaRayosX.mat (misma palabra clave
    // _SURFACE_TYPE_TRANSPARENT: esa variante del shader ya viaja en el build). Respaldo: Sprites/Default (siempre
    // incluido, ya transparente) y, último, Unlit/Color opaco.
    Material MaterialMano()
    {
        if (mat != null || sinMaterial) return mat;
        var sh = Shader.Find("Universal Render Pipeline/Unlit");
        if (sh != null)
        {
            mat = new Material(sh) { name = "Mano (código)" };
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 0f);
            mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
            mat.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_ZWrite", 0f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        }
        else
        {
            sh = Shader.Find("Sprites/Default");
            if (sh == null) sh = Shader.Find("Unlit/Color");
            if (sh == null) { sinMaterial = true; Debug.LogWarning("Silo manos: no hay shader para la mano; sigue solo la sombra del dedo."); return null; }
            mat = new Material(sh) { name = "Mano (código)" };
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
        }
        Debug.Log("Silo manos: material de la mano con " + sh.name + ".");
        return mat;
    }
}
