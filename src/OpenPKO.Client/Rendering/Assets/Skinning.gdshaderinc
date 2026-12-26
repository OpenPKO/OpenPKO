// Skinning from baked clips, for the TOP_SKINNED and TOP_RIGID variants.
//
//   bone_frames  one row for each baked frame. Texels 3b, 3b + 1 and 3b + 2
//                hold the rows of the 3x4 matrix "global pose of the bone x
//                bind pose" of bind b.
//   clip_a       the clip that plays: x first row, y frame count, z start
//   clip_b       time, w frames per second. clip_b fades in over clip_a.
//   fade         x start time, y length (0: clip_a only), z 1 if clip_a
//                loops, w 1 if clip_b loops. A clip that does not loop holds
//                its last frame.
//   rigid_bind   the bind that a TOP_RIGID mesh follows, and rigid_row0 to
//   rigid_row*   rigid_row2 the rows of the fixed 3x4 matrix from the mesh to
//                that bind.
//
// TOP_LOOPED reads no instance uniform. Each bind loops its own clip: texel 3b
// of row 0 holds the frame count of bind b, and row 1 + f holds frame f. The
// clip time moves by a phase that is a hash of the object origin.

global uniform float animation_time;

uniform sampler2D bone_frames : filter_nearest, repeat_disable;

#if defined(TOP_SKINNED) || defined(TOP_RIGID)
instance uniform vec4 clip_a = vec4(0.0, 1.0, 0.0, 0.0);
instance uniform vec4 clip_b = vec4(0.0, 1.0, 0.0, 0.0);
instance uniform vec4 fade = vec4(0.0);
#endif

#ifdef TOP_RIGID
instance uniform int rigid_bind = 0;
instance uniform vec4 rigid_row0 = vec4(1.0, 0.0, 0.0, 0.0);
instance uniform vec4 rigid_row1 = vec4(0.0, 1.0, 0.0, 0.0);
instance uniform vec4 rigid_row2 = vec4(0.0, 0.0, 1.0, 0.0);
#endif

mat4 rows_to_matrix(vec4 row0, vec4 row1, vec4 row2) {
	return mat4(
			vec4(row0.x, row1.x, row2.x, 0.0),
			vec4(row0.y, row1.y, row2.y, 0.0),
			vec4(row0.z, row1.z, row2.z, 0.0),
			vec4(row0.w, row1.w, row2.w, 1.0));
}

mat4 read_frame(float row, int bind) {
	ivec2 texel = ivec2(bind * 3, int(row));

	return rows_to_matrix(
			texelFetch(bone_frames, texel, 0),
			texelFetch(bone_frames, texel + ivec2(1, 0), 0),
			texelFetch(bone_frames, texel + ivec2(2, 0), 0));
}

mat4 sample_clip(vec4 clip, bool loops, int bind) {
	float last = clip.y - 1.0;
	float frame = max(animation_time - clip.z, 0.0) * clip.w;

	// GPU rounding can make mod() slightly negative at the loop end.
	frame = loops && last > 0.0 ? max(mod(frame, last), 0.0) : min(frame, last);

	float first = floor(frame);
	float weight = frame - first;

	return read_frame(clip.x + first, bind) * (1.0 - weight)
			+ read_frame(clip.x + min(first + 1.0, last), bind) * weight;
}

#if defined(TOP_SKINNED) || defined(TOP_RIGID)
mat4 sample_pose(int bind) {
	mat4 pose = sample_clip(clip_a, fade.z > 0.5, bind);

	if (fade.y > 0.0) {
		float weight = clamp((animation_time - fade.x) / fade.y, 0.0, 1.0);

		pose = pose * (1.0 - weight) + sample_clip(clip_b, fade.w > 0.5, bind) * weight;
	}

	return pose;
}
#endif

#ifdef TOP_LOOPED
const float LOOP_FRAMES_PER_SECOND = 30.0;
const float LOOP_PHASE_RANGE = 100.0;

float measure_phase(vec3 origin) {
	uint hash = floatBitsToUint(origin.x) * 0x9E3779B1u ^ floatBitsToUint(origin.z) * 0x85EBCA77u;

	hash ^= hash >> 16u;
	hash *= 0x7FEB352Du;
	hash ^= hash >> 15u;

	return float(hash >> 8u) / 16777216.0 * LOOP_PHASE_RANGE;
}

mat4 sample_loop(int bind, float phase) {
	float frame_count = texelFetch(bone_frames, ivec2(bind * 3, 0), 0).x;

	return sample_clip(vec4(1.0, frame_count, -phase, LOOP_FRAMES_PER_SECOND), true, bind);
}
#endif
