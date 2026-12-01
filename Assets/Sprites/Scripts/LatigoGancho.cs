using UnityEngine;
using UnityEngine.InputSystem;

// Látigo gancho (Fase 4): en el aire, X engancha el látigo a la rama más cercana y el Diablo Huma se balancea.
//   ← →        impulsan el balanceo
//   ↑ / ↓      acortan o alargan la cuerda (W / S)
//   soltar X   se suelta conservando el impulso
//   ESPACIO    se suelta con un salto extra
// Usa un DistanceJoint2D (física de Unity) que une al jugador con la rama, y un LineRenderer para la cuerda.
// Mientras hay una rama al alcance, un anillo dorado la marca y en el aire aparece una línea guía.
[RequireComponent(typeof(DistanceJoint2D))]
public class LatigoGancho : MonoBehaviour
{
    [Header("Alcance")]
    public float alcance = 6f;
    public float longitudMinima = 1.8f;
    public float longitudMaxima = 5.5f;
    public float velocidadCuerda = 3f;          // al subir o bajar por la cuerda

    [Header("Balanceo")]
    public float fuerzaBalanceo = 28f;
    public float velocidadMaxima = 15f;
    public float impulsoSalida = 1.15f;         // multiplica la velocidad al soltarse
    public float saltoAlSoltar = 7f;

    [Header("Partes")]
    public LineRenderer cuerda;
    public LineRenderer guia;
    public SpriteRenderer indicador;            // anillo dorado sobre la rama al alcance
    public Color colorCuerda = new Color(0.95f, 0.75f, 0.35f);
    public Color colorCuerdaFuego = new Color(1f, 0.45f, 0.1f);

    [Header("Efectos")]
    public AudioClip sonidoEnganche;
    public AudioClip sonidoSoltar;
    public GameObject prefabDestello;

    public bool Enganchado => actual != null;
    public PuntoGancho Actual => actual;

    private Rigidbody2D rb;
    private Collider2D col;
    private DistanceJoint2D junta;
    private MovimientoJugador mov;
    private PuntoGancho actual;
    private PuntoGancho objetivo;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<Collider2D>();
        mov = GetComponent<MovimientoJugador>();
        junta = GetComponent<DistanceJoint2D>();
        junta.enabled = false;
        junta.autoConfigureDistance = false;
        junta.autoConfigureConnectedAnchor = false;
        junta.connectedBody = null;
        junta.enableCollision = true;
        junta.maxDistanceOnly = false;
        if (cuerda != null) cuerda.enabled = false;
        if (guia != null) guia.enabled = false;
        // El anillo se mueve por el mundo: se separa del jugador para que no herede su escala ni su giro
        if (indicador != null) { indicador.transform.SetParent(null, true); indicador.enabled = false; }
    }

    void OnDestroy()
    {
        if (indicador != null) Destroy(indicador.gameObject);
    }

    Vector2 Mano => (Vector2)col.bounds.center + Vector2.up * 0.6f;

    void Update()
    {
        Keyboard k = Keyboard.current;
        bool jugando = GameManager.Instance == null || GameManager.Instance.Jugando;

        if (Enganchado)
        {
            // Subir y bajar por la cuerda
            if (k != null)
            {
                float subir = 0f;
                if (k.wKey.isPressed || k.upArrowKey.isPressed) subir -= 1f;
                if (k.sKey.isPressed || k.downArrowKey.isPressed) subir += 1f;
                junta.distance = Mathf.Clamp(junta.distance + subir * velocidadCuerda * Time.deltaTime, longitudMinima, longitudMaxima);
            }

            bool soltarX = k != null && k.xKey.wasReleasedThisFrame;
            bool saltar = k != null && k.spaceKey.wasPressedThisFrame;
            bool lejos = Vector2.Distance(Mano, actual.transform.position) > longitudMaxima * 1.6f;   // reapareció o se teletransportó
            if (saltar) Soltar(true);
            else if (soltarX || lejos || !jugando || !actual.Disponible) Soltar(false);
        }

        objetivo = Enganchado ? null : BuscarObjetivo();
        DibujarCuerda();
    }

    // Lo llama MovimientoJugador cuando se pulsa X: devuelve true si se enganchó (y entonces no hay latigazo)
    public bool IntentarEnganchar()
    {
        if (Enganchado || mov == null || mov.EnSuelo) return false;
        PuntoGancho p = objetivo != null ? objetivo : BuscarObjetivo();
        if (p == null) return false;

        actual = p;
        junta.connectedAnchor = p.transform.position;
        junta.distance = Mathf.Clamp(Vector2.Distance(Mano, p.transform.position), longitudMinima, longitudMaxima);
        junta.anchor = transform.InverseTransformPoint(Mano);
        junta.enabled = true;
        p.Enganchar(this);

        Sonar(sonidoEnganche);
        Destello.Crear(prefabDestello, p.transform.position, colorCuerda, 10);
        return true;
    }

    public void Soltar(bool conSalto)
    {
        if (!Enganchado) return;
        PuntoGancho p = actual;
        actual = null;
        junta.enabled = false;
        p.Soltar(this);

        Vector2 v = rb.linearVelocity * impulsoSalida;
        if (conSalto) v.y = Mathf.Max(v.y, 0f) + saltoAlSoltar;
        rb.linearVelocity = Vector2.ClampMagnitude(v, velocidadMaxima * 1.3f);
        if (mov != null) mov.RecuperarSaltoExtra();
        Sonar(sonidoSoltar);
    }

    // Balanceo: lo llama MovimientoJugador en FixedUpdate mientras está enganchado
    public void Balancear(float entrada)
    {
        rb.AddForce(new Vector2(entrada * fuerzaBalanceo * rb.mass, 0f));
        rb.linearVelocity = Vector2.ClampMagnitude(rb.linearVelocity, velocidadMaxima);
    }

    // Rama disponible más cercana, por encima de la mano y preferiblemente hacia donde mira
    PuntoGancho BuscarObjetivo()
    {
        PuntoGancho mejor = null;
        float mejorPuntaje = float.MaxValue;
        Vector2 mano = Mano;
        float dir = mov != null && !mov.Mirando ? -1f : 1f;
        foreach (PuntoGancho p in PuntoGancho.Todos)
        {
            if (!p.Disponible) continue;
            Vector2 d = (Vector2)p.transform.position - mano;
            if (d.y < -0.5f || d.magnitude > alcance) continue;
            float puntaje = d.magnitude + (Mathf.Sign(d.x) != dir ? 2f : 0f);
            if (puntaje < mejorPuntaje) { mejorPuntaje = puntaje; mejor = p; }
        }
        return mejor;
    }

    void DibujarCuerda()
    {
        Color color = MascaraDual.LatigoDeFuego ? colorCuerdaFuego : colorCuerda;

        if (cuerda != null)
        {
            cuerda.enabled = Enganchado;
            if (Enganchado)
            {
                cuerda.SetPosition(0, Mano);
                cuerda.SetPosition(1, actual.transform.position);
                cuerda.startColor = cuerda.endColor = color;
            }
        }

        bool mostrar = objetivo != null;
        if (indicador != null)
        {
            indicador.enabled = mostrar;
            if (mostrar)
            {
                indicador.transform.position = objetivo.transform.position;
                float pulso = 1f + Mathf.Sin(Time.time * 8f) * 0.15f;
                indicador.transform.localScale = Vector3.one * 0.9f * pulso;
                indicador.color = new Color(color.r, color.g, color.b, 0.9f);
            }
        }

        // La línea guía solo aparece en el aire, que es cuando X engancha
        if (guia != null)
        {
            guia.enabled = mostrar && mov != null && !mov.EnSuelo;
            if (guia.enabled)
            {
                guia.SetPosition(0, Mano);
                guia.SetPosition(1, objetivo.transform.position);
                guia.startColor = guia.endColor = new Color(color.r, color.g, color.b, 0.3f);
            }
        }
    }

    void Sonar(AudioClip clip)
    {
        if (clip == null) return;
        if (GameManager.Instance != null) GameManager.Instance.ReproducirSonido(clip);
        else AudioSource.PlayClipAtPoint(clip, transform.position, Ajustes.VolumenEfectos);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.85f, 0.2f, 0.4f);
        Gizmos.DrawWireSphere(transform.position, alcance);
    }
}
