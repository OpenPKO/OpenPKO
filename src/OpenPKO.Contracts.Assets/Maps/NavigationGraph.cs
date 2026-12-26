using System;
using System.Collections.Generic;

namespace OpenPKO.Contracts.Assets.Maps
{
    public class NavigationGraph
    {
        private readonly byte[] _nodeCounts;

        private readonly MapCell[] _centers;

        private readonly NavigationEdge[] _edges;

        private readonly int[] _firstNodes;

        private readonly int[] _edgeStarts;

        private readonly int[] _edgeIndexes;

        public NavigationGraph(byte[] nodeCounts, MapCell[] centers, NavigationEdge[] edges)
        {
            _nodeCounts = nodeCounts;
            _centers = centers;
            _edges = edges;
            _firstNodes = new int[nodeCounts.Length];
            _edgeStarts = new int[centers.Length + 1];
            _edgeIndexes = new int[2 * edges.Length];

            for (var chunk = 1; chunk < nodeCounts.Length; chunk++)
            {
                _firstNodes[chunk] = _firstNodes[chunk - 1] + nodeCounts[chunk - 1];
            }

            foreach (var edge in edges)
            {
                _edgeStarts[edge.First + 1]++;
                _edgeStarts[edge.Second + 1]++;
            }

            for (var node = 0; node < centers.Length; node++)
            {
                _edgeStarts[node + 1] += _edgeStarts[node];
            }

            var filled = new int[centers.Length];

            for (var index = 0; index < edges.Length; index++)
            {
                _edgeIndexes[_edgeStarts[edges[index].First] + filled[edges[index].First]++] = index;
                _edgeIndexes[_edgeStarts[edges[index].Second] + filled[edges[index].Second]++] = index;
            }
        }

        public IReadOnlyList<byte> NodeCounts => _nodeCounts;
        public IReadOnlyList<MapCell> Centers => _centers;
        public IReadOnlyList<NavigationEdge> Edges => _edges;

        public int FindFirstNode(int chunkIndex)
        {
            return _firstNodes[chunkIndex];
        }

        public ReadOnlySpan<int> ListEdgeIndexes(int node)
        {
            return _edgeIndexes.AsSpan(_edgeStarts[node], _edgeStarts[node + 1] - _edgeStarts[node]);
        }
    }
}
