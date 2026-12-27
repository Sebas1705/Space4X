shader_type spatial;
render_mode unshaded;
#include "noise.gdshaderinc"
uniform vec3 tint : source_color; uniform float dim = 0.; varying vec3 o;
void vertex() { o = normalize(VERTEX); VERTEX += NORMAL * .02 * length(VERTEX) * (noise3(o * 5. + TIME * .25) - .5); }
void fragment() {
	float t = TIME * .05; vec3 w = vec3(fbm(o * 3. + t, 4), fbm(o * 3. + 5. - t, 4), fbm(o * 3. + 9., 4));
	float cells = ridge(o * 9. + w * 2.5 + t, 4), spots = smoothstep(.36, .24, fbm(o * 2.2 + w * .7 + 4., 5)), fine = noise3(o * 60. + w * 6. + t * 6.);
	float limb = pow(max(dot(NORMAL, VIEW), 0.), .55), heat = (.55 + .75 * cells + .18 * fine) * (1. - .62 * spots) * mix(.55, 1.15, limb);
	ALBEDO = mix(tint * tint * vec3(1.2, .55, .35), mix(tint, vec3(1.), .18), clamp(heat * .8, 0., 1.)) * heat * 1.9;
	// What the duskwings leave of a star: a black crust, and embers in its cracks
	float crack = pow(clamp(ridge(o * 4. + w + t * .3, 5), 0., 1.), 3.) * 3.2; vec3 ember = vec3(1., .20, .035) * crack * (.7 + .4 * noise3(o * 3. + TIME * .3)) + vec3(.030, .010, .010) * limb;
	ALBEDO = mix(ALBEDO, ember, smoothstep(0., .30, dim) * smoothstep(.98 - dim, 1.28 - dim, fbm(o * 1.8 + 3., 3) * 1.4 + smoothstep(.8, 1., dim)));
}
