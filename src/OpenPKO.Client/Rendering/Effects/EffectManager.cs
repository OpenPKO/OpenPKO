using System;
using System.Collections.Generic;
using Godot;
using OpenPKO.Contracts.Assets.Effects;
using OpenPKO.Contracts.Tables.Effects;

namespace OpenPKO.Client.Rendering.Effects;

public class EffectManager : IDisposable
{
    private const int FirstEffectCapacity = 16;

    private const int NoDummy = -1;

    private const uint SegmentStartDummy = 2;

    private const uint SegmentEndDummy = 1;

    private const float DefaultShowSize = 80;

    private readonly IRandomSource _random;

    private readonly EffectWorkerPool _workers;

    private readonly Action<int> _stepEffect;

    private readonly Action<int> _readFollowed;

    private readonly Func<DrawKey, EffectBatch> _findBatch;

    private readonly List<EffectBatch> _batches = [];

    private readonly Dictionary<DrawKey, EffectBatch> _batchesByKey = [];

    private readonly List<HitEffectEvent> _hits = [];

    private readonly List<int> _ended = [];

    private readonly List<int> _impacts = [];

    private readonly List<StripPlayback> _strips = [];

    private readonly List<EffectDecal> _decals = [];

    private readonly List<FollowedReads> _followed = [];

    private readonly Dictionary<IFollowedObject, FollowedReads> _followedByObject = [];

    private LiveEffect[] _effects = new LiveEffect[FirstEffectCapacity];

    private int _effectCount;

    private int _nextId = 1;

    private float _delta;

    private Basis _board;

    public EffectManager(IRandomSource? random = null, int workerCount = 0)
    {
        _random = random ?? new SharedRandomSource();
        _workers = new EffectWorkerPool(workerCount);
        _stepEffect = StepEffect;
        _readFollowed = ReadFollowed;
        _findBatch = FindBatch;
    }

    public IReadOnlyList<EffectBatch> Batches => _batches;

    public int InstanceCount { get; private set; }

    public int EffectCount => _effectCount;

    public Basis Camera { get; set; } = Basis.Identity;

    public ITerrain? Terrain { get; set; }

    public Vector3? ShowCentre { get; set; }

    public float ShowSize { get; set; } = DefaultShowSize;

    public IReadOnlyList<HitEffectEvent> Hits => _hits;

    public IReadOnlyList<int> Ended => _ended;

    public IReadOnlyList<int> Impacts => _impacts;

    public IReadOnlyList<StripPlayback> Strips => _strips;

    public IReadOnlyList<EffectDecal> Decals => _decals;

    public Transform3D GlobalToLocal { get; set; } = Transform3D.Identity;

    public int Start(ModelEffectDefinition effect, Transform3D emitter, bool loops)
    {
        return Add(new ModelEffectPlayback(effect, loops, 1, _findBatch), emitter);
    }

    public int Start(ParticleEffectDefinition effect, Transform3D emitter, bool loops, float? yaw = null,
        bool repeatsUntilPlayTime = false)
    {
        return Add(new ParticleEffectPlayback(effect, loops, emitter.Origin, _random, _findBatch, yaw: yaw,
                repeatsUntilPlayTime: repeatsUntilPlayTime),
            emitter);
    }

    public int Start(ParticleEffectDefinition effect, IFollowedObject followed, FollowMode follow, uint dummyId,
        bool loops, Vector3? scale = null, float? alpha = null, bool stripsLoop = false, Basis? direction = null,
        bool repeatsUntilPlayTime = false)
    {
        var emitter = FindStartEmitter(followed, follow, dummyId);
        var playback = new ParticleEffectPlayback(effect, loops, emitter.Origin, _random, _findBatch, scale, alpha,
            stripsLoop, repeatsUntilPlayTime: repeatsUntilPlayTime)
        {
            IsBound = follow == FollowMode.Bind || (follow == FollowMode.Follow && followed.BindsFollowingEffects),
            Direction = direction is { } turned ? GlobalToLocal.Basis * turned.Orthonormalized() : Basis.Identity,
        };

        return Add(playback, emitter, followed, follow, dummyId, loops);
    }

    public int Start(ModelEffectDefinition effect, IFollowedObject followed, FollowMode follow, uint dummyId,
        bool loops)
    {
        return Add(new ModelEffectPlayback(effect, loops, 1, _findBatch),
            FindStartEmitter(followed, follow, dummyId), followed, follow, dummyId, loops);
    }

    public int Start(ProjectileDefinition projectile, Vector3 start, Vector3 target,
        IFollowedObject? followedTarget = null, float? speed = null, float? distance = null)
    {
        return Add(new ProjectilePlayback([projectile], null, start, target, speed, distance,
            ProjectilePlayback.DefaultFanAngle, _random, _findBatch), start, followedTarget);
    }

    public int Start(IReadOnlyList<ProjectileDefinition> projectiles, ProjectileEmission emission, Vector3 start,
        Vector3 target, IFollowedObject? followedTarget = null, float? speed = null, float? distance = null,
        float fanAngle = ProjectilePlayback.DefaultFanAngle)
    {
        return Add(new ProjectilePlayback(projectiles, emission, start, target, speed, distance, fanAngle, _random,
            _findBatch), start, followedTarget);
    }

    public static DrawKey DamageNumberKey(string texture)
    {
        return new DrawKey(BuiltInMesh.RectPlane, texture, BlendClass.Normal, Billboard: true,
            BaseMaterial3D.TextureFilterEnum.Linear, DepthTest: false);
    }

    public int StartDamageNumber(string texture, int? amount, Vector3 position, float delay)
    {
        return Add(new DamageNumberPlayback(FindBatch(DamageNumberKey(texture)), amount, delay),
            new Transform3D(Basis.Identity, position));
    }

    public bool TryGetEmitter(int id, out Transform3D emitter)
    {
        var index = IndexOf(id);

        emitter = index >= 0 ? _effects[index].Emitter : default;

        return index >= 0;
    }

    public void SetEmitter(int id, Transform3D emitter)
    {
        var index = IndexOf(id);

        if (index >= 0)
        {
            _effects[index].Emitter = emitter;
        }
    }

    public void SetSegment(int id, EmitterSegment segment)
    {
        var index = IndexOf(id);

        if (index >= 0 && _effects[index].Playback is ParticleEffectPlayback particleEffect)
        {
            particleEffect.Segment = segment;
        }
    }

    public void Stop(int id)
    {
        var index = IndexOf(id);

        if (index >= 0)
        {
            RemoveAt(index);
        }
    }

    public void Stop(IFollowedObject followed)
    {
        for (var i = _effectCount - 1; i >= 0; i--)
        {
            if (_effects[i].Followed?.Object == followed)
            {
                RemoveAt(i);
            }
        }
    }

    public void Unlink(IFollowedObject followed)
    {
        for (var i = _effectCount - 1; i >= 0; i--)
        {
            ref var live = ref _effects[i];

            if (live.Followed is not { } reads || reads.Object != followed)
            {
                continue;
            }

            if (live is { Projectile: null, Loops: false, Follow: FollowMode.Bind or FollowMode.None })
            {
                Unfollow(reads);
                live.Followed = null;
            }
            else
            {
                RemoveAt(i);
            }
        }
    }

    public void Step(float delta)
    {
        for (var i = 0; i < _batches.Count; i++)
        {
            _batches[i].Clear();
        }

        _hits.Clear();
        _strips.Clear();
        _decals.Clear();
        _ended.Clear();
        _impacts.Clear();
        _delta = delta;
        _board = new Basis(Camera.X, -Camera.Z, Camera.Y);
        _workers.Run(_followed.Count, _readFollowed);
        _workers.Run(_effectCount, _stepEffect);

        for (var i = _effectCount - 1; i >= 0; i--)
        {
            _effects[i].Projectile?.FinishStep(_random);
            _effects[i].Playback.MergeBounds();
            _effects[i].Playback.MoveHits(_hits);
            _effects[i].Playback.AddShownStrips(_strips);
            _effects[i].Playback.AddShownDecals(_decals);

            if (_effects[i] is { Projectile.HasLanded: true, HasLanded: false })
            {
                _effects[i].HasLanded = true;
                _impacts.Add(_effects[i].Id);
            }

            if (_effects[i].IsEnded)
            {
                RemoveAt(i);
            }
        }

        var instanceCount = 0;

        for (var i = 0; i < _batches.Count; i++)
        {
            instanceCount += _batches[i].Count;
        }

        InstanceCount = instanceCount;
    }

    public void Dispose()
    {
        _workers.Dispose();
    }

    private int Add(EffectPlayback playback, Transform3D emitter)
    {
        if (_effectCount == _effects.Length)
        {
            Array.Resize(ref _effects, _effects.Length * 2);
        }

        var id = _nextId++;

        _effects[_effectCount++] = new LiveEffect
        {
            Id = id,
            Playback = playback,
            Emitter = emitter,
        };

        return id;
    }

    private int Add(ProjectilePlayback playback, Vector3 start, IFollowedObject? followedTarget)
    {
        var id = Add(playback, new Transform3D(Basis.Identity, start));
        ref var live = ref _effects[_effectCount - 1];

        live.Projectile = playback;

        if (followedTarget != null)
        {
            live.Followed = Follow(followedTarget);
        }

        return id;
    }

    private int Add(EffectPlayback playback, Transform3D emitter, IFollowedObject followed, FollowMode follow,
        uint dummyId, bool loops)
    {
        var id = Add(playback, emitter);
        ref var live = ref _effects[_effectCount - 1];
        IReadOnlyList<StripPlayback> strips = playback is ParticleEffectPlayback particleEffect
            ? particleEffect.Strips
            : [];

        live.Loops = loops;

        if (follow == FollowMode.None && strips.Count == 0 && !loops)
        {
            return id;
        }

        live.Followed = Follow(followed);
        live.Follow = follow;
        live.DummyIndex = follow == FollowMode.Bind ? live.Followed.AddDummy(dummyId) : NoDummy;

        if (follow != FollowMode.None && followed is IFollowedItem
                                      && playback is ParticleEffectPlayback { UsesSegment: true })
        {
            live.SegmentStartIndex = live.Followed.AddDummy(SegmentStartDummy);
            live.SegmentEndIndex = live.Followed.AddDummy(SegmentEndDummy);
            live.HasSegment = true;
        }

        if (strips.Count > 0)
        {
            live.StripDummyIndices = new StripDummyIndex[strips.Count];

            for (var i = 0; i < strips.Count; i++)
            {
                live.StripDummyIndices[i] = new StripDummyIndex(
                    live.Followed.AddDummy(strips[i].Definition.StartDummy),
                    live.Followed.AddDummy(strips[i].Definition.EndDummy));
            }
        }

        return id;
    }

    private void StepEffect(int index)
    {
        ref var live = ref _effects[index];

        if (live is { Followed: { } target, Projectile: { } projectile })
        {
            projectile.TargetPosition = GlobalToLocal * target.Body.Origin;
        }

        if (live is { Followed: { } followed, Follow: not FollowMode.None })
        {
            live.Emitter = FindEmitter(followed.Body,
                live.DummyIndex != NoDummy ? followed.Dummies[live.DummyIndex] : null, live.Follow);
        }

        if (live is
            {
                StripDummyIndices: { } stripDummies, Followed: { } stripFollowed,
                Playback: ParticleEffectPlayback stripEffect
            })
        {
            for (var i = 0; i < stripEffect.Strips.Count; i++)
            {
                stripEffect.Strips[i].DummyPositions = stripFollowed.Dummies[stripDummies[i].Start] is { } start
                                                       && stripFollowed.Dummies[stripDummies[i].End] is { } end
                    ? new EmitterSegment(GlobalToLocal * start.Origin, GlobalToLocal * end.Origin)
                    : null;
            }
        }

        if (live is
            {
                Followed: { } followedObject, Follow: not FollowMode.None,
                Playback: ParticleEffectPlayback particleEffect
            })
        {
            particleEffect.Direction = GlobalToLocal.Basis * followedObject.Body.Basis.Orthonormalized();

            if (live.HasSegment)
            {
                particleEffect.Segment = followedObject.Dummies[live.SegmentStartIndex] is { } start
                                         && followedObject.Dummies[live.SegmentEndIndex] is { } end
                    ? new EmitterSegment(GlobalToLocal * start.Origin, GlobalToLocal * end.Origin)
                    : null;
            }
        }

        var isPlaying = live.Playback.Step(_delta, live.Emitter, _board, _random, Terrain);

        live.IsEnded = !isPlaying || IsOutsideShowArea(live.Projectile);
    }

    private bool IsOutsideShowArea(ProjectilePlayback? projectile)
    {
        return projectile != null && ShowCentre is { } centre && !projectile.IsInShowArea(centre, ShowSize);
    }

    private void ReadFollowed(int index)
    {
        _followed[index].Read();
    }

    private Transform3D FindStartEmitter(IFollowedObject followed, FollowMode follow, uint dummyId)
    {
        var body = followed.GetBodyTransform();
        var dummy = follow == FollowMode.Bind ? followed.GetDummyTransform(dummyId) : null;

        return FindEmitter(body, dummy, follow);
    }

    private Transform3D FindEmitter(in Transform3D body, in Transform3D? dummy, FollowMode follow)
    {
        return follow switch
        {
            FollowMode.Bind => dummy is { } bound ? GlobalToLocal * bound : FindBodyPosition(body),
            FollowMode.Follow => GlobalToLocal * new Transform3D(body.Basis.Orthonormalized(), body.Origin),
            _ => FindBodyPosition(body),
        };
    }

    private Transform3D FindBodyPosition(in Transform3D body)
    {
        return GlobalToLocal * new Transform3D(Basis.Identity, body.Origin);
    }

    private FollowedReads Follow(IFollowedObject followed)
    {
        if (!_followedByObject.TryGetValue(followed, out var reads))
        {
            reads = new FollowedReads(followed) { Index = _followed.Count };
            _followedByObject[followed] = reads;
            _followed.Add(reads);
        }

        reads.EffectCount++;

        return reads;
    }

    private void Unfollow(FollowedReads reads)
    {
        if (--reads.EffectCount > 0)
        {
            return;
        }

        var last = _followed[^1];

        last.Index = reads.Index;
        _followed[reads.Index] = last;
        _followed.RemoveAt(_followed.Count - 1);
        _followedByObject.Remove(reads.Object);
    }

    private int IndexOf(int id)
    {
        for (var i = 0; i < _effectCount; i++)
        {
            if (_effects[i].Id == id)
            {
                return i;
            }
        }

        return -1;
    }

    private EffectBatch FindBatch(DrawKey key)
    {
        if (!_batchesByKey.TryGetValue(key, out var batch))
        {
            batch = new EffectBatch(key, key.IsBuiltInMesh ? EffectMesh.BoundsOf(key.Mesh) : default);
            _batchesByKey[key] = batch;
            _batches.Add(batch);
        }

        return batch;
    }

    private void RemoveAt(int index)
    {
        _ended.Add(_effects[index].Id);
        _effects[index].Playback.Release();

        if (_effects[index].Followed is { } followed)
        {
            Unfollow(followed);
        }

        _effectCount--;
        _effects[index] = _effects[_effectCount];
        _effects[_effectCount] = default;
    }

    private struct LiveEffect
    {
        public int Id;
        public EffectPlayback Playback;
        public ProjectilePlayback? Projectile;
        public bool Loops;
        public Transform3D Emitter;
        public bool IsEnded;
        public bool HasLanded;
        public FollowedReads? Followed;
        public FollowMode Follow;
        public int DummyIndex;
        public bool HasSegment;
        public int SegmentStartIndex;
        public int SegmentEndIndex;
        public StripDummyIndex[]? StripDummyIndices;
    }

    private readonly record struct StripDummyIndex(int Start, int End);

    private class FollowedReads(IFollowedObject followed)
    {
        private readonly List<uint> _dummyIds = [];

        public IFollowedObject Object => followed;

        public int Index { get; set; }

        public int EffectCount { get; set; }

        public Transform3D Body { get; private set; }

        public List<Transform3D?> Dummies { get; } = [];

        public int AddDummy(uint dummyId)
        {
            var index = _dummyIds.IndexOf(dummyId);

            if (index >= 0)
            {
                return index;
            }

            _dummyIds.Add(dummyId);
            Dummies.Add(null);

            return Dummies.Count - 1;
        }

        public void Read()
        {
            Body = followed.GetBodyTransform();

            for (var i = 0; i < _dummyIds.Count; i++)
            {
                Dummies[i] = followed.GetDummyTransform(_dummyIds[i]);
            }
        }
    }
}
