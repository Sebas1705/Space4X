shader_type spatial;
render_mode blend_mix, cull_disabled, depth_prepass_alpha, specular_schlick_ggx;
#include "wing.gdshaderinc"
#include "noise.gdshaderinc"
// Glass that has drunk starlight: veins, scales, a colour that turns with the eye, and spots that keep the light of the stars it has put out.
uniform bool hind = false;
varying vec3 at; varying flat vec4 data;
void vertex() { at = VERTEX; data = INSTANCE_CUSTOM; beat(VERTEX, NORMAL, data, TIME); }
void fragment() {
	vec2 q = vec2(abs(at.x) - HINGE, -at.z - (hind ? -.10 : .14)); float r = length(q), a = atan(q.y, q.x), t = clamp(hind ? (a + 1.35) / 1.45 : (a + .30) / 1.35, 0., 1.), v = r / max(.05, reach(hind, t));
	float bend = t * 9. + .55 * sin(v * 3.2 + t * 4.), ray = abs(fract(bend) - .5) * 2., vein = smoothstep(.10 + .10 * v, 0., 1. - ray) , rib = smoothstep(.10, .0, abs(fract(v * 5. + .35 * sin(floor(bend + .5) * 2.4)) - .5)) * step(.22, v);
	float line = max(vein, rib * .5), rim = smoothstep(.93, 1., v) * step(.1, r), scale = noise3(at * 95.) * noise3(at * 31. + 4.);
	float face = abs(dot(normalize(NORMAL), VIEW)), turn = face * 1.35 + v * .75 + t * .5 + .25 * noise3(at * 3.);
	vec3 sheen = .5 + .5 * cos(TAU * (turn + vec3(.02, .30, .58))), deep = mix(vec3(.030, .020, .085), vec3(.05, .13, .22), v);
	vec2 eye = hind ? vec2(.50, -.10) : vec2(.86, .60), d = (q - eye) * vec2(1., 1.15); float e = length(d) / (hind ? .20 : .24), fed = .35 + .85 * data.y;
	float pupil = smoothstep(.30, .22, e), iris = smoothstep(.62, .40, e) * (1. - pupil), ring = smoothstep(.10, .0, abs(e - .82)), slit = smoothstep(.10, .0, abs(d.x) / .1) * pupil;
	float wave = .7 + .3 * sin(TIME * 1.7 - r * 5. + data.x * 9.), near = 1. - smoothstep(.75, 1., e);
	vec3 fire = mix(vec3(1.0, .34, .06), vec3(1., .82, .45), iris);
	ALBEDO = mix(deep + sheen * .10, vec3(.02, .015, .04), line * .6) * (1. - near * .6);
	METALLIC = .1; ROUGHNESS = .34; SPECULAR = .5;
	EMISSION = sheen * vec3(.30, .28, .62) * (.10 + .20 * pow(1. - face, 2.) + .35 * scale) * (1. - near) + vec3(.35, .55, 1.) * line * (.10 + .30 * wave * v) * (1. - near) + vec3(.42, .30, 1.) * rim * .55 * wave
		+ fire * (iris * 1.9 + ring * .75 + slit * 1.5 + near * .10) * fed * wave;
	ALPHA = clamp(.62 + .30 * line + .35 * rim + near * .5 + scale * .3, 0., .97);
}
