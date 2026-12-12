using System;
using System.Collections.Generic;
using OpenTK.Mathematics;

// Contact points for the features selected by the separating-axis test.
internal static class BoxContacts
{
    private const float Epsilon = 0.00001f;

    public static List<Vector3> Generate(OBB a, OBB b, Vector3 normal, int axisA, int axisB)
    {
        if (axisA >= 0 && axisB >= 0)
        {
            GetSupportEdge(a, axisA, normal, out Vector3 a0, out Vector3 a1);
            GetSupportEdge(b, axisB, -normal, out Vector3 b0, out Vector3 b1);
            ClosestPoints(a0, a1, b0, b1, out Vector3 pa, out Vector3 pb);
            return new List<Vector3> { (pa + pb) * 0.5f };
        }

        bool referenceIsA = axisA >= 0;
        OBB reference = referenceIsA ? a : b;

        OBB incident = referenceIsA ? b : a;

        int referenceAxis = referenceIsA ? axisA : axisB;
        Vector3 referenceNormal = referenceIsA ? normal : -normal;
        Vector3 referenceCenter = reference.Center + referenceNormal * Extent(reference, referenceAxis);

        int incidentAxis = 0;
        for (int i = 1; i < 3; i++)
            if (MathF.Abs(Vector3.Dot(incident.Axes[i], referenceNormal)) >
                MathF.Abs(Vector3.Dot(incident.Axes[incidentAxis], referenceNormal)))
                incidentAxis = i;

        float incidentSign = Vector3.Dot(incident.Axes[incidentAxis], referenceNormal) > 0f ? -1f : 1f;
        Vector3 incidentCenter = incident.Center + incident.Axes[incidentAxis] * (Extent(incident, incidentAxis) * incidentSign);

        int iu = (incidentAxis + 1) % 3;
        int iv = (incidentAxis + 2) % 3;

        Vector3 u = incident.Axes[iu] * Extent(incident, iu);
        Vector3 v = incident.Axes[iv] * Extent(incident, iv);

        var polygon = new List<Vector3> { incidentCenter - u - v, incidentCenter + u - v, incidentCenter + u + v, incidentCenter - u + v };

        // Clip the incident face to the four side planes of the reference face.
        int ru = (referenceAxis + 1) % 3;
        int rv = (referenceAxis + 2) % 3;

        polygon = Clip(polygon, referenceCenter, reference.Axes[ru], Extent(reference, ru));
        polygon = Clip(polygon, referenceCenter, -reference.Axes[ru], Extent(reference, ru));
        polygon = Clip(polygon, referenceCenter, reference.Axes[rv], Extent(reference, rv));
        polygon = Clip(polygon, referenceCenter, -reference.Axes[rv], Extent(reference, rv));

        var contacts = new List<Vector3>();
        foreach (Vector3 point in polygon)
        {
            float separation = Vector3.Dot(point - referenceCenter, referenceNormal);

            if (separation > Epsilon) continue;

            Vector3 contact = point - referenceNormal * (separation * 0.5f);
            bool duplicate = false;

            foreach (Vector3 existing in contacts)
                if ((existing - contact).LengthSquared < Epsilon * Epsilon) { duplicate = true; break; }

            if (!duplicate) contacts.Add(contact);
        }
        return contacts;
    }

    private static float Extent(OBB box, int axis) => axis == 0 ? box.HalfExtents.X : axis == 1 ? box.HalfExtents.Y : box.HalfExtents.Z;

    // Keep points for which dot(point - origin, normal) <= extent.
    private static List<Vector3> Clip(List<Vector3> input, Vector3 origin, Vector3 normal, float extent)
    {
        var output = new List<Vector3>();

        if (input.Count == 0) return output;

        Vector3 previous = input[input.Count - 1];
        float previousDistance = Vector3.Dot(previous - origin, normal) - extent;

        foreach (Vector3 current in input)
        {
            float currentDistance = Vector3.Dot(current - origin, normal) - extent;

            bool previousInside = previousDistance <= 0f;
            bool currentInside = currentDistance <= 0f;

            if (previousInside != currentInside)
            {
                float t = previousDistance / (previousDistance - currentDistance);
                output.Add(previous + (current - previous) * t);
            }

            if (currentInside) output.Add(current);

            previous = current;
            previousDistance = currentDistance;
        }
        return output;
    }

    private static void GetSupportEdge(OBB box, int edgeAxis, Vector3 direction, out Vector3 p0, out Vector3 p1)
    {
        Vector3 center = box.Center;
        for (int i = 0; i < 3; i++)
        {
            if (i == edgeAxis) continue;
            float sign = Vector3.Dot(box.Axes[i], direction) >= 0f ? 1f : -1f;
            center += box.Axes[i] * (Extent(box, i) * sign);
        }
        Vector3 edge = box.Axes[edgeAxis] * Extent(box, edgeAxis);
        p0 = center - edge;
        p1 = center + edge;
    }

    private static void ClosestPoints(Vector3 p1, Vector3 q1, Vector3 p2, Vector3 q2, out Vector3 c1, out Vector3 c2)
    {
        Vector3 d1 = q1 - p1, d2 = q2 - p2, r = p1 - p2;
        float a = Vector3.Dot(d1, d1), e = Vector3.Dot(d2, d2), f = Vector3.Dot(d2, r);
        float s, t;

        if (a <= Epsilon && e <= Epsilon) { c1 = p1; c2 = p2; return; }

        if (a <= Epsilon) { s = 0f; t = Math.Clamp(f / e, 0f, 1f); }
        else
        {
            float c = Vector3.Dot(d1, r);
            if (e <= Epsilon) { t = 0f; s = Math.Clamp(-c / a, 0f, 1f); }
            else
            {
                float b = Vector3.Dot(d1, d2), denominator = a * e - b * b;

                s = denominator > Epsilon ? Math.Clamp((b * f - c * e) / denominator, 0f, 1f) : 0f;
                t = (b * s + f) / e;

                if (t < 0f) { t = 0f; s = Math.Clamp(-c / a, 0f, 1f); }
                else if (t > 1f) { t = 1f; s = Math.Clamp((b - c) / a, 0f, 1f); }
            }
        }
        c1 = p1 + d1 * s;
        c2 = p2 + d2 * t;
    }
}
