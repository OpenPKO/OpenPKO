using System;
using System.Collections.Generic;
using System.Threading;
using OpenPKO.Conversion.Textures;

namespace OpenPKO.Conversion.Pipeline
{
    /// <summary>
    /// One run's converters, wired together. What they already converted is
    /// remembered for the life of the pipeline, so a batch builds each shared
    /// rig, module and merged monster once however many units name it.
    /// </summary>
    public class ConversionPipeline
    {
        public ConversionPipeline(ConversionSettings settings)
            : this(settings, new ClientTables(settings))
        {
        }

        public ConversionPipeline(ConversionSettings settings, ClientTables tables)
        {
            Settings = settings;
            ClientTables = tables;
            var translucency = new TextureTranslucency();

            Models = new ModelConverter(settings, tables, translucency);
            Rigs = new RigConverter(settings, tables);
            Items = new ItemConverter(settings, tables, Models);
            SceneObjects = new SceneObjectConverter(settings, tables, Models);
            Characters = new CharacterConverter(settings, tables, Rigs, Items, Models, translucency);
            Tables = new TableConverter(settings, tables);
            Maps = new MapConverter(settings, tables);
            MapImages = new MapImageConverter(settings);
            Cursors = new CursorConverter(settings);
            Effects = new EffectConverter(settings, Models);
            UiTextures = new UiTextureConverter(settings);
            Audio = new AudioConverter(settings);
        }

        public ConversionSettings Settings { get; }

        public ClientTables ClientTables { get; }

        public ModelConverter Models { get; }

        public RigConverter Rigs { get; }

        public ItemConverter Items { get; }

        public SceneObjectConverter SceneObjects { get; }

        public CharacterConverter Characters { get; }

        public TableConverter Tables { get; }

        public MapConverter Maps { get; }

        public MapImageConverter MapImages { get; }

        public CursorConverter Cursors { get; }

        public EffectConverter Effects { get; }

        public UiTextureConverter UiTextures { get; }

        public AudioConverter Audio { get; }

        public IEnumerable<UnitResult> ConvertAll(string kind, IProgress<ConversionProgress> progress = null,
            CancellationToken cancellation = default)
        {
            return kind switch
            {
                ContentKind.Character => Characters.ConvertAll(progress, cancellation),
                ContentKind.Item => Items.ConvertAll(progress, cancellation),
                ContentKind.Scene => SceneObjects.ConvertAll(progress, cancellation),
                ContentKind.Table => Tables.ConvertAll(progress, cancellation),
                ContentKind.Map => Maps.ConvertAll(progress, cancellation),
                ContentKind.MapImage => MapImages.ConvertAll(progress, cancellation),
                ContentKind.Cursor => Cursors.ConvertAll(progress, cancellation),
                ContentKind.Effect => Effects.ConvertAll(progress, cancellation),
                ContentKind.Ui => UiTextures.ConvertAll(progress, cancellation),
                ContentKind.Audio => Audio.ConvertAll(progress, cancellation),
                _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null)
            };
        }
    }
}
