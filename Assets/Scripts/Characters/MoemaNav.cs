using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Dreamscape.Characters
{
    /// <summary>
    /// Mapa de pisos da fase para a Moema. Cada colisor com topo andável vira um nó; dois pisos se ligam quando
    /// ela alcança um a partir do outro com o pulo duplo (vão e subida limitados) sem parede no caminho.
    /// Usado quando o rastro do jogador passa por onde não há mais chão (piso falso que caiu, pisos que cederam):
    /// ela procura outro caminho, pulando de piso em piso.
    /// </summary>
    public static class MoemaNav
    {
        public const float MaxGap = 5f;
        public const float MaxRise = 2.6f;
        public const float MaxDrop = 12f;
        const float TakeoffInset = 0.35f;
        const float LandingInset = 0.6f;

        public sealed class Floor
        {
            public Collider collider;
            public Bounds bounds;
            public readonly List<Edge> edges = new List<Edge>();

            // ainda está lá: colisor ligado e no lugar (pisos que cedem desligam o colisor e caem)
            public bool Valid => collider != null && collider.enabled && collider.gameObject.activeInHierarchy &&
                                 Mathf.Abs(collider.bounds.max.y - bounds.max.y) < 0.5f;
        }

        public struct Edge
        {
            public Floor to;
            public Vector3 takeoff, landing;
            public bool jump;
        }

        /// <summary>Um trecho da rota: andar até <see cref="takeoff"/> e dali pular (ou andar) até <see cref="landing"/>.</summary>
        public struct Hop
        {
            public Vector3 takeoff, landing;
            public bool jump;
        }

        static Scene builtFor;
        static List<Floor> floors;
        static readonly Dictionary<Collider, Floor> byCollider = new Dictionary<Collider, Floor>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            builtFor = default;
            floors = null;
            byCollider.Clear();
        }

        static void EnsureBuilt()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (floors != null && builtFor == scene)
                return;
            builtFor = scene;
            floors = new List<Floor>();
            byCollider.Clear();
            foreach (var col in Object.FindObjectsByType<Collider>(FindObjectsInactive.Exclude))
            {
                if (col.isTrigger || !col.enabled || col is CharacterController)
                    continue;
                if (col.GetComponentInParent<PlayerInputController>() != null || col.GetComponentInParent<MoemaChaser>() != null)
                    continue;
                Bounds b = col.bounds;
                if (b.size.x < 0.9f || b.size.z < 0.9f || b.size.x > 120f || b.size.z > 120f)
                    continue;
                // topo andável: um raio de cima, no centro, acerta este colisor com a normal para cima
                var down = new Ray(new Vector3(b.center.x, b.max.y + 0.3f, b.center.z), Vector3.down);
                if (!col.Raycast(down, out RaycastHit hit, b.size.y + 0.6f) || hit.normal.y < 0.75f)
                    continue;
                var floor = new Floor { collider = col, bounds = b };
                floors.Add(floor);
                byCollider[col] = floor;
            }
            foreach (Floor a in floors)
                foreach (Floor b in floors)
                    if (a != b)
                        TryLink(a, b);
        }

        // liga a → b se o vão entre os retângulos (vistos de cima) e a subida couberem no pulo duplo dela
        static void TryLink(Floor a, Floor b)
        {
            Bounds ra = a.bounds, rb = b.bounds;
            Closest(ra.min.x, ra.max.x, rb.min.x, rb.max.x, out float ax, out float bx);
            Closest(ra.min.z, ra.max.z, rb.min.z, rb.max.z, out float az, out float bz);
            float gap = new Vector2(bx - ax, bz - az).magnitude;
            if (gap > MaxGap)
                return;
            Vector3 takeoff = Inset(ra, new Vector3(ax, 0f, az), TakeoffInset);
            Vector3 landing = Inset(rb, new Vector3(bx, 0f, bz), LandingInset);
            if (!Surface(a.collider, takeoff, out takeoff) || !Surface(b.collider, landing, out landing))
                return;
            float rise = landing.y - takeoff.y;
            if (rise > MaxRise || rise < -MaxDrop)
                return;
            // parede no meio (na altura do peito, nos dois extremos do pulo)
            Vector3 from = takeoff + Vector3.up * 1.1f, to = landing + Vector3.up * 1.1f;
            if (rise > 0f) from.y = to.y;
            float span = Vector3.Distance(from, to);
            if (span > 0.05f)
                foreach (RaycastHit h in Physics.RaycastAll(from, (to - from) / span, span, ~0, QueryTriggerInteraction.Ignore))
                    if (h.collider != a.collider && h.collider != b.collider && !(h.collider is CharacterController))
                        return;
            bool jump = gap > 0.3f || Mathf.Abs(rise) > 0.3f;
            a.edges.Add(new Edge { to = b, takeoff = takeoff, landing = landing, jump = jump });
        }

        // pontos mais próximos entre dois intervalos; se se sobrepõem, o meio da sobreposição
        static void Closest(float aMin, float aMax, float bMin, float bMax, out float a, out float b)
        {
            if (aMax < bMin) { a = aMax; b = bMin; }
            else if (bMax < aMin) { a = aMin; b = bMax; }
            else a = b = (Mathf.Max(aMin, bMin) + Mathf.Min(aMax, bMax)) * 0.5f;
        }

        // puxa o ponto para dentro do piso (sem passar do centro)
        static Vector3 Inset(Bounds r, Vector3 p, float inset)
        {
            float x = Mathf.Clamp(p.x, Mathf.Min(r.min.x + inset, r.center.x), Mathf.Max(r.max.x - inset, r.center.x));
            float z = Mathf.Clamp(p.z, Mathf.Min(r.min.z + inset, r.center.z), Mathf.Max(r.max.z - inset, r.center.z));
            return new Vector3(x, 0f, z);
        }

        static bool Surface(Collider col, Vector3 p, out Vector3 point)
        {
            Bounds b = col.bounds;
            var ray = new Ray(new Vector3(p.x, b.max.y + 0.3f, p.z), Vector3.down);
            if (col.Raycast(ray, out RaycastHit hit, b.size.y + 0.6f) && hit.normal.y > 0.6f)
            {
                point = hit.point;
                return true;
            }
            point = default;
            return false;
        }

        /// <summary>O piso logo abaixo do ponto (ignora o jogador e a Moema).</summary>
        public static Floor FloorUnder(Vector3 p, float maxDistance = 3f)
        {
            EnsureBuilt();
            RaycastHit[] hits = Physics.RaycastAll(p + Vector3.up * 0.5f, Vector3.down, maxDistance + 0.5f, ~0, QueryTriggerInteraction.Ignore);
            System.Array.Sort(hits, (x, y) => x.distance.CompareTo(y.distance));
            foreach (RaycastHit h in hits)
            {
                if (h.collider is CharacterController)
                    continue;
                if (byCollider.TryGetValue(h.collider, out Floor f) && f.Valid)
                    return f;
                return null;
            }
            return null;
        }

        /// <summary>
        /// Rota de pisos de <paramref name="from"/> até o piso de <paramref name="to"/>. Vazia se já estão no mesmo
        /// piso; false se não há caminho só com pulos.
        /// </summary>
        public static bool Route(Vector3 from, Vector3 to, List<Hop> hops)
        {
            hops.Clear();
            Floor start = FloorUnder(from), goal = FloorUnder(to);
            if (start == null || goal == null)
                return false;
            if (start == goal)
                return true;

            // Dijkstra com o ponto de chegada em cada piso (andar até a decolagem + pular)
            var cost = new Dictionary<Floor, float> { [start] = 0f };
            var arrival = new Dictionary<Floor, Vector3> { [start] = from };
            var via = new Dictionary<Floor, Edge>();
            var parent = new Dictionary<Floor, Floor>();
            var open = new List<Floor> { start };
            var done = new HashSet<Floor>();
            while (open.Count > 0)
            {
                int best = 0;
                for (int i = 1; i < open.Count; i++)
                    if (cost[open[i]] < cost[open[best]]) best = i;
                Floor cur = open[best];
                open.RemoveAt(best);
                if (!done.Add(cur))
                    continue;
                if (cur == goal)
                    break;
                foreach (Edge e in cur.edges)
                {
                    if (done.Contains(e.to) || !e.to.Valid)
                        continue;
                    float c = cost[cur] + Flat(arrival[cur] - e.takeoff) + Vector3.Distance(e.takeoff, e.landing) + (e.jump ? 1.5f : 0f);
                    if (!cost.TryGetValue(e.to, out float old) || c < old)
                    {
                        cost[e.to] = c;
                        arrival[e.to] = e.landing;
                        via[e.to] = e;
                        parent[e.to] = cur;
                        open.Add(e.to);
                    }
                }
            }
            if (!parent.ContainsKey(goal))
                return false;
            var chain = new List<Edge>();
            for (Floor f = goal; f != start; f = parent[f])
                chain.Add(via[f]);
            chain.Reverse();
            foreach (Edge e in chain)
                hops.Add(new Hop { takeoff = e.takeoff, landing = e.landing, jump = e.jump });
            return true;
        }

        static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;
    }
}
