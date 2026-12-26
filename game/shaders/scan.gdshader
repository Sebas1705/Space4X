shader_type spatial;
render_mode blend_add, unshaded, cull_disabled, depth_draw_never;
uniform vec3 tint : source_color = vec3(.3, .9, 1.); varying vec3 v; void vertex() { v = VERTEX; }
void fragment() { float t = UV.y * 2.; ALBEDO = tint * (.10 + .5 * pow(.5 + .5 * sin(v.y * 9. + TIME * 7.), 8.)) * smoothstep(0., .5, t) * pow(abs(dot(NORMAL, VIEW)), .8) * .7; }
