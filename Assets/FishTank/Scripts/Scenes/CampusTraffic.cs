using System.Collections.Generic;
using UnityEngine;

namespace FishTank
{
    /// <summary>Road graph in map metres. OSM roads share their crossing points, so equal points are one node.</summary>
    public class PathNetwork
    {
        public readonly List<Vector2> Nodes = new List<Vector2>();
        /// <summary>Allowed driving directions; a one-way street is only linked forwards.</summary>
        public readonly List<List<int>> Links = new List<List<int>>();
        readonly List<List<int>> _neighbours = new List<List<int>>(); // both directions
        readonly Dictionary<Vector2Int, int> _index = new Dictionary<Vector2Int, int>();

        public void Add(List<Vector2> line, bool oneway)
        {
            for (int i = 0; i < line.Count - 1; i++)
            {
                int a = Node(line[i]), b = Node(line[i + 1]);
                if (a == b) continue;
                Link(Links, a, b);
                if (!oneway) Link(Links, b, a);
                Link(_neighbours, a, b);
                Link(_neighbours, b, a);
            }
        }

        static void Link(List<List<int>> links, int a, int b)
        {
            if (!links[a].Contains(b)) links[a].Add(b);
        }

        int Node(Vector2 p)
        {
            var key = new Vector2Int(Mathf.RoundToInt(p.x * 10f), Mathf.RoundToInt(p.y * 10f));
            if (_index.TryGetValue(key, out int i)) return i;
            _index[key] = Nodes.Count;
            Nodes.Add(p);
            Links.Add(new List<int>());
            _neighbours.Add(new List<int>());
            return Nodes.Count - 1;
        }

        /// <summary>Total road length connected to each node; short isolated pieces get no traffic.</summary>
        public float[] ConnectedLength()
        {
            var length = new float[Nodes.Count];
            var seen = new bool[Nodes.Count];
            for (int s = 0; s < Nodes.Count; s++)
            {
                if (seen[s]) continue;
                var group = new List<int> { s };
                seen[s] = true;
                float total = 0f;
                for (int i = 0; i < group.Count; i++)
                    foreach (int n in _neighbours[group[i]])
                    {
                        total += Vector2.Distance(Nodes[group[i]], Nodes[n]) / 2f;
                        if (!seen[n]) { seen[n] = true; group.Add(n); }
                    }
                foreach (int n in group) length[n] = total;
            }
            return length;
        }
    }

    /// <summary>Moves cars or people along a network; at each crossing they pick a random way on.</summary>
    public class CampusTraffic : MonoBehaviour
    {
        class Agent
        {
            public Transform Body;
            public int From, To;
            public float Travelled, Speed;
        }

        PathNetwork _net;
        float _scale, _z, _sideM;
        readonly List<Agent> _agents = new List<Agent>();
        readonly List<(int a, int b, float end)> _edges = new List<(int, int, float)>(); // end = running total length

        /// <param name="sideM">Distance kept to the right of the road centre line (Turkey drives on the right).</param>
        public void Init(PathNetwork net, float metersToMm, float z, float sideM)
        {
            _net = net; _scale = metersToMm; _z = z; _sideM = sideM;
        }

        /// <summary>Adds an agent on a random road piece; longer pieces are more likely.</summary>
        public void Spawn(IList<GameObject> bodies, float speedMps, float speedSpread, float minConnectedM, System.Random rng)
        {
            float[] connected = _net.ConnectedLength();
            float total = 0f;
            for (int a = 0; a < _net.Nodes.Count; a++)
                foreach (int b in _net.Links[a])
                    if (connected[a] >= minConnectedM) _edges.Add((a, b, total += Vector2.Distance(_net.Nodes[a], _net.Nodes[b])));
            if (_edges.Count == 0) return;

            foreach (GameObject body in bodies)
            {
                var agent = new Agent { Body = body.transform, Speed = speedMps * (1f + speedSpread * (2f * (float)rng.NextDouble() - 1f)) };
                _agents.Add(agent);
                PutOnRandomRoad(agent, (float)rng.NextDouble());
            }
        }

        void PutOnRandomRoad(Agent agent, float random01)
        {
            float pick = random01 * _edges[_edges.Count - 1].end;
            int i = 0;
            while (i < _edges.Count - 1 && _edges[i].end < pick) i++;
            (agent.From, agent.To, _) = _edges[i];
            agent.Travelled = 0f;
            Place(agent, 1f);
        }

        void Update()
        {
            float smoothing = 1f - Mathf.Exp(-4f * Time.deltaTime);
            foreach (Agent a in _agents)
            {
                float smooth = smoothing;
                a.Travelled += a.Speed * Time.deltaTime;
                float length = Vector2.Distance(_net.Nodes[a.From], _net.Nodes[a.To]);
                while (a.Travelled >= length)
                {
                    a.Travelled -= length;
                    int next = Next(a.From, a.To);
                    if (next < 0) { PutOnRandomRoad(a, Random.value); smooth = 1f; break; } // one-way road left the map
                    a.From = a.To;
                    a.To = next;
                    length = Vector2.Distance(_net.Nodes[a.From], _net.Nodes[a.To]);
                }
                Place(a, smooth);
            }
        }

        int Next(int from, int at)
        {
            List<int> links = _net.Links[at];
            bool canTurnBack = links.Contains(from);
            int options = links.Count - (canTurnBack ? 1 : 0);
            if (options == 0) return canTurnBack ? from : -1;
            int pick = Random.Range(0, options);
            foreach (int n in links) if (n != from && pick-- == 0) return n;
            return -1;
        }

        void Place(Agent a, float smooth)
        {
            Vector2 p = _net.Nodes[a.From], dir = (_net.Nodes[a.To] - p).normalized;
            p += dir * a.Travelled + new Vector2(dir.y, -dir.x) * _sideM;
            var target = new Vector3(p.x * _scale, p.y * _scale, _z);
            Quaternion heading = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f);
            // Smoothing rounds the corners.
            a.Body.localPosition = Vector3.Lerp(a.Body.localPosition, target, smooth);
            a.Body.localRotation = Quaternion.Slerp(a.Body.localRotation, heading, smooth);
        }
    }
}
