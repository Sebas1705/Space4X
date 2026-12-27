shader_type spatial;
render_mode blend_mix, unshaded, cull_disabled, depth_draw_never;
// The light that rises from a Threshold while its way is open. UV.x goes round it and UV.y goes from 0 at the far end to .5, as in every cylinder of Godot.
#include "noise.gdshaderinc"
uniform float open = 0.; uniform float power = 1.; uniform vec3 tint : source_color = vec3(.4, .7, 1.);
void fragment() {
	float up = 1. - UV.y * 2., a = UV.x * TAU, facing = abs(dot(NORMAL, VIEW)); vec3 round = vec3(cos(a + up * 2.6 - TIME * .25), sin(a + up * 2.6 - TIME * .25), up * 3.2 - TIME * .9);
	float thread = pow(ridge(round * 1.9, 4), 4.), veil = fbm(round * 1.1, 4), ring = pow(.5 + .5 * sin(up * 22. - TIME * 3.4), 14.);
	float seen = (1. - smoothstep(open * .55, open * 1.05 + .001, up)) * smoothstep(0., .04, up) * pow(facing, 1.2);
	vec3 c = (mix(vec3(.35, .75, 1.), tint, .3) * (thread * 1.6 + veil * .28) + vec3(1., .85, .6) * ring * .35) * seen * power * (1. - .6 * up); float most = max(max(c.r, c.g), max(c.b, .001)); ALPHA = min(most, 1.); ALBEDO = c / ALPHA; // a portrait has nothing behind it: what adds no light must not cover
}
