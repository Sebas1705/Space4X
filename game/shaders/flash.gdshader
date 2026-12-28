shader_type spatial;
render_mode blend_add, unshaded, cull_disabled, depth_draw_never;
#include "noise.gdshaderinc"
// Explosions and shield hits. Custom: age 0..1, seed, kind (0 fire, 1 shield, 2 a spark in the colour of who fired).
varying flat vec4 data; varying flat vec4 tone;
void vertex() { data = INSTANCE_CUSTOM; tone = COLOR; float s = length(MODEL_MATRIX[0].xyz); MODELVIEW_MATRIX = VIEW_MATRIX * mat4(INV_VIEW_MATRIX[0] * s, INV_VIEW_MATRIX[1] * s, INV_VIEW_MATRIX[2], MODEL_MATRIX[3]); }
void fragment() {
	vec2 q = UV * 2. - 1.; float r = length(q), t = data.x, n = fbm(vec3(q * 4. / (.35 + t), data.y * 40. + t), 4);
	float ball = smoothstep(.25 + .75 * sqrt(t), 0., r + (n - .5) * .7) * (1. - t) * (1. - t), wave = smoothstep(.06, 0., abs(r - sqrt(t) * .95)) * (1. - t) * .16 * smoothstep(.4, .7, n);
	vec3 fire = mix(vec3(1., .28, .04), vec3(1., .9, .7), clamp(ball * 1.6, 0., 1.)) * ball * 7. + vec3(1., .6, .3) * wave;
	vec3 shield = tone.rgb * (smoothstep(.12, 0., abs(r - .7)) + .3 * step(r, .7) * n) * (1. - t) * 2.;
	vec3 spark = tone.rgb * tone.rgb * (smoothstep(1., 0., r) * smoothstep(1., 0., r) * 2.6 + smoothstep(.1, 0., abs(r - sqrt(t))) * .9) * (1. - t);
	ALBEDO = data.z > 1.5 ? spark : data.z > .5 ? shield : fire;
}
