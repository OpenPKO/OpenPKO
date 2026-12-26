// Body shared by every effect shader variant. EffectMaterial writes the shader_type line, the render_mode line,
// the base_map uniform and the defines below around it.
//
//   EFFECT_ADDITIVE          the variant adds the effect color times its alpha to the frame. It blends premultiplied
//                            with alpha 0, so a glow does not make a transparent viewport opaque
//   EFFECT_ADDITIVE_COLOR    with EFFECT_ADDITIVE, the effect color takes the place of the alpha
//   EFFECT_ADDITIVE_INVERSE  with EFFECT_ADDITIVE, one minus the alpha takes the place of the alpha
//   EFFECT_SCREEN            the variant blends premultiplied, with the largest color channel as the alpha
//   EFFECT_OPAQUE            the variant draws with no blend and writes depth
//   EFFECT_BILLBOARD         the vertex shader turns the mesh to the camera
//   EFFECT_SHAPE             the mesh is a Cone or Cylinder that the vertex shader shapes
//   EFFECT_STRIP             the mesh is a strip, not a MultiMesh, and its vertices carry the UV and color
//   EFFECT_ANIMATED          the vertex shader skins the mesh from the clip in bone_frames
//   EFFECT_UV_ANIMATED       the vertex shader moves the UV by the clip in bone_frames
//
// INSTANCE_CUSTOM is the shape of a Cone or Cylinder (top radius, bottom radius, height). With EFFECT_ANIMATED or
// EFFECT_UV_ANIMATED, x is the effect age in seconds and the UV is the mesh UV. Else it is the UV rect (position,
// then size).
//
// A clip loops over clip_length seconds at 30 rows for each second. Row 1 + f holds frame f, as for TOP_LOOPED:
// texels 3b to 3b + 2 the matrix of bind b, or texel 0 the UV offset. The row after the last frame closes the loop.

// The original added effects in sRGB. Remove this define to add in Godot's linear space if fill rate is the limit.
#define EFFECT_SRGB_ADD

#include "res://Rendering/Assets/Color.gdshaderinc"

#if defined(EFFECT_ANIMATED) || defined(EFFECT_UV_ANIMATED)
#include "res://Rendering/Assets/Skinning.gdshaderinc"

const float EFFECT_FRAMES_PER_SECOND = 30.0;

uniform float clip_length = 1.0;
#endif

#ifdef EFFECT_ANIMATED
mat4 sample_bind(int bind, float row, float weight) {
	return read_frame(row, bind) * (1.0 - weight) + read_frame(row + 1.0, bind) * weight;
}
#endif

#if defined(EFFECT_ADDITIVE) && defined(EFFECT_SRGB_ADD)
uniform sampler2D frame_color : hint_screen_texture, filter_linear;
#endif

#ifdef EFFECT_ADDITIVE
vec3 source_factor(vec4 color) {
#if defined(EFFECT_ADDITIVE_COLOR)
	return color.rgb;
#elif defined(EFFECT_ADDITIVE_INVERSE)
	return vec3(1.0 - color.a);
#else
	return vec3(color.a);
#endif
}
#endif

void vertex() {
#if defined(EFFECT_ANIMATED) || defined(EFFECT_UV_ANIMATED)
	// GPU rounding can make mod() slightly negative at the loop end.
	float frame = max(mod(INSTANCE_CUSTOM.x, clip_length), 0.0) * EFFECT_FRAMES_PER_SECOND;
	float row = 1.0 + floor(frame);
	float weight = fract(frame);
#endif

#if defined(EFFECT_SHAPE)
	float radius = mix(INSTANCE_CUSTOM.y, INSTANCE_CUSTOM.x, VERTEX.y);

	VERTEX = vec3(VERTEX.x * radius, VERTEX.y * INSTANCE_CUSTOM.z, VERTEX.z * radius);
#elif defined(EFFECT_ANIMATED)
	mat4 skinning = sample_bind(int(BONE_INDICES.x), row, weight) * BONE_WEIGHTS.x
			+ sample_bind(int(BONE_INDICES.y), row, weight) * BONE_WEIGHTS.y
			+ sample_bind(int(BONE_INDICES.z), row, weight) * BONE_WEIGHTS.z
			+ sample_bind(int(BONE_INDICES.w), row, weight) * BONE_WEIGHTS.w;

	VERTEX = (skinning * vec4(VERTEX, 1.0)).xyz;
#elif defined(EFFECT_UV_ANIMATED)
	UV += mix(texelFetch(bone_frames, ivec2(0, int(row)), 0).xy, texelFetch(bone_frames, ivec2(0, int(row) + 1), 0).xy,
			weight);
#elif !defined(EFFECT_STRIP)
	UV = INSTANCE_CUSTOM.xy + UV * INSTANCE_CUSTOM.zw;
#endif

#ifdef EFFECT_BILLBOARD
	// Mesh X goes to the camera right, Y to the camera forward and Z to the camera up.
	mat3 board = mat3(INV_VIEW_MATRIX[0].xyz, -INV_VIEW_MATRIX[2].xyz, INV_VIEW_MATRIX[1].xyz);

	MODELVIEW_MATRIX = VIEW_MATRIX * mat4(
			vec4(board * MODEL_MATRIX[0].xyz, 0.0),
			vec4(board * MODEL_MATRIX[1].xyz, 0.0),
			vec4(board * MODEL_MATRIX[2].xyz, 0.0),
			MODEL_MATRIX[3]);
#endif
}

void fragment() {
	vec4 base = texture(base_map, UV) * COLOR;

#if defined(EFFECT_OPAQUE)
	ALBEDO = srgb_to_linear(base.rgb);
#elif defined(EFFECT_ADDITIVE) && defined(EFFECT_SRGB_ADD)
	vec3 frame = clamp(texture(frame_color, SCREEN_UV).rgb, 0.0, 1.0);

	ALBEDO = srgb_to_linear(min(linear_to_srgb(frame) + base.rgb * source_factor(base), vec3(1.0))) - frame;
	ALPHA = 0.0;
#elif defined(EFFECT_ADDITIVE)
	vec3 source = srgb_to_linear(base.rgb);

	ALBEDO = source * source_factor(vec4(source, base.a));
	ALPHA = 0.0;
#elif defined(EFFECT_SCREEN)
	ALBEDO = srgb_to_linear(base.rgb);
	ALPHA = max(base.r, max(base.g, base.b));
#else
	ALBEDO = srgb_to_linear(base.rgb);
	ALPHA = base.a;
#endif
}
