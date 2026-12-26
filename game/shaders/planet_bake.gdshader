shader_type canvas_item;
render_mode unshaded, blend_disabled;
// Paints a world once, as a flat map. Colour pass: colour and clouds. Detail pass: slope, gloss and where cities or lava are.
#include "world.gdshaderinc"
uniform bool detail;

void fragment() {
	float lon = UV.x * TAU, lat = UV.y * PI; vec3 o = vec3(sin(lat) * cos(lon), cos(lat), sin(lat) * sin(lon)); float h = height(o);
	if (detail) {
		float e = .0018; vec3 east = normalize(vec3(-o.z, 0., o.x) + 1e-5), north = cross(o, east); float wet = water(h);
		vec2 slope = vec2(height(normalize(o + east * e)) - h, height(normalize(o + north * e)) - h) / e * (kind == 4 ? .22 : .10) * (1. - wet);
		COLOR = vec4(clamp(slope * .5 + .5, 0., 1.), wet, places(o, h, wet));
	} else COLOR = vec4(paint(o, h), clamp(cloud(o), 0., 1.));
}
