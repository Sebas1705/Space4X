shader_type canvas_item;
render_mode unshaded, blend_disabled;
#include "noise.gdshaderinc"
uniform vec3 seed; uniform vec3 one = vec3(.14, .17, .36); uniform vec3 two = vec3(.34, .13, .27);
void fragment() {
	float lon = UV.x * TAU, lat = UV.y * PI; vec3 o = vec3(sin(lat) * cos(lon), cos(lat), sin(lat) * sin(lon)), p = o * 1.7 + seed;
	vec3 w = vec3(fbm(p * 1.5, 5), fbm(p * 1.5 + 4., 5), fbm(p * 1.5 + 8., 5)); float n = fbm(p + w * 1.4, 8), band = exp(-pow(dot(o, normalize(vec3(.35, .8, .4))) * 2.1, 2.));
	float dust = smoothstep(.40, .66, fbm(p * 2.6 + w, 8)), gas = pow(smoothstep(.36, .82, n), 1.6);
	vec3 c = mix(one, two, smoothstep(.38, .62, w.x)) * gas * (.35 + 1.1 * band) * (1. - .8 * dust) + vec3(.16, .14, .15) * band * n * .5 * (1. - .85 * dust);
	COLOR = vec4(sqrt(clamp(c, 0., 1.)), 1.);
}
