using System.Collections;
using UnityEngine;

// Barrera de lianas que tapa el camino. El látigo normal (cara INTI) no la corta:
// solo el látigo de fuego (cara KILLA) la quema. Esconde caminos secretos con Inti.
public class BarreraLianas : MonoBehaviour, IGolpeable
{
    public SpriteRenderer lianas;
    public GameObject prefabDestello;
    public GameObject particulasFuego;
    public AudioClip sonidoQuemar;
    public AudioClip sonidoRebote;
    public string mensajeSinFuego = "Las lianas son muy duras... ¡Quémalas con el látigo de fuego (C → KILLA)!";

    private bool quemando;

    public void RecibirLatigazo(Vector2 desde)
    {
        if (quemando) return;

        if (!MascaraDual.LatigoDeFuego)
        {
            Sonar(sonidoRebote);
            StartCoroutine(Sacudir());
            Mensaje(mensajeSinFuego);
            return;
        }
        StartCoroutine(Quemar());
    }

    IEnumerator Sacudir()
    {
        if (lianas == null) yield break;
        Vector3 inicio = lianas.transform.localPosition;
        for (float t = 0f; t < 0.3f; t += Time.deltaTime)
        {
            lianas.transform.localPosition = inicio + Vector3.right * Mathf.Sin(t * 70f) * 0.06f;
            yield return null;
        }
        lianas.transform.localPosition = inicio;
    }

    IEnumerator Quemar()
    {
        quemando = true;
        foreach (Collider2D c in GetComponentsInChildren<Collider2D>()) c.enabled = false;
        Sonar(sonidoQuemar);

        Bounds b = lianas != null ? lianas.bounds : new Bounds(transform.position, Vector3.one * 2f);
        for (int i = 0; i < 5; i++)
        {
            Vector3 p = new Vector3(b.center.x + Random.Range(-0.3f, 0.3f), Mathf.Lerp(b.min.y, b.max.y, i / 4f), 0f);
            GameManager.Particulas(particulasFuego, p);
            Destello.Crear(prefabDestello, p, new Color(1f, 0.5f, 0.1f), 10);
        }

        // Se pone negra, se encoge y desaparece
        if (lianas != null)
        {
            Color inicio = lianas.color;
            Vector3 escala = lianas.transform.localScale;
            for (float t = 0f; t < 0.9f; t += Time.deltaTime)
            {
                float p = t / 0.9f;
                Color c = Color.Lerp(inicio, new Color(0.15f, 0.08f, 0.05f), Mathf.Min(1f, p * 2f));
                c.a = 1f - p * p;
                lianas.color = c;
                lianas.transform.localScale = new Vector3(escala.x, escala.y * (1f - p * 0.4f), escala.z);
                yield return null;
            }
        }
        Destroy(gameObject);
    }

    void Mensaje(string texto)
    {
        if (GameManager.Instance != null) GameManager.Instance.MostrarMensaje(texto);
        else if (PracticaGancho.Instance != null) PracticaGancho.Instance.Aviso(texto);
    }

    void Sonar(AudioClip clip)
    {
        if (clip == null) return;
        if (GameManager.Instance != null) GameManager.Instance.ReproducirSonido(clip);
        else AudioSource.PlayClipAtPoint(clip, transform.position, Ajustes.VolumenEfectos);
    }
}
