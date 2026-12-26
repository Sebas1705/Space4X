shader_type spatial;
render_mode blend_mix, depth_draw_never, cull_back;
#include "sphere.gdshaderinc"
uniform sampler2D colour : source_color, filter_linear_mipmap_anisotropic, repeat_enable, hint_default_black;
uniform vec3 tint : source_color = vec3(.95);
varying vec3 o;
void vertex() { o = VERTEX; }
void fragment() {
	vec3 p = normalize(o); vec2 uv = globe_uv(p); float speed = cos(p.y * 5.) * .010, a = fract(TIME * .02), b = fract(a + .5);
	float c = mix(texture(colour, uv + vec2(speed * (a - .5) * 6., 0.)).a, texture(colour, uv + vec2(speed * (b - .5) * 6., 0.)).a, abs(a * 2. - 1.));
	ALBEDO = tint; ROUGHNESS = 1.; SPECULAR = 0.; ALPHA = c * .95;
}

// The day grows softly from the edge of the night.
void light() {
	float n = max(dot(NORMAL, LIGHT), 0.); DIFFUSE_LIGHT += pow(n, 1.35) * LIGHT_COLOR * ATTENUATION / PI;
	float g = mix(260., 6., ROUGHNESS); SPECULAR_LIGHT += pow(max(dot(NORMAL, normalize(LIGHT + VIEW)), 0.), g) * SPECULAR_AMOUNT * LIGHT_COLOR * ATTENUATION * (1. - ROUGHNESS) * .16 * step(0., n);
}
