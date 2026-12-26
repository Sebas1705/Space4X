shader_type spatial;
render_mode blend_mix, unshaded, depth_draw_never, cull_disabled;
// A fold in space: a hole that takes the light and gives it back as a slow whirl.
#include "noise.gdshaderinc"
void vertex() { MODELVIEW_MATRIX = VIEW_MATRIX * mat4(INV_VIEW_MATRIX[0] * length(MODEL_MATRIX[0].xyz), INV_VIEW_MATRIX[1] * length(MODEL_MATRIX[1].xyz), INV_VIEW_MATRIX[2], MODEL_MATRIX[3]); }
void fragment() {
	vec2 q = UV * 2. - 1.; float r = length(q), a = atan(q.y, q.x), wind = a + 2.6 / (r + .22) - TIME * .35; vec3 ray = vec3(cos(wind), sin(wind), 0.);
	float smoke = fbm(ray * 2.2 + vec3(0., 0., r * 2.6 + TIME * .05), 5), thread = ridge(ray * 3.4 + vec3(3., 0., r * 5. - TIME * .11), 4);
	float hole = smoothstep(.27, .22, r), rim = exp(-pow((r - .27 - .012 * sin(a * 3. + TIME)) * 26., 2.)), arms = smoothstep(.26, .40, r) * smoothstep(1., .35, r);
	vec3 c = mix(vec3(.16, .10, .55), vec3(.25, .85, 1.), smoothstep(.35, .75, thread)) * (.5 + 1.9 * thread * smoke) * arms * 1.9 + vec3(1., .82, .6) * rim * (2.2 + .5 * sin(TIME * 1.7 + a * 2.));
	float cover = clamp(arms * (smoke * 1.5 + thread * .5 - .28), 0., 1.); ALPHA = clamp(max(max(hole, rim), cover * smoothstep(1., .7, r)), 0., 1.); ALBEDO = c * (1. - hole * (1. - rim));
}
