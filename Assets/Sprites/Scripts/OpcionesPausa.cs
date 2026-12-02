using UnityEngine;

// Opciones dentro de la pausa (botón "Opciones" o tecla O). Usa el mismo panel del menú principal.
public class OpcionesPausa : MonoBehaviour
{
    public static OpcionesPausa Instance { get; private set; }
    public bool Abierta { get; private set; }
    public int CuadroCierre { get; private set; } = -1;     // para que el ESC que cierra no quite también la pausa

    private PanelAjustes panel;

    void Awake()
    {
        Instance = this;
        panel = new PanelAjustes(false, "  ·  se aplica al reiniciar el nivel", null);
    }

    public void Abrir()
    {
        panel.Abrir();
        Abierta = true;
    }

    public void Cerrar()
    {
        Abierta = false;
        CuadroCierre = Time.frameCount;
        Ajustes.Guardar();
    }

    void Update()
    {
        if (!Abierta) return;
        GameManager gm = GameManager.Instance;
        if (gm == null || !gm.Pausado) { Abierta = false; return; }
        if (panel.Teclas()) Cerrar();
    }

    void OnGUI()
    {
        if (!Abierta) return;
        GUI.depth = -100;
        if (panel.Dibujar(Screen.width, Screen.height)) Cerrar();
    }
}
