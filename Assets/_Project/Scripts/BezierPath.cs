// BezierPath.cs
// My own cubic Bezier curve, evaluated with De Casteljau's algorithm (Lerp, Lerp, Lerp).
// Segment 1 goes P0 -> P3. Segment 2 comes back P3 -> P0 with mirrored handles,
// so the loop has no corner. A rolling coin travels around it forever; Gizmos draw it in the Scene view.
using UnityEngine;

public class BezierPath : MonoBehaviour
{
    public Transform p0, p1, p2, p3;     // control points
    public Transform drone;              // the object that follows the curve (the rolling coin)
    public float secondsPerLoop = 12f;
    float t;

    public static Vector3 DeCasteljau(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t)
    {
        Vector3 ab = Vector3.Lerp(a, b, t), bc = Vector3.Lerp(b, c, t), cd = Vector3.Lerp(c, d, t);
        Vector3 abc = Vector3.Lerp(ab, bc, t), bcd = Vector3.Lerp(bc, cd, t);
        return Vector3.Lerp(abc, bcd, t);
    }

    // u from 0 to 1 = once around the loop
    Vector3 PointOnLoop(float u)
    {
        Vector3 a = p0.position, b = p1.position, c = p2.position, d = p3.position;
        if (u < 0.5f) return DeCasteljau(a, b, c, d, u * 2f);
        return DeCasteljau(d, 2f * d - c, 2f * a - b, a, u * 2f - 1f);   // mirrored handles
    }

    void Update()
    {
        t = (t + Time.deltaTime / secondsPerLoop) % 1f;
        Vector3 position = PointOnLoop(t);
        Vector3 ahead = PointOnLoop((t + 0.01f) % 1f);
        drone.position = position;
        drone.rotation = Quaternion.LookRotation(ahead - position);   // face along the curve
    }

    void OnDrawGizmos()
    {
        if (p0 == null || p1 == null || p2 == null || p3 == null) return;
        Gizmos.color = Color.gray;                                     // handles
        Gizmos.DrawLine(p0.position, p1.position);
        Gizmos.DrawLine(p2.position, p3.position);
        Gizmos.color = Color.cyan;                                     // the curve
        for (int i = 0; i < 50; i++)
            Gizmos.DrawLine(PointOnLoop(i / 50f), PointOnLoop((i + 1) / 50f % 1f));
    }
}
