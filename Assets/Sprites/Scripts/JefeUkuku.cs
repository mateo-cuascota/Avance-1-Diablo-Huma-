using System.Collections;
using UnityEngine;

// Combate final del Nivel 2: liberar al Ukuku, el oso guardián corrompido por el Supay.
// No se le puede dañar mientras está furioso: primero hay que aturdirlo.
//   FASE 1 · Embestida: ruge y cruza la arena corriendo. Se esquiva subiendo a una rama (o con un salto KILLA).
//            Al chocar contra el árbol del borde queda aturdido: ¡a latigazos!
//   FASE 2 · Golpes y troncos: camina y golpea el suelo (caen rocas). Cuando pasa bajo un tronco colgante,
//            hay que quemar la cuerda con el látigo de fuego (KILLA): el tronco le cae encima y lo aturde.
//   FASE 3 · Furia: mezcla embestidas y golpes, más rápido.
//   PURIFICACIÓN · Con la vida en cero se arrodilla: solo la luz de INTI (C) lo libera.
//            Cámara lenta, la calavera del Supay se rompe y el Ukuku vuelve a ser guardián.
public class JefeUkuku : MonoBehaviour, IGolpeable, IJefe
{
    [Header("Partes")]
    public OsoUkuku oso;
    public GameObject[] muros;                  // muros mágicos de la arena
    public TroncoColgante[] troncos;

    [Header("Arena")]
    public float xEntrada = 208f;              // al pasar por aquí empieza la pelea
    public float xIzquierda = 209f;            // donde choca al embestir
    public float xDerecha = 225f;
    public float ySuelo = -2.5f;
    public Vector2 centroCamara = new Vector2(217f, 1.6f);
    public float tamanoCamara = 6.3f;

    [Header("Combate")]
    public string nombre = "UKUKU";
    public int vidaMaxima = 12;
    public float velocidadEmbestida = 11f;
    public float velocidadCaminar = 2.6f;
    public float tiempoAturdido = 3f;
    public int danoMaximoPorAturdido = 4;       // al llegar a este daño se recupera (la pelea no se acaba de golpe)
    public float alturaGolpe = 3f;              // el golpe del oso alcanza hasta esta altura sobre el suelo
    public GameObject prefabRoca;
    public GameObject prefabDestello;
    public AudioClip sonidoGolpeado;
    public AudioClip sonidoBloqueo;

    // --- IJefe ---
    public string Nombre => nombre;
    public bool Activo { get; private set; }
    public bool Muerto => liberado;
    public bool EnFase2 => vida <= vidaMaxima / 2;
    public float VidaNormalizada => Mathf.Clamp01(vida / (float)vidaMaxima);
    public Vector3 Posicion => oso != null ? oso.transform.position : transform.position;
    public Vector3 PuntoReaparicion => new Vector3(xIzquierda + 1.5f, -0.9f, 0f);

    public bool Vulnerable => aturdido || purificando;

    private int vida;
    private int danoEsteAturdido;
    private bool aturdido;
    private bool purificando;
    private bool liberado;
    private bool empezo;
    private float invulnerableJugador;
    private float proximoAvisoBloqueo;
    private MovimientoJugador jugador;
    private CamaraSeguir camara;
    private SpriteRenderer[] piezas;
    private bool primeraEmbestida = true;

    void Start()
    {
        if (Ajustes.ModoFacil)      // modo fácil: menos vida, embiste más lento y queda aturdido más tiempo
        {
            vidaMaxima = Mathf.RoundToInt(vidaMaxima * 0.7f);
            velocidadEmbestida *= 0.85f;
            tiempoAturdido += 1f;
        }
        vida = vidaMaxima;
        jugador = FindAnyObjectByType<MovimientoJugador>();
        camara = FindAnyObjectByType<CamaraSeguir>();
        foreach (GameObject m in muros) if (m != null) m.SetActive(false);
        if (oso != null)
        {
            piezas = oso.GetComponentsInChildren<SpriteRenderer>(true);
            oso.gameObject.SetActive(false);
        }
    }

    void Update()
    {
        if (jugador == null || oso == null) return;
        if (!empezo && jugador.transform.position.x > xEntrada) StartCoroutine(Entrada());
        if (Activo && !Vulnerable && !liberado) RevisarChoque();
    }

    // --- Entrada ---

    // Pequeña cinemática: la arena se cierra, la tierra tiembla, el Ukuku cae de un salto,
    // la cámara se acerca a su cara mientras ruge y luego se aleja para mostrar toda la arena.
    IEnumerator Entrada()
    {
        empezo = true;
        GameManager gm = GameManager.Instance;
        jugador.BloquearControl(5.2f);
        jugador.Detener();

        // 1. Se cierra la arena (los muros suben desde el suelo) y la cámara va al centro
        foreach (GameObject m in muros) if (m != null) m.SetActive(true);
        if (camara != null) camara.Enfocar(centroCamara, 5.4f);
        yield return new WaitForSecondsRealtime(0.7f);

        // 2. La tierra tiembla y caen hojas: algo enorme se acerca
        if (camara != null) camara.Sacudir(0.12f, 1.1f);
        for (int i = 0; i < 4; i++)
        {
            Destello.Crear(prefabDestello, new Vector3(xDerecha - 1f - i * 2.5f, 6f, 0f), new Color(0.35f, 0.6f, 0.25f), 6);
            yield return new WaitForSecondsRealtime(0.25f);
        }

        // 3. Cae de un salto con los brazos en alto (no "corriendo en el aire")
        oso.gameObject.SetActive(true);
        Vector3 desde = new Vector3(xDerecha + 9f, ySuelo, 0f), hasta = new Vector3(xDerecha - 1.5f, ySuelo, 0f);
        oso.Rugir();
        for (float t = 0f; t < 0.75f; t += Time.unscaledDeltaTime)
        {
            float p = t / 0.75f;
            oso.transform.position = Vector3.Lerp(desde, hasta, p) + Vector3.up * Mathf.Sin(p * Mathf.PI) * 6f;
            yield return null;
        }
        oso.transform.position = hasta;
        oso.Quieto();

        // 4. Aterrizaje: polvo, sacudida fuerte y un instante congelado
        for (int i = -1; i <= 1; i++) Destello.Polvo(prefabDestello, hasta + Vector3.right * i * 1.2f, 14);
        if (camara != null) camara.Sacudir(0.6f, 0.4f);
        if (gm != null)
        {
            gm.ReproducirSonido(oso.sonidoImpacto);
            gm.Impacto(0.1f, 0f);
        }
        yield return new WaitForSecondsRealtime(0.6f);

        // 5. Primer plano: la cámara se acerca a su cara, ruge y aparece su nombre
        if (camara != null) camara.Enfocar((Vector2)hasta + Vector2.up * 3f, 3.6f);
        yield return new WaitForSecondsRealtime(0.4f);
        oso.Rugir();
        if (gm != null && gm.hud != null) gm.hud.MostrarNombreJefe("UKUKU · GUARDIÁN DEL BOSQUE", 2.2f);
        yield return new WaitForSecondsRealtime(2f);

        // 6. La cámara se aleja para mostrar toda la arena y empieza la pelea
        if (camara != null) camara.Enfocar(centroCamara, tamanoCamara);
        if (gm != null) gm.IniciarJefe(this);
        yield return new WaitForSecondsRealtime(1f);

        Activo = true;
        if (gm != null) gm.MostrarMensaje("Está furioso: no le haces daño. ¡Atúrdelo primero!", 3.5f);
        StartCoroutine(Pelea());
    }

    // --- Ciclo de ataques ---

    IEnumerator Pelea()
    {
        int intentosSinTronco = 0;
        while (!purificando && !liberado)
        {
            if (vida > vidaMaxima * 2 / 3)
            {
                yield return Embestida(1f);
            }
            else if (vida > vidaMaxima / 3)
            {
                // Fase 2: camina bajo los troncos y golpea el suelo; si no le cae ninguno, vuelve a embestir
                bool golpeado = false;
                yield return Caminar(r => golpeado = r);
                if (golpeado) intentosSinTronco = 0;
                else if (++intentosSinTronco >= 3) { intentosSinTronco = 0; yield return Embestida(1.1f); }
            }
            else
            {
                // Fase 3: furia, más rápido
                yield return Embestida(1.3f);
                if (purificando) break;
                bool golpeado = false;
                yield return Caminar(r => golpeado = r);
            }
            yield return new WaitForSeconds(0.4f);
        }
    }

    IEnumerator Embestida(float rapidez)
    {
        GameManager gm = GameManager.Instance;
        bool haciaDerecha = oso.transform.position.x < (xIzquierda + xDerecha) / 2f;
        float destino = haciaDerecha ? xDerecha : xIzquierda;

        // Aviso: ruge y escarba
        oso.Rugir();
        if (primeraEmbestida && gm != null)
        {
            gm.MostrarMensaje("¡Va a embestir! Súbete a una rama (X en el aire) para esquivarlo", 3f);
            primeraEmbestida = false;
        }
        yield return new WaitForSeconds(1.1f / rapidez);
        Destello.Polvo(prefabDestello, oso.transform.position, 12);

        oso.Correr();
        while (Mathf.Abs(oso.transform.position.x - destino) > 0.05f && !liberado)
        {
            float x = Mathf.MoveTowards(oso.transform.position.x, destino, velocidadEmbestida * rapidez * Time.deltaTime);
            oso.transform.position = new Vector3(x, ySuelo, 0f);
            yield return null;
        }

        // Choca contra el árbol del borde de la arena: hojas, sacudida y queda aturdido
        Destello.Crear(prefabDestello, oso.transform.position + Vector3.up * 3f, new Color(0.3f, 0.6f, 0.25f), 20);
        if (camara != null) camara.Sacudir(0.45f, 0.4f);
        if (gm != null) gm.ReproducirSonido(oso.sonidoImpacto);
        yield return Aturdir(tiempoAturdido);
    }

    IEnumerator Caminar(System.Action<bool> resultado)
    {
        bool golpeadoPorTronco = false;
        // Elige el tronco colgante más cercano al jugador y camina hasta debajo de él
        TroncoColgante objetivo = null;
        float mejor = float.MaxValue;
        foreach (TroncoColgante t in troncos)
        {
            if (t == null) continue;
            float d = Mathf.Abs(t.transform.position.x - jugador.transform.position.x);
            if (d < mejor) { mejor = d; objetivo = t; }
        }
        float destino = objetivo != null ? objetivo.transform.position.x : jugador.transform.position.x;
        destino = Mathf.Clamp(destino, xIzquierda, xDerecha);

        oso.Correr();
        float rapidez = vida <= vidaMaxima / 3 ? 1.4f : 1f;
        while (Mathf.Abs(oso.transform.position.x - destino) > 0.05f && !aturdido && !liberado)
        {
            float x = Mathf.MoveTowards(oso.transform.position.x, destino, velocidadCaminar * rapidez * Time.deltaTime);
            oso.transform.position = new Vector3(x, ySuelo, 0f);
            yield return null;
        }

        // Golpea el suelo dos veces (caen rocas); es el momento de quemar la cuerda del tronco
        for (int i = 0; i < 2 && !aturdido && !liberado; i++)
        {
            oso.GolpearSuelo();
            yield return new WaitForSeconds(0.5f);
            if (!aturdido) LluviaDeRocas();
            yield return new WaitForSeconds(1.1f / rapidez);
        }
        if (aturdido)
        {
            golpeadoPorTronco = true;
            while (aturdido) yield return null;     // el tronco ya lo aturdió: espera a que se recupere
        }
        resultado(golpeadoPorTronco);
    }

    void LluviaDeRocas()
    {
        if (prefabRoca == null || Camera.main == null) return;
        float y = Camera.main.transform.position.y + Camera.main.orthographicSize + 0.5f;
        for (int i = 0; i < 3; i++)
        {
            float x = Mathf.Clamp(jugador.transform.position.x + Random.Range(-4f, 4f), xIzquierda - 1f, xDerecha + 1f);
            Reciclador.Obtener(prefabRoca, new Vector3(x, y, 0f), Quaternion.identity);
        }
    }

    IEnumerator Aturdir(float segundos)
    {
        aturdido = true;
        danoEsteAturdido = 0;
        oso.Aturdir(segundos);
        for (float t = 0f; t < segundos && aturdido && !purificando; t += Time.deltaTime) yield return null;
        if (!purificando) aturdido = false;
    }

    // --- Daño ---

    // El oso golpea al Diablo Huma si lo toca cerca del suelo (desde una rama o en lo alto de un salto no lo alcanza)
    void RevisarChoque()
    {
        if (Time.time < invulnerableJugador) return;
        Collider2D c = jugador.GetComponent<Collider2D>();
        float dx = Mathf.Abs(jugador.transform.position.x - oso.transform.position.x);
        if (dx > 1.6f || c.bounds.min.y > ySuelo + alturaGolpe) return;

        invulnerableJugador = Time.time + 1.5f;
        if (GameManager.Instance != null) GameManager.Instance.JugadorGolpeado(oso.transform.position);
    }

    public void RecibirLatigazo(Vector2 desde)
    {
        if (!Activo || liberado) return;
        GameManager gm = GameManager.Instance;

        // Purificación: solo la luz de INTI lo libera
        if (purificando)
        {
            if (MascaraDual.Actual == Cara.Inti) StartCoroutine(Liberar());
            else
            {
                Bloqueado();
                if (gm != null && Time.time > proximoAvisoBloqueo)
                {
                    proximoAvisoBloqueo = Time.time + 2f;
                    gm.MostrarMensaje("El fuego no lo cura... ¡Cambia a INTI (C) y golpéalo con la luz del sol!", 3f);
                }
            }
            return;
        }

        if (!aturdido)
        {
            Bloqueado();
            if (gm != null && Time.time > proximoAvisoBloqueo)
            {
                proximoAvisoBloqueo = Time.time + 3f;
                gm.MostrarMensaje("¡Está furioso! Atúrdelo primero", 2f);
            }
            return;
        }

        int dano = MascaraDual.DanoLatigo + (AmanecerInti.Instance != null ? AmanecerInti.Instance.DanoExtraJefe : 0);
        QuitarVida(dano);
    }

    // Lo llama el tronco colgante cuando le cae encima
    public void GolpeDeTronco()
    {
        if (!Activo || liberado || purificando) return;
        QuitarVida(2);
        if (!purificando) StartCoroutine(Aturdir(tiempoAturdido + 0.5f));
    }

    public bool DebajoDe(float x) => Activo && !liberado && Mathf.Abs(oso.transform.position.x - x) < 1.8f;

    void QuitarVida(int dano)
    {
        GameManager gm = GameManager.Instance;
        vida = Mathf.Max(0, vida - dano);
        StartCoroutine(Parpadeo());
        if (gm != null)
        {
            gm.ReproducirSonido(sonidoGolpeado);
            gm.Impacto(0.06f, 0.25f);
        }
        Destello.Crear(prefabDestello, oso.transform.position + Vector3.up * 2.2f, oso.colorSupay, 12);

        if (vida <= vidaMaxima * 2 / 3 && vida + dano > vidaMaxima * 2 / 3 && gm != null)
            gm.MostrarMensaje("¡El Ukuku se enfurece! Cuando pase bajo un tronco, quema la cuerda con KILLA", 4f);
        if (vida <= 0) { EmpezarPurificacion(); return; }

        // Si ya recibió mucho daño en este aturdimiento, se sacude y vuelve a pelear
        danoEsteAturdido += dano;
        if (aturdido && danoEsteAturdido >= danoMaximoPorAturdido)
        {
            aturdido = false;
            oso.Aturdir(0.01f);
            oso.Rugir();
        }
    }

    void Bloqueado()
    {
        GameManager gm = GameManager.Instance;
        if (gm != null) gm.ReproducirSonido(sonidoBloqueo);
        Destello.Crear(prefabDestello, oso.transform.position + Vector3.up * 2f, Color.white, 5);
    }

    void EmpezarPurificacion()
    {
        purificando = true;
        aturdido = true;        // el ciclo de ataques se detiene solo al ver purificando
        oso.Aturdir(9999f);
        GameManager gm = GameManager.Instance;
        if (gm != null) gm.MostrarMensaje("¡Está débil! Cambia a INTI (C) y golpéalo con la luz del sol para liberarlo", 5f);
    }

    IEnumerator Liberar()
    {
        liberado = true;        // los demás ciclos (ataques, aturdido) terminan al ver liberado
        GameManager gm = GameManager.Instance;

        // Cámara lenta en el golpe final
        if (camara != null) camara.Enfocar((Vector2)oso.transform.position + Vector2.up * 2.5f, 3.6f);
        Time.timeScale = 0.25f;
        Destello.Crear(prefabDestello, oso.transform.position + Vector3.up * 2.2f, new Color(1f, 0.85f, 0.3f), 30);
        yield return new WaitForSecondsRealtime(1.2f);
        if (gm == null || gm.Jugando) Time.timeScale = 1f;

        oso.Liberar();
        yield return new WaitForSecondsRealtime(2.2f);

        foreach (GameObject m in muros) if (m != null) m.SetActive(false);
        if (camara != null) camara.SoltarEnfoque();
        if (gm != null)
        {
            gm.GanarVida();
            gm.JefeDerrotado("¡Liberaste al Ukuku! El guardián vuelve a cuidar el bosque  ·  +1 vida.");
        }
    }

    IEnumerator Parpadeo()
    {
        if (piezas == null) yield break;
        foreach (SpriteRenderer sr in piezas) if (sr != null) sr.color = new Color(1f, 0.5f, 0.5f);
        yield return new WaitForSeconds(0.12f);
        foreach (SpriteRenderer sr in piezas)
            if (sr != null && sr != oso.calavera) sr.color = Color.white;
    }

    void OnDrawGizmos()
    {
        Gizmos.color = new Color(1f, 0.5f, 0.2f);
        Gizmos.DrawLine(new Vector3(xIzquierda, ySuelo, 0f), new Vector3(xDerecha, ySuelo, 0f));
        Gizmos.DrawWireCube(new Vector3((xIzquierda + xDerecha) / 2f, ySuelo + alturaGolpe / 2f, 0f), new Vector3(xDerecha - xIzquierda, alturaGolpe, 0f));
    }
}
