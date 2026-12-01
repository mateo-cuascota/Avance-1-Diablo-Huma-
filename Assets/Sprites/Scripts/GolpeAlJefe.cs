using UnityEngine;

// Va en el cuerpo del Ukuku: cuando el látigo lo golpea, le avisa al controlador del combate (JefeUkuku).
public class GolpeAlJefe : MonoBehaviour, IGolpeable
{
    public JefeUkuku jefe;

    public void RecibirLatigazo(Vector2 desde)
    {
        if (jefe != null) jefe.RecibirLatigazo(desde);
    }
}
