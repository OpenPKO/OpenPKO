using System.Collections.Generic;
using System.IO;
using OpenPKO.Contracts.Tables.Characters;

namespace OpenPKO.Contracts.Assets.Maps
{
    public class NavigationGraphBuilder(MapFile map, MovementTerrain terrain)
    {
        public const byte NoNode = byte.MaxValue;

        private readonly int _cellsAcross = map.ChunkSize * MapTile.CellsPerTile;

        private readonly List<MapCell> _centers = [];

        private readonly List<NavigationEdge> _edges = [];

        public NavigationGraph Build()
        {
            var counts = new byte[map.ChunkCountX * map.ChunkCountY];
            var firstNodes = new int[counts.Length];
            var previousRow = new byte[map.ChunkCountX][];
            var currentRow = new byte[map.ChunkCountX][];

            for (var chunkY = 0; chunkY < map.ChunkCountY; chunkY++)
            {
                for (var chunkX = 0; chunkX < map.ChunkCountX; chunkX++)
                {
                    var chunkIndex = (chunkY * map.ChunkCountX) + chunkX;
                    var origin = new MapCell(checked((ushort)(chunkX * _cellsAcross)),
                        checked((ushort)(chunkY * _cellsAcross)));
                    var nodes = new byte[_cellsAcross * _cellsAcross];
                    var count = LabelNodes(map.Chunks[chunkX, chunkY], chunkX, chunkY, map.ChunkSize,
                        map.Width, map.Height, terrain, nodes);

                    counts[chunkIndex] = (byte)count;
                    firstNodes[chunkIndex] = _centers.Count;

                    AddCenters(nodes, count, origin);

                    if (chunkX > 0)
                    {
                        AddEdges(new Border(currentRow[chunkX - 1], firstNodes[chunkIndex - 1], nodes,
                            firstNodes[chunkIndex], origin, IsVertical: true));
                    }

                    if (chunkY > 0)
                    {
                        AddEdges(new Border(previousRow[chunkX], firstNodes[chunkIndex - map.ChunkCountX],
                            nodes, firstNodes[chunkIndex], origin, IsVertical: false));
                    }

                    currentRow[chunkX] = nodes;
                }

                var finishedRow = previousRow;

                previousRow = currentRow;
                currentRow = finishedRow;
            }

            return new NavigationGraph(counts, _centers.ToArray(), _edges.ToArray());
        }

        public static int LabelNodes(MapChunk chunk, int chunkX, int chunkY, int chunkSize, int tileCountX,
            int tileCountY, MovementTerrain terrain, byte[] nodes)
        {
            var cellsAcross = chunkSize * MapTile.CellsPerTile;
            var cellsInMapX = (tileCountX - (chunkX * chunkSize)) * MapTile.CellsPerTile;
            var cellsInMapY = (tileCountY - (chunkY * chunkSize)) * MapTile.CellsPerTile;
            var isOpen = new bool[nodes.Length];
            var pending = new int[nodes.Length];
            var count = 0;

            for (var index = 0; index < nodes.Length; index++)
            {
                isOpen[index] = IsWalkable(chunk, chunkSize, index % cellsAcross, index / cellsAcross, cellsInMapX,
                    cellsInMapY, terrain);
                nodes[index] = NoNode;
            }

            for (var start = 0; start < nodes.Length; start++)
            {
                if (!isOpen[start] || nodes[start] != NoNode)
                {
                    continue;
                }

                if (count == NoNode)
                {
                    throw new InvalidDataException($"A chunk has more than {NoNode} nodes.");
                }

                var number = (byte)count++;
                var pendingCount = 0;

                nodes[start] = number;
                pending[pendingCount++] = start;

                while (pendingCount > 0)
                {
                    var index = pending[--pendingCount];
                    var cellX = index % cellsAcross;
                    var cellY = index / cellsAcross;

                    if (cellX > 0)
                    {
                        pendingCount = Push(isOpen, nodes, pending, pendingCount, index - 1, number);
                    }

                    if (cellX < cellsAcross - 1)
                    {
                        pendingCount = Push(isOpen, nodes, pending, pendingCount, index + 1, number);
                    }

                    if (cellY > 0)
                    {
                        pendingCount = Push(isOpen, nodes, pending, pendingCount, index - cellsAcross, number);
                    }

                    if (cellY < cellsAcross - 1)
                    {
                        pendingCount = Push(isOpen, nodes, pending, pendingCount, index + cellsAcross, number);
                    }
                }
            }

            return count;
        }

        private static bool IsWalkable(MapChunk chunk, int chunkSize, int cellX, int cellY, int cellsInMapX,
            int cellsInMapY, MovementTerrain terrain)
        {
            if (cellX >= cellsInMapX || cellY >= cellsInMapY)
            {
                return false;
            }

            var tile = chunk?.Tiles[((cellY / MapTile.CellsPerTile) * chunkSize) + (cellX / MapTile.CellsPerTile)]
                       ?? default;

            return tile.IsWalkable(cellX, cellY, terrain);
        }

        private static int Push(bool[] isOpen, byte[] nodes, int[] pending, int pendingCount, int index,
            byte number)
        {
            if (!isOpen[index] || nodes[index] != NoNode)
            {
                return pendingCount;
            }

            nodes[index] = number;
            pending[pendingCount] = index;

            return pendingCount + 1;
        }

        private void AddCenters(byte[] nodes, int count, MapCell origin)
        {
            var sums = new CellSum[count];

            for (var index = 0; index < nodes.Length; index++)
            {
                var number = nodes[index];

                if (number != NoNode)
                {
                    sums[number] = new CellSum(sums[number].Count + 1, sums[number].X + (index % _cellsAcross),
                        sums[number].Y + (index / _cellsAcross));
                }
            }

            foreach (var sum in sums)
            {
                _centers.Add(new MapCell((ushort)(origin.X + (sum.X / sum.Count)),
                    (ushort)(origin.Y + (sum.Y / sum.Count))));
            }
        }

        private void AddEdges(Border border)
        {
            var runs = new List<Run>();
            var longest = new Dictionary<NodePair, int>();
            var run = new Run(new NodePair(NoNode, NoNode), 0, 0);

            for (var position = 0; position <= _cellsAcross; position++)
            {
                var pair = position < _cellsAcross
                    ? border.PairAt(position, _cellsAcross)
                    : new NodePair(NoNode, NoNode);

                if (pair == run.Pair && run.Length > 0)
                {
                    run = run with { Length = run.Length + 1 };

                    continue;
                }

                if (run.Length > 0)
                {
                    if (!longest.TryGetValue(run.Pair, out var best))
                    {
                        longest[run.Pair] = runs.Count;
                        runs.Add(run);
                    }
                    else if (run.Length > runs[best].Length)
                    {
                        runs[best] = run;
                    }
                }

                run = new Run(pair, position, pair.IsTouching ? 1 : 0);
            }

            foreach (var touching in runs)
            {
                var middle = touching.Start + ((touching.Length - 1) / 2);

                _edges.Add(new NavigationEdge(border.FirstBefore + touching.Pair.Before,
                    border.FirstAfter + touching.Pair.After, border.CellBefore(middle)));
            }
        }

        private readonly record struct CellSum(int Count, long X, long Y);

        private readonly record struct NodePair(byte Before, byte After)
        {
            public bool IsTouching => Before != NoNode && After != NoNode;
        }

        private readonly record struct Run(NodePair Pair, int Start, int Length);

        private readonly record struct Border(
            byte[] Before,
            int FirstBefore,
            byte[] After,
            int FirstAfter,
            MapCell OriginAfter,
            bool IsVertical)
        {
            public NodePair PairAt(int position, int cellsAcross)
            {
                var pair = IsVertical
                    ? new NodePair(Before[(position * cellsAcross) + cellsAcross - 1],
                        After[position * cellsAcross])
                    : new NodePair(Before[((cellsAcross - 1) * cellsAcross) + position], After[position]);

                return pair.IsTouching
                    ? pair
                    : new NodePair(NoNode, NoNode);
            }

            public MapCell CellBefore(int position)
            {
                return IsVertical
                    ? new MapCell((ushort)(OriginAfter.X - 1), (ushort)(OriginAfter.Y + position))
                    : new MapCell((ushort)(OriginAfter.X + position), (ushort)(OriginAfter.Y - 1));
            }
        }
    }
}
