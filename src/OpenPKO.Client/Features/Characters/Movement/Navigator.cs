using System;
using System.Collections.Generic;
using Godot;
using OpenPKO.Client.Features.Maps;
using OpenPKO.Contracts.Assets.Maps;
using OpenPKO.Contracts.Tables.Characters;

namespace OpenPKO.Client.Features.Characters.Movement;

public class Navigator(MapGrid mapGrid, MovementTerrain terrain, Pathfinder pathfinder)
{
    private const int LegChunkCount = 8;

    private const int JumpChunkCount = 8;

    private const int TargetSearchRadius = 8 * MapTile.CellsPerTile;

    private const int RetryCount = 2;

    private const int NoEdge = -1;

    private static readonly TimeSpan StillTime = TimeSpan.FromMilliseconds(500);

    private readonly List<Vector2I> _routeChunks = [];

    private readonly List<Vector2> _crossings = [];

    private Vector2 _lastPosition;

    private Vector2 _legStart;

    private Vector2 _waypoint;

    private int _legEnd;

    private bool _isWaypointPending;

    private TimeSpan _stillTime;

    private int _retryCount;

    public Vector2? Target { get; private set; }

    private int CellsPerChunk => mapGrid.ChunkSize * MapTile.CellsPerTile;

    private float ChunkLength => mapGrid.ChunkSize;

    public bool TryStart(Vector2 position, Vector2 target)
    {
        Stop();

        if (FindNearestWalkableCell(Pathfinder.ToCell(target)) is not { } targetCell
            || !TryFindRoute(position, targetCell))
        {
            return false;
        }

        Target = targetCell == Pathfinder.ToCell(target) ? target : Pathfinder.ToCenter(targetCell);
        _lastPosition = position;
        _legEnd = -1;
        _isWaypointPending = true;

        ResetStillTime();

        return true;
    }

    public NavigationStep Update(Vector2 position, bool isMoving, TimeSpan elapsed)
    {
        if (Target is not { } target)
        {
            return NavigationStep.None;
        }

        var hasMoved = !position.IsEqualApprox(_lastPosition);
        var jump = position.DistanceTo(_lastPosition);

        _lastPosition = position;

        if (jump > JumpChunkCount * ChunkLength)
        {
            Stop();

            return NavigationStep.None;
        }

        if (Pathfinder.IsNear(position, target))
        {
            Stop();

            return new NavigationStep(HasArrived: true);
        }

        if (_isWaypointPending || IsLegEnding(position))
        {
            _isWaypointPending = false;

            do
            {
                SelectWaypoint(position);
            } while (IsLegEnding(position));

            ResetStillTime();

            return GiveWaypoint(position);
        }

        if (!isMoving && !position.IsEqualApprox(_legStart))
        {
            ResetStillTime();

            return GiveWaypoint(position);
        }

        if (hasMoved)
        {
            ResetStillTime();

            return NavigationStep.None;
        }

        _stillTime += elapsed;

        if (_stillTime < StillTime)
        {
            return NavigationStep.None;
        }

        _stillTime = TimeSpan.Zero;

        if (_retryCount >= RetryCount)
        {
            Stop();

            return new NavigationStep(IsStuck: true);
        }

        _retryCount++;

        return GiveWaypoint(position);
    }

    public void Stop()
    {
        Target = null;

        _routeChunks.Clear();
        _crossings.Clear();
    }

    private static float MeasureDistance(MapCell from, MapCell to)
    {
        return new Vector2(from.X, from.Y).DistanceTo(new Vector2(to.X, to.Y));
    }

    private Vector2I? FindNearestWalkableCell(Vector2I cell)
    {
        if (mapGrid.IsWalkable(cell.X, cell.Y, terrain))
        {
            return cell;
        }

        Vector2I? nearest = null;
        var nearestDistance = (TargetSearchRadius * TargetSearchRadius) + 1;

        for (var offsetY = -TargetSearchRadius; offsetY <= TargetSearchRadius; offsetY++)
        {
            for (var offsetX = -TargetSearchRadius; offsetX <= TargetSearchRadius; offsetX++)
            {
                var distance = (offsetX * offsetX) + (offsetY * offsetY);

                if (distance < nearestDistance && mapGrid.IsWalkable(cell.X + offsetX, cell.Y + offsetY, terrain))
                {
                    nearest = cell + new Vector2I(offsetX, offsetY);
                    nearestDistance = distance;
                }
            }
        }

        return nearest;
    }

    private bool TryFindRoute(Vector2 position, Vector2I targetCell)
    {
        if (mapGrid.FindNavigationGraph(terrain) is not { } graph)
        {
            return true;
        }

        return FindNearestWalkableCell(Pathfinder.ToCell(position)) is { } startCell
               && mapGrid.FindNavigationNode(startCell, terrain) is { } start
               && mapGrid.FindNavigationNode(targetCell, terrain) is { } goal
               && SearchGraph(graph, start, goal);
    }

    private bool SearchGraph(NavigationGraph graph, int start, int goal)
    {
        var centers = graph.Centers;
        var costs = new Dictionary<int, float> { [start] = 0f };
        var parentEdges = new Dictionary<int, int> { [start] = NoEdge };
        var closed = new HashSet<int>();
        var frontier = new PriorityQueue<int, float>();

        frontier.Enqueue(start, MeasureDistance(centers[start], centers[goal]));

        while (frontier.TryDequeue(out var node, out _))
        {
            if (node == goal)
            {
                TraceRoute(graph, goal, parentEdges);

                return true;
            }

            if (!closed.Add(node))
            {
                continue;
            }

            foreach (var edgeIndex in graph.ListEdgeIndexes(node))
            {
                var edge = graph.Edges[edgeIndex];
                var neighbor = edge.First == node ? edge.Second : edge.First;
                var cost = costs[node] + MeasureDistance(centers[node], centers[neighbor]);

                if (costs.TryGetValue(neighbor, out var knownCost) && cost >= knownCost)
                {
                    continue;
                }

                costs[neighbor] = cost;
                parentEdges[neighbor] = edgeIndex;
                frontier.Enqueue(neighbor, cost + MeasureDistance(centers[neighbor], centers[goal]));
            }
        }

        return false;
    }

    private void TraceRoute(NavigationGraph graph, int goal, Dictionary<int, int> parentEdges)
    {
        var node = goal;

        while (true)
        {
            var center = graph.Centers[node];

            _routeChunks.Add(new Vector2I(center.X, center.Y) / CellsPerChunk);

            var edgeIndex = parentEdges[node];

            if (edgeIndex == NoEdge)
            {
                break;
            }

            var edge = graph.Edges[edgeIndex];

            _crossings.Add(Pathfinder.ToCenter(new Vector2I(edge.Crossing.X, edge.Crossing.Y)));
            node = edge.First == node ? edge.Second : edge.First;
        }

        _routeChunks.Reverse();
        _crossings.Reverse();
    }

    private void SelectWaypoint(Vector2 position)
    {
        var first = _legEnd + 1;
        var last = _crossings.Count - first <= LegChunkCount ? _crossings.Count : first + LegChunkCount - 1;
        var end = last;

        while (end > first && !FitsSearchWindow(position, end))
        {
            end--;
        }

        _legEnd = end;
        _waypoint = FindLegPoint(end);
    }

    private Vector2 FindLegPoint(int legEnd)
    {
        return legEnd < _crossings.Count ? _crossings[legEnd] : Target!.Value;
    }

    private bool FitsSearchWindow(Vector2 position, int legEnd)
    {
        if (pathfinder.MeasureSearchWindow(position, FindLegPoint(legEnd)) is not { } window
            || !window.Encloses(MeasureChunkCells(Pathfinder.ToCell(position) / CellsPerChunk)))
        {
            return false;
        }

        for (var index = Math.Max(_legEnd, 0); index <= Math.Min(legEnd + 1, _crossings.Count); index++)
        {
            if (!window.Encloses(MeasureChunkCells(_routeChunks[index])))
            {
                return false;
            }
        }

        return true;
    }

    private Rect2I MeasureChunkCells(Vector2I chunk)
    {
        return new Rect2I(chunk * CellsPerChunk, CellsPerChunk, CellsPerChunk);
    }

    private bool IsLegEnding(Vector2 position)
    {
        // TODO: Measure the rest of the leg along the path, not as a straight line to the waypoint.
        return _legEnd < _crossings.Count && position.DistanceTo(_waypoint) <= ChunkLength;
    }

    private NavigationStep GiveWaypoint(Vector2 position)
    {
        _legStart = position;

        return new NavigationStep(_waypoint);
    }

    private void ResetStillTime()
    {
        _stillTime = TimeSpan.Zero;
        _retryCount = 0;
    }
}
