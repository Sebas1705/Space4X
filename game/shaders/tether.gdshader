shader_type spatial;
render_mode blend_add, unshaded, cull_disabled, depth_draw_never;
// What an anchor pulls at: a thread between it and the ring. COLOR: the empire; UV.y runs from the anchor to the ring in units; UV2.x: how much of it is seen here; UV2.y: 1 while the work stands still.
void fragment() {
	float x = UV.x * 2. - 1., halt = UV2.y, shake = .16 * sin(UV.y * 3.1 + TIME * 9.) * sin(UV.y * .7 - TIME * 2.3) * mix(.35, 1., halt);
	float core = smoothstep(.16, .0, abs(x - shake)), glow = smoothstep(1., .0, abs(x));
	float run = pow(.5 + .5 * sin(UV.y * 1.9 - TIME * mix(4.2, .6, halt)), 9.), torn = mix(1., step(.45, fract(UV.y * .6 + .2 * sin(TIME * 1.7))), halt);
	vec3 c = mix(mix(COLOR.rgb, vec3(.45, .85, 1.), .5), vec3(1., .30, .16), halt * .8);
	ALBEDO = (c * (glow * .14 + run * glow * .8) + mix(c, vec3(1.), .6) * core * (.55 + run)) * torn * UV2.x * mix(1.2, .7, halt);
}
