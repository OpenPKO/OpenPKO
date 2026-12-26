namespace OpenPKO.Legacy.Protocol.Messages.Boats
{
    public class BoatInfoPart
    {
        public BoatInfoPart(byte flag, uint model, string name)
        {
            Flag = flag;
            Model = model;
            Name = name;
        }

        public byte Flag { get; }

        public uint Model { get; }

        public string Name { get; }
    }
}
