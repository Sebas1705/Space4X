shader_type spatial;
render_mode blend_add, unshaded, depth_draw_never, cull_disabled;
// Something calls from here, and nobody knows yet what it is.
void vertex() { MODELVIEW_MATRIX = VIEW_MATRIX * mat4(INV_VIEW_MATRIX[0] * length(MODEL_MATRIX[0].xyz), INV_VIEW_MATRIX[1] * length(MODEL_MATRIX[1].xyz), INV_VIEW_MATRIX[2], MODEL_MATRIX[3]); }
void fragment() {
	vec2 q = UV * 2. - 1.; float r = length(q), v = exp(-r * 26.) * (1.6 + sin(TIME * 5.)) + exp(-r * 7.) * .35, w = fwidth(r) + .006;
	for (int i = 0; i < 3; i++) { float t = fract(TIME * .28 + float(i) / 3.); v += smoothstep(w * 2.2, 0., abs(r - t * .95)) * (1. - t) * (1. - t) * 1.1; }
	ALBEDO = vec3(1., .80, .42) * v * smoothstep(1., .9, r);
}
