using UnityEngine;

[System.Serializable] public class SpringGroup { public Transform[] roots; public float stiff, gravity, drag, radius; public int[] colliders; }
[System.Serializable] public class SpringCollider { public Transform bone; public Vector3 offset; public float radius; }
[System.Serializable] public class ExprBind { public string name; public SkinnedMeshRenderer smr; public int index; public float weight; }

/// Baked onto the prefab by the editor script (GirlBaker).
public class GirlRig : MonoBehaviour { public string[] boneNames; public Transform[] bones; public SpringGroup[] springs; public SpringCollider[] colliders; public ExprBind[] exprs; public float height = 1.6f, age = 25, sleepy; public bool male; }
// cache key 1798031193: a new text makes Unity import this script afresh
