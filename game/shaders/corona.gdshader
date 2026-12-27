shader_type spatial;
render_mode blend_add, unshaded, depth_draw_never, cull_disabled;
#include "noise.gdshaderinc"
uniform vec3 tint : source_color; uniform float dim = 0.; uniform float core = .2; // radius of the star in the quad
void vertex() { MODELVIEW_MATRIX = VIEW_MATRIX * mat4(INV_VIEW_MATRIX[0] * length(MODEL_MATRIX[0].xyz), INV_VIEW_MATRIX[1] * length(MODEL_MATRIX[1].xyz), INV_VIEW_MATRIX[2], MODEL_MATRIX[3]); }
void fragment() {
	vec2 q = UV * 2. - 1.; float r = length(q), a = atan(q.y, q.x); vec3 ray = vec3(cos(a), sin(a), 0.);
	float flare = fbm(ray * 2.6 + vec3(0., 0., TIME * .09 - r * 1.3), 5), thin = fbm(ray * 9. + vec3(0., 0., TIME * .16 - r * 3.), 4), d = max(r - core * .92, 0.) / (1. - core);
	float glow = exp(-d * 7.5) * (.55 + 1.1 * flare * (.6 + .8 * thin)) + exp(-d * 3.4) * .06; ALBEDO = mix(mix(tint, vec3(1.), exp(-d * 16.) * .6), vec3(1., .25, .06), dim) * glow * 1.7 * mix(1., .10, dim) * smoothstep(1., .75, r) * smoothstep(core * .8, core, r) * smoothstep(.35, 1.6, length(NODE_POSITION_VIEW) / length(MODEL_MATRIX[0].xyz));
}
