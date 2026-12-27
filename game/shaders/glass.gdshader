shader_type canvas_item;
// Panels of dark glass in a brass frame: space moves, blurred, behind them, the pattern of a species is engraved at the top, and a light runs along the edge.
#include "noise.gdshaderinc"
uniform sampler2D screen : hint_screen_texture, filter_linear_mipmap, repeat_disable;
uniform vec2 size = vec2(100.); uniform vec3 accent : source_color = vec3(.35, .65, 1.); uniform vec3 body : source_color = vec3(.032, .038, .066); uniform float radius = 12.; uniform float dark = .80; uniform float seed; uniform int motif;
const vec3 BRASS = vec3(.43, .27, .095);
// Two corners are cut off
float edge(vec2 p) { vec2 q = abs(p - size * .5) - size * .5; float box = max(q.x, q.y), c = radius * 1.5; return max(box, max(c - p.x - p.y, p.x + p.y + c - size.x - size.y) * .7071); }
float line(float x, float w) { float f = fwidth(x); return smoothstep(w + f, w, abs(x)); }
float pattern(vec2 p) {
	float t = TIME * .12;
	if (motif == 0) { float y = p.y * .055 + .9 * sin(p.x * .013 + t * 2.) + .45 * sin(p.x * .031 - t * 3.); return line(fract(y) - .5, .035); } // currents
	if (motif == 1) { vec2 q = vec2(p.x + p.y * .57735, p.y * 1.1547) / 46.; vec2 f = fract(q); return max(max(line(f.x - .5, .012), line(f.y - .5, .012)), line(fract(q.x - q.y) - .5, .012)); } // facets
	if (motif == 2) { float x = p.x / 58., s = floor(x), u = abs(fract(x) - .5); float vein = line(fract(p.y / 21. + u * 1.7 + s * .37 + .03 * sin(TIME * .6 + s)) - .5, .025) * step(.03, u); return max(vein, line(u, .010)); } // leaves
	vec2 c = floor(p / 17.), f = fract(p / 17.) - .5; float h = fract(sin(dot(c, vec2(12.99, 78.23))) * 4375.5), on = h < .5 ? line(f.x, .035) : line(f.y, .035); return max(on * step(.18, h), smoothstep(.20, .13, length(f)) * step(.80, h) * (.6 + .4 * sin(TIME * 2. + h * 90.))); // wires
}
void fragment() {
	vec2 p = UV * size; float d = edge(p), a = smoothstep(.7, -.7, d); vec3 back = vec3(0.);
	for (int i = 0; i < 6; i++) { float t = float(i) * 1.047 + .4; back += textureLod(screen, SCREEN_UV + vec2(cos(t), sin(t)) * SCREEN_PIXEL_SIZE * 13., 4.).rgb; }
	back /= 6.; vec3 c = mix(back * 1.25, body, dark); c += accent * .050 * exp(-p.y / 60.) + accent * .018 * fbm(vec3(p * .008, TIME * .05 + seed), 3);
	c += accent * pattern(p) * (.115 * exp(-p.y / 85.) * smoothstep(size.x * .15, size.x, p.x) + .05 * exp(-(size.y - p.y) / 60.) * smoothstep(size.x * .7, 0., p.x)) * step(60., size.y);
	float turn = atan(p.y - size.y * .5, p.x - size.x * .5) / TAU, run = pow(.5 + .5 * cos((turn - TIME * .035 - seed) * TAU), 24.); vec3 metal = mix(BRASS, accent, .30);
	vec2 k = min(p, size - p); float corner = smoothstep(34., 20., max(k.x, k.y)), deep = step(60., size.y); // brackets
	c += metal * smoothstep(1.5, 0., abs(d + 1.)) * (.75 + 1.6 * run) + metal * smoothstep(1., 0., abs(d + 5.5)) * (.22 + .9 * corner) * deep + metal * smoothstep(1.8, .6, abs(d + 2.6)) * corner * deep + accent * run * .10 * smoothstep(-26., 0., d);
	float tick = step(fract(p.x / 12.), .09) * step(-6. - 4. * step(fract(p.x / 60.), .02), d) * step(d, -5.) * step(p.y, 14.); c += metal * tick * .55 * smoothstep(size.x * .5, size.x * .15, abs(p.x - size.x * .5)) * deep; // a scale along the top
	COLOR = vec4(c, a);
}
