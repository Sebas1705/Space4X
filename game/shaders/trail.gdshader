shader_type spatial;
render_mode blend_add, unshaded, cull_disabled, depth_draw_never;
// The way a fleet will take: arrows that run towards its goal. COLOR.a 1: to a fight. UV.y in units.
void fragment() {
	float x = abs(UV.x * 2. - 1.), run = fract(UV.y * 1.6 + x * .55 - TIME * .9), arrow = smoothstep(.0, .12, run) * smoothstep(.42, .20, run) * smoothstep(1., .75, x);
	ALBEDO = mix(COLOR.rgb, vec3(1., .45, .22), COLOR.a * .75) * (arrow * .75 + .05 * smoothstep(1., .2, x));
}
