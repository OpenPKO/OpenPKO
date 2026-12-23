// Body shared by every model shader variant. ModelShaderBuilder writes the
// shader_type line, the render_mode line and the defines below around it.
//
//   TOP_ALPHA_TEST   cut fragments whose texture alpha is under alpha_cutoff
//   TOP_OPAQUE       the variant stays in Godot's opaque pipeline
//   TOP_UNLIT        the variant declares unshaded, so lighting is skipped
//   TOP_SRC_ONE      the source color enters the blend unscaled
//   TOP_SRC_COLOR    the source color enters the blend scaled by itself
//   TOP_SRGB_ADD     the variant adds to the frame, and the sum runs in sRGB. It blends
//                    premultiplied with alpha 0, so a transparent viewport stays transparent
//   TOP_UV_ANIMATED  uv_transform and uv_offset carry a texture transform, and
//                    uv_transform_next and uv_offset_next the one of the next
//                    frame. uv_blend fades the texture to the next frame.
//   TOP_UV_SCROLL    the texture offset loops from (0, 0) to (1, 1) from uv_scroll_start
//   TOP_SKINNED      the vertex shader skins the mesh from baked clips
//   TOP_RIGID        the vertex shader moves the mesh with one bind of baked clips
//   TOP_LOOPED       the vertex shader skins the mesh from baked clips that loop

#include "res://Rendering/Assets/Color.gdshaderinc"

#if defined(TOP_SKINNED) || defined(TOP_RIGID) || defined(TOP_LOOPED)
#include "res://Rendering/Assets/Skinning.gdshaderinc"
#endif

uniform sampler2D base_map : filter_linear_mipmap, repeat_enable;
uniform float alpha_cutoff = 0.5;
uniform float opacity : hint_range(0.0, 1.0) = 1.0;
uniform vec4 uv_transform = vec4(1.0, 0.0, 0.0, 1.0);
uniform vec2 uv_offset = vec2(0.0, 0.0);

#ifdef TOP_UV_ANIMATED
uniform vec4 uv_transform_next = vec4(1.0, 0.0, 0.0, 1.0);
uniform vec2 uv_offset_next = vec2(0.0, 0.0);
uniform float uv_blend : hint_range(0.0, 1.0) = 0.0;

varying vec2 next_uv;
#endif

#ifdef TOP_UV_SCROLL
#if !defined(TOP_SKINNED) && !defined(TOP_RIGID) && !defined(TOP_LOOPED)
global uniform float animation_time;
#endif

// The original loops the offset in 360 frames at 30 frames per second.
const float UV_SCROLL_SECONDS = 12.0;

// animation_time does not roll over, so the loop has no jump.
uniform float uv_scroll_start = 0.0;
#endif

#ifndef TOP_UNLIT
global uniform vec3 ambient_sky_color;
global uniform vec3 ambient_horizon_color;
global uniform vec3 ambient_ground_color;

uniform vec3 ambient_tint = vec3(1.0);

#if (defined(TOP_SKINNED) || defined(TOP_RIGID) || defined(TOP_HIGHLIGHT)) && !defined(TOP_SRGB_ADD)
instance uniform vec3 highlight = vec3(0.0);
#else
const vec3 highlight = vec3(0.0);
#endif

varying vec3 world_normal;
#endif

#ifdef TOP_SRGB_ADD
uniform sampler2D frame_color : hint_screen_texture, filter_linear;

#ifndef TOP_UNLIT
varying vec3 add_source;
varying vec3 add_ambient;
#endif

vec3 add_in_srgb(vec2 frame_uv, vec3 source) {
	vec3 frame = clamp(texture(frame_color, frame_uv).rgb, 0.0, 1.0);

	return srgb_to_linear(min(linear_to_srgb(frame) + source, vec3(1.0))) - frame;
}
#endif

void vertex() {
#ifdef TOP_SKINNED
	mat4 skinning = sample_pose(int(BONE_INDICES.x)) * BONE_WEIGHTS.x
			+ sample_pose(int(BONE_INDICES.y)) * BONE_WEIGHTS.y
			+ sample_pose(int(BONE_INDICES.z)) * BONE_WEIGHTS.z
			+ sample_pose(int(BONE_INDICES.w)) * BONE_WEIGHTS.w;
#endif

#ifdef TOP_RIGID
	mat4 skinning = sample_pose(rigid_bind) * rows_to_matrix(rigid_row0, rigid_row1, rigid_row2);
#endif

#ifdef TOP_LOOPED
	float phase = measure_phase(MODEL_MATRIX[3].xyz);
	mat4 skinning = sample_loop(int(BONE_INDICES.x), phase) * BONE_WEIGHTS.x
			+ sample_loop(int(BONE_INDICES.y), phase) * BONE_WEIGHTS.y
			+ sample_loop(int(BONE_INDICES.z), phase) * BONE_WEIGHTS.z
			+ sample_loop(int(BONE_INDICES.w), phase) * BONE_WEIGHTS.w;
#endif

#if defined(TOP_SKINNED) || defined(TOP_RIGID) || defined(TOP_LOOPED)
	VERTEX = (skinning * vec4(VERTEX, 1.0)).xyz;
	NORMAL = normalize(mat3(skinning) * NORMAL);
#endif

#ifndef TOP_UNLIT
	world_normal = MODEL_NORMAL_MATRIX * NORMAL;
#endif

#ifdef TOP_UV_ANIMATED
	// The legacy transform is [u v 1] * M, written row by row. glTF and Godot
	// both put the UV origin top left, so it applies to UV as it stands.
	next_uv = vec2(
			UV.x * uv_transform_next.x + UV.y * uv_transform_next.z + uv_offset_next.x,
			UV.x * uv_transform_next.y + UV.y * uv_transform_next.w + uv_offset_next.y);
	UV = vec2(
			UV.x * uv_transform.x + UV.y * uv_transform.z + uv_offset.x,
			UV.x * uv_transform.y + UV.y * uv_transform.w + uv_offset.y);
#endif

#ifdef TOP_UV_SCROLL
	vec2 scroll = vec2(fract((animation_time - uv_scroll_start) / UV_SCROLL_SECONDS));

	UV += scroll;
#ifdef TOP_UV_ANIMATED
	next_uv += scroll;
#endif
#endif
}

#ifndef TOP_UNLIT
vec3 mix_ambient(vec3 normal) {
	vec3 ambient = normal.y > 0.0
			? mix(ambient_horizon_color, ambient_sky_color, normal.y)
			: mix(ambient_horizon_color, ambient_ground_color, -normal.y);

	return ambient * ambient_tint;
}

vec3 sum_light(vec3 normal, vec3 sun) {
	return min(mix_ambient(normal) + sun, vec3(1.0));
}

vec3 shade(vec3 normal, vec3 sun) {
	return srgb_to_linear(sum_light(normal, sun) + highlight);
}
#endif

void fragment() {
#ifdef TOP_UV_ANIMATED
	vec4 base = mix(texture(base_map, UV), texture(base_map, next_uv), uv_blend) * COLOR;
#else
	vec4 base = texture(base_map, UV) * COLOR;
#endif

#ifdef TOP_ALPHA_TEST
	if (base.a < alpha_cutoff) {
		discard;
	}
#endif

	vec3 rgb = base.rgb;

#ifndef TOP_OPAQUE
	float a = base.a * opacity;

#ifdef TOP_SRC_ONE
	a = 1.0;
#endif

#ifdef TOP_SRC_COLOR
	rgb *= rgb;
	a = 1.0;
#endif

	ALPHA *= a;
#endif

#ifdef TOP_SRGB_ADD
	ALPHA = 0.0;

#ifdef TOP_UNLIT
	ALBEDO = add_in_srgb(SCREEN_UV, rgb * a);
#else
	vec3 ambient_step = add_in_srgb(SCREEN_UV, rgb * a * sum_light(normalize(world_normal), vec3(0.0)));

	add_source = rgb * a;
	add_ambient = ambient_step;
	ALBEDO = vec3(1.0);
	EMISSION = ambient_step;
#endif
#else
	ALBEDO = srgb_to_linear(rgb);

#ifndef TOP_UNLIT
	EMISSION = ALBEDO * shade(normalize(world_normal), vec3(0.0));
#endif
#endif
}

#ifndef TOP_UNLIT
void light() {
	if (LIGHT_IS_DIRECTIONAL) {
		vec3 normal = normalize(world_normal);
		vec3 sun = linear_to_srgb(LIGHT_COLOR / PI) * (max(dot(NORMAL, LIGHT), 0.0) * ATTENUATION);

#ifdef TOP_SRGB_ADD
		DIFFUSE_LIGHT += add_in_srgb(SCREEN_UV, add_source * sum_light(normal, sun)) - add_ambient;
#else
		DIFFUSE_LIGHT += shade(normal, sun) - shade(normal, vec3(0.0));
#endif
	}
}
#endif
