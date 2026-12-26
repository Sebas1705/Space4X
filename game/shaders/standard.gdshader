shader_type spatial;
render_mode blend_add, unshaded, cull_disabled, depth_draw_never;
// A banner of light that flies over its fleet. UV.x runs from the mast to the free end; stripes tell which banner it is.
uniform vec3 tint : source_color = vec3(.4, .8, 1.); uniform float stripes = 1.; uniform float strength = 1.; uniform float war = 0.;
void vertex() {
	float far = UV.x; VERTEX.y += sin(UV.x * 7. - TIME * 4.2) * .09 * far + sin(UV.x * 15. - TIME * 7.1 + UV.y * 3.) * .025 * far;
	VERTEX.z += sin(UV.x * 6. - TIME * 3.6 + UV.y * 1.4) * .16 * far;
}
void fragment() {
	float notch = step(UV.x, 1. - .22 * (1. - abs(UV.y * 2. - 1.))), edge = smoothstep(.09, .0, min(min(UV.y, 1. - UV.y), UV.x * .7));
	float fold = .62 + .38 * sin(UV.x * 7. - TIME * 4.2 + 1.2), weave = .85 + .15 * sin(UV.y * 90.) * sin(UV.x * 120.);
	float s = (UV.x - .16) * 13., bar = step(0., s) * step(s, stripes) * smoothstep(.18, .30, fract(s)) * smoothstep(.92, .80, fract(s)) * smoothstep(.20, .26, UV.y) * smoothstep(.80, .74, UV.y);
	vec3 rim = mix(tint, vec3(1., .36, .14), war * (.75 + .25 * sin(TIME * 3.)));
	ALBEDO = (tint * .42 * fold * weave + rim * edge * .9 + vec3(1.) * bar * .9) * notch * mix(.45, 1., strength);
}
