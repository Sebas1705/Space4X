shader_type spatial;
render_mode cull_disabled;
// A ship under construction: solid up to where the work has come, a thin plan beyond.
#include "noise.gdshaderinc"
uniform float done; uniform float from; uniform float to; uniform vec3 base : source_color = vec3(.34, .36, .39); varying vec3 v;
void vertex() { v = (MODEL_MATRIX * vec4(VERTEX, 1.)).xyz; }
uniform vec3 nose; uniform vec3 origin; uniform float grid = 7.;
void fragment() {
	float t = (dot(v - origin, nose) - from) / (to - from), edge = done + .03 * (noise3(v * 40.) - .5);
	if (t > edge) { vec3 g = abs(fract(v * grid) - .5); if (max(g.x, max(g.y, g.z)) < .44) discard; ALBEDO = vec3(0.); EMISSION = vec3(.15, .55, .9) * .55; }
	else { ALBEDO = base * COLOR.rgb; METALLIC = .5; ROUGHNESS = .5; EMISSION = vec3(1., .55, .2) * smoothstep(.05, 0., edge - t) * 4. * (.5 + noise3(vec3(v.xy * 60., TIME * 30.))); }
}
