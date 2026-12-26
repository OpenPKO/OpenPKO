namespace OpenPKO.Client.Features.Ships;

public class MainCharacterSwitch(uint boundId)
{
    private uint? _requestedId;

    private uint? _keptId;

    public uint BoundId { get; private set; } = boundId;

    public MainCharacterSwitchStep Request(uint worldId, bool isInWorld)
    {
        if (worldId == BoundId)
        {
            _requestedId = null;

            return MainCharacterSwitchStep.None;
        }

        if (!isInWorld)
        {
            _requestedId = worldId;

            return MainCharacterSwitchStep.None;
        }

        return Bind(worldId);
    }

    public MainCharacterSwitchStep Appear(uint worldId)
    {
        return worldId == _requestedId ? Bind(worldId) : MainCharacterSwitchStep.None;
    }

    public MainCharacterSwitchStep Disappear(uint worldId)
    {
        if (worldId != BoundId)
        {
            return new MainCharacterSwitchStep(DetachId: worldId);
        }

        _keptId = worldId;

        return MainCharacterSwitchStep.None;
    }

    private MainCharacterSwitchStep Bind(uint worldId)
    {
        var detachId = _keptId == BoundId ? _keptId : null;

        BoundId = worldId;
        _requestedId = null;
        _keptId = null;

        return new MainCharacterSwitchStep(worldId, detachId);
    }
}
