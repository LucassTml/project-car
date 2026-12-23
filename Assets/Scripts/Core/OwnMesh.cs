using UnityEngine;

/// A mesh made while the game runs for exactly this object. Unity does not free such meshes together with the object, so this does. Copies made with Instantiate share the mesh and leave it alone.
public class OwnMesh : MonoBehaviour
{
    Mesh m; int me; public static void On(GameObject g, Mesh mesh) { var o = g.GetComponent<OwnMesh>(); if (!o) o = g.AddComponent<OwnMesh>(); o.m = mesh; o.me = o.GetInstanceID(); }
    /// All nameless meshes below: shared shapes from the caches always have a name.
    public static void Adopt(Transform root) { foreach (var f in root.GetComponentsInChildren<MeshFilter>(true)) if (f.sharedMesh && f.sharedMesh.name == "") On(f.gameObject, f.sharedMesh); }
    void OnDestroy() { if (m && me == GetInstanceID()) Destroy(m); }
}
