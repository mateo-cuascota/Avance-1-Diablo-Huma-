using System.Collections;
using UnityEngine;

// Tronco del Bosque de Ukuku: al pararse encima cruje, tiembla y a los pocos instantes cae al vacío.
// Hay que cruzar rápido. Después de un rato vuelve a aparecer en su lugar.
[RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
public class TroncoCaedizo : MonoBehaviour
{
    public Transform visual;                // la imagen tiembla sin mover el collider
    public float espera = 0.6f;
    public float tiempoRegreso = 3f;
    public AudioClip sonidoCrujido;
    public GameObject prefabDestello;

    private Rigidbody2D rb;
    private Collider2D col;
    private SpriteRenderer sr;
    private Vector3 inicio;
    private Quaternion giroInicio;
    private bool cayendo;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<Collider2D>();
        if (visual != null) sr = visual.GetComponent<SpriteRenderer>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        inicio = transform.position;
        giroInicio = transform.rotation;
    }

    void OnCollisionEnter2D(Collision2D choque)
    {
        if (cayendo || !choque.collider.CompareTag("Player")) return;
        // Solo cuando lo pisa desde arriba
        if (choque.collider.bounds.min.y < col.bounds.max.y - 0.2f) return;
        StartCoroutine(Caer());
    }

    // Lo usa la persecución: el Ukuku pasa por encima y el puente se viene abajo
    public void Derribar()
    {
        if (!cayendo) StartCoroutine(Caer());
    }

    IEnumerator Caer()
    {
        cayendo = true;
        if (sonidoCrujido != null && GameManager.Instance != null) GameManager.Instance.ReproducirSonido(sonidoCrujido);

        for (float t = 0f; t < espera; t += Time.deltaTime)
        {
            if (visual != null) visual.localPosition = (Vector3)Random.insideUnitCircle * Mathf.Lerp(0.02f, 0.09f, t / espera);
            yield return null;
        }
        if (visual != null) visual.localPosition = Vector3.zero;
        Destello.Polvo(prefabDestello, transform.position, 10);

        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.gravityScale = 3f;
        rb.angularVelocity = Random.Range(-60f, 60f);
        yield return new WaitForSeconds(0.3f);
        col.enabled = false;

        yield return new WaitForSeconds(tiempoRegreso);

        // Vuelve a su lugar apareciendo poco a poco
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.linearVelocity = Vector2.zero;
        rb.angularVelocity = 0f;
        transform.SetPositionAndRotation(inicio, giroInicio);
        for (float t = 0f; t < 0.5f; t += Time.deltaTime)
        {
            if (sr != null) sr.color = new Color(1f, 1f, 1f, t / 0.5f);
            yield return null;
        }
        if (sr != null) sr.color = Color.white;
        col.enabled = true;
        cayendo = false;
    }
}
