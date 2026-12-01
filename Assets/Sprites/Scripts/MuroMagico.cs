using System.Collections;
using UnityEngine;

// Muro mágico que cierra la arena de un jefe. En vez de aparecer de golpe, sube desde el suelo
// con un destello y luego brilla suavemente. Al desactivarlo (jefe vencido) desaparece.
[RequireComponent(typeof(SpriteRenderer), typeof(BoxCollider2D))]
public class MuroMagico : MonoBehaviour
{
    public float duracionSubida = 0.6f;
    public GameObject prefabDestello;

    private SpriteRenderer sr;
    private BoxCollider2D col;
    private Vector2 tamano;
    private Vector3 posicion;
    private Color color;
    private bool listo;

    void Preparar()
    {
        if (listo) return;
        listo = true;
        sr = GetComponent<SpriteRenderer>();
        col = GetComponent<BoxCollider2D>();
        tamano = sr.drawMode != SpriteDrawMode.Simple ? sr.size : col.size;
        posicion = transform.position;
        color = sr.color;
    }

    void OnEnable()
    {
        Preparar();
        StartCoroutine(Subir());
    }

    IEnumerator Subir()
    {
        float abajo = posicion.y - tamano.y / 2f;
        Destello.Crear(prefabDestello, new Vector3(posicion.x, abajo + 2.4f, 0f), new Color(0.7f, 0.35f, 1f), 14);
        for (float t = 0f; t < duracionSubida; t += Time.unscaledDeltaTime)
        {
            float p = Mathf.SmoothStep(0f, 1f, t / duracionSubida);
            Fijar(abajo, Mathf.Max(0.05f, tamano.y * p));
            sr.color = Color.Lerp(Color.white, color, p);
            yield return null;
        }
        Fijar(abajo, tamano.y);
        sr.color = color;
    }

    void Fijar(float abajo, float alto)
    {
        // La base queda fija en el suelo y el muro crece hacia arriba
        transform.position = new Vector3(posicion.x, abajo + alto / 2f, posicion.z);
        if (sr.drawMode != SpriteDrawMode.Simple) sr.size = new Vector2(tamano.x, alto);
        col.size = new Vector2(col.size.x, alto);
    }

    void Update()
    {
        // Brillo suave mientras la arena está cerrada
        if (sr != null && sr.color.a > 0f)
        {
            Color c = color;
            c.a = color.a * (0.8f + 0.2f * Mathf.Sin(Time.time * 3f));
            sr.color = c;
        }
    }
}
