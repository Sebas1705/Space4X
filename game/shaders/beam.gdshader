shader_type spatial;
render_mode blend_add, unshaded, cull_disabled, depth_draw_never;
varying flat vec4 tone; varying flat vec4 data; varying vec3 v;
void vertex() { tone = COLOR; data = INSTANCE_CUSTOM; v = VERTEX; }
// Custom: strength, kind (0 a plain ray, 1 a dart, 2 a lance, 3 a ball with a tail). A weapon keeps the colour of whoever fires it; only its heart is white.
void fragment() {
	float edge = abs(dot(NORMAL, VIEW));
	if (data.y < .5) ALBEDO = mix(tone.rgb, vec3(1.), .4) * pow(edge, 1.5) * 5. * data.x;
	else {
		float along = clamp(v.y + .5, 0., 1.), tail = data.y > 1.5 && data.y < 2.5 ? .55 + .45 * along : along * along; vec3 deep = tone.rgb * tone.rgb;
		ALBEDO = (deep * edge * 1.9 + mix(tone.rgb, vec3(1.), .5) * smoothstep(.86, 1., edge) * .9) * tail * data.x;
	}
}
