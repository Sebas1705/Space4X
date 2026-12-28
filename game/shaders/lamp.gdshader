shader_type spatial;
render_mode unshaded;
// A light seen from outside: pale where it looks at us and of its own colour towards the edges. In space it is strong enough for its halo;
// the cards have no halo, and there the same strength would only be a white hole.
uniform vec3 tint = vec3(.25, 1.1, 2.6); uniform vec3 blaze = vec3(2.4, 11., 36.); uniform float core = 1.; instance uniform float calm = 0.;
void fragment() {
	float facing = clamp(dot(normalize(NORMAL), VIEW), 0., 1.); vec3 near = tint * mix(.45, 1.25, facing) + core * vec3(.5) * pow(facing, 7.);
	ALBEDO = mix(blaze, near, calm);
}
