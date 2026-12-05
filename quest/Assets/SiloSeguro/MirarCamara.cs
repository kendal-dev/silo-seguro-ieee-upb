// Gira el texto de estado para que siempre mire a quien tiene el visor puesto.
using UnityEngine;

public class MirarCamara : MonoBehaviour
{
    void LateUpdate()
    {
        var cam = Camera.main;
        if (cam == null) return;
        transform.rotation = Quaternion.LookRotation(transform.position - cam.transform.position);
    }
}
