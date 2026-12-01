using System.Collections;
using UnityEngine;

// Árbol que el Ukuku derriba durante la persecución. Cruje y tiembla (aviso), cae hacia el jugador
// (si lo alcanza, lo golpea) y queda atravesado en el camino como un tronco que hay que saltar.
// Cuando el Ukuku llega, lo aplasta y lo hace astillas.
public class ArbolQueCae : MonoBehaviour
{
    public BoxCollider2D tronco;            // golpea mientras cae; después es un obstáculo sólido
    public float aviso = 0.45f;
    public float duracionCaida = 0.75f;
    public float radioTronco = 0.33f;
    public AudioClip sonidoCrujido;
    public AudioClip sonidoImpacto;
    public GameObject prefabDestello;

    public bool EnElSuelo { get; private set; }

    private bool golpeo;

    void Start()
    {
        StartCoroutine(Caer());
    }

    IEnumerator Caer()
    {
        tronco.isTrigger = true;
        Sonar(sonidoCrujido);

        // Aviso: tiembla en su lugar
        Vector3 inicio = transform.position;
        for (float t = 0f; t < aviso; t += Time.deltaTime)
        {
            transform.position = inicio + Vector3.right * Mathf.Sin(t * 60f) * 0.06f;
            yield return null;
        }
        transform.position = inicio;

        // Cae girando desde la base, cada vez más rápido, hacia la izquierda (hacia el jugador)
        for (float t = 0f; t < duracionCaida; t += Time.deltaTime)
        {
            float p = t / duracionCaida;
            transform.rotation = Quaternion.Euler(0f, 0f, 90f * p * p);
            transform.position = inicio + Vector3.up * radioTronco * p * p;     // queda apoyado, no enterrado
            yield return null;
        }
        transform.rotation = Quaternion.Euler(0f, 0f, 90f);
        transform.position = inicio + Vector3.up * radioTronco;

        // Impacto: polvo a lo largo del tronco, sonido y sacudida
        EnElSuelo = true;
        tronco.isTrigger = false;
        Sonar(sonidoImpacto);
        for (int i = 0; i < 4; i++)
            Destello.Polvo(prefabDestello, transform.position + Vector3.left * (1f + i * 1.3f) + Vector3.up * 0.3f, 8);
        var cam = FindAnyObjectByType<CamaraSeguir>();
        if (cam != null) cam.Sacudir(0.3f, 0.25f);
    }

    void OnTriggerEnter2D(Collider2D otro)
    {
        if (EnElSuelo || golpeo || !otro.CompareTag("Player")) return;
        golpeo = true;
        if (GameManager.Instance != null) GameManager.Instance.JugadorGolpeado(transform.position);
    }

    // El Ukuku pasa por encima y lo hace astillas
    public void Aplastar()
    {
        for (int i = 0; i < 3; i++)
            Destello.Crear(prefabDestello, transform.position + Vector3.left * (1f + i * 1.5f) + Vector3.up * 0.4f, new Color(0.5f, 0.35f, 0.2f), 10);
        Sonar(sonidoImpacto);
        Destroy(gameObject);
    }

    void Sonar(AudioClip clip)
    {
        if (clip != null && GameManager.Instance != null) GameManager.Instance.ReproducirSonido(clip);
    }
}
