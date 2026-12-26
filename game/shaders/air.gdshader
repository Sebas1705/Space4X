shader_type spatial;
render_mode blend_add, unshaded, cull_front, depth_draw_never;
// Light scattered in a shell of air around a world; the star is at the origin.
uniform float inner; uniform float outer;
uniform vec3 tint : source_color = vec3(.10, .25, .62);
varying vec3 at; varying vec3 centre;
void vertex() { at = (MODEL_MATRIX * vec4(VERTEX, 1.)).xyz; centre = MODEL_MATRIX[3].xyz; }
void fragment() {
	vec3 sun = normalize(-centre), from = CAMERA_POSITION_WORLD - centre, way = normalize(at - CAMERA_POSITION_WORLD);
	float b = dot(from, way), c = dot(from, from), q = b * b - c + outer * outer; if (q < 0.) discard;
	float t0 = max(0., -b - sqrt(q)), t1 = -b + sqrt(q), s = b * b - c + inner * inner; if (s > 0. && -b - sqrt(s) > 0.) t1 = -b - sqrt(s);
	float step_size = (t1 - t0) / 10., scale = (outer - inner) * .24, deep = 0.; vec3 sum = vec3(0.);
	for (int i = 0; i < 10; i++) {
		vec3 p = from + way * (t0 + (float(i) + .5) * step_size); float n = exp(-max(length(p) - inner, 0.) / scale) * step_size / scale; deep += n;
		float mu = dot(normalize(p), sun); sum += n * smoothstep(-.22, .3, mu) * mix(vec3(1., .45, .2), vec3(1.), smoothstep(-.1, .35, mu)) * exp(-deep * vec3(.012, .03, .075));
	}
	float m = dot(way, sun); ALBEDO = sum * tint * .085 * (.75 * (1. + m * m) + .35 * pow(max(m, 0.), 12.));
}
