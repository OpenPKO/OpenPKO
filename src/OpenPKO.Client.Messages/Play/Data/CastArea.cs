namespace OpenPKO.Client.Messages.Play.Data
{
    public record CastArea(AreaShape Shape)
    {
        public static readonly CastArea None = new CastArea(AreaShape.None);

        public float Length { get; init; }

        public float Width { get; init; }

        public float Radius { get; init; }

        public float Angle { get; init; }

        public float HalfSide { get; init; }
    }
}
