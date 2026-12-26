using System;
using Godot;

namespace OpenPKO.Client.Features.Characters;

public class NameplateDrawing
{
    private readonly CanvasItem _owner;

    private readonly int _drawIndex;

    private readonly Action<Rid> _draw;

    private readonly Callable _redraw;

    private Rid _item;

    private bool _isRedrawQueued;

    private bool _isFreed;

    public NameplateDrawing(CanvasItem owner, int drawIndex, Action<Rid> draw)
    {
        _owner = owner;
        _drawIndex = drawIndex;
        _draw = draw;
        _redraw = Callable.From(Redraw);
    }

    public void QueueRedraw()
    {
        if (_isRedrawQueued || _isFreed)
        {
            return;
        }

        _isRedrawQueued = true;
        _redraw.CallDeferred();
    }

    public void Free()
    {
        _isFreed = true;

        if (_item.IsValid)
        {
            RenderingServer.FreeRid(_item);
            _item = default;
        }
    }

    private void Redraw()
    {
        _isRedrawQueued = false;

        if (_isFreed || !GodotObject.IsInstanceValid(_owner))
        {
            return;
        }

        if (!_item.IsValid)
        {
            _item = RenderingServer.CanvasItemCreate();
            RenderingServer.CanvasItemSetParent(_item, _owner.GetCanvasItem());
            RenderingServer.CanvasItemSetDrawIndex(_item, _drawIndex);
        }

        RenderingServer.CanvasItemClear(_item);
        _draw(_item);
    }
}
