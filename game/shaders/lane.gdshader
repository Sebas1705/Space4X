shader_type spatial;
render_mode blend_add, unshaded, cull_disabled, depth_draw_never;
// COLOR: empire or grey; alpha is 1 inside an empire. UV.y runs along the lane in units.
void fragment() {
	float x = abs(UV.x * 2. - 1.), line = smoothstep(1., .0, x), pulse = pow(.5 + .5 * sin(UV.y * 1.6 - TIME * 2.6), 14.);
	ALBEDO = COLOR.rgb * line * (mix(.16, .42, COLOR.a) + pulse * mix(.0, 1.3, COLOR.a));
}
