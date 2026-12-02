using UnityEngine;

// Estilo visual común de las pantallas dibujadas con OnGUI (menú, historia, pantalla de carga):
// paneles oscuros con franjas tejidas andinas (rombos escalonados) y líneas doradas.
// La interfaz con Canvas (HUD y mapa) usa el mismo diseño con la imagen Franja_Andina.
public static class EstiloAndino
{
    public static readonly Color Dorado = new Color(1f, 0.82f, 0.2f);
    public static readonly Color Fondo = new Color(0.06f, 0.03f, 0.08f, 0.86f);

    static readonly Color[] colores =
    {
        new Color(1f, 0.78f, 0.2f), new Color(0.2f, 0.55f, 0.3f), new Color(1f, 0.78f, 0.2f), new Color(0.95f, 0.45f, 0.15f)
    };

    public static void Rectangulo(Rect r, Color c)
    {
        Color antes = GUI.color;
        GUI.color = c;
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = antes;
    }

    // Panel oscuro con una franja tejida arriba y abajo
    public static void Marco(Rect r, float franja, float opacidad = 0.86f)
    {
        Rectangulo(r, new Color(Fondo.r, Fondo.g, Fondo.b, opacidad));
        Franja(new Rect(r.x, r.y, r.width, franja));
        Franja(new Rect(r.x, r.yMax - franja, r.width, franja));
        Rectangulo(new Rect(r.x, r.y + franja, r.width, 2), Dorado);
        Rectangulo(new Rect(r.x, r.yMax - franja - 2, r.width, 2), Dorado);
    }

    // Franja como un tejido andino: rombos escalonados en dorado, verde y naranja sobre rojo
    public static void Franja(Rect r)
    {
        Rectangulo(r, new Color(0.45f, 0.06f, 0.08f));
        float c = r.height;
        int n = Mathf.CeilToInt(r.width / c);
        for (int i = 0; i < n; i++)
        {
            float x = r.x + i * c;
            float ancho = Mathf.Min(c, r.xMax - x);
            Color col = colores[i % colores.Length];
            Rectangulo(new Rect(x + c * 0.3f, r.y + c * 0.15f, Mathf.Min(c * 0.4f, ancho), c * 0.7f), col);
            Rectangulo(new Rect(x + c * 0.15f, r.y + c * 0.35f, Mathf.Min(c * 0.7f, ancho), c * 0.3f), col);
            Rectangulo(new Rect(x + c * 0.42f, r.y + c * 0.42f, Mathf.Min(c * 0.16f, ancho), c * 0.16f), new Color(0.12f, 0.03f, 0.04f));
        }
    }
}
