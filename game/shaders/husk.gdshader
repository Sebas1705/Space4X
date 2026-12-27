shader_type spatial;
render_mode cull_disabled, specular_schlick_ggx;
#include "noise.gdshaderinc"
// The nest: black leaves with veins that beat like one heart, slower and weaker as it dies.
uniform float web = 0.; uniform float lamp = 0.; uniform float life = 1.; varying vec3 at;
void vertex() { at = VERTEX; }
void fragment() {
	float edge = pow(1. - abs(dot(normalize(NORMAL), VIEW)), 2.), a = atan(at.x, at.z), veins = pow(ridge(at * 2.6 + vec3(0., 3., 0.), 4), 3.) * 2.6, n = fbm(at * 7., 4);
	float beat = pow(.5 + .5 * sin(TIME * mix(.6, 1.5, life) - length(at) * 2.4 + at.y), 3.);
	ALBEDO = mix(vec3(.030, .026, .055) * (.5 + 1.2 * n), vec3(.30, .28, .42), web) * COLOR.rgb; ROUGHNESS = mix(.26 + .3 * n, .6, web); METALLIC = .25 * (1. - web); SPECULAR = .8;
	EMISSION = (vec3(.42, .24, 1.) * veins * (.12 + .85 * beat) + vec3(.30, .34, .95) * edge * .32) * (1. - web) * (.25 + .75 * life) + vec3(.55, .50, 1.) * web * (.16 + .5 * beat) * (.3 + .7 * life);
	if (lamp > 0.) EMISSION = mix(vec3(1., .34, .07), vec3(1., .78, .40), beat) * (.35 + 1.9 * beat) * (.25 + .75 * life);
}
