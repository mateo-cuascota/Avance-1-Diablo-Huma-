using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;

// Ukuku, el oso guardián del bosque, corrompido por el Supay (Nivel 2).
// Está armado por piezas (torso, cabeza, brazos, piernas y la calavera del Supay) y sus animaciones
// son clips del Animator (Assets/Sprites/Oso/Animaciones): Idle, Correr, Rugido, GolpeSuelo, Aturdido y Liberacion.
// Este script solo decide qué animación toca y pone los efectos (sacudida, polvo, sonido, estrellas, calavera).
// En la Fase 6 lo usará el combate; por ahora la escena PruebaOso permite ver cada animación con las teclas 1 a 6.
public class OsoUkuku : MonoBehaviour
{
    [Header("Partes")]
    public Animator animador;
    public SpriteRenderer calavera;             // la marca del Supay: brilla morada hasta que se libera
    public Light2D luzCalavera;
    public Transform[] estrellasAturdido;       // giran sobre la cabeza mientras está aturdido
    public Transform cabeza;
    public Sprite cabezaLiberada;               // cara tranquila que aparece al romperse la calavera
    public Transform[] manos;                   // de ahí sale el polvo del golpe al suelo
    public Transform[] pies;

    [Header("Efectos")]
    public GameObject prefabDestello;
    public AudioClip sonidoRugido;
    public AudioClip sonidoImpacto;
    public AudioClip sonidoPaso;
    public AudioClip sonidoLiberacion;
    public Color colorSupay = new Color(0.75f, 0.3f, 1f);

    [Header("Prueba (escena PruebaOso)")]
    public bool modoDemostracion;

    public bool Aturdido { get; private set; }
    public bool Liberado { get; private set; }

    private AudioSource fuente;
    private CamaraSeguir camara;
    private float finAturdido;

    void Awake()
    {
        if (animador == null) animador = GetComponent<Animator>();
        fuente = gameObject.AddComponent<AudioSource>();
        foreach (Transform t in estrellasAturdido) t.gameObject.SetActive(false);
    }

    void Start()
    {
        camara = FindAnyObjectByType<CamaraSeguir>();
    }

    // --- Acciones (las usará el combate) ---

    public void Quieto() => Reproducir("Idle");
    public void Correr() => Reproducir("Correr");
    public void Rugir() => Reproducir("Rugido");
    public void GolpearSuelo() => Reproducir("GolpeSuelo");

    public void Aturdir(float segundos)
    {
        if (Liberado) return;
        Aturdido = true;
        finAturdido = Time.time + segundos;
        Reproducir("Aturdido");
        foreach (Transform t in estrellasAturdido) t.gameObject.SetActive(true);
    }

    // Final del combate: la calavera del Supay se rompe y el Ukuku vuelve a ser guardián
    public void Liberar()
    {
        if (Liberado) return;
        Liberado = true;
        Aturdido = false;
        foreach (Transform t in estrellasAturdido) t.gameObject.SetActive(false);
        Reproducir("Liberacion");
        StartCoroutine(RomperCalavera());
    }

    void Reproducir(string estado)
    {
        if (animador != null) animador.CrossFadeInFixedTime(estado, 0.12f);
    }

    void Update()
    {
        // La calavera late en morado mientras el Supay lo controla
        if (!Liberado && calavera != null)
        {
            float pulso = 0.5f + 0.5f * Mathf.Sin(Time.time * 4f);
            calavera.color = Color.Lerp(Color.white, colorSupay, pulso * 0.7f);
            if (luzCalavera != null) luzCalavera.intensity = 0.6f + pulso * 0.9f;
        }

        // Estrellas girando sobre la cabeza
        if (Aturdido)
        {
            for (int i = 0; i < estrellasAturdido.Length; i++)
            {
                float a = Time.time * 4f + i * Mathf.PI * 2f / estrellasAturdido.Length;
                estrellasAturdido[i].localPosition = new Vector3(Mathf.Cos(a) * 0.9f, 1.7f + Mathf.Sin(a) * 0.25f, 0f);
            }
            if (Time.time >= finAturdido)
            {
                Aturdido = false;
                foreach (Transform t in estrellasAturdido) t.gameObject.SetActive(false);
                Quieto();
            }
        }

        if (modoDemostracion) TeclasDemostracion();
    }

    void TeclasDemostracion()
    {
        Keyboard k = Keyboard.current;
        if (k == null) return;
        // Números de arriba del teclado o del teclado numérico
        if (k.digit1Key.wasPressedThisFrame || k.numpad1Key.wasPressedThisFrame) Quieto();
        if (k.digit2Key.wasPressedThisFrame || k.numpad2Key.wasPressedThisFrame) Correr();
        if (k.digit3Key.wasPressedThisFrame || k.numpad3Key.wasPressedThisFrame) Rugir();
        if (k.digit4Key.wasPressedThisFrame || k.numpad4Key.wasPressedThisFrame) GolpearSuelo();
        if (k.digit5Key.wasPressedThisFrame || k.numpad5Key.wasPressedThisFrame) Aturdir(3f);
        if (k.digit6Key.wasPressedThisFrame || k.numpad6Key.wasPressedThisFrame) Liberar();
        if (k.rKey.wasPressedThisFrame) UnityEngine.SceneManagement.SceneManager.LoadScene(gameObject.scene.name);
    }

    void OnGUI()
    {
        if (!modoDemostracion) return;
        // Ayuda grande y legible en la esquina
        var estilo = new GUIStyle(GUI.skin.label) { fontSize = Mathf.Max(16, Screen.height / 34), fontStyle = FontStyle.Bold };
        Color antes = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, 0.6f);
        GUI.DrawTexture(new Rect(10, 10, Screen.width - 20, estilo.fontSize * 2.2f), Texture2D.whiteTexture);
        GUI.color = antes;
        GUI.Label(new Rect(24, 14, Screen.width - 40, estilo.fontSize * 2f),
            "PRUEBA DEL OSO  ·  1 Idle   2 Correr   3 Rugido   4 Golpe   5 Aturdido   6 Liberación   ·   R reiniciar", estilo);
    }

    // --- Eventos de animación (los llaman los clips en el momento exacto) ---

    public void EventoRugido()
    {
        Sonar(sonidoRugido, 1f);
        Sacudir(0.35f, 0.6f);
    }

    public void EventoImpacto()
    {
        Sonar(sonidoImpacto, 1f);
        Sacudir(0.5f, 0.35f);
        foreach (Transform m in manos)
            if (m != null) Destello.Polvo(prefabDestello, m.position, 14);
    }

    public void EventoPaso()
    {
        // Cuanto más cerca está del Diablo Huma, más fuerte se sienten sus pisadas
        float cerca = 1f;
        if (GameManager.Instance != null && GameManager.Instance.Jugador != null)
            cerca = 1f - Mathf.Clamp01(Mathf.Abs(GameManager.Instance.Jugador.transform.position.x - transform.position.x) / 14f);
        Sonar(sonidoPaso, 0.25f + 0.35f * cerca);
        Sacudir(0.04f + 0.14f * cerca, 0.12f);
    }

    void Sacudir(float fuerza, float duracion)
    {
        if (camara != null) camara.Sacudir(fuerza, duracion);
    }

    void Sonar(AudioClip clip, float volumen)
    {
        if (clip != null) fuente.PlayOneShot(clip, volumen * Ajustes.VolumenEfectos);
    }

    IEnumerator RomperCalavera()
    {
        // Tiembla, destella y se rompe; la luz pasa de morada a dorada
        if (calavera != null)
        {
            Vector3 inicio = calavera.transform.localPosition;
            for (float t = 0f; t < 0.6f; t += Time.deltaTime)
            {
                calavera.transform.localPosition = inicio + (Vector3)Random.insideUnitCircle * 0.04f;
                calavera.color = Color.Lerp(colorSupay, Color.white, t / 0.6f);
                yield return null;
            }
            calavera.transform.localPosition = inicio;
            Destello.Crear(prefabDestello, calavera.bounds.center, colorSupay, 20);
            Destello.Crear(prefabDestello, calavera.bounds.center, Color.white, 12);
            calavera.gameObject.SetActive(false);
        }
        if (cabeza != null && cabezaLiberada != null)
        {
            var sr = cabeza.GetComponent<SpriteRenderer>();
            if (sr != null) sr.sprite = cabezaLiberada;
        }
        Sonar(sonidoLiberacion, 1f);
        Sacudir(0.25f, 0.3f);

        if (luzCalavera != null)
        {
            luzCalavera.color = new Color(1f, 0.85f, 0.4f);
            for (float t = 0f; t < 1f; t += Time.deltaTime)
            {
                luzCalavera.intensity = Mathf.Lerp(2.5f, 0.8f, t);
                yield return null;
            }
        }
    }
}
