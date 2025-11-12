using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class cube_slope : MonoBehaviour
{
    [SerializeField, Tooltip("rot")]
    private float slopeAngleDeg;
    [SerializeField, Tooltip("down")]
    private Vector3 downhillDirWorld;

    private void Start() => ComputeSlope();
#if UNITY_EDITOR
    private void OnValidate() => ComputeSlope();
#endif

    private void ComputeSlope()
    {
        Vector3 normal = transform.up;
        slopeAngleDeg = Vector3.Angle(normal, Vector3.up);
        Vector3 downProj = Vector3.ProjectOnPlane(Vector3.down, normal);
        downhillDirWorld = downProj.sqrMagnitude > 1e-6f ? downProj.normalized : Vector3.zero;
    }

    public float SlopeAngle => slopeAngleDeg;
    public Vector3 DownhillWorld => downhillDirWorld;
}


