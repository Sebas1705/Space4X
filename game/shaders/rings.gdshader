shader_type spatial;
render_mode cull_disabled, unshaded, depth_draw_never;
#include "noise.gdshaderinc"
uniform float inner; uniform float outer; uniform float planet; uniform vec3 tint : source_color; uniform float seed;
varying vec3 at; varying vec3 centre; varying vec3 o;
void vertex() { o = VERTEX; at = (MODEL_MATRIX * vec4(VERTEX, 1.)).xyz; centre = MODEL_MATRIX[3].xyz; }
void fragment() {
	float r = length(o.xz), t = (r - inner) / (outer - inner); if (t < 0. || t > 1.) discard;
	float n = fbm(vec3(t * 34. + seed, seed, 0.), 5), gap = smoothstep(.02, .035, abs(t - .62)) * smoothstep(0., .06, t) * smoothstep(1., .9, t);
	vec3 way = normalize(at), from = at - centre; float along = dot(from, way), side = length(from - way * along); // shadow of the world
	float shadow = along > 0. ? smoothstep(planet * .97, planet * 1.05, side) : 1.;
	float sparkle = .85 + .3 * hash3(floor(vec3(atan(o.z, o.x) * 260., r * 60., 1.)));
	ALBEDO = tint * (.45 + .75 * n) * sparkle * mix(.04, 1., shadow); ALPHA = clamp(smoothstep(.25, .62, n) * gap * .85, 0., 1.);
}
