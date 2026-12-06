// Placa de fondo detrás de un TextMesh: un borde del color del estado y, encima, el fondo oscuro
// semitransparente. Las dos son hijas del texto: giran y laten con él (MirarCamara, AvisoPersona).
// Se ajustan al tamaño del texto con renderer.localBounds UNA vez por cambio de texto (Poner), no por frame.
// Si no hay shader para la placa (EstiloSilo.MaterialPlaca == null), el texto se ve igual, sin placa.
// La agrega EstiloSilo.TextoConPlaca por código: no va en la escena. Hecho en el evento (sáb 05/12).
using UnityEngine;

public class PlacaTexto : MonoBehaviour
{
    public TextMesh txt;
    Renderer rTexto, fondo, borde;
    MaterialPropertyBlock mpbFondo, mpbBorde;
    float margen, grosorBorde;
    int ajustarDesde = -1, intentos;
    bool deseado = true;   // 06/12 10:20: lo que pidió Mostrar (InicioSilo lo devuelve con Reaplicar al dejar de ocultar)

    public void Iniciar(TextMesh t, float margenMetros)
    {
        txt = t; rTexto = t.GetComponent<Renderer>();
        margen = margenMetros; grosorBorde = Mathf.Max(0.003f, margenMetros * 0.35f);
        mpbFondo = new MaterialPropertyBlock(); mpbBorde = new MaterialPropertyBlock();
        // el texto se lee desde -Z: lo que está en +Z queda detrás. El borde, más atrás que el fondo.
        borde = EstiloSilo.Quad(transform, "Placa borde", 0.006f, EstiloSilo.Gris, mpbBorde, EstiloSilo.OrdenBorde);
        fondo = EstiloSilo.Quad(transform, "Placa fondo", 0.003f, EstiloSilo.Placa, mpbFondo, EstiloSilo.OrdenFondo);
        if (borde != null) borde.enabled = false;   // se prende al primer ajuste (no un cuadrado vacío)
        if (fondo != null) fondo.enabled = false;
    }

    // Cambiar el texto SIEMPRE por acá: así la placa sabe que tiene que reajustarse.
    public void Poner(string s)
    {
        if (txt == null) return;
        txt.text = s;
        ajustarDesde = Time.frameCount; intentos = 0;
    }

    public void ColorTexto(Color c) { if (txt != null) txt.color = c; }
    public void ColorBorde(Color c) { EstiloSilo.Pintar(borde, c, mpbBorde); }

    public void Reaplicar()
    {
        if (rTexto != null) rTexto.enabled = deseado;
        if (!deseado) { if (fondo) fondo.enabled = false; if (borde) borde.enabled = false; }
        else ajustarDesde = Time.frameCount;
    }

    public void Mostrar(bool si)
    {
        deseado = si;
        if (rTexto != null) rTexto.enabled = si;
        if (!si) { if (fondo) fondo.enabled = false; if (borde) borde.enabled = false; }
        else ajustarDesde = Time.frameCount;
    }

    void LateUpdate()
    {
        // se ajusta un frame después de cambiar el texto (la malla del TextMesh ya está rehecha)
        if (InicioSilo.Oculto) return;   // 06/12 10:20: oculto = no se reajusta (InicioSilo la devuelve al mostrar)
        if (ajustarDesde < 0 || Time.frameCount <= ajustarDesde || rTexto == null) return;
        if (fondo == null && borde == null) { ajustarDesde = -1; return; }
        Bounds b = rTexto.localBounds;
        if (b.size.x <= 1e-5f || b.size.y <= 1e-5f)
        {
            if (++intentos > 30) ajustarDesde = -1;   // texto vacío: se deja de intentar
            return;
        }
        ajustarDesde = -1;
        bool visible = rTexto.enabled;
        // localBounds está en el espacio del texto, sin su escala: la placa es hija, así que coincide.
        Vector3 c = b.center;
        if (fondo != null)
        {
            fondo.transform.localPosition = new Vector3(c.x, c.y, 0.003f);
            fondo.transform.localScale = new Vector3(b.size.x + 2f * margen, b.size.y + 2f * margen, 1f);
            fondo.enabled = visible;
        }
        if (borde != null)
        {
            borde.transform.localPosition = new Vector3(c.x, c.y, 0.006f);
            borde.transform.localScale = new Vector3(b.size.x + 2f * (margen + grosorBorde), b.size.y + 2f * (margen + grosorBorde), 1f);
            borde.enabled = visible;
        }
    }
}
