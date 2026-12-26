// Value noise without textures, so that every world comes from its number alone.
float hash3(vec3 p) { p = fract(p * vec3(.1031, .1030, .0973)); p += dot(p, p.yxz + 33.33); return fract((p.x + p.y) * p.z); }
float noise3(vec3 x) {
	vec3 i = floor(x), f = fract(x); f = f * f * f * (f * (f * 6. - 15.) + 10.);
	return mix(mix(mix(hash3(i), hash3(i + vec3(1, 0, 0)), f.x), mix(hash3(i + vec3(0, 1, 0)), hash3(i + vec3(1, 1, 0)), f.x), f.y),
		mix(mix(hash3(i + vec3(0, 0, 1)), hash3(i + vec3(1, 0, 1)), f.x), mix(hash3(i + vec3(0, 1, 1)), hash3(i + vec3(1, 1, 1)), f.x), f.y), f.z);
}
float fbm(vec3 p, int octaves) { float a = .5, s = 0.; for (int i = 0; i < octaves; i++) { s += a * noise3(p); p = mat3(vec3(1.6, 1.2, .1), vec3(-1.2, 1.6, .2), vec3(-.1, -.2, 2.)) * p + 7.3; a *= .5; } return s; }
float ridge(vec3 p, int octaves) { float a = .5, s = 0.; for (int i = 0; i < octaves; i++) { float n = 1. - abs(2. * noise3(p) - 1.); s += a * n * n; p = p * 2.07 + 3.1; a *= .5; } return s; }
