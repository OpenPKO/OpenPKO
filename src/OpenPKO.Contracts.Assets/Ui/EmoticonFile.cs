namespace OpenPKO.Contracts.Assets.Ui
{
    public static class EmoticonFile
    {
        public const int Count = 21;

        public static string ContentPath(int index) => $"textures/ui/face/{index + 1}.png";
    }
}
