shader_type spatial;
render_mode blend_add, unshaded, cull_disabled, depth_draw_never, shadows_disabled, fog_disabled;
// Far stars that twinkle, always behind everything. Custom: how bright, a number of its own.
varying flat vec3 tone;
void vertex() {
	vec3 far = mat3(VIEW_MATRIX) * MODEL_MATRIX[3].xyz; vec4 at = PROJECTION_MATRIX * vec4(far, 1.); float b = INSTANCE_CUSTOM.x, wide = (1.1 + 1.6 * b) * max(1., VIEWPORT_SIZE.y / 1080.);
	tone = COLOR.rgb * (.05 + 1.5 * b) * (.8 + .2 * sin(TIME * (1. + INSTANCE_CUSTOM.y * 6.) + INSTANCE_CUSTOM.y * 90.));
	POSITION = far.z < 0. ? vec4(at.xy / at.w + VERTEX.xy * wide * 2. / VIEWPORT_SIZE, 1e-7, 1.) : vec4(2., 2., 2., 1.);
}
void fragment() { float r = length(UV * 2. - 1.); ALBEDO = tone * exp(-r * r * 3.2) * step(r, 1.); }
