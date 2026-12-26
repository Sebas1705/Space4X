shader_type canvas_item;
render_mode unshaded;
// The moving sign of an empire: its shape comes from its number, so it is known without its colour.
uniform vec3 tint : source_color; uniform int shape; uniform float alive = 1.;
float ngon(vec2 p, float n, float r) { float a = atan(p.x, p.y), s = TAU / n; return cos(floor(.5 + a / s) * s - a) * length(p) - r; }
vec2 spin(vec2 p, float t) { return mat2(vec2(cos(t), sin(t)), vec2(-sin(t), cos(t))) * p; }
void fragment() {
	vec2 q = UV * 2. - 1.; float w = fwidth(q.x) * 1.3, t = TIME * .25 * alive, r = length(q), sides = float(3 + shape % 4), v = 0.; vec3 c = tint;
	v += smoothstep(.045 + w, .045, abs(ngon(spin(q, t), sides, .84 * cos(PI / sides)))); v += .55 * smoothstep(.02 + w, .02, abs(ngon(spin(q, -t * 1.4), sides, .58 * cos(PI / sides))));
	float a = atan(q.y, q.x); v += .5 * smoothstep(.02 + w, .02, abs(r - .93)) * step(.35, fract(a / TAU * sides * 2. + t * .8));
	float core = shape / 4 % 2 == 0 ? r - .17 : ngon(spin(q, t * 2.), 4., .15); v += smoothstep(w, -w, core) * (.85 + .15 * sin(TIME * 2.)) + exp(-max(core, 0.) * 7.) * .35;
	COLOR = vec4(c * (.75 + .5 * v), clamp(v + .10 * smoothstep(.9, .85, r), 0., 1.) * mix(.35, 1., alive));
}
