using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Rama donde se engancha el látigo (tecla X en el aire). La rama dorada es firme;
// la rama seca (fragil = true) tiembla, cruje y se rompe al poco tiempo de engancharse,
// así que no se puede quedar colgado: hay que balancearse y soltarse rápido. Luego vuelve a crecer.
public class PuntoGancho : MonoBehaviour
{
    public static readonly List<PuntoGancho> Todos = new List<PuntoGancho>();

    [Header("Rama")]
    public SpriteRenderer rama;
    public bool fragil;
    public float tiempoRotura = 1.5f;
    public float tiempoRegreso = 4f;

    [Header("Efectos")]
    public GameObject prefabDestello;
    public AudioClip sonidoCrujido;
    public AudioClip sonidoRotura;

    public bool Disponible { get; private set; } = true;

    private LatigoGancho enganchado;
    private Vector3 posRama;
    private AudioSource fuente;

    void OnEnable() { Todos.Add(this); }
    void OnDisable() { Todos.Remove(this); }

    void Awake()
    {
        fuente = gameObject.AddComponent<AudioSource>();
        if (rama != null) posRama = rama.transform.localPosition;
    }

    // Lo llama LatigoGancho al engancharse y al soltarse
    public void Enganchar(LatigoGancho quien)
    {
        enganchado = quien;
        if (fragil) StartCoroutine(Crujir());
    }

    public void Soltar(LatigoGancho quien)
    {
        if (enganchado == quien) enganchado = null;
    }

    // Lo usa la persecución: el Ukuku golpea la rama al pasar y la rompe
    public void Quebrar()
    {
        if (Disponible) StartCoroutine(Romper());
    }

    IEnumerator Crujir()
    {
        Sonar(sonidoCrujido);
        for (float t = 0f; t < tiempoRotura && enganchado != null; t += Time.deltaTime)
        {
            // Tiembla cada vez más fuerte a medida que se acerca la rotura
            float fuerza = Mathf.Lerp(0.02f, 0.1f, t / tiempoRotura);
            if (rama != null) rama.transform.localPosition = posRama + (Vector3)Random.insideUnitCircle * fuerza;
            yield return null;
        }
        if (rama != null) rama.transform.localPosition = posRama;
        if (enganchado != null) StartCoroutine(Romper());
    }

    IEnumerator Romper()
    {
        Disponible = false;
        LatigoGancho quien = enganchado;
        enganchado = null;
        if (quien != null) quien.Soltar(false);
        Sonar(sonidoRotura);
        Destello.Polvo(prefabDestello, transform.position, 14);

        // Un pedazo de la rama cae girando
        if (rama != null)
        {
            GameObject pedazo = Instantiate(rama.gameObject, rama.transform.position, rama.transform.rotation);
            var rb = pedazo.AddComponent<Rigidbody2D>();
            rb.gravityScale = 2f;
            rb.angularVelocity = Random.Range(-300f, 300f);
            Destroy(pedazo, 2.5f);
            rama.enabled = false;
        }

        yield return new WaitForSeconds(tiempoRegreso);

        // La rama vuelve a crecer
        if (rama != null)
        {
            rama.enabled = true;
            Color c = rama.color;
            for (float t = 0f; t < 0.6f; t += Time.deltaTime)
            {
                rama.color = new Color(c.r, c.g, c.b, t / 0.6f);
                rama.transform.localScale = Vector3.one * Mathf.Lerp(0.3f, 1f, t / 0.6f);
                yield return null;
            }
            rama.color = c;
            rama.transform.localScale = Vector3.one;
        }
        Disponible = true;
    }

    void Sonar(AudioClip clip)
    {
        if (clip != null) fuente.PlayOneShot(clip, Ajustes.VolumenEfectos);
    }

    void OnDrawGizmos()
    {
        Gizmos.color = fragil ? new Color(0.8f, 0.6f, 0.3f) : new Color(1f, 0.85f, 0.2f);
        Gizmos.DrawWireSphere(transform.position, 0.3f);
    }
}
