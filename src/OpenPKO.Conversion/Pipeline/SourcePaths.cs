namespace OpenPKO.Conversion.Pipeline
{
    /// <summary>
    /// Where the original client keeps each kind of file.
    /// </summary>
    public class SourcePaths
    {
        private readonly string _root;

        public SourcePaths(string root)
        {
            _root = root;
        }

        public string Models => Find("model");

        public string Textures => Find("texture");

        public string Animations => Find("animation");

        public string Maps => Find("map");

        public string Effects => Find("effect");

        public string CharacterAction => Find("scripts", "txt", "CharacterAction.tx");

        public string Tips => Find("scripts", "txt", "tips.tx");

        public string NameFilter => Find("scripts", "lua", "filter.clu");

        public string ItemLights => Find("scripts", "txt", "item.lit");

        public string LightAnimations => Find("scripts", "txt", "aaa.tx");

        public string ClientAttributes => Find("scripts", "lua", "CharacterConf.clu");

        public string GemHints => Find("scripts", "lua", "table", "scripts.lua");

        public string QuestNames => Find("scripts", "lua", "mission", "missioninfo.lua");

        public string Model(string folder, string fileName) => Find("model", folder, fileName);

        public string MapTerrain(string name) => Find("map", name + ".map");

        public string MapObjects(string name) => Find("map", name + ".obj");

        public string TextureDir(string kind) => Find("texture", kind.ToLowerInvariant());

        public string Skeleton(int model) => Skeleton($"{model:D4}");

        public string Skeleton(string name) => Find("animation", name + ".lab");

        public string Table(string name) => Find("scripts", "table", name);

        public string Cursor(string fileName) => Find("cursor", fileName);

        public string File(string relativePath) => Find(relativePath);

        private string Find(params string[] segments) => CaseInsensitivePath.Find(_root, segments);
    }
}
