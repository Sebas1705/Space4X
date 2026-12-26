shader_type spatial;
render_mode blend_mix, cull_disabled, depth_draw_never, specular_schlick_ggx;
// The skin of a creature that floats: nearly nothing in the middle, light at its edges, and a slow wave that runs through all of them at once.
uniform vec3 tint : source_color = vec3(.62, .58, .95); uniform vec3 inner : source_color = vec3(.34, .26, .95);
varying vec3 at;
void vertex() { at = VERTEX; }
void fragment() {
	float edge = pow(1. - abs(dot(normalize(NORMAL), VIEW)), 2.2), wave = pow(.5 + .5 * sin(at.y * 5. - TIME * 1.5), 4.), veins = .5 + .5 * sin(atan(at.x, at.z) * 18.);
	ALBEDO = tint; ROUGHNESS = .25; SPECULAR = .6;
	EMISSION = inner * (.12 + edge * .9 + wave * .35) + tint * edge * .25; ALPHA = clamp(.13 + edge * .75 + veins * .05 + wave * .06, 0., .92);
}
