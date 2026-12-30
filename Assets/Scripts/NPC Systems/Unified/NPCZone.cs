using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace NPC_Systems
{
    /// <summary>
    /// Defines a walkable zone that NPCs can roam inside.
    ///
    /// Two modes:
    ///  - Circle:   uses <see cref="Radius"/> around this transform (default).
    ///  - Polygon:  uses <see cref="Polygon"/> points (local XZ space) once 3+
    ///              points exist. Draw/edit them in the Scene view — select the
    ///              zone, press "Edit Polygon", then Shift+Click to add points,
    ///              drag points to move them, Delete removes the selected point.
    ///
    /// Attach to an empty GameObject per area of your level. NPCs pick random
    /// walkable points inside via <see cref="GetRandomPoint"/>.
    /// </summary>
    public class NPCZone : MonoBehaviour
    {
        [Tooltip("Circle radius used when no polygon is defined.")]
        public float Radius = 20f;

        [Tooltip("Polygon outline in local space (XZ plane). 3+ points enables polygon mode.")]
        public List<Vector3> Polygon = new List<Vector3>();

        /// <summary>True when the zone is defined by a polygon outline.</summary>
        public bool IsPolygon => Polygon != null && Polygon.Count >= 3;

        /// <summary>Number of polygon points (0 when in circle mode).</summary>
        public int PointCount => Polygon != null ? Polygon.Count : 0;

        /// <summary>
        /// Radius of the largest circle centered on the zone that stays inside it.
        /// For polygon zones this is half the smaller bounds extent, minus a margin.
        /// </summary>
        public float InnerRadius
        {
            get
            {
                if (!IsPolygon)
                    return Radius;

                GetLocalBounds(out Vector3 min, out Vector3 max);
                return Mathf.Max(1f, Mathf.Min(max.x - min.x, max.z - min.z) * 0.5f - 1f);
            }
        }

        #region Containment

        /// <summary>Whether a world position lies inside this zone.</summary>
        public bool Contains(Vector3 worldPosition)
        {
            Vector3 local = transform.InverseTransformPoint(worldPosition);

            if (IsPolygon)
                return PointInPolygon(new Vector2(local.x, local.z));

            return new Vector2(local.x, local.z).sqrMagnitude <= Radius * Radius;
        }

        bool PointInPolygon(Vector2 p)
        {
            bool inside = false;
            int n = Polygon.Count;

            for (int i = 0, j = n - 1; i < n; j = i++)
            {
                Vector2 a = new Vector2(Polygon[i].x, Polygon[i].z);
                Vector2 b = new Vector2(Polygon[j].x, Polygon[j].z);

                if ((a.y > p.y) != (b.y > p.y) &&
                    p.x < (b.x - a.x) * (p.y - a.y) / (b.y - a.y) + a.x)
                {
                    inside = !inside;
                }
            }

            return inside;
        }

        #endregion

        #region Random Points

        /// <summary>
        /// Returns a random walkable point inside this zone.
        /// Falls back to the zone center if nothing valid is found.
        /// </summary>
        public Vector3 GetRandomPoint()
        {
            for (int i = 0; i < 60; i++)
            {
                Vector3 candidate = RandomPointInBounds();

                if (Contains(candidate) &&
                    NavMesh.SamplePosition(candidate, out NavMeshHit hit, 3f, NavMesh.AllAreas))
                {
                    return hit.position;
                }
            }

            return SampleNavMesh(transform.position, 5f);
        }

        /// <summary>
        /// Returns a random walkable point near <paramref name="center"/>.
        /// When <paramref name="stayInZone"/> is true the result is clamped to
        /// this zone; pass false for "misbehaving" NPCs that wander off-zone.
        /// </summary>
        public Vector3 GetRandomPointNear(Vector3 center, float radius, bool stayInZone = true)
        {
            for (int i = 0; i < 40; i++)
            {
                Vector3 offset = Random.insideUnitSphere * radius;
                offset.y = 0f;
                Vector3 candidate = center + offset;

                if (NavMesh.SamplePosition(candidate, out NavMeshHit hit, 2f, NavMesh.AllAreas) &&
                    (!stayInZone || Contains(hit.position)))
                {
                    return hit.position;
                }
            }

            return GetRandomPoint();
        }

        /// <summary>
        /// Returns a random walkable point on the zone's perimeter —
        /// along a polygon edge for polygon zones, on the circumference
        /// for circle zones. Nudge inward by <paramref name="inset"/> so
        /// the point stays inside the walkable area.
        /// </summary>
        public Vector3 GetEdgePoint(float inset = 1.5f)
        {
            Vector3 edge = SampleEdgePoint(inset);

            for (int i = 0; i < 20; i++)
            {
                Vector3 jitter = edge + new Vector3(
                    Random.Range(-1f, 1f), 0f, Random.Range(-1f, 1f));

                if (NavMesh.SamplePosition(jitter, out NavMeshHit hit, 2f, NavMesh.AllAreas) &&
                    Contains(hit.position))
                {
                    return hit.position;
                }
            }

            return SampleNavMesh(edge, 3f);
        }

        /// <summary>Raw point on the perimeter (before navmesh snapping).</summary>
        Vector3 SampleEdgePoint(float inset)
        {
            float length = GetPerimeterLength();
            return GetPerimeterPointAt(Random.value * length, inset);
        }

        /// <summary>
        /// Total perimeter length in local space.
        /// </summary>
        float GetPerimeterLength()
        {
            if (!IsPolygon)
                return 2f * Mathf.PI * Radius;

            float length = 0f;

            for (int i = 0; i < Polygon.Count; i++)
            {
                Vector2 a = new Vector2(Polygon[i].x, Polygon[i].z);
                Vector2 b = new Vector2(
                    Polygon[(i + 1) % Polygon.Count].x,
                    Polygon[(i + 1) % Polygon.Count].z);

                length += Vector2.Distance(a, b);
            }

            return length;
        }

        /// <summary>
        /// Finds the closest position along the perimeter to a world position.
        /// </summary>
        float GetPerimeterCoordinate(Vector3 worldPosition)
        {
            Vector3 local = transform.InverseTransformPoint(worldPosition);

            if (!IsPolygon)
            {
                float angle = Mathf.Atan2(local.z, local.x);
                return Mathf.Repeat(angle, Mathf.PI * 2f) * Radius;
            }

            float bestDistance = float.MaxValue;
            float bestCoordinate = 0f;
            float travelled = 0f;

            for (int i = 0; i < Polygon.Count; i++)
            {
                Vector2 a = new Vector2(Polygon[i].x, Polygon[i].z);
                Vector2 b = new Vector2(
                    Polygon[(i + 1) % Polygon.Count].x,
                    Polygon[(i + 1) % Polygon.Count].z);

                Vector2 edge = b - a;
                float length = edge.magnitude;

                float t = length > 0.001f
                    ? Mathf.Clamp01(Vector2.Dot(
                        new Vector2(local.x, local.z) - a, edge) /
                        (length * length))
                    : 0f;

                Vector2 closest = a + edge * t;
                float distance = (new Vector2(local.x, local.z) - closest).sqrMagnitude;

                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    bestCoordinate = travelled + length * t;
                }

                travelled += length;
            }

            return bestCoordinate;
        }

        /// <summary>
        /// Gets a position along the perimeter, nudged slightly inward.
        /// </summary>
        Vector3 GetPerimeterPointAt(float distance, float inset)
        {
            float total = GetPerimeterLength();

            if (total <= 0.001f)
                return transform.position;

            distance = Mathf.Repeat(distance, total);

            if (!IsPolygon)
            {
                float angle = distance / Radius;

                float r = Mathf.Max(0.5f, Radius - inset);

                return transform.TransformPoint(new Vector3(
                    Mathf.Cos(angle) * r,
                    0f,
                    Mathf.Sin(angle) * r));
            }

            float travelled = 0f;

            // Determine polygon winding.
            float signedArea = 0f;

            for (int i = 0; i < Polygon.Count; i++)
            {
                Vector3 a = Polygon[i];
                Vector3 b = Polygon[(i + 1) % Polygon.Count];

                signedArea += a.x * b.z - b.x * a.z;
            }

            for (int i = 0; i < Polygon.Count; i++)
            {
                Vector2 a = new Vector2(Polygon[i].x, Polygon[i].z);
                Vector2 b = new Vector2(
                    Polygon[(i + 1) % Polygon.Count].x,
                    Polygon[(i + 1) % Polygon.Count].z);

                Vector2 edge = b - a;
                float length = edge.magnitude;

                if (distance <= travelled + length && length > 0.001f)
                {
                    float t = (distance - travelled) / length;
                    Vector2 point = Vector2.Lerp(a, b, t);

                    // Calculate the inward-facing edge normal.
                    Vector2 inward = signedArea > 0f
                        ? new Vector2(-edge.y, edge.x).normalized
                        : new Vector2(edge.y, -edge.x).normalized;

                    point += inward * inset;

                    return transform.TransformPoint(
                        new Vector3(point.x, 0f, point.y));
                }

                travelled += length;
            }

            return transform.position;
        }

        /// <summary>
        /// Generates a sequence of waypoints along the perimeter.
        /// NPCs first approach their nearest edge, then follow the
        /// shorter direction around the perimeter to their destination.
        /// </summary>
        public List<Vector3> GetPerimeterRoute(
            Vector3 from,
            Vector3 destination,
            float waypointSpacing = 2f,
            float inset = 1.5f)
        {
            List<Vector3> route = new List<Vector3>();

            float length = GetPerimeterLength();

            if (length <= 0.001f)
                return route;

            float start = GetPerimeterCoordinate(from);
            float end = GetPerimeterCoordinate(destination);

            float forward = Mathf.Repeat(end - start, length);

            // Choose the shorter direction around the perimeter.
            float delta = forward <= length - forward
                ? forward
                : forward - length;

            Vector3 nearestEdge = GetPerimeterPointAt(start, inset);

            // First approach the nearest perimeter position.
            if (Vector3.Distance(from, nearestEdge) > 0.75f)
                route.Add(SampleNavMesh(nearestEdge, 2f));

            int steps = Mathf.Max(
                1,
                Mathf.CeilToInt(
                    Mathf.Abs(delta) / Mathf.Max(0.5f, waypointSpacing)));

            // Follow the perimeter towards the assigned destination.
            for (int i = 1; i <= steps; i++)
            {
                float coordinate = start + delta * (i / (float)steps);

                Vector3 point = GetPerimeterPointAt(coordinate, inset);
                Vector3 sampled = SampleNavMesh(point, 2f);

                if (route.Count == 0 ||
                    Vector3.Distance(route[route.Count - 1], sampled) > 0.25f)
                {
                    route.Add(sampled);
                }
            }

            return route;
        }

        /// <summary>Random point inside the zone's local bounds (may be outside the shape).</summary>
        public Vector3 RandomPointInBounds()
        {
            GetLocalBounds(out Vector3 min, out Vector3 max);

            float x = Random.Range(min.x, max.x);
            float z = Random.Range(min.z, max.z);

            return transform.TransformPoint(new Vector3(x, 0f, z));
        }

        void GetLocalBounds(out Vector3 min, out Vector3 max)
        {
            if (IsPolygon)
            {
                min = new Vector3(float.MaxValue, 0f, float.MaxValue);
                max = new Vector3(float.MinValue, 0f, float.MinValue);

                foreach (Vector3 p in Polygon)
                {
                    min.x = Mathf.Min(min.x, p.x);
                    min.z = Mathf.Min(min.z, p.z);
                    max.x = Mathf.Max(max.x, p.x);
                    max.z = Mathf.Max(max.z, p.z);
                }
            }
            else
            {
                min = new Vector3(-Radius, 0f, -Radius);
                max = new Vector3(Radius, 0f, Radius);
            }
        }

        static Vector3 SampleNavMesh(Vector3 position, float maxDistance)
        {
            return NavMesh.SamplePosition(position, out NavMeshHit hit, maxDistance, NavMesh.AllAreas)
                ? hit.position
                : position;
        }

        #endregion

        #region Gizmos

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.2f, 0.6f, 1f, 0.9f);

            if (IsPolygon)
            {
                for (int i = 0; i < Polygon.Count; i++)
                {
                    Vector3 a = transform.TransformPoint(Polygon[i]);
                    Vector3 b = transform.TransformPoint(Polygon[(i + 1) % Polygon.Count]);
                    Gizmos.DrawLine(a, b);
                }

                // fan fill so the area reads clearly
                Vector3 center = transform.position;
                for (int i = 0; i < Polygon.Count; i++)
                {
                    Vector3 a = transform.TransformPoint(Polygon[i]);
                    Vector3 b = transform.TransformPoint(Polygon[(i + 1) % Polygon.Count]);
                    Gizmos.DrawLine(center, a);
                    Gizmos.DrawLine(center, b);
                }
            }
            else
            {
                Gizmos.DrawWireSphere(transform.position, Radius);
            }
        }

        #endregion
    }
}
