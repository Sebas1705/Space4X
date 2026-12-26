shader_type spatial;
render_mode blend_add, unshaded, cull_disabled, depth_draw_never;
// What ties a system to the seat of its region. COLOR: the owner; COLOR.a: tension 0..1; UV.y runs from the seat outwards in units.
// Calm it breathes slowly in the colour of the empire; the tenser it is, the redder, the faster and the more broken.
void fragment() {
	float x = UV.x * 2. - 1., t = COLOR.a, core = smoothstep(.45, .0, abs(x)), glow = smoothstep(1., .0, abs(x));
	float beat = pow(.5 + .5 * sin(UV.y * 1.7 - TIME * mix(1.2, 7., t)), mix(3., 10., t)), torn = mix(1., step(.35, fract(UV.y * .9 + sin(TIME * 2.) * .15 * t)), smoothstep(.55, .8, t));
	vec3 c = mix(COLOR.rgb, vec3(1., .30, .16), smoothstep(.30, .75, t));
	ALBEDO = c * (glow * .10 + core * .16 + beat * glow * mix(.35, 1.2, t)) * torn * mix(.55, 1.25, t);
}
