shader_type spatial;
render_mode blend_add, unshaded, cull_disabled, depth_draw_never;
#include "noise.gdshaderinc"
uniform vec3 tint : source_color = vec3(.12, .36, 1.); uniform float power = 1.; varying vec3 v;
void vertex() { v = VERTEX; }
void fragment() {
	float t = clamp(v.y / 4. + .5, 0., 1.), n = noise3(vec3(v.xz * 7., v.y * 2. - TIME * 26.)), f = pow(1. - t, 2.2);
	ALBEDO = mix(tint, vec3(.8, .93, 1.), f * f) * f * pow(abs(dot(NORMAL, VIEW)), 1.6) * (.65 + .7 * n) * power * 1.7;
}
