using UnityEngine;
using UnityEngine.Rendering.Universal;

// Iluminación 2D del nivel (URP 2D Lights). Todas las luces son objetos de la escena que se pueden
// ajustar en el Inspector; este script solo las anima según lo que pasa en el juego:
//   · El mundo gris tiene una luz fría y apagada; con cada etapa del Amanecer del Inti se vuelve cálida.
//   · En la cara KILLA cae la noche de verdad: todo se oscurece y solo el Diablo Huma lleva luz.
//   · El látigo de fuego ilumina alrededor y aparecen luciérnagas.
//   · Al subir de etapa hay un destello dorado; al recibir un golpe, uno rojo.
public class IluminacionNivel : MonoBehaviour
{
    [Header("Luz global")]
    public Light2D luzGlobal;
    public Color colorGris = new Color(0.84f, 0.87f, 0.96f);
    public float intensidadGris = 0.82f;
    public Color colorAmanecer = new Color(1f, 0.95f, 0.85f);
    public float intensidadAmanecer = 1.05f;
    public Color colorKilla = new Color(0.55f, 0.6f, 1f);
    public float intensidadKilla = 0.6f;

    [Header("Luces del Diablo Huma")]
    public Light2D luzJugador;
    public float luzJugadorInti = 0.2f;
    public float luzJugadorKilla = 1.15f;
    public Light2D luzLatigo;
    public float luzLatigoIntensidad = 1.4f;

    [Header("Ambiente")]
    public ParticleSystem polen;            // motas doradas: hay más cuanto más ha amanecido
    public float polenMaximo = 14f;
    public ParticleSystem luciernagas;      // solo de noche (cara Killa)
    public float luciernagasNoche = 9f;

    [Header("Destellos")]
    public Color colorEtapa = new Color(1f, 0.85f, 0.4f);
    public Color colorGolpe = new Color(1f, 0.3f, 0.25f);

    private Color colorActual;
    private float intensidadActual;
    private float destello;
    private Color colorDestello;
    private int etapaVista;
    private int vidasVistas = -1;

    void Start()
    {
        if (luzGlobal != null)
        {
            colorActual = luzGlobal.color;
            intensidadActual = luzGlobal.intensity;
        }
        if (AmanecerInti.Instance != null) etapaVista = AmanecerInti.Instance.Etapa;
    }

    // Otros scripts pueden pedir un destello de color (por ejemplo, el jefe al morir)
    public void Destellar(Color color, float fuerza)
    {
        colorDestello = color;
        destello = Mathf.Max(destello, fuerza);
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        float amanecer = AmanecerInti.Instance != null ? AmanecerInti.Instance.Etapa / 5f : 1f;
        bool noche = MascaraDual.Actual == Cara.Killa;

        RevisarEventos();

        // Luz global: gris → cálida con el amanecer; azul y oscura de noche
        Color objetivo = noche ? colorKilla : Color.Lerp(colorGris, colorAmanecer, amanecer);
        float intensidad = noche ? intensidadKilla : Mathf.Lerp(intensidadGris, intensidadAmanecer, amanecer);
        colorActual = Color.Lerp(colorActual, objetivo, 3f * dt);
        intensidadActual = Mathf.Lerp(intensidadActual, intensidad, 3f * dt);
        destello = Mathf.MoveTowards(destello, 0f, 1.6f * dt);

        if (luzGlobal != null)
        {
            luzGlobal.color = Color.Lerp(colorActual, colorDestello, destello * 0.6f);
            luzGlobal.intensity = intensidadActual + destello * 0.5f;
        }

        // El Diablo Huma lleva su propia luz, que de noche es la que deja ver el camino
        if (luzJugador != null)
            luzJugador.intensity = Mathf.Lerp(luzJugador.intensity, noche ? luzJugadorKilla : luzJugadorInti, 4f * dt);

        // El látigo de fuego ilumina y titila como una llama
        if (luzLatigo != null)
        {
            float llama = MascaraDual.LatigoDeFuego
                ? luzLatigoIntensidad * (0.8f + 0.4f * Mathf.PerlinNoise(Time.time * 8f, 0.3f))
                : 0f;
            luzLatigo.intensity = Mathf.Lerp(luzLatigo.intensity, llama, 10f * dt);
        }

        Emitir(polen, polenMaximo * amanecer * (noche ? 0.3f : 1f));
        Emitir(luciernagas, noche ? luciernagasNoche : 0f);
    }

    // Detecta una etapa nueva del amanecer o una vida perdida sin tener que modificar otros scripts
    void RevisarEventos()
    {
        if (AmanecerInti.Instance != null && AmanecerInti.Instance.Etapa > etapaVista)
        {
            etapaVista = AmanecerInti.Instance.Etapa;
            Destellar(colorEtapa, 1f);
        }

        GameManager gm = GameManager.Instance;
        if (gm == null) return;
        if (vidasVistas >= 0 && gm.Vidas < vidasVistas) Destellar(colorGolpe, 0.8f);
        vidasVistas = gm.Vidas;
    }

    static void Emitir(ParticleSystem ps, float cantidad)
    {
        if (ps == null) return;
        ParticleSystem.EmissionModule em = ps.emission;
        em.rateOverTime = cantidad;
        if (cantidad > 0f && !ps.isPlaying) ps.Play();
    }
}
