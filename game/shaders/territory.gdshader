shader_type spatial;
render_mode blend_mix, unshaded, cull_disabled, depth_draw_never;
#include "noise.gdshaderinc"
// Space of the empires: colour from the map, alpha is the distance to the nearest border.
uniform sampler2D area : source_color, filter_linear, repeat_disable; uniform sampler2D before : source_color, filter_linear, repeat_disable; uniform float change = 1.; uniform float reach = 10.;
varying vec3 at;
void vertex() { at = VERTEX; }
void fragment() {
	vec4 m = mix(texture(before, UV), texture(area, UV), change); float d = m.a; if (d < .01) discard;
	float mist = fbm(vec3(at.xz * .09, TIME * .03), 3) * 1.1, flow = .5 + .5 * sin((at.x + at.z) * .7 - TIME * 1.1 + mist * 9.);
	float w = clamp(length(fwidth(at.xz)) / reach * 6., .018, .06) /* as thin on the screen from near as from far */, edge = smoothstep(w * .25, w, d) * smoothstep(w * 3.3, w, d), inside = smoothstep(.03, .3, d);
	ALBEDO = m.rgb / max(max(m.r, max(m.g, m.b)), .01) * (.75 + 1.1 * edge * (.65 + .5 * flow)); ALPHA = edge * .62 + inside * (.05 + .20 * mist * mist * 1.6);
}
