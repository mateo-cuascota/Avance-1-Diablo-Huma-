using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Mapa de los Andes: pantalla para elegir nivel.
//   · El Diablo Huma camina por un sendero entre los niveles (← → o clic en un nivel).
//   · Cada nivel muestra sus estrellas, el mejor tiempo y si está completado, bloqueado o en construcción.
//   · Al completar un nivel por primera vez, el sendero se ilumina punto por punto y el candado del siguiente se rompe.
// Todos los objetos (nodos, sendero, candados, textos) son de la escena "Mapa" y se pueden mover en el editor.
public class MapaAndes : MonoBehaviour
{
    [System.Serializable]
    public class Nodo
    {
        public string nombre;
        [TextArea(2, 3)] public string descripcion;
        public SpriteRenderer icono;        // sol, bosque...
        public GameObject candado;          // visible mientras el nivel está bloqueado
        public int indiceRuta;              // posición del nodo dentro de la ruta
    }

    [Header("Mapa")]
    public Nodo[] nodos;
    public Transform[] ruta;                // puntos del sendero en orden (los nodos también están aquí)
    public Transform marcador;              // el Diablo Huma
    public float velocidadMarcador = 7f;    // puntos de la ruta por segundo
    public Color senderoApagado = new Color(0.3f, 0.28f, 0.33f, 0.8f);
    public Color senderoEncendido = new Color(1f, 0.82f, 0.3f);

    [Header("Interfaz")]
    public Text textoNombre;
    public Text textoDescripcion;
    public Text textoEstado;
    public Text textoTiempo;
    public Text textoTotal;
    public Text textoAviso;
    public Image[] estrellas;
    public Sprite estrellaGanada;
    public Sprite estrellaVacia;

    [Header("Sonido")]
    public AudioClip musica;
    public AudioClip sonidoMover;
    public AudioClip sonidoBloqueado;
    public AudioClip sonidoDesbloqueo;
    public AudioClip sonidoElegir;
    public GameObject prefabDestello;

    [Header("Escenas")]
    public string escenaMenu = "MenuPrincipal";
    public string escenaHistoria = "Historia";

    private int seleccion;
    private float posRuta;
    private bool animando;
    private bool cargando;
    private float finAviso;
    private int ocultar;                    // nivel que se ve bloqueado hasta que termine su animación
    private AudioSource fuente;
    private AudioSource fuenteMusica;
    private Vector3 escalaMarcador;
    private Vector3[] baseIconos;

    void Start()
    {
        Time.timeScale = 1f;
        fuente = gameObject.AddComponent<AudioSource>();
        if (musica != null)
        {
            fuenteMusica = gameObject.AddComponent<AudioSource>();
            fuenteMusica.clip = musica;
            fuenteMusica.loop = true;
            fuenteMusica.volume = 0.35f * Ajustes.VolumenMusica;
            fuenteMusica.Play();
        }

        baseIconos = new Vector3[nodos.Length];
        for (int i = 0; i < nodos.Length; i++)
            if (nodos[i].icono != null) baseIconos[i] = nodos[i].icono.transform.localPosition;

        seleccion = Mathf.Clamp(Progreso.UltimoNivel - 1, 0, nodos.Length - 1);
        if (!Progreso.Desbloqueado(seleccion + 1)) seleccion = 0;
        posRuta = nodos[seleccion].indiceRuta;
        escalaMarcador = marcador.localScale;
        ColocarMarcador(false);

        int nuevo = Progreso.NuevoDesbloqueo;
        if (nuevo >= 2 && nuevo <= nodos.Length)
        {
            ocultar = nuevo;
            StartCoroutine(Desbloquear(nuevo));
        }
        PintarMapa();
    }

    void Update()
    {
        AnimarNodos();

        // El Diablo Huma camina por el sendero hasta el nivel elegido
        float objetivo = nodos[seleccion].indiceRuta;
        bool caminando = !Mathf.Approximately(posRuta, objetivo);
        float antes = posRuta;
        posRuta = Mathf.MoveTowards(posRuta, objetivo, velocidadMarcador * Time.deltaTime);
        if (caminando)
        {
            Vector3 e = escalaMarcador;
            e.x = Mathf.Abs(e.x) * (posRuta >= antes ? 1f : -1f);
            marcador.localScale = e;
        }
        ColocarMarcador(caminando);

        ActualizarInterfaz();
        if (cargando || animando) return;

        Keyboard k = Keyboard.current;
        if (k != null)
        {
            if (k.rightArrowKey.wasPressedThisFrame || k.dKey.wasPressedThisFrame) Seleccionar(seleccion + 1);
            if (k.leftArrowKey.wasPressedThisFrame || k.aKey.wasPressedThisFrame) Seleccionar(seleccion - 1);
            if (k.enterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame) Jugar();
            if (k.escapeKey.wasPressedThisFrame) Volver();
            if (k.hKey.wasPressedThisFrame) VerHistoria();
        }

        // Clic sobre un nivel: la primera vez lo elige, la segunda entra
        Mouse m = Mouse.current;
        if (m != null && m.leftButton.wasPressedThisFrame && Camera.main != null)
        {
            Vector2 punto = Camera.main.ScreenToWorldPoint(m.position.ReadValue());
            for (int i = 0; i < nodos.Length; i++)
            {
                Transform t = ruta[nodos[i].indiceRuta];
                if (Vector2.Distance(punto, t.position + Vector3.up * 1.4f) > 1.7f) continue;
                if (i == seleccion) Jugar();
                else Seleccionar(i);
                break;
            }
        }
    }

    // --- Acciones (también las usan los botones de la interfaz) ---

    public void Seleccionar(int i)
    {
        if (i < 0 || i >= nodos.Length || i == seleccion || cargando || animando) return;

        if (!Progreso.Desbloqueado(i + 1))
        {
            Aviso("Completa " + nodos[i - 1].nombre + " para abrir este camino");
            Sonar(sonidoBloqueado);
            StartCoroutine(Temblar(nodos[i].candado != null ? nodos[i].candado.transform : nodos[i].icono.transform));
            return;
        }
        seleccion = i;
        Sonar(sonidoMover);
    }

    public void Jugar()
    {
        if (cargando || animando) return;
        int n = seleccion + 1;
        if (!Progreso.Existe(n))
        {
            Aviso("¡Próximamente! " + nodos[seleccion].nombre + " está en construcción");
            Sonar(sonidoBloqueado);
            return;
        }
        Sonar(sonidoElegir);
        string escena = Progreso.Escenas[seleccion];
        if (n == 2 && !Progreso.PrologoNivel2Visto && Application.CanStreamedLevelBeLoaded("Prologo2")) escena = "Prologo2";
        Cargar(escena);
    }

    public void Volver() { if (!cargando) Cargar(escenaMenu); }

    public void VerHistoria() { if (!cargando) Cargar(escenaHistoria); }

    void Cargar(string escena)
    {
        cargando = true;
        if (TransicionIris.Instance != null) TransicionIris.Instance.Cerrar(() => PantallaCarga.Cargar(escena));
        else PantallaCarga.Cargar(escena);
    }

    // --- Dibujo del mapa ---

    // Colores del sendero, íconos y candados según el progreso guardado
    void PintarMapa()
    {
        for (int i = 0; i < nodos.Length; i++)
        {
            bool abierto = Abierto(i + 1);
            if (nodos[i].icono != null) nodos[i].icono.color = abierto ? Color.white : new Color(0.3f, 0.3f, 0.36f);
            if (nodos[i].candado != null) nodos[i].candado.SetActive(!abierto);
        }

        for (int j = 0; j < ruta.Length; j++)
        {
            SpriteRenderer punto = PuntoSendero(j);
            if (punto != null) punto.color = Abierto(NodoSiguiente(j) + 1) ? senderoEncendido : senderoApagado;
        }
    }

    bool Abierto(int n) => Progreso.Desbloqueado(n) && n != ocultar;

    // Los puntos del sendero son los de la ruta que no son nodos
    SpriteRenderer PuntoSendero(int j)
    {
        foreach (Nodo nodo in nodos) if (nodo.indiceRuta == j) return null;
        return ruta[j].GetComponent<SpriteRenderer>();
    }

    // Primer nodo que está en la posición j de la ruta o después
    int NodoSiguiente(int j)
    {
        for (int i = 0; i < nodos.Length; i++) if (nodos[i].indiceRuta >= j) return i;
        return nodos.Length - 1;
    }

    void ColocarMarcador(bool caminando)
    {
        int a = Mathf.FloorToInt(posRuta);
        int b = Mathf.Min(a + 1, ruta.Length - 1);
        Vector3 p = Vector3.Lerp(ruta[a].position, ruta[b].position, posRuta - a);
        if (caminando) p.y += Mathf.Abs(Mathf.Sin(Time.time * 14f)) * 0.22f;          // saltitos al caminar
        else p.y += Mathf.Sin(Time.time * 2f) * 0.04f;                                  // respira
        marcador.position = p;
    }

    void AnimarNodos()
    {
        for (int i = 0; i < nodos.Length; i++)
        {
            SpriteRenderer ic = nodos[i].icono;
            if (ic == null) continue;
            bool abierto = Abierto(i + 1);
            float flotar = abierto ? Mathf.Sin(Time.time * 2f + i) * 0.08f : 0f;
            ic.transform.localPosition = baseIconos[i] + Vector3.up * flotar;
            float escala = i == seleccion ? 1.12f + Mathf.Sin(Time.time * 4f) * 0.04f : 1f;
            ic.transform.localScale = Vector3.Lerp(ic.transform.localScale, Vector3.one * escala, 10f * Time.deltaTime);
        }
    }

    void ActualizarInterfaz()
    {
        int n = seleccion + 1;
        Nodo nodo = nodos[seleccion];
        if (textoNombre != null) textoNombre.text = "NIVEL " + n + "  ·  " + nodo.nombre;
        if (textoDescripcion != null) textoDescripcion.text = nodo.descripcion;

        if (textoEstado != null)
        {
            if (!Progreso.Existe(n)) { textoEstado.text = "PRÓXIMAMENTE"; textoEstado.color = new Color(0.65f, 0.8f, 1f); }
            else if (Progreso.Completado(n)) { textoEstado.text = "COMPLETADO"; textoEstado.color = new Color(0.55f, 1f, 0.5f); }
            else { textoEstado.text = "¡NUEVO!"; textoEstado.color = new Color(1f, 0.82f, 0.3f); }
        }

        int ganadas = Progreso.Estrellas(n);
        if (estrellas != null)
            for (int i = 0; i < estrellas.Length; i++)
                estrellas[i].sprite = i < ganadas ? estrellaGanada : estrellaVacia;

        float mejor = Progreso.MejorTiempo(n);
        if (textoTiempo != null) textoTiempo.text = mejor >= 0f ? "Mejor tiempo  " + GameManager.Formato(mejor) : "Sin récord todavía";
        if (textoTotal != null) textoTotal.text = Progreso.EstrellasTotales + " / " + (Progreso.TotalNiveles * 3);

        if (textoAviso != null)
        {
            float a = Mathf.Clamp01((finAviso - Time.time) * 2f);
            textoAviso.color = new Color(1f, 0.85f, 0.4f, a);
        }
    }

    void Aviso(string texto)
    {
        if (textoAviso != null) textoAviso.text = texto;
        finAviso = Time.time + 2.5f;
    }

    void Sonar(AudioClip clip)
    {
        if (clip != null) fuente.PlayOneShot(clip, Ajustes.VolumenEfectos);
    }

    // --- Animaciones ---

    // Recompensa al volver de ganar: el sendero se enciende punto por punto y el candado se rompe
    IEnumerator Desbloquear(int n)
    {
        animando = true;
        Progreso.NuevoDesbloqueo = 0;
        yield return new WaitForSeconds(0.9f);

        int desde = nodos[n - 2].indiceRuta, hasta = nodos[n - 1].indiceRuta;
        for (int j = desde + 1; j < hasta; j++)
        {
            SpriteRenderer punto = PuntoSendero(j);
            if (punto == null) continue;
            punto.color = senderoEncendido;
            StartCoroutine(Saltito(punto.transform));
            fuente.pitch = 1f + (j - desde) * 0.06f;
            Sonar(sonidoMover);
            yield return new WaitForSeconds(0.13f);
        }
        fuente.pitch = 1f;

        Nodo nodo = nodos[n - 1];
        if (nodo.candado != null) yield return Temblar(nodo.candado.transform);
        Vector3 pos = nodo.candado != null ? nodo.candado.transform.position : ruta[hasta].position;
        Destello.Crear(prefabDestello, pos, new Color(1f, 0.85f, 0.3f), 24);
        Sonar(sonidoDesbloqueo);

        ocultar = 0;
        PintarMapa();
        if (nodo.icono != null) StartCoroutine(Saltito(nodo.icono.transform));
        Aviso("¡Nuevo camino abierto: " + nodo.nombre + "!   ·   Recompensa: LÁTIGO GANCHO");
        animando = false;
    }

    IEnumerator Temblar(Transform t)
    {
        Vector3 inicio = t.localPosition;
        for (float x = 0f; x < 0.45f; x += Time.deltaTime)
        {
            t.localPosition = inicio + Vector3.right * Mathf.Sin(x * 60f) * 0.08f;
            yield return null;
        }
        t.localPosition = inicio;
    }

    IEnumerator Saltito(Transform t)
    {
        Vector3 escala = t.localScale;
        for (float x = 0f; x < 0.25f; x += Time.deltaTime)
        {
            t.localScale = escala * (1f + Mathf.Sin(x / 0.25f * Mathf.PI) * 0.5f);
            yield return null;
        }
        t.localScale = escala;
    }
}
