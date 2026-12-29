shader_type spatial;
render_mode blend_mix, cull_disabled, depth_draw_never, specular_schlick_ggx;
// The skin of a creature that floats: nearly nothing in the middle, light at its edges, and a slow wave that runs through all of them at once.
// In a living one green tells how far down an arm the point is, and blue which arm, so that they bend like weed.
uniform vec3 tint : source_color = vec3(.62, .58, .95); uniform vec3 inner : source_color = vec3(.34, .26, .95); uniform float alive = 0.;
instance uniform vec4 flush : source_color = vec4(1., 1., 1., 0.); instance uniform vec4 weed = vec4(0., 1., 0., 0.); // the beat, how wide they swing, how far they open, how much they hang
varying vec3 at; varying float far;
void vertex() {
	far = alive * COLOR.g;
	if (alive > 0.) {
		float g = COLOR.g, k = COLOR.b * 6.283, t = weed.x; vec2 out_ = normalize(VERTEX.xz + vec2(.001));
		VERTEX.xz += (vec2(sin(t * 1.3 - g * 5. + k), cos(t * 1.1 - g * 4. + k * 1.7)) * .10 + vec2(sin(t * 2.6 - g * 9. + k), sin(t * 2.2 - g * 8. - k)) * .035) * g * sqrt(g) * weed.y * 1.5;
		VERTEX.xz += out_ * weed.z * g * g; VERTEX.y += (abs(weed.z) * .55 * g * g - weed.w * g * .12);
	}
	at = VERTEX;
}
void fragment() {
	float edge = pow(1. - abs(dot(normalize(NORMAL), VIEW)), 2.2), wave = pow(.5 + .5 * sin(at.y * 5. - TIME * 1.5), 4.), veins = .5 + .5 * sin(atan(at.x, at.z) * 18.); vec3 own = mix(tint, flush.rgb, flush.a), deep = mix(inner, flush.rgb * .8, flush.a);
	ALBEDO = own; ROUGHNESS = .25; SPECULAR = .6; float tip = smoothstep(.972, .985, far);
	EMISSION = deep * (.12 + edge * .9 + wave * .35) + own * edge * .25 + tip * vec3(1.6, 2.6, 3.4); ALPHA = clamp(.13 + edge * .75 + veins * .05 + wave * .06 + tip, 0., .95);
}
