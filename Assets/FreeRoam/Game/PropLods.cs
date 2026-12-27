using UnityEngine;

// Baked by PropPrep onto a prepared prop prefab: its detail levels and how far each is used (metres).
public class PropLods : MonoBehaviour
{
    public Mesh[] lods;                 // full detail, then coarser
    public int[] forceLod;              // per entry: the Mesh LOD level to draw (-1 = the mesh as it is)
    public float[] lodDistance;          // switch to lods[i+1] beyond lodDistance[i]
    public float drawDistance = 300f;    // not drawn beyond
    public float radius = 1f;            // bounding radius at scale 1
    public Material[] materials;
    public Mesh farMesh; public Material farMaterial; public float farFrom;   // flat pictures of a building for beyond farFrom metres (PropFar)
}
