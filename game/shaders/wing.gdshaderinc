// How a duskwing moves. Whatever is farther from the middle than the hinge beats, and the tips follow a little later.
// Custom of an instance: x its moment, y how much light it has drunk, z how fast it beats (0 is 1), w how far it is at rest.
const float HINGE = .10;
void beat(inout vec3 p, inout vec3 n, vec4 custom, float time) {
	float t = time * (custom.z > 0. ? custom.z : 1.) * 3.1 + custom.x * 40., far = max(abs(p.x) - HINGE, 0.), side = p.x < 0. ? -1. : 1.;
	float glide = smoothstep(-.35, .45, sin(t * .131 + custom.x * 17.)), a = mix(.10, .62, glide) * sin(t - far * .85 - p.z * .22) + .16;
	a = mix(a, 1.02 + .20 * sin(t * .23), custom.w); if (p.z > .02) a *= .90; // the hind wings lag behind
	p.y -= .07 * glide * sin(t) * (1. - custom.w); if (far <= 0.) return;
	float s = sin(a), c = cos(a), up = p.y; p.x = side * (HINGE + far * c - up * s * .15); p.y = up * c + far * s; n = normalize(vec3(n.x * c - side * n.y * s, n.y * c + side * n.x * s, n.z));
}
// The outline of a wing, the same as in tools/models/duskwings.py.
float reach(bool hind, float t) {
	if (hind) return 1.15 * pow(sin(PI * (.16 + .70 * t)), .8) + .62 * exp(-pow((t - .22) / .055, 2.));
	return 1.74 * pow(sin(PI * (.14 + .72 * pow(t, 1.6))), .9) * (1. - .030 * abs(sin(t * 19.)));
}
