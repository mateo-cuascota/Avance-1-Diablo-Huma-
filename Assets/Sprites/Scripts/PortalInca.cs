using UnityEngine;
using UnityEngine.Rendering.Universal;

// Portal inca de la meta: está apagado hasta que el jugador tiene todos los Inti y venció al jefe.
// Al cumplirlo se enciende, para que el jugador vea que ya puede entrar sin leer ningún mensaje.
public class PortalInca : MonoBehaviour
{
    public Sprite spriteApagado;
    public Sprite spriteEncendido;
    public GameObject prefabDestello;
    public AudioClip sonidoEncender;

    [Header("Fase 1: luz y partículas")]
    public Light2D luz;                  // se enciende junto con el portal
    public float intensidadLuz = 1.6f;
    public ParticleSystem particulas;    // chispas doradas que suben del portal abierto

    private SpriteRenderer sr;
    private bool encendido;

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        if (spriteApagado != null) sr.sprite = spriteApagado;
    }

    void Update()
    {
        GameManager gm = GameManager.Instance;
        if (gm == null) return;

        if (!encendido && gm.MetaAbierta)
        {
            encendido = true;
            if (spriteEncendido != null) sr.sprite = spriteEncendido;
            Destello.Crear(prefabDestello, transform.position + Vector3.up * 2f, new Color(1f, 0.85f, 0.25f), 24);
            gm.ReproducirSonido(sonidoEncender);
            if (particulas != null) particulas.Play();
        }

        if (luz != null)
        {
            float objetivo = encendido ? intensidadLuz * (0.85f + 0.3f * Mathf.PingPong(Time.time * 1.5f, 1f)) : 0f;
            luz.intensity = Mathf.MoveTowards(luz.intensity, objetivo, 2f * Time.deltaTime);
        }

        // Encendido, el portal late suavemente
        if (encendido)
            sr.color = Color.Lerp(Color.white, new Color(1f, 0.92f, 0.7f), Mathf.PingPong(Time.time * 1.5f, 1f));
    }
}
