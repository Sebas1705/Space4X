shader_type spatial;
render_mode blend_add, unshaded, cull_disabled, depth_draw_never;
// The way of the freighters between two partners. COLOR: the empire at this end; UV.y runs along the way in units, both directions flow at once.
void fragment() {
	float x = UV.x * 2. - 1., core = smoothstep(.35, .0, abs(x)), glow = smoothstep(1., .0, abs(x));
	float go = pow(.5 + .5 * sin(UV.y * 2.2 - TIME * 3.4), 8.) * smoothstep(.1, .5, x + .3), back = pow(.5 + .5 * sin(UV.y * 2.2 + TIME * 3.4), 8.) * smoothstep(.1, .5, .3 - x);
	vec3 gold = vec3(1., .78, .38);
	ALBEDO = mix(COLOR.rgb, gold, .55) * (glow * .22 + core * .30 + (go + back) * glow * .9) * COLOR.a;
}
