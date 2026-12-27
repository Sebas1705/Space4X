shader_type canvas_item;
#include "noise.gdshaderinc"
// A gauge with twenty slanted marks and a current inside.
uniform float value; uniform vec3 tint : source_color = vec3(.35, .7, 1.); uniform vec2 size = vec2(100., 8.); uniform float flow = 1.;
void fragment() {
	vec2 p = UV * size; float s = p.x + (p.y - size.y) * .6, x = s - value * size.x, on = smoothstep(.8, -.8, x), cell = size.x / 20., gap = abs(fract(s / cell + .5) - .5) * cell, a = smoothstep(.7, 1.6, gap) * step(0., s + .5);
	float wave = .72 + .5 * noise3(vec3(p.x * .06 - TIME * 1.6 * flow, p.y * .12, TIME * .3)), tip = exp(-abs(x) * .22) * step(.004, value) * step(x, 1.);
	COLOR = vec4(mix(vec3(.13, .13, .17), tint * wave * (1.15 - .5 * UV.y) + tip * .6, on), a * mix(.75, 1., on));
}
