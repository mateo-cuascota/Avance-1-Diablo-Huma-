using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Post-procesado (URP Volume) que reacciona al juego. Los valores base se ajustan en el perfil
// "PostProcesado_Nivel" (Assets/Settings); este script solo añade los cambios momentáneos:
//   · Golpe al jugador: viñeta roja y aberración cromática que se desvanecen.
//   · Etapa del amanecer y victoria: el bloom (resplandor) se intensifica.
//   · Cara KILLA: filtro azulado y viñeta más cerrada.
//   · Pelea con el jefe: viñeta morada.
//   · Pausa y Game Over: el mundo pierde el color detrás del menú.
[RequireComponent(typeof(Volume))]
public class EfectosPantalla : MonoBehaviour
{
    [Header("Valores base")]
    public float bloomBase = 0.6f;
    public float vinetaBase = 0.28f;
    public float saturacionBase = 10f;

    [Header("Cara Killa")]
    public float vinetaKilla = 0.42f;
    public Color filtroKilla = new Color(0.82f, 0.86f, 1f);

    [Header("Jefe")]
    public float vinetaJefe = 0.4f;
    public Color colorJefe = new Color(0.22f, 0f, 0.28f);

    [Header("Golpe")]
    public Color colorGolpe = new Color(0.6f, 0f, 0f);

    private Bloom bloom;
    private Vignette vineta;
    private ChromaticAberration aberracion;
    private ColorAdjustments ajustes;

    private float golpe, brillo, noche, jefe, pausa, fiesta;
    private int vidasVistas = -1;
    private int etapaVista;

    void Start()
    {
        VolumeProfile perfil = GetComponent<Volume>().profile;     // copia propia para no cambiar el asset
        perfil.TryGet(out bloom);
        perfil.TryGet(out vineta);
        perfil.TryGet(out aberracion);
        perfil.TryGet(out ajustes);
        if (AmanecerInti.Instance != null) etapaVista = AmanecerInti.Instance.Etapa;
    }

    void Update()
    {
        GameManager gm = GameManager.Instance;
        if (gm == null) return;
        float dt = Time.unscaledDeltaTime;

        // Eventos
        if (vidasVistas >= 0 && gm.Vidas < vidasVistas) golpe = 1f;
        vidasVistas = gm.Vidas;
        if (AmanecerInti.Instance != null && AmanecerInti.Instance.Etapa > etapaVista)
        {
            etapaVista = AmanecerInti.Instance.Etapa;
            brillo = 1f;
        }

        // Estados que se mezclan suavemente
        JefeSupay j = gm.Jefe;
        bool peleando = j != null && j.Activo && !j.Muerto;
        bool celebrando = !gm.Jugando && !gm.Pausado && !gm.Perdido;
        noche = Mathf.MoveTowards(noche, MascaraDual.Actual == Cara.Killa ? 1f : 0f, 3f * dt);
        jefe = Mathf.MoveTowards(jefe, peleando ? 1f : 0f, 1.5f * dt);
        pausa = Mathf.MoveTowards(pausa, gm.Pausado || gm.Perdido ? 1f : 0f, 3f * dt);
        fiesta = Mathf.MoveTowards(fiesta, celebrando ? 1f : 0f, 1f * dt);
        golpe = Mathf.MoveTowards(golpe, 0f, 2.5f * dt);
        brillo = Mathf.MoveTowards(brillo, 0f, 1.2f * dt);

        if (bloom != null)
            bloom.intensity.value = bloomBase + brillo * 1.6f + fiesta * 0.8f;

        if (vineta != null)
        {
            float v = Mathf.Max(vinetaBase, Mathf.Lerp(vinetaBase, vinetaKilla, noche), Mathf.Lerp(vinetaBase, vinetaJefe, jefe));
            vineta.intensity.value = v + golpe * 0.2f;
            Color c = Color.Lerp(Color.black, colorJefe, jefe);
            vineta.color.value = Color.Lerp(c, colorGolpe, golpe);
        }

        if (aberracion != null)
            aberracion.intensity.value = golpe * 0.8f;

        if (ajustes != null)
        {
            ajustes.colorFilter.value = Color.Lerp(Color.white, filtroKilla, noche);
            ajustes.saturation.value = Mathf.Lerp(saturacionBase, -70f, pausa);
        }
    }
}
