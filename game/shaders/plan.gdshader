shader_type spatial;
render_mode blend_add, unshaded, cull_back, depth_draw_never;
// The plan of what is not there yet: only outlines of light, with a pulse that runs along it.
uniform vec3 tint : source_color = vec3(.25, .65, 1.); varying vec3 at;
void vertex() { at = (MODEL_MATRIX * vec4(VERTEX, 1.)).xyz; }
void fragment() { float edge = pow(clamp(1. - abs(dot(NORMAL, VIEW)), 0., 1.), 2.5), run = pow(clamp(.5 + .5 * sin(atan(at.z, at.x) * 3. - TIME * 1.2), 0., 1.), 8.); ALBEDO = tint * (.05 + .55 * edge) * (.55 + 1.1 * run); }
