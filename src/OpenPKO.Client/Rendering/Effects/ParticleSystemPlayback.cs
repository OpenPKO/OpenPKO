using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using OpenPKO.Contracts.Assets.Effects;

namespace OpenPKO.Client.Rendering.Effects;

public class ParticleSystemPlayback
{
    private const float MaxHeight = 50;

    private const float SeaHitHeight = 0.1f;

    private static readonly Vector4 WholeTexture = new Vector4(0, 0, 1, 1);

    private readonly ParticleSystemDefinition _system;

    private readonly bool _repeats;

    private readonly float _playTime;

    private readonly bool _stopsEmitting;

    private readonly ParticleKey[] _keys;

    private readonly Particle[] _particles;

    private readonly ModelEffectPlayback? _modelEffect;

    private readonly Transform3D[] _transforms = [];

    private readonly float[] _alphas = [];

    private readonly List<HitEffectEvent> _hits;

    private readonly List<EffectDecal> _decals;

    private readonly float[] _pathEnds;

    private BatchWriter _writer;

    private ITerrain? _terrain;

    private EmitterSegment? _segment;

    private float _pathTravel;

    private int _pathSegment;

    private Vector3 _pathPosition;

    private float _orbitAngle;

    private Vector3 _origin;

    private bool _isPlaying = true;

    private float _time;

    private float _age;

    private int _deadCount;

    private float _spawnCounter;

    private float _spawnTime;

    private bool _spawnEnded;

    private bool _isStopped;

    private Basis? _dummyBasis;

    public ParticleSystemPlayback(ParticleSystemDefinition system, bool loops, bool repeatsUntilPlayTime,
        Vector3 emitterPosition, IRandomSource random, Func<DrawKey, EffectBatch> findBatch, List<HitEffectEvent> hits,
        List<EffectDecal> decals, float longestPlayTime, float? yaw)
    {
        _system = system;
        _repeats = loops || repeatsUntilPlayTime;
        _hits = hits;
        _decals = decals;
        var spawnsWithoutPlayTime = !_repeats && system.PlayTime <= 0
                                           && (system.SpawnKind == SpawnKind.Continuous
                                               || (system.SpawnKind == SpawnKind.Single
                                                   && !system.EndsWithModelEffect));

        _playTime = loops ? 0 : system.PlayTime;

        if (spawnsWithoutPlayTime)
        {
            _playTime = longestPlayTime > 0 ? longestPlayTime : system.Life;
        }

        _stopsEmitting = spawnsWithoutPlayTime || system.StopBehavior == StopBehavior.StopEmitting;
        _keys = system.OverLife.ToArray();

        if (yaw is { } turned && system.ModelEffect != null)
        {
            for (var i = 0; i < _keys.Length; i++)
            {
                _keys[i] = _keys[i] with { Angle = _keys[i].Angle with { Y = turned } };
            }
        }
        _particles = new Particle[system.ParticleCount];
        Array.Fill(_particles, new Particle { Size = 1, Color = Colors.White });
        _pathEnds = new float[Math.Max(system.PathPoints.Count - 1, 0)];

        for (var i = 0; i < _pathEnds.Length; i++)
        {
            var length = system.PathPoints[i].DistanceTo(system.PathPoints[i + 1]);

            _pathEnds[i] = i == 0 ? length : _pathEnds[i - 1] + length;
        }

        _pathPosition = system.PathPoints.Count > 0 ? system.PathPoints[0] : Vector3.Zero;

        var origin = emitterPosition + system.Offset + _pathPosition;

        if (system.ModelEffect != null)
        {
            _modelEffect = new ModelEffectPlayback(system.ModelEffect, _repeats || !system.EndsWithModelEffect,
                system.ParticleCount, findBatch);
            _transforms = new Transform3D[system.ParticleCount];
            _alphas = new float[system.ParticleCount];
        }
        else if (!IsDecal)
        {
            _writer = new BatchWriter(findBatch(system.DrawKey!.Value));
            _writer.Batch.Reserve(system.ParticleCount);
        }

        if (system.SpawnKind == SpawnKind.Single)
        {
            Spawn(ref _particles[0], 0, origin, random);
        }
        else if ((system.SpawnKind == SpawnKind.Burst && system.Delay <= 0) || system.SpawnKind == SpawnKind.OneShot)
        {
            Burst(origin, random);
        }

        _spawnCounter = system.SpawnAtStart ? system.SpawnInterval : 0;
    }

    public Vector3 Scale { get; init; } = Vector3.One;

    public float? Alpha { get; init; }

    private bool IsDelayed => _system.Delay > 0 && _time < _system.Delay;

    private bool IsDecal => _system.DrawKey is { IsDecal: true };

    public bool Update(float delta, Vector3 emitterPosition, Basis? dummyBasis, IRandomSource random,
        ITerrain? terrain, EmitterSegment? segment)
    {
        if (!_isPlaying)
        {
            return false;
        }

        if (_system.OriginKind == OriginKind.Segment && segment == null)
        {
            _isPlaying = false;

            return false;
        }

        _terrain = terrain;
        _segment = segment;
        _dummyBasis = dummyBasis;

        if (!IsDelayed && AdvancePath(delta) && _system.EndKind == EndKind.PathEnd && !_isStopped)
        {
            EndPath(emitterPosition);
        }

        _origin = emitterPosition + _system.Offset + _pathPosition;

        if (!IsDelayed && _isPlaying)
        {
            MoveParticles(delta, _origin, random);
        }

        return _isPlaying && !_isStopped;
    }

    public bool Draw(float delta, in Basis board, in Basis? dummyBasis, in Basis direction, IRandomSource random)
    {
        if (!_isPlaying)
        {
            return false;
        }

        _age += delta;

        if (_isStopped || AdvanceTimer(delta, _origin, random))
        {
            Emit(board, dummyBasis, direction);
        }

        return _isPlaying && !_isStopped;
    }

    public void MergeBounds()
    {
        if (_modelEffect != null)
        {
            _modelEffect.MergeBounds();
        }
        else if (!IsDecal)
        {
            _writer.MergeBounds();
        }
    }

    public void Release()
    {
        if (_modelEffect != null)
        {
            _modelEffect.Release();
        }
        else if (!IsDecal)
        {
            _writer.Batch.Release(_system.ParticleCount);
        }
    }

    private void MoveParticles(float delta, Vector3 origin, IRandomSource random)
    {
        if (_system.SpawnDuration > 0 && !_spawnEnded)
        {
            _spawnTime += delta;
            _spawnEnded = _spawnTime > _system.SpawnDuration;
        }

        var holdsModelEffect = false;

        if (_system.MotionKind == MotionKind.Orbit)
        {
            _orbitAngle = (_orbitAngle + (_system.OrbitSpeed * delta)) % Mathf.Tau;
        }

        var orbit = _system.MotionKind == MotionKind.Orbit ? new Basis(Vector3.Up, _orbitAngle) : Basis.Identity;

        for (var i = 0; i < _particles.Length; i++)
        {
            ref var particle = ref _particles[i];

            if (!particle.IsLive)
            {
                if (_system.SpawnKind == SpawnKind.Continuous && !_spawnEnded && !_isStopped)
                {
                    SpawnContinuous(ref particle, i, delta, origin, random);
                }

                continue;
            }

            if (_system.MotionKind == MotionKind.None)
            {
                particle.Position = origin + particle.Origin;
            }

            var keyChange = AdvanceKey(ref particle, delta);

            if (keyChange == KeyChange.Ended)
            {
                holdsModelEffect |= _system.SpawnKind == SpawnKind.Single;
                End(ref particle, origin, random);

                continue;
            }

            if (keyChange == KeyChange.StartedAgain)
            {
                continue;
            }

            var key = _keys[particle.Key];
            var next = _keys[particle.Key + 1 < _keys.Length ? particle.Key + 1
                : _system.LifeLoops ? 0
                : particle.Key];
            var weight = particle.KeyTime / particle.KeyLength;

            particle.Size = key.Size + ((next.Size - key.Size) * weight);

            if (_system.MotionKind == MotionKind.Orbit)
            {
                particle.Position = origin + (orbit * particle.Origin);
            }

            Move(ref particle, delta, random);

            if (IsAtEnd(particle))
            {
                particle.IsLive = false;
                End(ref particle, origin, random);

                continue;
            }

            particle.Color = key.Color.Lerp(next.Color, weight);
            particle.Angle = key.Angle.Lerp(next.Angle, weight) + new Vector3(0, particle.Turn, 0);
        }

        if ((_spawnEnded || _isStopped) && !HasLiveParticle())
        {
            _isPlaying = false;

            return;
        }

        if (_modelEffect != null && !holdsModelEffect && !_modelEffect.Advance(delta))
        {
            _isPlaying = false;
        }
    }

    private void Move(ref Particle particle, float delta, IRandomSource random)
    {
        if (_system.MotionKind == MotionKind.Ballistic)
        {
            particle.Position += particle.Velocity * delta;
            particle.Velocity += _system.Acceleration * delta;
        }
        else if (_system.MotionKind == MotionKind.Linear)
        {
            var step = particle.Velocity * delta;

            if (_system.Jitter is { } jitter)
            {
                step += random.NextSign() ? jitter * delta : -(jitter * delta);
            }

            particle.Position += step;
        }
        else if (_system.MotionKind == MotionKind.Spiral)
        {
            particle.Offset += particle.Velocity * delta;
            particle.Turn = (particle.Turn + (_system.OrbitSpeed * delta)) % Mathf.Tau;
            particle.Position = particle.Center + particle.Origin
                                                + (new Basis(Vector3.Up, particle.Turn) * particle.Offset);
        }
    }

    private bool IsAtEnd(in Particle particle)
    {
        if (_system.EndKind == EndKind.GroundContact)
        {
            var position = particle.Position;
            var ground = GroundHeightAt(position);

            if (position.Y >= ground && position.Y <= MaxHeight)
            {
                return false;
            }

            StartHitEffect(new Vector3(position.X, ground, position.Z));

            return true;
        }

        if (_system.EndKind == EndKind.CenterDistance)
        {
            var distance = (particle.Position - particle.Center).Abs();

            return distance.X < _system.EndDistance && distance.Y < _system.EndDistance
                                                    && distance.Z < _system.EndDistance;
        }

        return false;
    }

    private bool HasLiveParticle()
    {
        foreach (var particle in _particles)
        {
            if (particle.IsLive)
            {
                return true;
            }
        }

        return false;
    }

    private void SpawnContinuous(ref Particle particle, int slot, float delta, Vector3 origin, IRandomSource random)
    {
        _spawnCounter += delta;

        if (_spawnCounter < _system.SpawnInterval)
        {
            return;
        }

        _spawnCounter = Math.Min(_spawnCounter - _system.SpawnInterval, _system.SpawnInterval);
        Spawn(ref particle, slot, origin, random);
    }

    private KeyChange AdvanceKey(ref Particle particle, float delta)
    {
        particle.KeyTime += delta;

        while (particle.KeyTime >= particle.KeyLength)
        {
            particle.KeyTime -= particle.KeyLength;
            particle.Key++;

            if (particle.Key < _keys.Length)
            {
                continue;
            }

            if (_system.LifeLoops)
            {
                particle.Key = 0;

                return KeyChange.StartedAgain;
            }

            particle.IsLive = false;

            return KeyChange.Ended;
        }

        return KeyChange.None;
    }

    private bool AdvancePath(float delta)
    {
        if (_pathEnds.Length == 0 || _pathEnds[^1] <= 0)
        {
            return false;
        }

        var length = _pathEnds[^1];
        var hasEnded = false;

        _pathTravel += _system.PathSpeed * delta;

        if (_pathTravel >= length)
        {
            _pathTravel %= length;
            _pathSegment = 0;
            hasEnded = true;
        }

        while (_pathTravel >= _pathEnds[_pathSegment])
        {
            _pathSegment++;
        }

        var start = _system.PathPoints[_pathSegment];
        var direction = (_system.PathPoints[_pathSegment + 1] - start).Normalized();
        var segmentStart = _pathSegment == 0 ? 0 : _pathEnds[_pathSegment - 1];

        _pathPosition = start + (direction * (_pathTravel - segmentStart));

        return hasEnded;
    }

    private void EndPath(Vector3 emitterPosition)
    {
        var end = emitterPosition + _system.Offset + _system.PathPoints[^1];
        var ground = GroundHeightAt(end);

        StartHitEffect(new Vector3(end.X, ground < 0 ? SeaHitHeight : ground, end.Z));

        if (_system.StopBehavior == StopBehavior.StopEmitting)
        {
            _isStopped = true;
        }
        else
        {
            _isPlaying = false;
        }
    }

    private float GroundHeightAt(Vector3 point)
    {
        return _terrain?.GroundHeightAt(point.X, point.Z) ?? 0;
    }

    private void StartHitEffect(Vector3 point)
    {
        if (_system.HitEffect != null)
        {
            _hits.Add(new HitEffectEvent(_system.HitEffect, point));
        }
    }

    private void End(ref Particle particle, Vector3 origin, IRandomSource random)
    {
        if (_system.SpawnKind == SpawnKind.Single)
        {
            if (!_isStopped)
            {
                Spawn(ref particle, 0, origin, random);
            }

            return;
        }

        if (_system.SpawnKind == SpawnKind.Continuous)
        {
            return;
        }

        _deadCount++;

        if (_deadCount < _particles.Length)
        {
            return;
        }

        if (_system.SpawnKind is SpawnKind.Burst or SpawnKind.OneShot && _repeats && !_isStopped)
        {
            Burst(origin, random);
        }
        else
        {
            _isPlaying = false;
        }
    }

    private bool AdvanceTimer(float delta, Vector3 origin, IRandomSource random)
    {
        if (_playTime <= 0)
        {
            if (!IsDelayed)
            {
                return true;
            }

            _time += delta;

            return false;
        }

        if (IsDelayed)
        {
            _time += delta;

            return false;
        }

        if (_system.Delay > 0 && _system.SpawnKind == SpawnKind.Burst && !_particles[0].IsLive)
        {
            Burst(origin, random);
        }

        if (_time >= _playTime)
        {
            if (_stopsEmitting)
            {
                _isStopped = true;

                return true;
            }

            _isPlaying = false;

            return false;
        }

        _time += delta;

        return true;
    }

    private void Burst(Vector3 origin, IRandomSource random)
    {
        for (var i = 0; i < _particles.Length; i++)
        {
            Spawn(ref _particles[i], i, origin, random);
        }

        _deadCount = 0;
    }

    private void Spawn(ref Particle particle, int slot, Vector3 origin, IRandomSource random)
    {
        particle.Velocity = NextVelocity(random);
        particle.Origin = _system.OriginKind switch
        {
            OriginKind.Box => NextBoxPoint(random),
            OriginKind.BoxTop => NextBoxTopPoint(random),
            OriginKind.Ring => new Basis(Vector3.Up, slot * Mathf.Tau / _particles.Length)
                               * new Vector3(0, 0, _system.RingRadius),
            OriginKind.Segment => NextSegmentPoint(random) - origin,
            _ => Vector3.Zero,
        };
        particle.Position = origin + particle.Origin;
        particle.Center = origin;
        particle.Offset = Vector3.Zero;

        if (_system.VelocityKind == VelocityKind.TowardCenter)
        {
            particle.Velocity = -particle.Origin.Normalized() * _system.Speed;
        }

        particle.IsLive = true;
        particle.KeyLength = _system.Life > 0
            ? random.NextFloat(_system.Life / _system.RangeDivisor, _system.Life) / _keys.Length
            : float.PositiveInfinity;
        particle.KeyTime = 0;
        particle.Key = 0;
        particle.Size = _keys[0].Size;
        particle.Color = _keys[0].Color;
        particle.Angle = _keys[0].Angle;
        particle.SpawnBasis = _system.BindsAtSpawn ? _dummyBasis : null;
    }

    private Vector3 NextVelocity(IRandomSource random)
    {
        return _system.VelocityKind switch
        {
            VelocityKind.RandomBox or VelocityKind.RandomRange => NextBoxVelocity(random),
            VelocityKind.Direction => _system.Direction.Normalized() * _system.Speed,
            _ => Vector3.Zero,
        };
    }

    private Vector3 NextBoxVelocity(IRandomSource random)
    {
        var direction = _system.Direction;
        var x = NextSpeed(random);
        var z = NextSpeed(random);
        var y = NextSpeed(random);

        if (_system.RandomSigns)
        {
            x *= random.NextSign() ? direction.X : -direction.X;
            z *= random.NextSign() ? direction.Z : -direction.Z;
        }
        else
        {
            x *= direction.X;
            z *= direction.Z;
        }

        return new Vector3(x, y * direction.Y, z);
    }

    private float NextSpeed(IRandomSource random)
    {
        return _system.VelocityKind == VelocityKind.RandomRange
            ? random.NextFloat(_system.Speed / _system.VelocityRangeDivisor, _system.Speed)
            : random.NextFloat(_system.Speed);
    }

    private Vector3 NextBoxTopPoint(IRandomSource random)
    {
        var size = _system.BoxSize;
        var x = random.NextFloat(size.X);
        var z = random.NextFloat(size.Z);

        return new Vector3(x, size.Y, z) - (size / 2);
    }

    private Vector3 NextBoxPoint(IRandomSource random)
    {
        var size = _system.BoxSize;
        var x = random.NextFloat(size.X);
        var z = random.NextFloat(size.Z);
        var y = random.NextFloat(size.Y);

        return new Vector3(x, y, z) - (size / 2);
    }

    private Vector3 NextSegmentPoint(IRandomSource random)
    {
        var segment = _segment!.Value;
        var length = segment.Start.DistanceTo(segment.End);

        if (length == 0)
        {
            return segment.Start;
        }

        var part = length / _particles.Length;

        return segment.Start
               + ((segment.End - segment.Start).Normalized() * (random.NextBelow(_particles.Length) * part));
    }

    private void Emit(in Basis board, in Basis? dummyBasis, in Basis direction)
    {
        if (_modelEffect != null)
        {
            EmitModelEffects(board, dummyBasis, direction);

            return;
        }

        if (IsDecal)
        {
            EmitDecals();

            return;
        }

        var count = 0;

        foreach (var particle in _particles)
        {
            if (particle.IsLive)
            {
                count++;
            }
        }

        var index = _writer.Batch.Claim(count);

        foreach (var particle in _particles)
        {
            if (particle.IsLive)
            {
                var transform = new Transform3D(BasisOf(particle, new Basis(Vector3.Up, particle.Turn), null),
                    particle.Position);

                var color = particle.Color;

                color.A = Alpha ?? color.A;
                _writer.Write(index++, in transform, in color, in WholeTexture, _age);
            }
        }
    }

    private void EmitModelEffects(in Basis board, in Basis? dummyBasis, in Basis direction)
    {
        var count = 0;

        foreach (var particle in _particles)
        {
            if (particle.IsLive)
            {
                var basis = BasisOf(particle, board, dummyBasis);

                _transforms[count] = new Transform3D(_system.HasModelDirection ? direction * basis : basis,
                    particle.Position);
                _alphas[count] = Alpha ?? particle.Color.A;
                count++;
            }
        }

        if (count > 0)
        {
            _modelEffect!.Emit(_transforms.AsSpan(0, count), _alphas.AsSpan(0, count),
                _system.BindsToDummy || _system.Billboard);
        }
    }

    private void EmitDecals()
    {
        foreach (var particle in _particles)
        {
            if (particle.IsLive)
            {
                var position = particle.Position;
                var color = particle.Color;

                position.Y = _terrain?.GroundHeightAt(position.X, position.Z) ?? position.Y;
                color.A = Alpha ?? color.A;
                _decals.Add(new EffectDecal(_system.DrawKey!.Value, position, particle.Size * Scale.X, color));
            }
        }
    }

    private Basis BasisOf(in Particle particle, in Basis billboardRotation, in Basis? dummyBasis)
    {
        var rotation = _system.BindsToDummy && dummyBasis is { } dummy ? dummy
            : particle.SpawnBasis is { } spawn ? spawn
            : _system.AlignToVelocity ? AlignToVelocity(particle.Velocity)
            : _system.Billboard ? billboardRotation
            : Basis.FromEuler(particle.Angle, EulerOrder.Zxy);

        return rotation * Basis.FromScale(Scale * particle.Size);
    }

    private static Basis AlignToVelocity(Vector3 velocity)
    {
        if (velocity == Vector3.Zero)
        {
            return Basis.Identity;
        }

        var front = velocity.Normalized();
        var horizontal = Mathf.Sqrt((front.X * front.X) + (front.Z * front.Z));
        var right = horizontal > 0 ? new Vector3(front.Z / horizontal, 0, -front.X / horizontal) : Vector3.Right;

        return new Basis(right, front.Cross(right), front);
    }

    private struct Particle
    {
        public bool IsLive;
        public Vector3 Origin;
        public Vector3 Center;
        public Vector3 Position;
        public Vector3 Velocity;
        public Vector3 Offset;
        public float Turn;
        public float KeyLength;
        public float KeyTime;
        public int Key;
        public float Size;
        public Color Color;
        public Vector3 Angle;
        public Basis? SpawnBasis;
    }

    private enum KeyChange
    {
        None,
        Ended,
        StartedAgain,
    }
}
