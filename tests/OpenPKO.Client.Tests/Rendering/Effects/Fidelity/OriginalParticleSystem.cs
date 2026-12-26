using System;
using System.Collections.Generic;
using System.Numerics;
using OpenPKO.Client.Rendering.Effects;

namespace OpenPKO.Client.Tests.Rendering.Effects.Fidelity;

/// <summary>
/// A literal copy of the original particle system formulas for the Snow, Fire, Blast, Ripple, Model, Strip, Wind, Arrow,
/// Round, Shrink, Range2 and Dummy types with a mesh, with the original axes and names. It copies these
/// <c>CMPPartSys</c> functions from MPParticleSys.cpp: Play, SetLoop, MoveTo, FrameMove, Render, UpdateDelay,
/// IsCreatePart, Stop, IsPlaying, GetDummyPosList, and the _Create and _FrameMove functions of each type. It also copies
/// <c>CMPParticle</c>, Rand, Randf, PointPointRange, GetDirRotation and RotatingXZ from MPParticleSys.h, and
/// <c>CEffPath</c> from MPModelEff.h. The copy does not include the matrix, bone, model point range and model effect
/// parts, and the Fire hit effect with no map. <c>m_pMap</c> gives the grid height, and SendResMessage records the hit
/// effect. The client always has a map, so the tests compare hit effects only with a map. C# takes the random values of
/// one expression from left to right. There are seven changes:
/// <list type="bullet">
/// <item>A particle takes the size and color of the first frame when it spawns. The original keeps the values of the
/// slot until the next step, but it draws the stored matrix of the slot, so that it does not draw them at the new
/// position.</item>
/// <item><c>CMPParticle.GetCurFrame</c> keeps the time after the end of a frame.</item>
/// <item>A continuous spawn keeps the time after the spawn interval in the spawn counter, up to one interval.</item>
/// <item>A spawn does not take the random number of <c>m_fPartTime</c>, because no code reads it.</item>
/// <item>A Round particle keeps the time after the last frame when its frames start again.</item>
/// <item>A Fire hit effect starts below the centre of the range at the last point of the path. The original starts it
/// below the corner of the range after the path starts again at its first point.</item>
/// <item>CEffPath calculates the segment lengths and directions from the points, as LoadPathFromFile does.</item>
/// </list>
/// </summary>
internal class OriginalParticleSystem(IRandomSource random)
{
    public const int PARTTICLE_SNOW = 1;

    public const int PARTTICLE_FIRE = 2;

    public const int PARTTICLE_BLAST = 3;

    public const int PARTTICLE_RIPPLE = 4;

    public const int PARTTICLE_MODEL = 5;

    public const int PARTTICLE_STRIP = 6;

    public const int PARTTICLE_WIND = 7;

    public const int PARTTICLE_ARRAW = 8;

    public const int PARTTICLE_ROUND = 9;

    public const int PARTTICLE_SHRINK = 12;

    public const int PARTTICLE_RANGE2 = 15;

    public const int PARTTICLE_DUMMY = 16;

    public int _iType;

    public int _iParNum;

    public CMPParticle[] _vecParticle = [];

    public float[] _fRange = new float[3];

    public ushort _wFrameCount;

    public float[] _vecFrameSize = [];

    public Vector4[] _vecFrameColor = [];

    public float _fLife;

    public float _fVecl;

    public Vector3 _vDir;

    public Vector3 _vAccel;

    public Vector3 _vOffset;

    public float _fDelayTime;

    public float _fPlayTime;

    public int _iRoadom;

    public float _fStep;

    public float _pfDailTime;

    public string m_strHitEff = "";

    public IGridHeight? m_pMap;

    public CEffPath? _pcPath;

    /// <summary>
    /// The positions of item dummy 1 and item dummy 2, or null for no item.
    /// </summary>
    public Vector3[]? _pItem;

    public readonly List<SentHit> SentHits = [];

    private Vector3 _vPos;

    private Vector3 _vSavePos;

    private Vector3 _vDummyPos;

    private Vector3 _vDummyDir;

    private float _fDummyDist;

    private bool _bPlay;

    private bool _bLoop = true;

    private bool _bStop = true;

    private float _fCurTime;

    private ushort _wDeath;

    private float _fCurPlayTime;

    private int rand()
    {
        return random.Next();
    }

    private int Rand(int _ix)
    {
        if (_ix == 0)
            return 0;
        return rand() % _ix;
    }

    private float Randf(float _fx)
    {
        if (_fx == 0)
            return 0;
        if (_fx == 1)
            return (float)(rand() % 1000) / 1000;
        int x = Rand((int)_fx);
        float ft = _fx - (int)_fx;
        if (ft > 0 && ((int)ft) == 0)
            return (float)x + (float)Rand((int)(ft * 1000)) / 1000;

        return (float)x + (float)(rand() % 1000) / 1000;
    }

    private float Randf(float _f1, float _f2)
    {
        if (_f1 == _f2) return _f2;
        float x = Randf(_f2 - _f1);

        return _f1 + x;
    }

    private float Randf(float _fx, int count)
    {
        if (_fx == 0)
            return 0;
        if (count == 0)
            return 0;
        float d = _fx / (float)count;
        return (float)Rand(count) * d;
    }

    private void SendResMessage(string strPartName, Vector3 vPos)
    {
        if (strPartName == "")
            return;
        SentHits.Add(new SentHit(strPartName, vPos));
    }

    private bool GetDummyPosList()
    {
        if (_pItem == null)
        {
            return false;
        }
        Vector3 pv1 = _pItem[0];
        Vector3 pv2 = _pItem[1];
        _vDummyDir = pv1 - pv2;
        _fDummyDist = _vDummyDir.Length();
        _vDummyDir = D3DXVec3Normalize(_vDummyDir);
        _vDummyPos = pv2;
        return true;
    }

    public void Play(int iTime)
    {
        _fCurPlayTime = 0;

        switch (_iType)
        {
            case PARTTICLE_BLAST:
            {
                _bPlay = true;
                _bLoop = iTime == 0 ? true : false;
                _fCurTime = 0;
                if (_fDelayTime <= 0)
                    _CreateBlast(this, null);
                return;
            }
            case PARTTICLE_RIPPLE:
            {
                _bStop = false;
                _bPlay = true;
                _bLoop = iTime == 0 ? true : false;
                _fCurTime = 0;
                _wDeath = 0;
                _fCurTime = _fStep;
                return;
            }
            case PARTTICLE_MODEL:
            {
                _bPlay = true;
                _bLoop = iTime == 0 ? true : false;
                _fCurTime = 0;
                _CreateModel(this, _vecParticle[0]);
                return;
            }
            case PARTTICLE_STRIP:
            {
                _bPlay = true;
                _bLoop = iTime == 0 ? true : false;
                _fCurTime = 0;
                _CreateStrip(this, _vecParticle[0]);
                return;
            }
            case PARTTICLE_WIND:
            {
                _bStop = false;
                _bLoop = iTime == 0 ? true : false;
                _fCurTime = 0;
                _bPlay = true;
                _wDeath = 0;
                return;
            }
            case PARTTICLE_ARRAW:
            {
                _bPlay = true;
                _bLoop = iTime == 0 ? true : false;
                _fCurTime = 0;
                _CreateArraw(this, _vecParticle[0]);
                return;
            }
            case PARTTICLE_ROUND:
            {
                _bPlay = true;
                _bLoop = iTime == 0 ? true : false;
                _fCurTime = 0;
                _CreateRound(this, null);
                break;
            }
            case PARTTICLE_RANGE2:
            {
                _bPlay = true;
                _bStop = false;
                _wDeath = 0;
                _fCurTime = 0;
                _vecParticle[0].m_fLife = 0;
                return;
            }
        }

        _bStop = false;
        _bPlay = true;
        _bLoop = iTime == 0 ? true : false;
        _fCurTime = 0;
    }

    public void SetLoop(bool bLoop)
    {
        _bLoop = bLoop;
        if (_bLoop)
            _fPlayTime = 0;
    }

    public void Stop()
    {
        CMPParticle pParticle;
        switch (_iType)
        {
            case PARTTICLE_SNOW:
            case PARTTICLE_FIRE:
                if (_bStop)
                    return;
                _wDeath = 0;
                for (ushort n = 0; n < _iParNum; ++n)
                {
                    pParticle = _vecParticle[n];
                    if (!pParticle.m_bLive)
                        _wDeath++;
                }
                _bStop = true;
                break;
            case PARTTICLE_BLAST:
            case PARTTICLE_RIPPLE:
            case PARTTICLE_MODEL:
            case PARTTICLE_STRIP:
            case PARTTICLE_WIND:
            case PARTTICLE_ARRAW:
            case PARTTICLE_ROUND:
            case PARTTICLE_RANGE2:
            case PARTTICLE_DUMMY:
                _bPlay = false;
                break;
            case PARTTICLE_SHRINK:
                _wDeath = 0;
                _bStop = true;
                break;
        }
    }

    public bool IsPlaying()
    {
        switch (_iType)
        {
            case PARTTICLE_SNOW:
            case PARTTICLE_FIRE:
                return !_bStop;
            case PARTTICLE_BLAST:
            case PARTTICLE_RIPPLE:
            case PARTTICLE_MODEL:
            case PARTTICLE_STRIP:
            case PARTTICLE_WIND:
            case PARTTICLE_ARRAW:
            case PARTTICLE_ROUND:
            case PARTTICLE_RANGE2:
            case PARTTICLE_DUMMY:
                return _bPlay;
            case PARTTICLE_SHRINK:
                return !_bStop;
        }

        return false;
    }

    public void MoveTo(Vector3 vPos)
    {
        _vPos = new Vector3(vPos.X - _fRange[0] / 2, vPos.Y - _fRange[1] / 2, vPos.Z - _fRange[2] / 2);

        _vPos += _vOffset;

        _vSavePos = _vPos;
    }

    public void FrameMove()
    {
        if (!_bPlay)
            return;
        if (IsDelay())
            return;

        if (_pcPath != null)
        {
            _pcPath.FrameMove(_pfDailTime);
            _vPos = _vSavePos + _pcPath.GetCurPos();
        }

        switch (_iType)
        {
            case PARTTICLE_SNOW:
                _FrameMoveSnow(this);
                break;
            case PARTTICLE_FIRE:
                _FrameMoveFire(this);
                break;
            case PARTTICLE_BLAST:
                _FrameMoveBlast(this);
                break;
            case PARTTICLE_RIPPLE:
                _FrameMoveRipple(this);
                break;
            case PARTTICLE_MODEL:
                _FrameMoveModel(this);
                break;
            case PARTTICLE_STRIP:
                _FrameMoveStrip(this);
                break;
            case PARTTICLE_WIND:
                _FrameMoveWind(this);
                break;
            case PARTTICLE_ARRAW:
                _FrameMoveArraw(this);
                break;
            case PARTTICLE_ROUND:
                _FrameMoveRound(this);
                break;
            case PARTTICLE_DUMMY:
                _FrameMoveDummy(this);
                break;
            case PARTTICLE_SHRINK:
                _FrameMoveShrink(this);
                break;
            case PARTTICLE_RANGE2:
                _FrameMoveRange2(this);
                break;
        }
    }

    /// <summary>Gives true when RenderSoft draws the live particles.</summary>
    public bool Render()
    {
        if (!_bPlay)
            return false;
        return UpdateDelay();
    }

    private bool IsDelay()
    {
        return (_fDelayTime > 0 && _fCurPlayTime < _fDelayTime);
    }

    private bool UpdateDelay()
    {
        if (_fPlayTime <= 0)
        {
            if (_fDelayTime > 0)
            {
                if (_fCurPlayTime >= _fDelayTime)
                {
                    return true;
                }
                _fCurPlayTime += _pfDailTime;
                return false;
            }
            return true;
        }
        else
        {
            if (_fDelayTime <= 0)
            {
                if (_fCurPlayTime >= _fPlayTime)
                {
                    Stop();
                    return _bPlay;
                }
                _fCurPlayTime += _pfDailTime;
                return true;
            }
            else
            {
                if (_fCurPlayTime >= _fDelayTime)
                {
                    if (!IsCreatePart())
                    {
                        switch (_iType)
                        {
                            case PARTTICLE_BLAST:
                                _CreateBlast(this, null);
                                break;
                        }
                    }
                    if (_fCurPlayTime >= _fPlayTime)
                    {
                        Stop();
                        return _bPlay;
                    }
                    _fCurPlayTime += _pfDailTime;
                    return true;
                }
                _fCurPlayTime += _pfDailTime;
                return false;
            }
        }
    }

    private bool IsCreatePart()
    {
        switch (_iType)
        {
            case PARTTICLE_BLAST:
                if (_vecParticle[0].m_bLive)
                    return true;
                break;
        }
        return false;
    }

    private static bool _CreateModel(OriginalParticleSystem pPart, CMPParticle pCtrl)
    {
        pPart._iParNum = 1;

        pCtrl.m_bLive = true;

        pCtrl.m_fLife = pPart._fLife;

        pCtrl.m_fFrameTime = pCtrl.m_fLife / pPart._wFrameCount;

        pCtrl.m_fCurTime = 0;
        pCtrl.m_wCurFrame = 0;
        pCtrl.m_fSize = pPart._vecFrameSize[0];
        pCtrl.m_SCurColor = pPart._vecFrameColor[0];

        return true;
    }

    private static void _FrameMoveModel(OriginalParticleSystem pPart)
    {
        ushort wCurFrame;
        ushort wNextFrame;
        float fLerp;
        CMPParticle pParticle;

        pParticle = pPart._vecParticle[0];
        pParticle.m_vPos = pPart._vPos + new Vector3(pPart._fRange[0] / 2,
            pPart._fRange[1] / 2, pPart._fRange[2] / 2);

        wCurFrame = pParticle.GetCurFrame(pPart._pfDailTime, pPart._wFrameCount);
        if (wCurFrame == pPart._wFrameCount)
        {
            _CreateModel(pPart, pParticle);
            return;
        }
        else
        {
            if (wCurFrame == pPart._wFrameCount - 1)
                wNextFrame = wCurFrame;
            else
                wNextFrame = (ushort)(wCurFrame + 1);
        }
        fLerp = pParticle.GetLerpValue();
        pParticle.m_fSize = pPart._vecFrameSize[wCurFrame] +
                            (pPart._vecFrameSize[wNextFrame] - pPart._vecFrameSize[wCurFrame]) * fLerp;
        pParticle.m_SCurColor = D3DXColorLerp(pPart._vecFrameColor[wCurFrame], pPart._vecFrameColor[wNextFrame],
            fLerp);
    }

    private static bool _CreateBlast(OriginalParticleSystem pPart, CMPParticle? pCtrl)
    {
        CMPParticle pParticle;
        for (int n = 0; n < pPart._iParNum; ++n)
        {
            pParticle = pPart._vecParticle[n];
            pParticle.m_vOldPos = new Vector3(pPart.Randf(pPart._fVecl),
                -pPart.Randf(pPart._fVecl), pPart.Randf(pPart._fVecl));
            pParticle.m_vAccel = pPart._vAccel;
            pParticle.m_vOldPos.X *= pPart.Rand(2) != 0 ? pPart._vDir.X : -pPart._vDir.X;
            pParticle.m_vOldPos.Y *= pPart.Rand(2) != 0 ? pPart._vDir.Y : -pPart._vDir.Y;
            pParticle.m_vOldPos.Z *= pPart._vDir.Z;

            pParticle.m_vPos = pPart._vPos + new Vector3(pPart.Randf(pPart._fRange[0]),
                pPart.Randf(pPart._fRange[1]), pPart.Randf(pPart._fRange[2]));
            pParticle.m_bLive = true;
            pParticle.m_fLife = pPart.Randf(pPart._fLife / pPart._iRoadom, pPart._fLife);

            pParticle.m_fFrameTime = pParticle.m_fLife / pPart._wFrameCount;

            pParticle.m_fCurTime = 0;
            pParticle.m_wCurFrame = 0;
            pParticle.m_fSize = pPart._vecFrameSize[0];
            pParticle.m_SCurColor = pPart._vecFrameColor[0];
            pParticle.m_fPartTime = -1;
        }
        pPart._wDeath = 0;
        return true;
    }

    private static void _FrameMoveBlast(OriginalParticleSystem pPart)
    {
        ushort wCurFrame;
        ushort wNextFrame;
        float fLerp;
        CMPParticle pParticle;

        for (ushort n = 0; n < pPart._iParNum; ++n)
        {
            pParticle = pPart._vecParticle[n];
            if (pParticle.m_bLive)
            {
                wCurFrame = pParticle.GetCurFrame(pPart._pfDailTime, pPart._wFrameCount);
                if (wCurFrame == pPart._wFrameCount)
                {
                    pPart._wDeath++;
                    if (pPart._wDeath == pPart._iParNum)
                    {
                        if (pPart._bLoop)
                        {
                            _CreateBlast(pPart, null);
                        }
                        else
                            pPart._bPlay = false;
                    }
                    continue;
                }
                else
                {
                    if (wCurFrame == pPart._wFrameCount - 1)
                        wNextFrame = wCurFrame;
                    else
                        wNextFrame = (ushort)(wCurFrame + 1);
                }
                fLerp = pParticle.GetLerpValue();
                pParticle.m_fSize = pPart._vecFrameSize[wCurFrame] +
                                    (pPart._vecFrameSize[wNextFrame] - pPart._vecFrameSize[wCurFrame]) * fLerp;

                pParticle.m_vVel = pParticle.m_vOldPos * pPart._pfDailTime;

                pParticle.m_vPos += pParticle.m_vVel;
                pParticle.m_vOldPos += pParticle.m_vAccel * pPart._pfDailTime;

                pParticle.m_SCurColor = D3DXColorLerp(pPart._vecFrameColor[wCurFrame],
                    pPart._vecFrameColor[wNextFrame], fLerp);
            }
        }
    }

    // This is different from the original, which sets _fCurTime to 0.
    private static void KeepSpawnTime(OriginalParticleSystem pPart)
    {
        pPart._fCurTime = Math.Min(pPart._fCurTime - pPart._fStep, pPart._fStep);
    }

    private static bool _CreateStrip(OriginalParticleSystem pPart, CMPParticle pCtrl)
    {
        pPart._iParNum = 1;
        pCtrl.m_bLive = true;
        return true;
    }

    private static void _FrameMoveStrip(OriginalParticleSystem pPart)
    {
        CMPParticle pParticle;

        pParticle = pPart._vecParticle[0];
        pParticle.m_vPos = pPart._vPos;
        pParticle.m_SCurColor = pPart._vecFrameColor[0];

        pParticle.m_fSize = pPart._vecFrameSize[0];
    }

    private static bool _CreateFire(OriginalParticleSystem pPart, CMPParticle pCtrl)
    {
        pPart._fCurTime += pPart._pfDailTime;

        if (pPart._fCurTime >= pPart._fStep)
        {
            KeepSpawnTime(pPart);

            pCtrl.m_vOldPos = D3DXVec3Normalize(pPart._vDir);
            pCtrl.m_vPos = pPart._vPos + new Vector3(pPart.Randf(pPart._fRange[0]),
                pPart.Randf(pPart._fRange[1]), pPart.Randf(pPart._fRange[2]));
            pCtrl.m_bLive = true;
            pCtrl.m_fLife = pPart.Randf(pPart._fLife / pPart._iRoadom, pPart._fLife);

            pCtrl.m_fFrameTime = pCtrl.m_fLife / pPart._wFrameCount;

            pCtrl.m_fCurTime = 0;
            pCtrl.m_wCurFrame = 0;
            pCtrl.m_fSize = pPart._vecFrameSize[0];
            pCtrl.m_SCurColor = pPart._vecFrameColor[0];

            return true;
        }
        return false;
    }

    private static void _FrameMoveFire(OriginalParticleSystem pPart)
    {
        ushort wCurFrame;
        ushort wNextFrame;
        float fLerp;
        CMPParticle pParticle;

        if (pPart._bStop == false)
        {
            if (pPart.m_strHitEff != "")
            {
                if (pPart.m_pMap != null)
                {
                    if (pPart._pcPath != null)
                    {
                        if (pPart._pcPath.IsEnd())
                        {
                            Vector3 VPos = pPart._vSavePos + new Vector3(pPart._fRange[0] / 2,
                                pPart._fRange[1] / 2, pPart._fRange[2] / 2) + pPart._pcPath.GetEnd();
                            VPos.Z = pPart.m_pMap.GetGridHeight((int)VPos.X * 2, (int)VPos.Y * 2);
                            if (VPos.Z < 0)
                                VPos.Z = 0.1f;
                            pPart.Stop();
                            pPart.SendResMessage(pPart.m_strHitEff, VPos);
                        }
                    }
                    else
                    {
                        pPart.Stop();
                    }
                }
            }
        }

        for (ushort n = 0; n < pPart._iParNum; ++n)
        {
            pParticle = pPart._vecParticle[n];
            if (pParticle.m_bLive)
            {
                wCurFrame = pParticle.GetCurFrame(pPart._pfDailTime, pPart._wFrameCount);
                if (wCurFrame == pPart._wFrameCount)
                {
                    if (pPart._bStop)
                    {
                        pPart._wDeath++;
                        if (pPart._wDeath >= pPart._iParNum)
                        {
                            pPart._bPlay = false;
                            return;
                        }
                    }
                    continue;
                }
                else
                {
                    if (wCurFrame == pPart._wFrameCount - 1)
                        wNextFrame = wCurFrame;
                    else
                        wNextFrame = (ushort)(wCurFrame + 1);
                }
                fLerp = pParticle.GetLerpValue();
                pParticle.m_fSize = pPart._vecFrameSize[wCurFrame] +
                                    (pPart._vecFrameSize[wNextFrame] - pPart._vecFrameSize[wCurFrame]) * fLerp;

                pParticle.m_vVel = pParticle.m_vOldPos * (pPart._fVecl * pPart._pfDailTime);
                if (pPart.rand() % 2 != 0)
                    pParticle.m_vAccel = (pPart._vAccel * pPart._pfDailTime);
                else
                    pParticle.m_vAccel = -(pPart._vAccel * pPart._pfDailTime);

                pParticle.m_vVel += pParticle.m_vAccel;

                pParticle.m_vPos += pParticle.m_vVel;
                pParticle.m_SCurColor = D3DXColorLerp(pPart._vecFrameColor[wCurFrame],
                    pPart._vecFrameColor[wNextFrame], fLerp);
            }
            else
            {
                if (!pPart._bStop)
                {
                    _CreateFire(pPart, pParticle);
                }
            }
        }
    }

    private static bool _CreateSnow(OriginalParticleSystem pPart, CMPParticle pCtrl)
    {
        pPart._fCurTime += pPart._pfDailTime;

        if (pPart._fCurTime >= pPart._fStep)
        {
            KeepSpawnTime(pPart);

            if (pPart._iRoadom == 1)
                pCtrl.m_vOldPos = new Vector3(pPart._fVecl, pPart._fVecl, pPart._fVecl);
            else
            {
                float flerp = pPart._fVecl / pPart._iRoadom;
                pCtrl.m_vOldPos = new Vector3(pPart.Randf(flerp, pPart._fVecl), pPart.Randf(flerp, pPart._fVecl),
                    pPart.Randf(flerp, pPart._fVecl));
            }
            pCtrl.m_vAccel = pPart._vAccel;
            pCtrl.m_vOldPos.X *= pPart.Rand(2) != 0 ? pPart._vDir.X : -pPart._vDir.X;
            pCtrl.m_vOldPos.Y *= pPart.Rand(2) != 0 ? pPart._vDir.Y : -pPart._vDir.Y;
            pCtrl.m_vOldPos.Z *= pPart._vDir.Z;
            if (!(pCtrl.m_vOldPos.Z != 0.0f))
                return false;

            pCtrl.m_vPos = pPart._vPos + new Vector3(pPart.Randf(pPart._fRange[0]),
                pPart.Randf(pPart._fRange[1]), pPart.Randf(pPart._fRange[2]));
            pCtrl.m_bLive = true;
            pCtrl.m_fLife = pPart.Randf(pPart._fLife / pPart._iRoadom, pPart._fLife);

            pCtrl.m_fFrameTime = pCtrl.m_fLife / pPart._wFrameCount;

            pCtrl.m_fCurTime = 0;
            pCtrl.m_wCurFrame = 0;
            pCtrl.m_fSize = pPart._vecFrameSize[0];
            pCtrl.m_SCurColor = pPart._vecFrameColor[0];

            return true;
        }
        return false;
    }

    private static void _FrameMoveSnow(OriginalParticleSystem pPart)
    {
        ushort wCurFrame;
        ushort wNextFrame;
        float fLerp;
        CMPParticle pParticle;

        for (ushort n = 0; n < pPart._iParNum; ++n)
        {
            pParticle = pPart._vecParticle[n];
            if (pParticle.m_bLive)
            {
                wCurFrame = pParticle.GetCurFrame(pPart._pfDailTime, pPart._wFrameCount);
                if (wCurFrame == pPart._wFrameCount)
                {
                    if (pPart._bStop)
                    {
                        pPart._wDeath++;
                        if (pPart._wDeath >= pPart._iParNum)
                        {
                            pPart._bPlay = false;
                            return;
                        }
                    }
                    continue;
                }
                else
                {
                    if (wCurFrame == pPart._wFrameCount - 1)
                        wNextFrame = wCurFrame;
                    else
                        wNextFrame = (ushort)(wCurFrame + 1);
                }
                fLerp = pParticle.GetLerpValue();
                pParticle.m_fSize = pPart._vecFrameSize[wCurFrame] +
                                    (pPart._vecFrameSize[wNextFrame] - pPart._vecFrameSize[wCurFrame]) * fLerp;

                pParticle.m_vVel = pParticle.m_vOldPos * pPart._pfDailTime;
                if (pPart.rand() % 2 != 0)
                    pParticle.m_vVel += (pParticle.m_vAccel * pPart._pfDailTime);
                else
                    pParticle.m_vVel -= (pParticle.m_vAccel * pPart._pfDailTime);

                pParticle.m_vPos += pParticle.m_vVel;

                pParticle.m_SCurColor = D3DXColorLerp(pPart._vecFrameColor[wCurFrame],
                    pPart._vecFrameColor[wNextFrame], fLerp);
            }
            else
            {
                if (!pPart._bStop)
                {
                    _CreateSnow(pPart, pParticle);
                }
            }
        }
    }

    private static bool _CreateRipple(OriginalParticleSystem pPart, CMPParticle pCtrl)
    {
        pPart._fCurTime += pPart._pfDailTime;

        if (pPart._fCurTime >= pPart._fStep)
        {
            KeepSpawnTime(pPart);
            pCtrl.m_vPos = pPart._vPos + new Vector3(pPart.Randf(pPart._fRange[0]),
                pPart.Randf(pPart._fRange[1]), pPart.Randf(pPart._fRange[2]));
            pCtrl.m_bLive = true;
            pCtrl.m_fLife = pPart.Randf(pPart._fLife / pPart._iRoadom, pPart._fLife);

            pCtrl.m_fFrameTime = pCtrl.m_fLife / pPart._wFrameCount;

            pCtrl.m_fCurTime = 0;
            pCtrl.m_wCurFrame = 0;
            pCtrl.m_fSize = pPart._vecFrameSize[0];
            pCtrl.m_SCurColor = pPart._vecFrameColor[0];

            return true;
        }
        return false;
    }

    // The copy does not include the branch for a stopped ripple, because Stop does not set _bStop for a ripple.
    private static void _FrameMoveRipple(OriginalParticleSystem pPart)
    {
        ushort wCurFrame;
        ushort wNextFrame;
        float fLerp;
        CMPParticle pParticle;

        if (pPart._wDeath >= pPart._iParNum)
            return;
        for (ushort n = 0; n < pPart._iParNum; ++n)
        {
            pParticle = pPart._vecParticle[n];
            if (pParticle.m_bLive)
            {
                wCurFrame = pParticle.GetCurFrame(pPart._pfDailTime, pPart._wFrameCount);
                if (wCurFrame == pPart._wFrameCount)
                {
                    continue;
                }
                else
                {
                    if (wCurFrame == pPart._wFrameCount - 1)
                        wNextFrame = wCurFrame;
                    else
                        wNextFrame = (ushort)(wCurFrame + 1);
                }
                fLerp = pParticle.GetLerpValue();
                pParticle.m_fSize = pPart._vecFrameSize[wCurFrame] +
                                    (pPart._vecFrameSize[wNextFrame] - pPart._vecFrameSize[wCurFrame]) * fLerp;
                pParticle.m_SCurColor = D3DXColorLerp(pPart._vecFrameColor[wCurFrame],
                    pPart._vecFrameColor[wNextFrame], fLerp);
            }
            else
            {
                if (!pPart._bStop)
                    _CreateRipple(pPart, pParticle);
            }
        }
    }

    private static bool _CreateShrink(OriginalParticleSystem pPart, CMPParticle pCtrl)
    {
        pPart._fCurTime += pPart._pfDailTime;

        if (pPart._fCurTime >= pPart._fStep)
        {
            KeepSpawnTime(pPart);

            Vector3 vpos = pPart._vPos + new Vector3(pPart._fRange[0] / 2, pPart._fRange[1] / 2,
                pPart._fRange[2] / 2);
            pCtrl.m_vOldPos = vpos;

            pCtrl.m_vPos = pPart._vPos + new Vector3(pPart.Randf(pPart._fRange[0]),
                pPart.Randf(pPart._fRange[1]), pPart.Randf(pPart._fRange[2]));

            pCtrl.m_vAccel = vpos - pCtrl.m_vPos;
            pCtrl.m_vAccel = D3DXVec3Normalize(pCtrl.m_vAccel);

            pCtrl.m_bLive = true;
            pCtrl.m_fLife = pPart.Randf(pPart._fLife / pPart._iRoadom, pPart._fLife);

            pCtrl.m_fFrameTime = pCtrl.m_fLife / pPart._wFrameCount;

            pCtrl.m_fCurTime = 0;
            pCtrl.m_wCurFrame = 0;
            pCtrl.m_fSize = pPart._vecFrameSize[0];
            pCtrl.m_SCurColor = pPart._vecFrameColor[0];

            return true;
        }
        return false;
    }

    private static void _FrameMoveShrink(OriginalParticleSystem pPart)
    {
        ushort wCurFrame;
        ushort wNextFrame;
        float fLerp;
        CMPParticle pParticle;

        for (ushort n = 0; n < pPart._iParNum; ++n)
        {
            pParticle = pPart._vecParticle[n];
            if (pParticle.m_bLive)
            {
                wCurFrame = pParticle.GetCurFrame(pPart._pfDailTime, pPart._wFrameCount);
                if (wCurFrame == pPart._wFrameCount)
                {
                    continue;
                }
                else
                {
                    if (wCurFrame == pPart._wFrameCount - 1)
                        wNextFrame = wCurFrame;
                    else
                        wNextFrame = (ushort)(wCurFrame + 1);
                }
                fLerp = pParticle.GetLerpValue();
                pParticle.m_fSize = pPart._vecFrameSize[wCurFrame] +
                                    (pPart._vecFrameSize[wNextFrame] - pPart._vecFrameSize[wCurFrame]) * fLerp;

                pParticle.m_vPos += pParticle.m_vAccel * (pPart._fVecl * pPart._pfDailTime);
                if (PointPointRange(pParticle.m_vPos, pParticle.m_vOldPos, 0.5f))
                {
                    pParticle.m_bLive = false;
                    if (pPart._bStop)
                    {
                        pPart._wDeath++;
                        if (pPart._wDeath >= pPart._iParNum)
                            pPart._bPlay = false;
                    }
                    continue;
                }

                pParticle.m_SCurColor = D3DXColorLerp(pPart._vecFrameColor[wCurFrame],
                    pPart._vecFrameColor[wNextFrame], fLerp);
            }
            else
            {
                if (!pPart._bStop)
                {
                    _CreateShrink(pPart, pParticle);
                }
            }
        }
    }

    private static bool _CreateRange2(OriginalParticleSystem pPart, CMPParticle pCtrl)
    {
        pPart._fCurTime += pPart._pfDailTime;

        if (pPart._fCurTime >= pPart._fStep)
        {
            KeepSpawnTime(pPart);

            pCtrl.m_vOldPos = D3DXVec3Normalize(pPart._vDir);

            pCtrl.m_vPos = pPart._vPos + new Vector3(pPart.Randf(pPart._fRange[0]),
                pPart.Randf(pPart._fRange[1]), pPart._fRange[2]);

            pCtrl.m_bLive = true;
            pCtrl.m_SCurColor = new Vector4(1, 1, 1, 1);
            pCtrl.m_fSize = pPart._vecFrameSize[0];

            return true;
        }
        return false;
    }

    private static void _FrameMoveRange2(OriginalParticleSystem pPart)
    {
        CMPParticle pParticle;

        pParticle = pPart._vecParticle[0];
        pParticle.m_fLife += pPart._pfDailTime;
        if (pParticle.m_fLife > pPart._fLife)
            pPart._bStop = true;

        bool bcon = false;

        for (ushort n = 0; n < pPart._iParNum; ++n)
        {
            pParticle = pPart._vecParticle[n];
            if (pParticle.m_bLive)
            {
                bcon = true;
                pParticle.m_vVel = pParticle.m_vOldPos * (pPart._fVecl * pPart._pfDailTime);

                pParticle.m_vPos += pParticle.m_vVel;

                if (pPart.m_pMap != null)
                {
                    float fei = pPart.m_pMap.GetGridHeight((int)pParticle.m_vPos.X * 2,
                        (int)pParticle.m_vPos.Y * 2);
                    if (pParticle.m_vPos.Z < fei || pParticle.m_vPos.Z > 50.0f)
                    {
                        pParticle.m_bLive = false;
                        pParticle.m_vPos.Z = fei;
                        pPart.SendResMessage(pPart.m_strHitEff, pParticle.m_vPos);
                        continue;
                    }
                }
                else
                {
                    if (pParticle.m_vPos.Z < 0 || pParticle.m_vPos.Z > 50.0f)
                    {
                        pParticle.m_bLive = false;
                        pPart.SendResMessage(pPart.m_strHitEff, pParticle.m_vPos);
                        continue;
                    }
                }

                pParticle.m_fSize = pPart._vecFrameSize[0];
            }
            else
            {
                if (!pPart._bStop)
                    _CreateRange2(pPart, pParticle);
            }
        }
        if (pPart._bStop)
        {
            if (!bcon)
            {
                pPart._bPlay = false;
                return;
            }
        }
    }

    private static bool _CreateWind(OriginalParticleSystem pPart, CMPParticle pCtrl)
    {
        pPart._fCurTime += pPart._pfDailTime;

        if (pPart._fCurTime >= pPart._fStep)
        {
            KeepSpawnTime(pPart);

            pCtrl.m_vPos = pPart._vPos + new Vector3(pPart.Randf(pPart._fRange[0]),
                pPart.Randf(pPart._fRange[1]), pPart.Randf(pPart._fRange[2]));
            pCtrl.m_vOldPos = pCtrl.m_vPos;
            pCtrl.m_vAccel = new Vector3(0, 0, 0);

            pCtrl.m_bLive = true;
            pCtrl.m_fLife = pPart._fLife;

            pCtrl.m_fFrameTime = pCtrl.m_fLife / pPart._wFrameCount;

            pCtrl.m_vVel.Z = pPart._fVecl;

            pCtrl.m_fCurTime = 0;
            pCtrl.m_wCurFrame = 0;
            pCtrl.m_fSize = pPart._vecFrameSize[0];
            pCtrl.m_SCurColor = pPart._vecFrameColor[0];

            return true;
        }
        return false;
    }

    private static void _FrameMoveWind(OriginalParticleSystem pPart)
    {
        ushort wCurFrame;
        ushort wNextFrame;
        float fLerp;
        CMPParticle pParticle;

        for (ushort n = 0; n < pPart._iParNum; ++n)
        {
            pParticle = pPart._vecParticle[n];
            if (pParticle.m_bLive)
            {
                wCurFrame = pParticle.GetCurFrame(pPart._pfDailTime, pPart._wFrameCount);
                if (wCurFrame == pPart._wFrameCount)
                {
                    if (pPart._bStop)
                    {
                        pPart._wDeath++;
                        if (pPart._wDeath == pPart._iParNum)
                        {
                            pPart._bPlay = false;
                            pPart._wDeath = 0;
                            return;
                        }
                    }
                    continue;
                }
                else
                {
                    if (wCurFrame == pPart._wFrameCount - 1)
                        wNextFrame = wCurFrame;
                    else
                        wNextFrame = (ushort)(wCurFrame + 1);
                }
                fLerp = pParticle.GetLerpValue();
                pParticle.m_fSize = pPart._vecFrameSize[wCurFrame] +
                                    (pPart._vecFrameSize[wNextFrame] - pPart._vecFrameSize[wCurFrame]) * fLerp;
                pParticle.m_SCurColor = D3DXColorLerp(pPart._vecFrameColor[wCurFrame],
                    pPart._vecFrameColor[wNextFrame], fLerp);

                pParticle.m_vAccel.Y += pPart._vDir.Y * pPart._pfDailTime;
                pParticle.m_vAccel.Z += pPart._vDir.Z * pPart._pfDailTime;

                Matrix4x4 tm;
                Vector3 tpos;

                ref float fz = ref pParticle.m_vCurAngle.Z;
                fz += pParticle.m_vVel.Z * pPart._pfDailTime;
                if (fz >= 6.283185f)
                    fz = fz - 6.283185f;
                tm = Matrix4x4.CreateRotationZ(fz);
                tpos = Vector3.Transform(pParticle.m_vAccel, tm);
                pParticle.m_vPos = tpos + pParticle.m_vOldPos;
            }
            else
            {
                if (!pPart._bStop)
                    _CreateWind(pPart, pParticle);
            }
        }
    }

    private static bool _CreateArraw(OriginalParticleSystem pPart, CMPParticle pCtrl)
    {
        pPart._iParNum = 1;

        pCtrl.m_bLive = true;

        pCtrl.m_fLife = pPart._fLife;

        pCtrl.m_fFrameTime = pCtrl.m_fLife / pPart._wFrameCount;

        pCtrl.m_fCurTime = 0;
        pCtrl.m_wCurFrame = 0;
        pCtrl.m_fSize = pPart._vecFrameSize[0];
        pCtrl.m_SCurColor = pPart._vecFrameColor[0];

        return true;
    }

    private static void _FrameMoveArraw(OriginalParticleSystem pPart)
    {
        ushort wCurFrame;
        ushort wNextFrame;
        float fLerp;
        CMPParticle pParticle;

        pParticle = pPart._vecParticle[0];
        pParticle.m_vPos = pPart._vPos + new Vector3(pPart._fRange[0] / 2,
            pPart._fRange[1] / 2, pPart._fRange[2] / 2);

        wCurFrame = pParticle.GetCurFrame(pPart._pfDailTime, pPart._wFrameCount);
        if (wCurFrame == pPart._wFrameCount)
        {
            _CreateArraw(pPart, pParticle);
            return;
        }
        else
        {
            if (wCurFrame == pPart._wFrameCount - 1)
                wNextFrame = wCurFrame;
            else
                wNextFrame = (ushort)(wCurFrame + 1);
        }
        fLerp = pParticle.GetLerpValue();
        pParticle.m_fSize = pPart._vecFrameSize[wCurFrame] +
                            (pPart._vecFrameSize[wNextFrame] - pPart._vecFrameSize[wCurFrame]) * fLerp;
        pParticle.m_SCurColor = D3DXColorLerp(pPart._vecFrameColor[wCurFrame], pPart._vecFrameColor[wNextFrame],
            fLerp);
    }

    private static bool _CreateRound(OriginalParticleSystem pPart, CMPParticle? pCtrl)
    {
        float angle = (float)(MathF.PI * 2) / pPart._iParNum;
        Vector3 dir = new Vector3(0, pPart._fRange[1], 0);
        Vector3 pos;
        Matrix4x4 mat;
        CMPParticle pParticle;
        for (int n = 0; n < pPart._iParNum; ++n)
        {
            pParticle = pPart._vecParticle[n];

            mat = Matrix4x4.CreateRotationZ(angle * n);
            pos = Vector3.Transform(dir, mat);

            pParticle.m_vOldPos = pos;

            pParticle.m_bLive = true;
            pParticle.m_fLife = pPart._fLife;

            pParticle.m_fFrameTime = pParticle.m_fLife / pPart._wFrameCount;

            pParticle.m_fCurTime = 0;
            pParticle.m_wCurFrame = 0;
            pParticle.m_fSize = pPart._vecFrameSize[0];
            pParticle.m_SCurColor = pPart._vecFrameColor[0];

        }
        pPart._wDeath = 0;
        pPart._fCurTime = 0;
        return true;
    }

    private static void _FrameMoveRound(OriginalParticleSystem pPart)
    {
        ushort wCurFrame;
        ushort wNextFrame;
        float fLerp;
        CMPParticle pParticle;
        Vector3 pos;
        Matrix4x4 mat;

        pPart._fCurTime += pPart._fVecl * pPart._pfDailTime;
        if (pPart._fCurTime >= 6.283185f)
            pPart._fCurTime = pPart._fCurTime - 6.283185f;
        mat = Matrix4x4.CreateRotationZ(pPart._fCurTime);

        for (ushort n = 0; n < pPart._iParNum; ++n)
        {
            pParticle = pPart._vecParticle[n];
            if (pParticle.m_bLive)
            {
                wCurFrame = pParticle.GetCurFrame(pPart._pfDailTime, pPart._wFrameCount);
                if (wCurFrame == pPart._wFrameCount)
                {
                    pParticle.m_bLive = true;
                    pParticle.m_wCurFrame = 0;
                    continue;
                }
                else
                {
                    if (wCurFrame == pPart._wFrameCount - 1)
                        wNextFrame = 0;
                    else
                        wNextFrame = (ushort)(wCurFrame + 1);
                }
                fLerp = pParticle.GetLerpValue();
                pParticle.m_fSize = pPart._vecFrameSize[wCurFrame] +
                                    (pPart._vecFrameSize[wNextFrame] - pPart._vecFrameSize[wCurFrame]) * fLerp;

                pos = Vector3.Transform(pParticle.m_vOldPos, mat);
                pParticle.m_vPos = pos;
                Vector3 vt = pPart._vPos + new Vector3(pPart._fRange[0] / 2, pPart._fRange[1] / 2,
                    pPart._fRange[2] / 2);
                pParticle.m_vPos += vt;

                pParticle.m_SCurColor = D3DXColorLerp(pPart._vecFrameColor[wCurFrame],
                    pPart._vecFrameColor[wNextFrame], fLerp);
            }
        }
    }

    private static bool _CreateDummy(OriginalParticleSystem pPart, CMPParticle pCtrl)
    {
        pPart._fCurTime += pPart._pfDailTime;

        if (pPart._fCurTime >= pPart._fStep)
        {
            KeepSpawnTime(pPart);

            pCtrl.m_vOldPos = D3DXVec3Normalize(pPart._vDir);

            float dist = pPart.Randf(pPart._fDummyDist, pPart._iParNum);
            pCtrl.m_vPos = pPart._vDummyPos + pPart._vDummyDir * dist;

            pCtrl.m_bLive = true;
            pCtrl.m_fLife = pPart.Randf(pPart._fLife / pPart._iRoadom, pPart._fLife);

            pCtrl.m_fFrameTime = pCtrl.m_fLife / pPart._wFrameCount;

            pCtrl.m_fCurTime = 0;
            pCtrl.m_wCurFrame = 0;
            pCtrl.m_fSize = pPart._vecFrameSize[0];
            pCtrl.m_SCurColor = pPart._vecFrameColor[0];

            return true;
        }
        return false;
    }

    private static void _FrameMoveDummy(OriginalParticleSystem pPart)
    {
        if (!pPart.GetDummyPosList())
            pPart._bPlay = false;

        ushort wCurFrame;
        ushort wNextFrame;
        float fLerp;
        CMPParticle pParticle;

        for (ushort n = 0; n < pPart._iParNum; ++n)
        {
            pParticle = pPart._vecParticle[n];
            if (pParticle.m_bLive)
            {
                wCurFrame = pParticle.GetCurFrame(pPart._pfDailTime, pPart._wFrameCount);
                if (wCurFrame == pPart._wFrameCount)
                {
                    continue;
                }
                else
                {
                    if (wCurFrame == pPart._wFrameCount - 1)
                        wNextFrame = wCurFrame;
                    else
                        wNextFrame = (ushort)(wCurFrame + 1);
                }
                fLerp = pParticle.GetLerpValue();
                pParticle.m_fSize = pPart._vecFrameSize[wCurFrame] +
                                    (pPart._vecFrameSize[wNextFrame] - pPart._vecFrameSize[wCurFrame]) * fLerp;

                pParticle.m_vVel = pParticle.m_vOldPos * (pPart._fVecl * pPart._pfDailTime);
                if (pPart.rand() % 2 != 0)
                    pParticle.m_vAccel = (pPart._vAccel * pPart._pfDailTime);
                else
                    pParticle.m_vAccel = -(pPart._vAccel * pPart._pfDailTime);

                pParticle.m_vVel += pParticle.m_vAccel;

                pParticle.m_vPos += pParticle.m_vVel;
                pParticle.m_SCurColor = D3DXColorLerp(pPart._vecFrameColor[wCurFrame],
                    pPart._vecFrameColor[wNextFrame], fLerp);
            }
            else
            {
                _CreateDummy(pPart, pParticle);
            }
        }
    }

    /// <summary>
    /// The turn of the model effect of a Shrink or Range2 particle: RotatingXZ of GetDirRotation of its direction.
    /// </summary>
    public static Matrix4x4 DirectionTurn(Vector3 vDir)
    {
        Vector2 vangle;
        GetDirRotation(out vangle, vDir);
        Matrix4x4 mat;
        RotatingXZ(out mat, vangle.X, vangle.Y);
        return mat;
    }

    private static void GetDirRotation(out Vector2 pOut, Vector3 pDir)
    {
        pOut = default;
        float fDist = pDir.Length();
        if (pDir.Z == 0)
        {
            pOut.X = 0;
        }
        else
        {
            var v = new Vector3(0.0f, 0.0f, 1.0f);
            pOut.X = MathF.Asin(Vector3.Dot(pDir, v) / fDist);
        }
        if (pDir.X == 0 && pDir.Y == 0)
        {
            pOut.Y = 0;
        }
        else
        {
            Vector3[] v = [new Vector3(pDir.X, pDir.Y, 0.0f), new Vector3(0.0f, 1.0f, 0.0f)];
            fDist = v[0].Length();
            pOut.Y = MathF.Acos(Vector3.Dot(v[0], v[1]) / fDist);
            if (pDir.X >= 0.0f)
            {
                pOut.Y = -pOut.Y;
            }
        }
    }

    // D3DXMatrixRotationX, D3DXMatrixRotationZ and D3DXMatrixMultiply use the same row vectors as System.Numerics.
    private static void RotatingXZ(out Matrix4x4 pmat, float fAngleX, float fAngleZ)
    {
        Matrix4x4 mat;
        mat = Matrix4x4.CreateRotationX(fAngleX);
        pmat = Matrix4x4.CreateRotationZ(fAngleZ);
        pmat = Matrix4x4.Multiply(mat, pmat);
    }

    private static bool PointPointRange(Vector3 vPoint1, Vector3 vPoint2, float fRange)
    {
        return ((MathF.Abs(vPoint1.X - vPoint2.X) < fRange) &&
                (MathF.Abs(vPoint1.Y - vPoint2.Y) < fRange) &&
                (MathF.Abs(vPoint1.Z - vPoint2.Z) < fRange));
    }

    // D3DXVec3Normalize gives a zero vector for a zero vector.
    private static Vector3 D3DXVec3Normalize(Vector3 pV)
    {
        float norm = pV.Length();
        return norm == 0 ? Vector3.Zero : pV / norm;
    }

    private static Vector4 D3DXColorLerp(Vector4 pC1, Vector4 pC2, float s)
    {
        return new Vector4(pC1.X + s * (pC2.X - pC1.X), pC1.Y + s * (pC2.Y - pC1.Y), pC1.Z + s * (pC2.Z - pC1.Z),
            pC1.W + s * (pC2.W - pC1.W));
    }

    public class CMPParticle
    {
        public Vector3 m_vPos = new Vector3(0, 0, 0);
        public Vector3 m_vOldPos = new Vector3(0, 0, 0);
        public Vector3 m_vVel = new Vector3(0, 0, 0);
        public Vector3 m_vAccel = new Vector3(0, 0, 0);
        public Vector3 m_vCurAngle = new Vector3(0, 0, 0);
        public bool m_bLive = false;
        public float m_fLife = 0;
        public float m_fCurTime = 0;
        public ushort m_wCurFrame = 0;
        public float m_fFrameTime = 0;
        public Vector4 m_SCurColor = new Vector4(1, 1, 1, 1);
        public float m_fSize = 1.0f;
        public float m_fPartTime = 0;

        // This is different from the original and the same as the client. The time after the end of a frame goes to the
        // next frames. The original moves only one frame and sets m_fCurTime to 0.
        public ushort GetCurFrame(float fDailTime, ushort wTotalFrame)
        {
            m_fCurTime += fDailTime;
            while (m_fCurTime >= m_fFrameTime)
            {
                m_fCurTime -= m_fFrameTime;
                m_wCurFrame++;
                if (m_wCurFrame >= wTotalFrame)
                {
                    m_wCurFrame = wTotalFrame;
                    m_bLive = false;
                    break;
                }
            }
            return m_wCurFrame;
        }

        public float GetLerpValue()
        {
            return m_fCurTime / m_fFrameTime;
        }
    }

    public record SentHit(string Name, Vector3 Point);

    /// <summary>
    /// The grid height of <c>MPMap</c>, at two cells for each metre.
    /// </summary>
    public interface IGridHeight
    {
        float GetGridHeight(int nX, int nY);
    }

    public class CEffPath
    {
        public Vector3[] m_vecPath;
        public float[] m_vecDist;
        public Vector3[] m_vecDir;
        public int m_iFrameCount;
        public float m_fVel;
        public int m_iCurFrame;
        public float m_fCurDist;
        public Vector3 m_vCurPos;
        public bool m_bEnd;

        public CEffPath(Vector3[] points, float vel)
        {
            m_iFrameCount = points.Length;
            m_vecPath = points;
            m_vecDist = new float[m_iFrameCount];
            m_vecDir = new Vector3[m_iFrameCount];
            m_fVel = vel;
            for (int n = 0; n < m_iFrameCount - 1; n++)
            {
                m_vecDir[n] = m_vecPath[n + 1] - m_vecPath[n];
                m_vecDist[n] = m_vecDir[n].Length();
                m_vecDir[n] = D3DXVec3Normalize(m_vecDir[n]);
            }
            Reset();
        }

        public void Reset() { m_iCurFrame = 0; m_vCurPos = m_vecPath[0]; m_fCurDist = 0; }

        public void FrameMove(float fDailTime)
        {
            if (m_iFrameCount <= 0)
                return;
            m_bEnd = false;

            float fvel = m_fVel * fDailTime;
            m_fCurDist += fvel;
            while (m_fCurDist >= m_vecDist[m_iCurFrame])
            {
                m_fCurDist -= m_vecDist[m_iCurFrame];
                m_iCurFrame++;
                if (m_iCurFrame >= m_iFrameCount - 1)
                {
                    m_iCurFrame = 0;
                    m_bEnd = true;
                }
            }
            m_vCurPos = m_vecPath[m_iCurFrame] + (m_vecDir[m_iCurFrame] * m_fCurDist);
        }

        public Vector3 GetCurPos() { return m_vCurPos; }

        public Vector3 GetEnd() { return m_vecPath[m_iFrameCount - 1]; }

        public bool IsEnd() { return m_bEnd; }
    }
}
