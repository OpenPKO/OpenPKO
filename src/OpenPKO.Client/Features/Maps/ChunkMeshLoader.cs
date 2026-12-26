using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Godot;
using Array = Godot.Collections.Array;

namespace OpenPKO.Client.Features.Maps;

public abstract partial class ChunkMeshLoader : Node3D, IChunkLoader
{
    private const ulong BudgetMicroseconds = 2000;

    private readonly Dictionary<Vector2I, Node3D> _loadedChunks = new Dictionary<Vector2I, Node3D>();

    private readonly List<ChunkBuild> _buildQueue = [];

    private MapGrid _mapGrid = null!;
    private Material _material = null!;

    protected virtual Mesh.ArrayFormat SurfaceFormat => 0;

    public void Initialize(MapGrid mapGrid, Material material)
    {
        _mapGrid = mapGrid;
        _material = material;
    }

    public void Load(Vector2I chunk)
    {
        var mapGrid = _mapGrid;
        var build = new ChunkBuild(chunk, () => BuildArrays(mapGrid, chunk));

        _buildQueue.Add(build);

        ThreadPool.QueueUserWorkItem(_ => build.Run());
    }

    public void Unload(Vector2I chunk)
    {
        var index = FindBuildIndex(chunk);

        if (index >= 0)
        {
            _buildQueue[index].Cancel();
            _buildQueue.RemoveAt(index);
        }

        if (_loadedChunks.Remove(chunk, out var instance))
        {
            instance.QueueFree();
        }
    }

    public void CreateMeshes(IEnumerable<Vector2I> chunks)
    {
        foreach (var chunk in chunks)
        {
            var index = FindBuildIndex(chunk);

            if (index >= 0)
            {
                _buildQueue[index].Run();

                CreateMeshAt(index);
            }
        }
    }

    public override void _Process(double delta)
    {
        CreateBuiltMeshes();
    }

    protected abstract Array? BuildArrays(MapGrid mapGrid, Vector2I chunk);

    private void CreateBuiltMeshes()
    {
        var deadline = Time.GetTicksUsec() + BudgetMicroseconds;

        for (var i = 0; i < _buildQueue.Count && Time.GetTicksUsec() < deadline;)
        {
            if (_buildQueue[i].Arrays.IsCompleted)
            {
                CreateMeshAt(i);
            }
            else
            {
                i++;
            }
        }
    }

    private int FindBuildIndex(Vector2I chunk)
    {
        return _buildQueue.FindIndex(build => build.Chunk == chunk);
    }

    private void CreateMeshAt(int index)
    {
        var build = _buildQueue[index];

        _buildQueue.RemoveAt(index);

        if (build.Arrays.GetAwaiter().GetResult() is { } arrays)
        {
            CreateMesh(build.Chunk, arrays);
        }
    }

    private void CreateMesh(Vector2I chunk, Array arrays)
    {
        var chunkSize = _mapGrid.ChunkSize;
        var mesh = new ArrayMesh();

        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays, flags: SurfaceFormat);

        // Without this, the garbage collector can free the arrays while the engine still reads them.
        GC.KeepAlive(arrays);

        var instance = new MeshInstance3D
        {
            Name = $"chunk_{chunk.X}_{chunk.Y}",
            Position = MapSpace.ToWorld(chunk.X * chunkSize, chunk.Y * chunkSize, 0f),
            Mesh = mesh,
            MaterialOverride = _material,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };

        AddChild(instance);

        _loadedChunks[chunk] = instance;
    }

    private class ChunkBuild(Vector2I chunk, Func<Array?> buildArrays)
    {
        private readonly TaskCompletionSource<Array?> _arrays = new TaskCompletionSource<Array?>();

        private int _isClaimed;

        public Vector2I Chunk => chunk;

        public Task<Array?> Arrays => _arrays.Task;

        public void Run()
        {
            if (!Claim())
            {
                return;
            }

            try
            {
                _arrays.SetResult(buildArrays());
            }
            catch (Exception exception)
            {
                _arrays.SetException(exception);
            }
        }

        public void Cancel()
        {
            Claim();
        }

        private bool Claim()
        {
            return Interlocked.Exchange(ref _isClaimed, 1) == 0;
        }
    }
}
