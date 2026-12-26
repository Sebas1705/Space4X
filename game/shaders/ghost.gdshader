shader_type spatial;
render_mode blend_add, unshaded, cull_back, depth_draw_opaque;
// A ship that is still to be built: only the light of its plan.
uniform vec3 tint : source_color = vec3(.35, .7, 1.); varying vec3 at;
void vertex() { at = VERTEX; }
void fragment() {
	float edge = pow(1. - abs(dot(normalize(NORMAL), VIEW)), 1.8), line = smoothstep(.75, 1., sin(at.z * 9. - TIME * 2.4));
	ALBEDO = tint * (.05 + edge * .42 + line * .16);
}
