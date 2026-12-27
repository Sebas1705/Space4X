shader_type canvas_item;
// The dark glass of the panels for small graphics cards: it does not blur space behind it, but its light still goes round.
uniform vec2 size = vec2(100.); uniform vec3 accent : source_color = vec3(.35, .65, 1.); uniform vec3 body : source_color = vec3(.025, .035, .062); uniform float radius = 12.; uniform float dark = .80; uniform float seed;
float edge(vec2 p) { vec2 q = abs(p - size * .5) - size * .5 + radius; return length(max(q, 0.)) + min(max(q.x, q.y), 0.) - radius; }
void fragment() {
	vec2 p = UV * size; float d = edge(p), a = smoothstep(.7, -.7, d); vec3 c = body + accent * .045 * exp(-p.y / 60.) + accent * .012 * (.5 + .5 * sin(p.x * .011 + p.y * .007 + TIME * .25 + seed * 9.));
	float turn = atan(p.y - size.y * .5, p.x - size.x * .5) / TAU, run = pow(.5 + .5 * cos((turn - TIME * .035 - seed) * TAU), 24.), line = smoothstep(1.6, 0., abs(d + 1.));
	c += accent * line * (.20 + 1.1 * run) + accent * run * .14 * smoothstep(-26., 0., d); COLOR = vec4(c, a * mix(dark, 1., .45));
}
