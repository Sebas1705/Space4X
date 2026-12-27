shader_type canvas_item;
render_mode unshaded;
// The place where somebody stands: a chart of circles that turn behind them, a light from below and the floor under their feet.
uniform vec3 tint : source_color = vec3(.5, .7, 1.); uniform vec2 size = vec2(200., 150.); uniform float power = 1.;
float ring(float r, float at, float w) { float f = fwidth(r); return smoothstep(w + f, w, abs(r - at)); }
void fragment() {
	vec2 p = (UV - vec2(.5, .50)) * size / size.y * 2.; float r = length(p), a = atan(p.y, p.x) / TAU, t = TIME * .012; vec3 brass = vec3(.55, .38, .17);
	float lines = ring(r, .80, .004) * .8 + ring(r, .93, .003) * .5 * step(.18, fract(a * 4. + t * 3.)) + ring(r, .52, .003) * .35;
	lines += smoothstep(.012, .004, abs(fract(a * 72. + t * 40.) - .5) / 72. * r * 6.28) * step(.80, r) * step(r, .84 + .04 * step(fract((a * 72. + t * 40.) / 6.), .17)) * .7;
	float moon = smoothstep(.030, .016, length(p - .93 * vec2(cos(TIME * .16), sin(TIME * .16)))), glow = exp(-dot(p - vec2(0., .25), p - vec2(0., .25)) * 2.2) * .34;
	vec2 g = vec2(p.x, (p.y - .84) * 4.2); float f = length(g), floor_ = ring(f, .62, .012) * .9 + ring(f, .74, .008) * .4 + smoothstep(.62, 0., f) * .30;
	float fade = smoothstep(1.06, .90, max(r * .98, abs(p.y))); vec3 c = tint * (glow + floor_) + mix(brass, tint, .25) * lines + mix(tint, vec3(1.), .5) * moon;
	float v = clamp((glow + floor_ + lines * .8 + moon) * fade * power, 0., 1.); COLOR = vec4(c / max(.001, max(c.r, max(c.g, c.b))), v * min(1., max(c.r, max(c.g, c.b)) * 1.4));
}
