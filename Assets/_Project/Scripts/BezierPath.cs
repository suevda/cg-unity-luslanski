// BezierPath.cs
// My own cubic Bezier curve, evaluated with De Casteljau's algorithm (repeated Lerp).
// 4 control points (child transforms) P0..P3 define segment A. Segment B goes back
// from P3 to P0 with MIRRORED handles, so the loop is smooth (C1) at both joins:
//   B = P3, 2*P3 - P2, 2*P0 - P1, P0
// A drone (the "rider") flies along the loop forever. Gizmos draw the curve in the Scene view.
using UnityEngine;

public class BezierPath : MonoBehaviour
{
    public Transform[] controlPoints = new Transform[4];   // P0, P1, P2, P3
    public Transform rider;                                // the drone
    public float loopSeconds = 14f;                        // time for one full loop
    public int gizmoSegments = 48;

    float u;   // 0..1 progress around the whole loop

    // De Casteljau: Lerp the 4 points down to 3, then 2, then 1. The last point is on the curve.
    public static Vector3 DeCasteljau(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
    {
        Vector3 a = Vector3.Lerp(p0, p1, t);
        Vector3 b = Vector3.Lerp(p1, p2, t);
        Vector3 c = Vector3.Lerp(p2, p3, t);
        Vector3 d = Vector3.Lerp(a, b, t);
        Vector3 e = Vector3.Lerp(b, c, t);
        return Vector3.Lerp(d, e, t);
    }

    // u in [0,1): first half = segment A, second half = mirrored segment B
    public Vector3 Evaluate(float u)
    {
        Vector3 p0 = controlPoints[0].position, p1 = controlPoints[1].position;
        Vector3 p2 = controlPoints[2].position, p3 = controlPoints[3].position;
        float s = u * 2f;
        if (s < 1f) return DeCasteljau(p0, p1, p2, p3, s);
        return DeCasteljau(p3, 2f * p3 - p2, 2f * p0 - p1, p0, s - 1f);
    }

    void Update()
    {
        if (rider == null) return;
        u = (u + Time.deltaTime / loopSeconds) % 1f;

        Vector3 position = Evaluate(u);
        Vector3 ahead = Evaluate((u + 0.01f) % 1f);    // a point slightly ahead = tangent direction
        rider.position = position;
        if ((ahead - position).sqrMagnitude > 1e-6f)
            rider.rotation = Quaternion.LookRotation(ahead - position, Vector3.up);
    }

    void OnDrawGizmos()
    {
        foreach (var p in controlPoints) if (p == null) return;

        // Handles (control polygon) in grey
        Gizmos.color = Color.gray;
        for (int i = 0; i < 3; i++) Gizmos.DrawLine(controlPoints[i].position, controlPoints[i + 1].position);
        foreach (var p in controlPoints) Gizmos.DrawWireSphere(p.position, 0.15f);

        // The curve itself in cyan, drawn as a polyline of short segments
        Gizmos.color = Color.cyan;
        Vector3 previous = Evaluate(0f);
        for (int i = 1; i <= gizmoSegments; i++)
        {
            Vector3 next = Evaluate((float)i / gizmoSegments % 1f);
            Gizmos.DrawLine(previous, next);
            previous = next;
        }
    }
}
