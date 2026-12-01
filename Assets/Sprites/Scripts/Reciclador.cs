using System.Collections.Generic;
using UnityEngine;

// Object pooling (Fase 8): en vez de crear y destruir objetos que aparecen muchas veces
// (destellos, partículas, rocas, bolas de fuego), se reutilizan. Un objeto "vuelve" al reciclador
// simplemente desactivándose (SetActive(false)); la próxima vez que se pida, se vuelve a activar.
// Así se evitan picos de memoria y tirones, algo que se nota sobre todo en la versión web.
public static class Reciclador
{
    static readonly Dictionary<GameObject, List<GameObject>> listas = new Dictionary<GameObject, List<GameObject>>();

    // Estadísticas para el panel de depuración (F1)
    public static int Creados { get; private set; }
    public static int Reutilizados { get; private set; }

    public static int Activos
    {
        get
        {
            int n = 0;
            foreach (var lista in listas.Values)
                foreach (GameObject go in lista)
                    if (go != null && go.activeSelf) n++;
            return n;
        }
    }

    public static int EnReserva
    {
        get
        {
            int n = 0;
            foreach (var lista in listas.Values)
                foreach (GameObject go in lista)
                    if (go != null && !go.activeSelf) n++;
            return n;
        }
    }

    public static GameObject Obtener(GameObject prefab, Vector3 posicion, Quaternion giro)
    {
        if (prefab == null) return null;
        if (!listas.TryGetValue(prefab, out List<GameObject> lista))
        {
            lista = new List<GameObject>();
            listas[prefab] = lista;
        }

        for (int i = lista.Count - 1; i >= 0; i--)
        {
            GameObject go = lista[i];
            if (go == null) { lista.RemoveAt(i); continue; }     // se destruyó al cambiar de escena
            if (go.activeSelf) continue;
            go.transform.SetPositionAndRotation(posicion, giro);
            go.SetActive(true);
            Reutilizados++;
            return go;
        }

        GameObject nuevo = Object.Instantiate(prefab, posicion, giro);
        lista.Add(nuevo);
        Creados++;
        return nuevo;
    }

    public static void Devolver(GameObject go)
    {
        if (go != null) go.SetActive(false);
    }
}
