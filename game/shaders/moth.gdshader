shader_type spatial;
render_mode specular_schlick_ggx;
#include "wing.gdshaderinc"
#include "noise.gdshaderinc"
// The body of a duskwing: black glass, fur that catches the light, or the light that it has drunk.
uniform float fur = 0.; uniform float feast = 0.;
varying vec3 at; varying flat vec4 data;
void vertex() { at = VERTEX; data = INSTANCE_CUSTOM; beat(VERTEX, NORMAL, data, TIME); }
void fragment() {
	float edge = pow(1. - max(dot(normalize(NORMAL), VIEW), 0.), 2.5), wave = .65 + .35 * sin(TIME * 2.1 + at.z * 7. + data.x * 9.), n = noise3(at * 24.);
	ALBEDO = mix(vec3(.035, .030, .070) * (.6 + n), vec3(.42, .40, .58), fur) * COLOR.rgb; ROUGHNESS = mix(.28, .85, fur); METALLIC = .2 * (1. - fur); SPECULAR = .7;
	EMISSION = mix(vec3(.30, .26, .85) * edge * .8, vec3(.20, .20, .42) * (.25 + edge), fur); if (feast > 0.) EMISSION = mix(vec3(1., .36, .07), vec3(1., .80, .42), .3 + .4 * wave) * (.9 + 1.6 * data.y) * wave * feast;
}
