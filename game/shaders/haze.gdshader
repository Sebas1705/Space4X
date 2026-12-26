shader_type spatial;
render_mode blend_add, unshaded, cull_disabled, depth_draw_never;
#include "noise.gdshaderinc"
uniform vec3 one : source_color = vec3(.16, .22, .50); uniform vec3 two : source_color = vec3(.42, .17, .40); uniform float seed; varying vec3 at;
void vertex() { at = VERTEX; }
void fragment() {
	vec2 q = at.xz / 150.; float r = length(q), a = atan(q.y, q.x); // two arms that wind out of a warm heart
	float arm = pow(.5 + .5 * cos(a * 2. + log(r + .06) * 4.6 + seed), 2.); vec3 p = vec3(q * 3.4, seed) + vec3(0., 0., TIME * .006);
	float n = fbm(p + fbm(p * 1.8, 3), 5), dust = smoothstep(.45, .68, fbm(p * 2.3 + 6., 5)), f = exp(-r * 2.3) * (.35 + 1.25 * arm) * n;
	ALBEDO = (mix(one, two, smoothstep(.35, .65, fbm(p * 1.4 + 3., 3))) * f * (1. - .75 * dust) + vec3(.55, .40, .26) * exp(-r * 7.5) * .24 * n) * .55 * smoothstep(1.35, .8, r);
}
