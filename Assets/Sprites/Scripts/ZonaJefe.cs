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
        foreach (GameObject m in muros) if (m != null) m.SetActive(true);
        StartCoroutine(EntradaDelJefe(otro.GetComponent<MovimientoJugador>()));
    }

    IEnumerator EntradaDelJefe(MovimientoJugador jugador)
    {
        GameManager gm = GameManager.Instance;

        if (jugador != null) jugador.BloquearControl(duracionEntrada);
        if (camara != null)
        {
            camara.FijarZona(camaraX, camaraY);
            camara.Enfocar(jefe.transform.position, tamanoAcercamiento);
        }
        if (gm != null)
        {
            gm.IniciarJefe(jefe);
            if (gm.hud != null) gm.hud.MostrarNombreJefe(jefe.nombre, duracionEntrada);
        }

        yield return new WaitForSeconds(0.5f);
        jefe.Activar();     // ruge y empieza su ciclo de ataques

        yield return new WaitForSeconds(duracionEntrada - 0.5f);
        if (camara != null) camara.SoltarEnfoque();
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
