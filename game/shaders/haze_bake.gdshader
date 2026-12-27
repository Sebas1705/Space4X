shader_type canvas_item;
render_mode unshaded, blend_disabled;
// The mist of the galaxy, painted once: working it out in every frame took 22 ms on a small graphics card.
#include "noise.gdshaderinc"
uniform vec3 one : source_color = vec3(.16, .22, .50); uniform vec3 two : source_color = vec3(.42, .17, .40); uniform float seed;
void fragment() {
	vec2 q = (UV - .5) * 2.8; float r = length(q), a = atan(q.y, q.x); // two arms that wind out of a warm heart
	float arm = pow(.5 + .5 * cos(a * 2. + log(r + .06) * 4.6 + seed), 2.); vec3 p = vec3(q * 3.4, seed);
	float n = fbm(p + fbm(p * 1.8, 3), 5), dust = smoothstep(.45, .68, fbm(p * 2.3 + 6., 5)), f = exp(-r * 2.3) * (.35 + 1.25 * arm) * n;
	vec3 c = (mix(one, two, smoothstep(.35, .65, fbm(p * 1.4 + 3., 3))) * f * (1. - .75 * dust) + vec3(.55, .40, .26) * exp(-r * 7.5) * .24 * n) * .55 * smoothstep(1.35, .8, r);
	COLOR = vec4(sqrt(c) + (hash3(vec3(FRAGCOORD.xy, 3.)) - .5) / 255., 1.); // the grain hides the steps between dark colours
}
