// How every kind of world looks: height, colour, clouds and the places where cities or lava are.
#include "noise.gdshaderinc"
uniform int kind; // 0 ocean, 1 jungle, 2 desert, 3 ice, 4 barren, 5 lava, 6 toxic, 7 gas, 8 cold gas
uniform vec3 seed;
uniform float sea = .5;

float craters(vec3 p) {
	float h = 0.;
	for (int k = 0; k < 4; k++) {
		float s = 3. * pow(2.1, float(k)); vec3 q = p * s + float(k) * 9.7, i = floor(q);
		for (int n = 0; n < 8; n++) {
			vec3 c = i + vec3(float(n & 1), float((n >> 1) & 1), float((n >> 2) & 1)) - vec3(.0);
			vec3 at = c + (vec3(hash3(c + 1.3), hash3(c + 5.1), hash3(c + 8.7)) - .5) * .5; float r = .18 + .3 * hash3(c + 2.9), d = length(q - at) / r;
			if (d < 1.4) h += (smoothstep(.55, 1., d) * .5 - .5 + .55 * exp(-pow((d - 1.) * 5., 2.))) * r / float(k + 1) * step(.35, hash3(c + 4.4));
		}
	}
	return h;
}

float height(vec3 o) {
	vec3 p = o * 1.6 + seed;
	if (kind >= 7) return 0.;
	if (kind == 4) return .5 + craters(o + seed) * .32 + (fbm(p * 2.5, 7) - .5) * .35;
	vec3 w = vec3(fbm(p * 1.3 + 3.1, 4), fbm(p * 1.3 + 7.7, 4), fbm(p * 1.3 + 12.4, 4)) - .5;
	float land = fbm(p + w * .9, 9);
	float hills = ridge(p * 2.6 + w * .6, 7);
	if (kind == 5) return .42 + .5 * (land - .5) + .22 * hills;
	return land + (hills - .35) * .16 * smoothstep(sea - .02, sea + .12, land);
}

vec3 bands(vec3 o, out float storm) {
	float y = o.y; vec3 q = vec3(o.x, y * 3.2, o.z) * 1.4 + seed;
	vec3 w = vec3(fbm(q * 1.6, 6), fbm(q * 1.6 + 5.2, 6), 0.) - vec3(.5, .5, 0.);
	float t = y * 7. + w.y * 1.5 + seed.x, a = .5 + .5 * sin(t * 2.1 + 1.7 * sin(t * .9)), fine = fbm(vec3(o.x * 2., y * 22. + w.x * 5., o.z * 2.) + seed, 6);
	vec3 spot = normalize(vec3(cos(seed.y), -.32, sin(seed.y))); float d = length((o - spot) * vec3(1., 1.9, 1.)); storm = smoothstep(.26, .1, d + .06 * w.x);
	float swirl = .5 + .5 * sin(d * 60. + w.x * 16.);
	vec3 one = kind == 7 ? vec3(.80, .66, .47) : vec3(.36, .60, .74), two = kind == 7 ? vec3(.50, .30, .18) : vec3(.12, .27, .50), top = kind == 7 ? vec3(.93, .87, .74) : vec3(.72, .87, .92);
	vec3 c = mix(two, one, a); c = mix(c, top, smoothstep(.5, .8, fine) * .7); c *= .72 + .5 * fine;
	c = mix(c, mix(two * 1.15, one * vec3(1.1, .75, .6), swirl), storm * .85);
	return mix(c, c * .7, smoothstep(.75, 1., abs(y)));
}

float cloud(vec3 o) {
	if (kind == 4 || kind >= 7) return 0.;
	vec3 p = o * vec3(1.8, 2.9, 1.8) + seed * 1.7, w = vec3(fbm(p * 1.4, 5), fbm(p * 1.4 + 4., 5), fbm(p * 1.4 + 8., 5));
	float c = fbm(p + w * 1.9, 9), low = kind == 6 ? .34 : kind == 2 ? .60 : kind == 5 ? .56 : kind == 3 ? .52 : .50;
	return smoothstep(low, low + .2, c) * (.6 + .55 * fbm(o * 24. + w * 3., 4));
}


float places(vec3 o, float h, float wet) {
	if (kind == 5) { vec3 p = o * 2.3 + seed; float w = fbm(p * 1.4, 4), crack = 1. - abs(2. * fbm(p * 1.7 + w * 1.3, 6) - 1.), thin = 1. - abs(2. * fbm(p * 5. + w * 2., 5) - 1.); return clamp(smoothstep(.90, .99, crack) + .7 * smoothstep(.93, .995, thin) + smoothstep(.36, .30, h), 0., 1.); }
	return kind >= 7 ? 0. : (1. - wet) * smoothstep(.46, .66, fbm(o * 6. + seed * 2., 5) + .12 * smoothstep(sea + .06, sea, h));
}

float water(float h) { return kind <= 1 || kind == 3 ? 1. - smoothstep(sea - .003, sea + .003, h) : 0.; }

vec3 paint(vec3 o, float h) {
	float storm = 0.;
	vec3 c; float cold = abs(o.y) + .14 * (fbm(o * 5. + seed, 5) - .5), dry = fbm(o * 2.7 + seed * 3., 6), up = smoothstep(sea + .08, sea + .22, h), grain = fbm(o * 60. + seed, 4);
	if (kind >= 7) c = bands(o, storm);
	else if (kind == 4) { c = mix(vec3(.30, .28, .26), vec3(.58, .55, .51), smoothstep(.35, .7, h)); c = mix(c, vec3(.40, .31, .25), smoothstep(.5, .7, dry) * .6); }
	else if (kind == 5) c = mix(vec3(.10, .075, .07), vec3(.27, .21, .19), smoothstep(.45, .75, h));
	else if (kind == 6) c = mix(vec3(.45, .40, .17), vec3(.70, .58, .29), smoothstep(.4, .65, h + (dry - .5) * .4));
	else if (kind == 2) { c = mix(vec3(.64, .40, .23), vec3(.83, .65, .42), smoothstep(.38, .62, dry)); c = mix(c, vec3(.42, .24, .16), up); c *= .88 + .24 * smoothstep(.4, .6, fbm(vec3(o.x * 9., o.y * 40., o.z * 9.) + seed, 4)); }
	else {
		vec3 green = kind == 1 ? vec3(.16, .31, .10) : vec3(.27, .36, .16), sand = kind == 1 ? vec3(.39, .42, .20) : vec3(.60, .50, .34);
		if (kind == 3) { green = vec3(.66, .72, .76); sand = vec3(.47, .49, .50); }
		c = mix(sand, green, smoothstep(.62, .44, dry + .1 * up)); c = mix(c, vec3(.42, .37, .32), up);
		vec3 water = mix(vec3(.02, .075, .20), vec3(.07, .33, .42), smoothstep(sea - .07, sea, h)); if (kind == 3) water = mix(vec3(.22, .36, .47), vec3(.62, .75, .82), smoothstep(sea - .1, sea, h + .05 * ridge(o * 9. + seed, 4)));
		c = mix(water, c, smoothstep(sea - .003, sea + .003, h));
		c = mix(c, vec3(.90, .94, .97), smoothstep(kind == 3 ? .52 : .80, kind == 3 ? .64 : .87, cold + up * .10));
	}
	return clamp(c * (kind >= 7 ? 1. : .84 + .32 * grain), 0., 1.);
}
