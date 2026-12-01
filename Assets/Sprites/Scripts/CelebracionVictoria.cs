using System.Collections;
using UnityEngine;

// Fiesta al entrar al portal: cae confeti con los colores del Inti Raymi y el Diablo Huma salta de alegría.
public class CelebracionVictoria : MonoBehaviour
{
    public Sprite spriteConfeti;
    public int cantidad = 140;

    private Transform[] piezas;
    private Vector2[] velocidades;
    private float[] giros;
    private Camera cam;
    private bool activa;

    private static readonly Color[] colores =
    {
        new Color(1f, 0.82f, 0f), new Color(0.02f, 0.25f, 0.65f), new Color(0.85f, 0.1f, 0.15f),
        new Color(0.2f, 0.7f, 0.3f), new Color(1f, 0.5f, 0.1f), new Color(0.7f, 0.3f, 0.85f)
    };

    public void Iniciar(MovimientoJugador jugador)
    {
        if (activa) return;
        activa = true;
        cam = Camera.main;

        piezas = new Transform[cantidad];
        velocidades = new Vector2[cantidad];
        giros = new float[cantidad];
        for (int i = 0; i < cantidad; i++)
        {
            var go = new GameObject("Confeti");
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = spriteConfeti;
            sr.color = colores[i % colores.Length];
            sr.sortingOrder = 20;
            piezas[i] = go.transform;
            // Empiezan por encima de la pantalla, a distintas alturas, para que caigan como lluvia
            Colocar(i, Random.Range(0f, 9f));
        }

        if (jugador != null) StartCoroutine(Bailar(jugador));
    }

    void Colocar(int i, float sobreElBorde)
    {
        float alto = cam.orthographicSize;
        float ancho = alto * cam.aspect;
        Vector3 c = cam.transform.position;
        piezas[i].position = new Vector3(c.x + Random.Range(-ancho, ancho), c.y + alto + sobreElBorde, 0f);
        velocidades[i] = new Vector2(Random.Range(-0.6f, 0.6f), -Random.Range(2.5f, 5f));
        giros[i] = Random.Range(-360f, 360f);
    }

    void Update()
    {
        if (!activa || cam == null) return;

        float dt = Time.unscaledDeltaTime;
        float piso = cam.transform.position.y - cam.orthographicSize - 1f;
        for (int i = 0; i < piezas.Length; i++)
        {
            Vector3 p = piezas[i].position;
            p.x += (velocidades[i].x + Mathf.Sin(Time.unscaledTime * 3f + i)) * dt;
            p.y += velocidades[i].y * dt;
            piezas[i].position = p;
            piezas[i].Rotate(0f, 0f, giros[i] * dt);
            if (p.y < piso) Colocar(i, Random.Range(0f, 1.5f));
        }
    }

    IEnumerator Bailar(MovimientoJugador jugador)
    {
        while (jugador != null)
        {
            if (jugador.EnSuelo) jugador.Rebotar(0.55f);
            yield return new WaitForSecondsRealtime(0.15f);
        }
    }
}
