using UnityEngine;

// Sombra suave en el suelo, debajo de un personaje (Diablo Huma, Supay, Gran Supay).
// Busca el suelo hacia abajo y se achica y aclara cuanto más alto está el personaje:
// ayuda a medir los saltos y hace que todos los personajes se vean parte del mismo mundo.
[RequireComponent(typeof(SpriteRenderer))]
public class SombraSuelo : MonoBehaviour
{
    public float ancho = 1.6f;              // ancho de la sombra en unidades cuando toca el suelo
    public float alcance = 9f;
    public float opacidad = 0.4f;

    private SpriteRenderer sr;
    private Transform duenio;
    private Collider2D[] propios;
    private Collider2D cuerpo;
    private readonly RaycastHit2D[] golpes = new RaycastHit2D[8];
    private ContactFilter2D filtro;

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        duenio = transform.parent != null ? transform.parent : transform;
        propios = duenio.GetComponentsInChildren<Collider2D>(true);
        cuerpo = duenio.GetComponent<Collider2D>();
        filtro = new ContactFilter2D { useTriggers = false };
    }

    void LateUpdate()
    {
        Vector2 origen = cuerpo != null ? new Vector2(cuerpo.bounds.center.x, cuerpo.bounds.min.y + 0.05f) : (Vector2)duenio.position;
        int n = Physics2D.Raycast(origen, Vector2.down, filtro, golpes, alcance);

        RaycastHit2D? suelo = null;
        for (int i = 0; i < n; i++)
        {
            if (System.Array.IndexOf(propios, golpes[i].collider) >= 0) continue;   // su propio cuerpo
            suelo = golpes[i];
            break;
        }

        if (suelo == null) { sr.enabled = false; return; }
        sr.enabled = true;

        float altura = Mathf.Clamp01((origen.y - suelo.Value.point.y) / alcance);
        transform.position = new Vector3(origen.x, suelo.Value.point.y + 0.03f, 0f);
        transform.rotation = Quaternion.identity;

        // Tamaño en el mundo, sin importar la escala del dueño
        float tam = ancho * (1f - altura * 0.6f);
        float base_ = sr.sprite != null ? sr.sprite.bounds.size.x : 1f;
        Vector3 escalaDuenio = transform.parent != null ? transform.parent.lossyScale : Vector3.one;
        transform.localScale = new Vector3(tam / base_ / Mathf.Max(0.001f, Mathf.Abs(escalaDuenio.x)),
                                           tam / base_ / Mathf.Max(0.001f, Mathf.Abs(escalaDuenio.y)), 1f);
        Color c = sr.color;
        c.a = opacidad * (1f - altura);
        sr.color = c;
    }
}
