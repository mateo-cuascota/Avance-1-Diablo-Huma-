using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// Movimiento del Diablo Huma con técnicas de plataformas para que se sienta fluido:
// aceleración, salto variable, coyote time, jump buffer, caída rápida y doble salto (pluma de cóndor).
// También maneja el latigazo (tecla X) que daña todo lo que implemente IGolpeable.
public class MovimientoJugador : MonoBehaviour
{
    [Header("Caminar")]
    public float velocidad = 6.5f;
    public float aceleracion = 60f;
    public float frenado = 70f;
    public float aceleracionAire = 35f;

    [Header("Salto")]
    public float fuerzaSalto = 12f;
    public float multiplicadorCaida = 1.6f;    // cae más rápido de lo que sube
    public float cortarSalto = 0.5f;           // al soltar el botón se corta el salto
    public float velocidadMaxCaida = 18f;
    public float tiempoCoyote = 0.1f;          // aún puede saltar justo después de dejar el borde
    public float tiempoBuffer = 0.12f;         // recuerda el salto si se presiona un poco antes de aterrizar

    [Header("Efectos")]
    public AudioClip sonidoSalto;
    public AudioClip sonidoAterrizar;
    public GameObject prefabPolvo;
    public ParticleSystem polvoCorrer;         // estela de polvo en los pies al correr (Fase 1)
    public GameObject particulasFuego;         // brasas del látigo de fuego (Fase 1)

    [Header("Squash & stretch")]
    public float estirarSalto = 0.18f;         // se estira al saltar
    public float aplastarMax = 0.28f;          // se aplasta al caer, según la altura
    public float recuperacion = 10f;

    [Header("Latigazo (tecla X)")]
    public AudioClip sonidoLatigo;
    public Vector2 tamanoGolpe = new Vector2(2.6f, 2.4f);
    public float retrasoGolpe = 0.08f;         // espera a que el látigo se extienda en la animación
    public float enfriamientoLatigo = 0.4f;
    public AudioClip sonidoLatigoFuego;

    public bool Mirando { get; private set; } = true;   // true = derecha
    public bool EnSuelo => enSuelo;
    public bool TieneDobleSalto => Time.time < finDobleSalto;
    public float TiempoDobleSalto => Mathf.Max(0f, finDobleSalto - Time.time);

    private Rigidbody2D rb;
    private Collider2D col;
    private MascaraDual mascara;
    private LatigoGancho gancho;               // Fase 4: látigo gancho (solo si el jugador lo tiene)
    private bool latigoLargo;
    private float finCinematica;
    private Transform partesVisuales;
    private Animator[] animaciones;
    private bool[] animTieneVelocidad, animTieneEnAire, animTieneAtacar;

    private float movimiento;
    private bool enSuelo;
    private float ultimoSuelo = -10f;
    private float ultimoSalto = -10f;
    private bool soltoSalto;
    private bool saltosExtraUsados;
    private float finDobleSalto;
    private float bloqueoControl;
    private float proximoLatigo;
    private float golpePendiente = -1f;
    private bool estabaEnSuelo = true;
    private float caidaMaxima;

    private readonly List<Collider2D> resultados = new List<Collider2D>();

    // Squash & stretch: se deforman solo las partes visuales, nunca el collider
    private Vector3 escalaVisual = Vector3.one;
    private Vector3 posicionVisual;
    private float alturaPies;
    private Vector2 deformacion = Vector2.one;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<Collider2D>();
        mascara = GetComponent<MascaraDual>();
        gancho = GetComponent<LatigoGancho>();
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;   // evita temblores con la cámara
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        // Las partes del cuerpo se voltean para mirar hacia donde camina
        partesVisuales = transform.Find("Partes_DiabloHuma");
        if (partesVisuales != null)
        {
            Vector3 e = partesVisuales.localScale;
            escalaVisual = new Vector3(Mathf.Abs(e.x), e.y, e.z);
            posicionVisual = partesVisuales.localPosition;
            // Distancia (en el espacio del jugador) de las partes a los pies, para aplastar sin despegarse del suelo
            alturaPies = transform.InverseTransformPoint(new Vector3(0f, col.bounds.min.y, 0f)).y - posicionVisual.y;
        }

        // Se revisa una sola vez qué parámetros tiene cada Animator (antes se hacía en cada frame)
        animaciones = GetComponentsInChildren<Animator>();
        animTieneVelocidad = new bool[animaciones.Length];
        animTieneEnAire = new bool[animaciones.Length];
        animTieneAtacar = new bool[animaciones.Length];
        for (int i = 0; i < animaciones.Length; i++)
        {
            foreach (AnimatorControllerParameter p in animaciones[i].parameters)
            {
                if (p.name == "Velocidad" && p.type == AnimatorControllerParameterType.Float) animTieneVelocidad[i] = true;
                if (p.name == "EnAire" && p.type == AnimatorControllerParameterType.Bool) animTieneEnAire[i] = true;
                if (p.name == "Atacar" && p.type == AnimatorControllerParameterType.Trigger) animTieneAtacar[i] = true;
            }
        }
    }

    void Update()
    {
        if (Time.timeScale == 0f) return;

        movimiento = 0f;
        bool atacar = false;
        Keyboard k = Keyboard.current;

        // Sin control durante la entrada del jefe y la celebración final
        bool sinControl = Time.unscaledTime < finCinematica ||
                          (GameManager.Instance != null && !GameManager.Instance.Jugando);

        if (k != null && !sinControl)
        {
            if (k.aKey.isPressed || k.leftArrowKey.isPressed) movimiento -= 1f;
            if (k.dKey.isPressed || k.rightArrowKey.isPressed) movimiento += 1f;

            if (k.spaceKey.wasPressedThisFrame || k.wKey.wasPressedThisFrame || k.upArrowKey.wasPressedThisFrame)
                ultimoSalto = Time.time;

            if (k.spaceKey.wasReleasedThisFrame || k.wKey.wasReleasedThisFrame || k.upArrowKey.wasReleasedThisFrame)
                soltoSalto = true;

            // X en el aire cerca de una rama: se engancha en vez de dar un latigazo
            if (k.xKey.wasPressedThisFrame)
            {
                if (gancho != null && gancho.IntentarEnganchar()) proximoLatigo = Time.time + enfriamientoLatigo;
                else if (Time.time >= proximoLatigo) atacar = true;
            }
        }

        if (bloqueoControl > 0f)
        {
            bloqueoControl -= Time.deltaTime;
            movimiento = 0f;
        }

        if (movimiento != 0f) Mirando = movimiento > 0f;
        if (gancho != null && gancho.Enganchado && Mathf.Abs(rb.linearVelocity.x) > 0.5f) Mirando = rb.linearVelocity.x > 0f;
        if (partesVisuales != null)
        {
            // Vuelve poco a poco a su forma normal después de estirarse o aplastarse
            deformacion = Vector2.Lerp(deformacion, Vector2.one, recuperacion * Time.deltaTime);
            partesVisuales.localScale = new Vector3(escalaVisual.x * deformacion.x * (Mirando ? 1f : -1f),
                                                    escalaVisual.y * deformacion.y, escalaVisual.z);
            partesVisuales.localPosition = posicionVisual + Vector3.up * alturaPies * (1f - deformacion.y);
        }

        // Polvo en los pies mientras corre por el suelo
        if (polvoCorrer != null)
        {
            ParticleSystem.EmissionModule em = polvoCorrer.emission;
            em.rateOverTime = enSuelo && Mathf.Abs(rb.linearVelocity.x) > 3f ? 16f : 0f;
        }

        if (atacar)
        {
            proximoLatigo = Time.time + enfriamientoLatigo;
            golpePendiente = Time.time + retrasoGolpe;
            if (GameManager.Instance != null) GameManager.Instance.ReproducirSonido(sonidoLatigo);
        }

        if (golpePendiente > 0f && Time.time >= golpePendiente)
        {
            golpePendiente = -1f;
            AplicarLatigazo();
        }

        for (int i = 0; i < animaciones.Length; i++)
        {
            Animator anim = animaciones[i];
            if (anim == null) continue;
            if (animTieneVelocidad[i]) anim.SetFloat("Velocidad", Mathf.Abs(rb.linearVelocity.x) / velocidad);
            if (animTieneEnAire[i]) anim.SetBool("EnAire", !enSuelo);
            if (animTieneAtacar[i] && atacar) anim.SetTrigger("Atacar");
        }
    }

    void FixedUpdate()
    {
        RevisarSuelo();

        // Colgado del látigo: la física de la cuerda manda; las flechas solo impulsan el balanceo
        if (gancho != null && gancho.Enganchado)
        {
            gancho.Balancear(movimiento);
            ultimoSalto = -10f;
            return;
        }

        // Movimiento horizontal con aceleración y frenado
        Vector2 v = rb.linearVelocity;
        if (bloqueoControl <= 0f)
        {
            float objetivo = movimiento * velocidad * MultVelocidad;
            float acel = !enSuelo ? aceleracionAire : (Mathf.Abs(objetivo) > 0.01f ? aceleracion : frenado);
            v.x = Mathf.MoveTowards(v.x, objetivo, acel * Time.fixedDeltaTime);
        }

        // Salto (con coyote time y jump buffer)
        bool pidioSalto = Time.time - ultimoSalto <= tiempoBuffer;
        bool puedeSaltar = Time.time - ultimoSuelo <= tiempoCoyote;
        if (pidioSalto && puedeSaltar)
        {
            v.y = fuerzaSalto * MultSalto;
            ultimoSalto = -10f;
            ultimoSuelo = -10f;
            soltoSalto = false;
            EfectoSalto();
        }
        else if (pidioSalto && !enSuelo && TieneDobleSalto && !saltosExtraUsados)
        {
            v.y = fuerzaSalto * MultSalto * 0.9f;
            saltosExtraUsados = true;
            ultimoSalto = -10f;
            soltoSalto = false;
            EfectoSalto();
        }

        // Salto variable: si suelta el botón mientras sube, el salto se corta
        if (soltoSalto)
        {
            if (v.y > 0f) v.y *= cortarSalto;
            soltoSalto = false;
        }

        // Caída más rápida para que el salto no se sienta "flotante"
        if (v.y < 0f)
        {
            v.y += Physics2D.gravity.y * rb.gravityScale * (multiplicadorCaida - 1f) * Time.fixedDeltaTime;
            v.y = Mathf.Max(v.y, -velocidadMaxCaida);
        }

        rb.linearVelocity = v;
    }

    // Detecta el suelo con una caja delgada bajo los pies (ignora triggers y al propio jugador)
    void RevisarSuelo()
    {
        Bounds b = col.bounds;
        Vector2 centro = new Vector2(b.center.x, b.min.y);
        Vector2 tamano = new Vector2(b.size.x * 0.8f, 0.12f);

        enSuelo = false;
        if (rb.linearVelocity.y <= 0.01f)
        {
            ContactFilter2D filtro = new ContactFilter2D { useTriggers = false };
            Physics2D.OverlapBox(centro, tamano, 0f, filtro, resultados);
            foreach (Collider2D c in resultados)
            {
                if (c.attachedRigidbody == rb) continue;
                enSuelo = true;
                break;
            }
        }

        if (enSuelo)
        {
            ultimoSuelo = Time.time;
            saltosExtraUsados = false;
        }

        // Aterrizaje: si venía cayendo rápido levanta polvo
        if (!enSuelo) caidaMaxima = Mathf.Min(caidaMaxima, rb.linearVelocity.y);
        if (enSuelo && !estabaEnSuelo)
        {
            // Aterrizaje: se aplasta más cuanto más fuerte cae
            float a = aplastarMax * Mathf.Clamp01(-caidaMaxima / velocidadMaxCaida);
            if (a > 0.04f) deformacion = new Vector2(1f + a, 1f - a);
            if (caidaMaxima < -6f)
            {
                Destello.Polvo(prefabPolvo, Pies(), 9);
                if (GameManager.Instance != null) GameManager.Instance.ReproducirSonido(sonidoAterrizar);
            }
            caidaMaxima = 0f;
        }
        estabaEnSuelo = enSuelo;
    }

    Vector3 Pies()
    {
        return new Vector3(col.bounds.center.x, col.bounds.min.y + 0.1f, 0f);
    }

    void EfectoSalto()
    {
        deformacion = new Vector2(1f - estirarSalto * 0.6f, 1f + estirarSalto);
        Destello.Polvo(prefabPolvo, Pies(), 6);
        if (GameManager.Instance != null) GameManager.Instance.ReproducirSonido(sonidoSalto);
    }

    Vector2 CentroGolpe()
    {
        Bounds b = col.bounds;
        float dir = Mirando ? 1f : -1f;
        return new Vector2(b.center.x + dir * (b.extents.x * 0.5f + tamanoGolpe.x * 0.5f), b.center.y);
    }

    // Poderes de la cara Killa (más velocidad y salto)
    float MultVelocidad => mascara != null ? mascara.MultVelocidad : 1f;
    float MultSalto => mascara != null ? mascara.MultSalto : 1f;

    void AplicarLatigazo()
    {
        // Chispas doradas en la punta para que se note el látigo largo
        if (latigoLargo)
        {
            float punta = (Mirando ? 1f : -1f) * tamanoGolpe.x * 0.5f;
            Destello.Crear(prefabPolvo, CentroGolpe() + Vector2.right * punta, new Color(1f, 0.85f, 0.3f), 8);
        }

        // Látigo de fuego: llamarada en el área del golpe
        if (MascaraDual.LatigoDeFuego)
        {
            Destello d = Destello.Crear(prefabPolvo, CentroGolpe(), new Color(1f, 0.5f, 0.1f), 16);
            if (d != null) { d.velocidad = 3f; d.tamano = 0.5f; }
            Destello.Crear(prefabPolvo, CentroGolpe(), new Color(1f, 0.85f, 0.3f), 8);
            GameManager.Particulas(particulasFuego, CentroGolpe());
            if (GameManager.Instance != null) GameManager.Instance.ReproducirSonido(sonidoLatigoFuego);
        }

        ContactFilter2D filtro = new ContactFilter2D { useTriggers = true };
        Physics2D.OverlapBox(CentroGolpe(), tamanoGolpe, 0f, filtro, resultados);
        HashSet<IGolpeable> golpeados = new HashSet<IGolpeable>();
        foreach (Collider2D c in resultados)
        {
            IGolpeable g = c.GetComponentInParent<IGolpeable>();
            if (g != null && golpeados.Add(g))
                g.RecibirLatigazo(transform.position);
        }
    }

    // --- Lo llaman otros scripts ---

    public void Rebotar(float fuerza = 0.8f)
    {
        rb.linearVelocity = new Vector2(rb.linearVelocity.x, fuerzaSalto * fuerza);
        saltosExtraUsados = false;
    }

    public void Empujar(Vector2 desde)
    {
        float dir = transform.position.x >= desde.x ? 1f : -1f;
        rb.linearVelocity = new Vector2(dir * 7f, 7f);
        bloqueoControl = 0.3f;
    }

    // Recompensa del amanecer (9 Inti): el latigazo alcanza más lejos
    public void AlargarLatigo()
    {
        if (latigoLargo) return;
        latigoLargo = true;
        tamanoGolpe.x *= 1.5f;
    }

    // Al soltarse del gancho se puede volver a usar el doble salto
    public void RecuperarSaltoExtra()
    {
        saltosExtraUsados = false;
    }

    public void BloquearControl(float segundos)
    {
        finCinematica = Time.unscaledTime + segundos;
    }

    public void ActivarDobleSalto(float segundos)
    {
        finDobleSalto = Time.time + segundos;
        saltosExtraUsados = false;
    }

    public void Detener()
    {
        rb.linearVelocity = Vector2.zero;
        bloqueoControl = 0.15f;
    }

    // Dibuja en la vista Scene el área del latigazo y del detector de suelo (depuración)
    void OnDrawGizmosSelected()
    {
        Collider2D c = col != null ? col : GetComponent<Collider2D>();
        if (c == null) return;
        Gizmos.color = new Color(1f, 0.3f, 0.2f, 0.5f);
        Gizmos.DrawWireCube(Application.isPlaying ? (Vector3)CentroGolpe()
                            : c.bounds.center + Vector3.right * (c.bounds.extents.x * 0.5f + tamanoGolpe.x * 0.5f), tamanoGolpe);
        Gizmos.color = Color.green;
        Gizmos.DrawWireCube(new Vector3(c.bounds.center.x, c.bounds.min.y), new Vector3(c.bounds.size.x * 0.8f, 0.12f));
    }
}
