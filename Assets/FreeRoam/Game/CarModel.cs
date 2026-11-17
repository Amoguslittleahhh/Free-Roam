using UnityEngine;

// Data baked by CarPrep onto a prepared car prefab: where the hubs are, the tyre radius, the overall size, which material is the paint.
public class CarModel : MonoBehaviour
{
    public Vector3[] hubs = new Vector3[4];   // 0 front-left, 1 front-right, 2 rear-left, 3 rear-right (car space, ground at y = 0)
    public float radius;                      // loaded tyre radius
    public Vector3 size;                      // width, height, length
    public string paintMaterial;              // name of the body-colour material
}
