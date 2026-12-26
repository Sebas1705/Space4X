shader_type canvas_item;
// Panels of dark glass: space moves, blurred, behind them, and a light runs along their edge.
#include "noise.gdshaderinc"
uniform sampler2D screen : hint_screen_texture, filter_linear_mipmap, repeat_disable;
uniform vec2 size = vec2(100.); uniform vec3 accent : source_color = vec3(.35, .65, 1.); uniform vec3 body : source_color = vec3(.025, .035, .062); uniform float radius = 12.; uniform float dark = .80; uniform float seed;
float edge(vec2 p) { vec2 q = abs(p - size * .5) - size * .5 + radius; return length(max(q, 0.)) + min(max(q.x, q.y), 0.) - radius; }
void fragment() {
	vec2 p = UV * size; float d = edge(p), a = smoothstep(.7, -.7, d); vec3 back = vec3(0.);
	for (int i = 0; i < 6; i++) { float t = float(i) * 1.047 + .4; back += textureLod(screen, SCREEN_UV + vec2(cos(t), sin(t)) * SCREEN_PIXEL_SIZE * 13., 4.).rgb; }
	back /= 6.; vec3 c = mix(back * 1.25, body, dark); c += accent * .045 * exp(-p.y / 60.) + accent * .020 * fbm(vec3(p * .008, TIME * .05 + seed), 3);
	float turn = atan(p.y - size.y * .5, p.x - size.x * .5) / TAU, run = pow(.5 + .5 * cos((turn - TIME * .035 - seed) * TAU), 24.), line = smoothstep(1.6, 0., abs(d + 1.)); // the light goes round
	c += accent * line * (.20 + 1.1 * run) + accent * run * .14 * smoothstep(-26., 0., d); COLOR = vec4(c, a);
}
