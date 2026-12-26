shader_type spatial;
render_mode blend_mix, unshaded, depth_draw_never, cull_disabled;
// What the ring of the Threshold holds: threads of light between the star and the finished part, and a way out of the galaxy once it is whole.
#include "noise.gdshaderinc"
uniform float built = 0.; uniform float open = 0.; uniform float power = 1.; uniform vec3 tint : source_color = vec3(.4, .7, 1.); uniform float inner = 5.; const float EDGE = 10.55;
varying vec3 o;
void vertex() { o = VERTEX; }
void fragment() {
	float r = length(o.xz); if (r > EDGE || r < inner * .9) discard; float a = fract(atan(-o.z, o.x) / TAU + 1.), t = (r - inner) / (EDGE - inner); vec3 ray = vec3(cos(a * TAU), sin(a * TAU), 0.);
	float has = max(smoothstep(built + .004, built - .012, a), open), near_rim = exp(-(EDGE - r) * 2.2);
	float thread = pow(ridge(ray * 7. + vec3(0., 0., r * .22 - TIME * .35), 4), 5.), slow = fbm(ray * 2. + vec3(4., 1., r * .15 - TIME * .12), 4);
	vec3 c = mix(vec3(.25, .75, 1.), tint, .35) * (thread * 2.2 * (.35 + t) + near_rim * (.9 + .35 * sin(TIME * 2. + a * 60.))) * has * power; float cover = clamp((thread * .55 + near_rim * .5) * has, 0., .8);
	float turn = a * TAU + 3.4 / (t + .35) - TIME * .22; vec3 whirl = vec3(cos(turn), sin(turn), 0.); float cloud = fbm(whirl * 2.4 + vec3(0., 0., t * 2.2 + TIME * .05), 5), vein = pow(ridge(whirl * 3.6 + vec3(7., 0., t * 3. - TIME * .09), 4), 3.);
	float star = step(.9965, hash3(floor(vec3(whirl.xy * (4. + t * 14.) * 9., floor(t * 22.))))) * smoothstep(.1, .5, t);
	vec3 way = mix(vec3(.05, .03, .22), vec3(.08, .38, .95), smoothstep(.35, .8, cloud)) * (.4 + 1.0 * cloud) + vec3(.55, .85, 1.) * vein * .9 + vec3(3.) * star + vec3(1., .82, .55) * near_rim * 1.8;
	ALBEDO = mix(c, way, open); ALPHA = clamp(mix(cover, .82 + .15 * cloud, open), 0., 1.) * smoothstep(0., .16, t);
}
