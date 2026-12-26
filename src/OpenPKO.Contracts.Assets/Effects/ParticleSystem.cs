using Newtonsoft.Json;

namespace OpenPKO.Contracts.Assets.Effects
{
    public class ParticleSystem
    {
        [JsonProperty("decal", DefaultValueHandling = DefaultValueHandling.Ignore)]
        public bool Decal;

        [JsonProperty("mesh", NullValueHandling = NullValueHandling.Ignore)]
        public string Mesh;

        [JsonProperty("modelEffect", NullValueHandling = NullValueHandling.Ignore)]
        public string ModelEffect;

        [JsonProperty("texture", NullValueHandling = NullValueHandling.Ignore)]
        public string Texture;

        [JsonProperty("blend", NullValueHandling = NullValueHandling.Ignore)]
        public BlendClass? Blend;

        [JsonProperty("textureFilter", NullValueHandling = NullValueHandling.Ignore)]
        public TextureFilter? TextureFilter;

        [JsonProperty("particleCount", Required = Required.Always)]
        public int ParticleCount;

        [JsonProperty("billboard", Required = Required.Always)]
        public bool Billboard;

        [JsonProperty("alignToVelocity", DefaultValueHandling = DefaultValueHandling.Ignore)]
        public bool AlignToVelocity;

        [JsonProperty("bindsToDummy", DefaultValueHandling = DefaultValueHandling.Ignore)]
        public bool BindsToDummy;

        [JsonProperty("hasModelDirection", DefaultValueHandling = DefaultValueHandling.Ignore)]
        public bool HasModelDirection;

        [JsonProperty("bindsAtSpawn", DefaultValueHandling = DefaultValueHandling.Ignore)]
        public bool BindsAtSpawn;

        [JsonProperty("offset", Required = Required.Always)]
        public Float3 Offset;

        [JsonProperty("delay", Required = Required.Always)]
        public float Delay;

        [JsonProperty("playTime", Required = Required.Always)]
        public float PlayTime;

        [JsonProperty("stopBehavior", DefaultValueHandling = DefaultValueHandling.Ignore)]
        public StopBehavior StopBehavior;

        [JsonProperty("hitEffect", NullValueHandling = NullValueHandling.Ignore)]
        public string HitEffect;

        [JsonProperty("endsWithModelEffect", DefaultValueHandling = DefaultValueHandling.Ignore)]
        public bool EndsWithModelEffect;

        [JsonProperty("spawn", Required = Required.Always)]
        public ParticleSpawn Spawn;

        [JsonProperty("origin", Required = Required.Always)]
        public ParticleOrigin Origin;

        [JsonProperty("velocity", NullValueHandling = NullValueHandling.Ignore)]
        public ParticleVelocity Velocity;

        [JsonProperty("motion", Required = Required.Always)]
        public ParticleMotion Motion;

        [JsonProperty("path", NullValueHandling = NullValueHandling.Ignore)]
        public ParticlePath Path;

        [JsonProperty("end", NullValueHandling = NullValueHandling.Ignore)]
        public ParticleEnd End;

        [JsonProperty("lifetime", NullValueHandling = NullValueHandling.Ignore)]
        public ParticleLifetime Lifetime;

        [JsonProperty("overLife", Required = Required.Always)]
        public ParticleKeyframe[] OverLife;
    }
}
