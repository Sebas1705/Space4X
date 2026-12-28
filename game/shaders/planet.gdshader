shader_type spatial;
// A world lit by the star at the origin. People light up its night, a siege burns it and heat glows in its cracks.
#include "noise.gdshaderinc"
#include "sphere.gdshaderinc"
uniform sampler2D colour : source_color, filter_linear_mipmap_anisotropic, repeat_enable, hint_default_black;
uniform sampler2D detail : filter_linear_mipmap_anisotropic, repeat_enable, hint_default_black;
uniform float people; uniform float fire; uniform float scar; uniform float lava; uniform float gas; uniform float clouds_at; uniform float ready = 1.;
uniform vec3 plain : source_color = vec3(.3);
varying vec3 o; varying vec3 world;
void vertex() { o = VERTEX; world = (MODEL_MATRIX * vec4(VERTEX, 1.)).xyz; }
void fragment() {
	vec3 p = normalize(o); vec2 uv = globe_uv(p); vec4 c, d;
	if (gas > .5) { // the bands slide past each other
		float speed = sin(p.y * 14.) * .02, a = fract(TIME * .05), b = fract(a + .5);
		c = mix(texture(colour, uv + vec2(speed * (a - .5) * 4., 0.)), texture(colour, uv + vec2(speed * (b - .5) * 4., 0.)), abs(a * 2. - 1.)); d = vec4(.5, .5, 0., 0.);
	} else { c = texture(colour, uv); d = texture(detail, uv); }
	vec3 east = normalize(vec3(-p.z, 0., p.x) + 1e-5), north = cross(p, east), n = normalize(p - (east * (d.x * 2. - 1.) + north * (d.y * 2. - 1.)) * ready);
	mat3 m = mat3(MODEL_MATRIX); vec3 up = normalize(m * p), sun = normalize(-world); float day = dot(up, sun);
	float shade = gas > .5 ? 0. : textureLod(colour, uv + vec2(clouds_at + .004, .002), 1.).a;
	ALBEDO = mix(plain, c.rgb, ready) * (1. - .45 * shade * ready); ROUGHNESS = mix(.93, .34, d.z * ready); SPECULAR = mix(.12, .55, d.z * ready);
	NORMAL = normalize((VIEW_MATRIX * vec4(normalize(m * n), 0.)).xyz);
	float night = smoothstep(.12, -.12, day);
	// Lights gather in the best places first and spread as people come.
	float town = smoothstep(1. - people * .8, 1.35 - people * .8, d.w) * step(.001, people);
	float web = smoothstep(.10, .0, abs(noise3(p * 26.) - .5)) * .35, lamps = smoothstep(.70, .95, noise3(p * 190.)) * 1.3 * smoothstep(.35, .75, noise3(p * 34.)) + web * noise3(p * 150.) + .03; lamps *= .85 + .15 * sin(TIME * 2. + noise3(p * 40.) * 40.);
	// Where a war has been the ground is black, the cities are dark and embers glow until all is built again.
	float hurt = scar > .001 && gas < .5 ? smoothstep(.64 - scar * .24, .72 - scar * .24, noise3(p * 4. + 11.) * .62 + noise3(p * 13. + 4.) * .26 + noise3(p * 41.) * .12) * step(d.z, .5) : 0.; ALBEDO = mix(ALBEDO, vec3(.030, .025, .024) + .055 * noise3(p * 31.) * noise3(p * 9. + 2.), hurt * .92);
	vec3 e = vec3(1., .66, .30) * town * (1. - hurt) * lamps * night * 3.2 * (1. - .6 * shade);
	e += vec3(1., .22, .03) * lava * d.w * (1.6 + 1.1 * noise3(p * 9. + vec3(0., TIME * .12, 0.)));
	float burn = smoothstep(.62, .9, noise3(p * 40. + TIME * .05)) * smoothstep(.50, .72, noise3(p * 6. + 3.)) * step(d.z, .5); e += vec3(1., .30, .05) * fire * burn * (.6 + 3.4 * noise3(p * 70. + vec3(0., TIME * 2.5, 0.)));
	float edge = hurt * (1. - hurt) * 4., vein = pow(1. - min(1., abs(noise3(p * 15. + noise3(p * 33.) * .6) - .5) * 9.), 3.) * smoothstep(.42, .72, noise3(p * 7. + 9.)); // embers in the cracks, and a front that still burns
	e += vec3(1., .22, .03) * scar * (edge * smoothstep(.35, .75, noise3(p * 22. + vec3(0., TIME * .25, 0.))) * .8 + hurt * vein * 1.9) * (.65 + .5 * noise3(p * 12. + vec3(0., TIME * .7, 0.)));
	EMISSION = e * ready;
}

// The day grows softly from the edge of the night.
void light() {
	float n = max(dot(NORMAL, LIGHT), 0.); DIFFUSE_LIGHT += pow(n, 1.35) * LIGHT_COLOR * ATTENUATION / PI;
	float g = mix(260., 6., ROUGHNESS); SPECULAR_LIGHT += pow(max(dot(NORMAL, normalize(LIGHT + VIEW)), 0.), g) * SPECULAR_AMOUNT * LIGHT_COLOR * ATTENUATION * (1. - ROUGHNESS) * .16 * step(0., n);
}
