using UnityEngine;

public sealed class AttachedReferenceProbe : MonoBehaviour
{
    [SerializeField]
    private Object referencedScript = null;

    public Object ReferencedScript => referencedScript;
}
