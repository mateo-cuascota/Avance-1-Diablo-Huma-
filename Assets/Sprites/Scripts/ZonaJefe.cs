using System.Collections;
using UnityEngine;

// Detector de la arena del jefe: cuando el jugador entra, se cierran los muros y empieza la entrada del jefe:
// la cámara se acerca, aparece su nombre en grande y ruge. Al vencerlo todo se vuelve a abrir.
[RequireComponent(typeof(Collider2D))]
public class ZonaJefe : MonoBehaviour
{
    public JefeSupay jefe;
    public GameObject[] muros;
    public float camaraX = 70.5f;
    public float camaraY = 1.5f;

    [Header("Entrada del jefe")]
    public float tamanoAcercamiento = 3.4f;
    public float duracionEntrada = 2.4f;

    private bool iniciado;
    private bool terminado;
    private CamaraSeguir camara;

    void Start()
    {
        camara = FindAnyObjectByType<CamaraSeguir>();
        foreach (GameObject m in muros) if (m != null) m.SetActive(false);
    }

    void OnTriggerEnter2D(Collider2D otro)
    {
        if (iniciado || jefe == null || !otro.CompareTag("Player")) return;

        iniciado = true;
        StartCoroutine(EntradaDelJefe(otro.GetComponent<MovimientoJugador>()));
    }

    IEnumerator EntradaDelJefe(MovimientoJugador jugador)
    {
        GameManager gm = GameManager.Instance;
        if (jugador != null)
        {
            jugador.BloquearControl(duracionEntrada + 1f);
            jugador.Detener();
        }

        // 1. La arena se cierra: los muros suben desde el suelo y la tierra tiembla
        foreach (GameObject m in muros) if (m != null) m.SetActive(true);
        if (camara != null)
        {
            camara.FijarZona(camaraX, camaraY);
            camara.Sacudir(0.15f, 0.8f);
        }
        yield return new WaitForSecondsRealtime(1f);

        // 2. Primer plano del jefe: ruge y aparece su nombre
        if (camara != null) camara.Enfocar(jefe.transform.position, tamanoAcercamiento);
        if (gm != null && gm.hud != null) gm.hud.MostrarNombreJefe(jefe.nombre, duracionEntrada);
        yield return new WaitForSecondsRealtime(0.5f);
        jefe.Activar();     // ruge y empieza su ciclo de ataques

        // 3. La cámara vuelve a mostrar toda la arena; recién ahí se recuperan las vidas (sin mensajes encimados)
        yield return new WaitForSecondsRealtime(duracionEntrada - 0.5f);
        if (camara != null) camara.SoltarEnfoque();
        if (gm != null) gm.IniciarJefe(jefe);
    }

    void Update()
    {
        if (!iniciado || terminado) return;
        if (jefe != null && !jefe.Muerto) return;

        terminado = true;
        foreach (GameObject m in muros) if (m != null) m.SetActive(false);
        if (camara != null) camara.LiberarZona();
    }
}
