shader_type spatial;
render_mode blend_add, unshaded, cull_disabled, depth_draw_never;
// Starlight on its way into a duskwing. Custom: how much of it flows, a number of its own.
varying flat vec4 tone; varying flat vec4 data; varying float along;
void vertex() {
	tone = COLOR; data = INSTANCE_CUSTOM; along = VERTEX.y + .5; float w = mix(1.6, .35, along), bow = sin(along * PI);
	VERTEX.xz = VERTEX.xz * w + vec2(sin(along * 9. - TIME * 2.3 + data.y * 40.), cos(along * 7. - TIME * 1.9 + data.y * 23.)) * bow * 2.6;
}
void fragment() { float edge = pow(abs(dot(NORMAL, VIEW)), 1.6), run = pow(.5 + .5 * sin(along * 26. - TIME * 9. + data.y * 40.), 3.); ALBEDO = mix(tone.rgb, vec3(1., .95, .85), run * .6) * edge * (.18 + 1.5 * run) * data.x * smoothstep(0., .12, along); }
