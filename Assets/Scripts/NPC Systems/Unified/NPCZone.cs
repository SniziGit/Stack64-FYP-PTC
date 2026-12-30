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
