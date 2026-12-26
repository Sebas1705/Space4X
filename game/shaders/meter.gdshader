shader_type canvas_item;
#include "noise.gdshaderinc"
uniform float value; uniform vec3 tint : source_color = vec3(.35, .7, 1.); uniform vec2 size = vec2(100., 8.); uniform float flow = 1.;
void fragment() {
	vec2 p = UV * size; float r = size.y * .5, d = length(vec2(max(0., max(r - p.x, p.x - size.x + r)), p.y - r)) - r, a = smoothstep(.6, -.6, d), x = p.x - value * size.x, on = smoothstep(.8, -.8, x);
	float wave = .72 + .5 * noise3(vec3(p.x * .06 - TIME * 1.6 * flow, p.y * .12, TIME * .3)), tip = exp(-abs(x) * .22) * step(.004, value) * step(x, 1.);
	COLOR = vec4(mix(vec3(.10, .13, .20), tint * wave * (1.15 - .5 * UV.y) + tip * .6, on), a * mix(.75, 1., on));
}
