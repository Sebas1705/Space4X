shader_type spatial;
render_mode blend_add, unshaded, cull_disabled, depth_draw_never, depth_test_disabled;
// Rings that lie on the map. Custom: kind (0 capital, 1 chosen, 2 pointed at, 3 progress, 4 siege), progress 0..1.
varying flat vec4 data; varying flat vec4 tone;
void vertex() { data = INSTANCE_CUSTOM; tone = COLOR; }
void fragment() {
	vec2 q = UV * 2. - 1.; float r = length(q), a = atan(q.x, -q.y) / TAU + .5, v = 0., w = fwidth(r) * 1.2 + .012; int k = int(data.x + .5);
	if (k == 0) v = smoothstep(w * 1.6, 0., abs(r - .52)) + .25 * smoothstep(w, 0., abs(r - .62)) * step(.5, fract(a * 24. + TIME * .1));
	else if (k == 1) v = smoothstep(w * 1.8, 0., abs(r - .84)) * step(.22, fract(a * 4. + TIME * .12)) + .8 * smoothstep(w, 0., abs(r - .74 - .03 * sin(TIME * 3.))) * step(.5, fract(a * 36. - TIME * .2));
	else if (k == 2) v = .5 * smoothstep(w * 1.4, 0., abs(r - .80));
	else { float open = step(a, data.y); v = smoothstep(w * (k == 4 ? 3. : 2.), 0., abs(r - .66)) * mix(.14, 1., open) + open * smoothstep(.03, 0., abs(a - data.y)) * smoothstep(.12, 0., abs(r - .66)) * 2.; if (k == 4) v *= .8 + .5 * sin(TIME * 6.); }
	ALBEDO = tone.rgb * v * 1.6;
}
