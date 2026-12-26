shader_type spatial;
render_mode blend_add, unshaded, cull_back, depth_draw_never;
#include "noise.gdshaderinc"
// The shelter of an aegis: a skin of light that ripples where it is hit.
// Many at once: colour and strength in COLOR, and in INSTANCE_CUSTOM the side that was hit and the age of that hit (0 to 1).
uniform vec3 tint : source_color = vec3(1.); uniform float power = 1.; uniform bool alone = false;
varying flat vec4 hit; varying flat vec4 tone; varying vec3 at;
void vertex() { hit = alone ? vec4(0., 1., 0., 1.) : INSTANCE_CUSTOM; tone = alone ? vec4(tint, power) : COLOR; at = normalize(VERTEX); }
float cells(vec2 p) { // the edges of a net of hexagons
	const vec2 s = vec2(1., 1.7320508); vec2 a = mod(p, s) - s * .5, b = mod(p - s * .5, s) - s * .5, g = abs(dot(a, a) < dot(b, b) ? a : b);
	return smoothstep(.40, .49, max(dot(g, normalize(s)), g.x));
}
void fragment() {
	float rim = pow(1. - clamp(dot(normalize(NORMAL), VIEW), 0., 1.), 2.6), far = acos(clamp(dot(at, normalize(hit.xyz + 1e-5)), -1., 1.)), age = hit.w, left = (1. - age) * (1. - age);
	vec2 p = vec2(atan(at.x, -at.z), asin(clamp(at.y, -1., 1.))) * 5.; float net = cells(p) * smoothstep(1.3, .8, abs(at.y) * 1.3), drift = fbm(at * 2.6 + vec3(0., TIME * .25, 0.), 3);
	float ring = smoothstep(.22, 0., abs(far - age * 1.9)) * left, spot = exp(-far * far * 7.) * left;
	ALBEDO = tone.rgb * tone.a * (rim * (.30 + .45 * drift) + net * (.012 + .05 * rim) + (ring * (.45 + net) + spot * (1.1 + 1.2 * net)));
}
