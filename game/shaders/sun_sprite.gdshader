shader_type spatial;
render_mode blend_add, unshaded, depth_draw_never, depth_test_disabled, cull_disabled;
#include "noise.gdshaderinc"
// Every star of the galaxy map in one draw: colour of the instance, and custom = seed, how well known it is, how dark the duskwings have made it, unused.
varying flat vec4 data; varying flat vec4 tone;
void vertex() {
	data = INSTANCE_CUSTOM; tone = COLOR; float s = length(MODEL_MATRIX[0].xyz);
	MODELVIEW_MATRIX = VIEW_MATRIX * mat4(INV_VIEW_MATRIX[0] * s, INV_VIEW_MATRIX[1] * s, INV_VIEW_MATRIX[2], MODEL_MATRIX[3]);
}
void fragment() {
	vec2 q = UV * 2. - 1.; float r = length(q), a = atan(q.y, q.x), t = TIME * .15 + data.x * 50.;
	float live = noise3(vec3(cos(a) * 2., sin(a) * 2., t) + data.x * 9.), core = smoothstep(.13, .07, r), glow = exp(-r * 8.) * (.8 + .7 * live), wide = exp(-r * 3.4) * .13;
	float spike = exp(-abs(q.x) * 46.) * exp(-abs(q.y) * 5.) + exp(-abs(q.y) * 46.) * exp(-abs(q.x) * 5.);
	float twinkle = .88 + .12 * sin(t * 9.);
	vec3 hue = pow(tone.rgb, vec3(1.7));
	ALBEDO = (mix(hue, vec3(1.), .45) * core * 2.2 + hue * (glow * 1.35 + wide + spike * .4 * data.y)) * twinkle * mix(.30, 1., data.y) * smoothstep(1., .7, r);
	float ember = smoothstep(.13, .09, r) * (.35 + .9 * smoothstep(.06, .12, r)) + exp(-r * 9.) * .22; ALBEDO = mix(ALBEDO, vec3(1., .20, .05) * ember * (.8 + .2 * live), smoothstep(0., 1., data.z) * .97); // a dark star is only a red edge
}
