// Value noise without textures, so that every world comes from its number alone.
// Whole numbers only: with fractions the two sides of a cell can round differently, and the picture shows a cut there.
float hash3(vec3 p) { uvec3 q = uvec3(ivec3(floor(p))) * uvec3(1597334673u, 3812015801u, 2798796415u); uint n = (q.x ^ q.y ^ q.z) * 1597334673u; n = (n ^ (n >> 15u)) * 2246822519u; n ^= n >> 13u; return float(n >> 8u) / 16777216.; }
float noise3(vec3 x) {
	vec3 i = floor(x), f = fract(x); f = f * f * f * (f * (f * 6. - 15.) + 10.);
	return mix(mix(mix(hash3(i), hash3(i + vec3(1, 0, 0)), f.x), mix(hash3(i + vec3(0, 1, 0)), hash3(i + vec3(1, 1, 0)), f.x), f.y),
		mix(mix(hash3(i + vec3(0, 0, 1)), hash3(i + vec3(1, 0, 1)), f.x), mix(hash3(i + vec3(0, 1, 1)), hash3(i + vec3(1, 1, 1)), f.x), f.y), f.z);
}
float fbm(vec3 p, int octaves) { float a = .5, s = 0.; for (int i = 0; i < octaves; i++) { s += a * noise3(p); p = mat3(vec3(1.6, 1.2, .1), vec3(-1.2, 1.6, .2), vec3(-.1, -.2, 2.)) * p + 7.3; a *= .5; } return s; }
float ridge(vec3 p, int octaves) { float a = .5, s = 0.; for (int i = 0; i < octaves; i++) { float n = 1. - abs(2. * noise3(p) - 1.); s += a * n * n; p = p * 2.07 + 3.1; a *= .5; } return s; }
