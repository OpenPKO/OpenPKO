using System;

namespace OpenPKO.Client.Rendering.Effects;

public class StripPlayback(StripDefinition strip, bool loops)
{
    private const int LoopGrowth = 50;

    private const int LoopLimit = 1000;

    private StripSample[] _samples = new StripSample[strip.MaxSamples];

    private float[] _ages = new float[strip.MaxSamples];

    private int _count;

    private int _maxSamples = strip.MaxSamples;

    private float _time;

    private bool _isStarted;

    private bool _isPlaying = true;

    public StripDefinition Definition => strip;

    public EmitterSegment? DummyPositions { get; set; }

    public ReadOnlySpan<StripSample> Samples => _samples.AsSpan(0, _count);

    public bool IsShown => _isPlaying && _count > 1;

    public bool Step(float delta)
    {
        if (!_isPlaying)
        {
            return false;
        }

        if (!_isStarted)
        {
            _isStarted = true;
            _isPlaying = DummyPositions != null;
            TakeSample();
        }
        else
        {
            _time += delta;

            if (_time > strip.Interval)
            {
                _time -= strip.Interval;
                TakeSample();
            }
        }

        if (IsShown)
        {
            Fade(delta);
        }

        return _isPlaying;
    }

    private void TakeSample()
    {
        if (!_isPlaying || DummyPositions is not { } dummies)
        {
            return;
        }

        if (_count >= _maxSamples)
        {
            _maxSamples += LoopGrowth;

            if (!loops || _maxSamples > LoopLimit)
            {
                _isPlaying = false;

                return;
            }

            Array.Resize(ref _samples, _maxSamples);
            Array.Resize(ref _ages, _maxSamples);
        }

        _samples[_count] = new StripSample(dummies.Start, dummies.End, strip.Color);
        _ages[_count] = 0;
        _count++;
    }

    private void Fade(float delta)
    {
        for (var i = 0; i < _count; i++)
        {
            var age = _ages[i];

            if (age >= strip.Life)
            {
                _samples[i] = _samples[i] with { Color = strip.Color with { A = 0 } };

                continue;
            }

            _samples[i] = _samples[i] with
            {
                Color = strip.Color with { A = strip.Color.A * (1 - (age / strip.Life)) }
            };
            _ages[i] = age + delta;
        }
    }
}
