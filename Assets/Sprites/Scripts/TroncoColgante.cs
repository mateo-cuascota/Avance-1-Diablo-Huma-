using System.Collections;
using UnityEngine;

// Tronco colgado de una cuerda sobre la arena del Ukuku.
// El látigo normal no corta la cuerda; el látigo de fuego (KILLA) la quema y el tronco cae.
// Si el Ukuku está debajo, le cae encima: le quita vida y lo deja aturdido. Luego vuelve a colgar otro tronco.
public class TroncoColgante : MonoBehaviour, IGolpeable
{
    public JefeUkuku jefe;
    public SpriteRenderer tronco;
    public LineRenderer cuerda;
    public float ySuelo = -2.5f;
    public float tiempoRegreso = 5f;
    public GameObject particulasFuego;
    public GameObject prefabDestello;
    public AudioClip sonidoQuemar;
    public AudioClip sonidoRebote;
    public AudioClip sonidoRomper;

    private bool cayendo;
    private Vector3 posTronco;
    private Collider2D col;
    private float proximoAviso;

    void Awake()
    {
        col = GetComponent<Collider2D>();
        posTronco = tronco.transform.position;
    }

    void Update()
    {
        // La cuerda se balancea un poco
        if (!cayendo && tronco != null)
            tronco.transform.position = posTronco + Vector3.right * Mathf.Sin(Time.time * 1.3f + posTronco.x) * 0.08f;
        if (cuerda != null && cuerda.enabled)
            cuerda.SetPosition(1, tronco.transform.position + Vector3.up * 0.2f);
    }

    public void RecibirLatigazo(Vector2 desde)
    {
        if (cayendo) return;
        GameManager gm = GameManager.Instance;

        if (!MascaraDual.LatigoDeFuego)
        {
            if (gm != null) gm.ReproducirSonido(sonidoRebote);
            StartCoroutine(Columpiar());
            if (gm != null && Time.time > proximoAviso)
            {
                proximoAviso = Time.time + 3f;
                gm.MostrarMensaje("La cuerda es muy fuerte... ¡Quémala con el látigo de fuego (KILLA)!", 2.5f);
            }
            return;
        }
        StartCoroutine(Caer());
    }

    IEnumerator Columpiar()
    {
        for (float t = 0f; t < 0.4f; t += Time.deltaTime)
        {
            tronco.transform.position = posTronco + Vector3.right * Mathf.Sin(t * 40f) * 0.15f * (1f - t / 0.4f);
            yield return null;
        }
    }

    IEnumerator Caer()
    {
        cayendo = true;
        GameManager gm = GameManager.Instance;
        if (gm != null) gm.ReproducirSonido(sonidoQuemar);
        GameManager.Particulas(particulasFuego, tronco.transform.position + Vector3.up * 0.4f);
        Destello.Crear(prefabDestello, tronco.transform.position + Vector3.up * 0.5f, new Color(1f, 0.5f, 0.1f), 12);
        if (cuerda != null) cuerda.enabled = false;
        if (col != null) col.enabled = false;

        // Cae con gravedad; si el Ukuku está debajo, le pega
        float v = 0f;
        Vector3 p = tronco.transform.position;
        while (true)
        {
            v += 30f * Time.deltaTime;
            p.y -= v * Time.deltaTime;
            tronco.transform.position = p;
            tronco.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Sin(p.y) * 6f);

            if (jefe != null && jefe.DebajoDe(p.x) && p.y < ySuelo + 4.2f)
            {
                jefe.GolpeDeTronco();
                break;
            }
            if (p.y <= ySuelo + 0.35f) break;
            yield return null;
        }

        // Se hace astillas
        for (int i = -1; i <= 1; i++)
            Destello.Crear(prefabDestello, tronco.transform.position + Vector3.right * i * 0.9f, new Color(0.5f, 0.35f, 0.2f), 8);
        if (gm != null) gm.ReproducirSonido(sonidoRomper);
        tronco.enabled = false;

        // Después de un rato cuelga otro tronco
        yield return new WaitForSeconds(tiempoRegreso);
        tronco.transform.SetPositionAndRotation(posTronco, Quaternion.identity);
        tronco.enabled = true;
        for (float t = 0f; t < 0.5f; t += Time.deltaTime)
        {
            tronco.color = new Color(1f, 1f, 1f, t / 0.5f);
            yield return null;
        }
        tronco.color = Color.white;
        if (cuerda != null) cuerda.enabled = true;
        if (col != null) col.enabled = true;
        cayendo = false;
    }
}
