shader_type spatial;
render_mode blend_add, unshaded, cull_disabled, depth_draw_never;
varying flat vec4 tone; varying flat vec4 data; varying vec3 v;
void vertex() { tone = COLOR; data = INSTANCE_CUSTOM; v = VERTEX; }
void fragment() { float edge = pow(abs(dot(NORMAL, VIEW)), 1.5); ALBEDO = mix(tone.rgb, vec3(1.), .4) * edge * 5. * data.x; }
