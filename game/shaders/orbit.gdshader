shader_type spatial;
render_mode blend_add, unshaded, cull_disabled, depth_draw_never;
uniform vec3 tint : source_color = vec3(.35, .5, .8); uniform float lead; // where the world is, in turns
varying vec3 v; void vertex() { v = VERTEX; }
void fragment() { float a = fract(lead - atan(v.z, v.x) / TAU); ALBEDO = tint * (.05 + .4 * pow(1. - a, 5.)) * smoothstep(6., 42., length(VERTEX)); }
