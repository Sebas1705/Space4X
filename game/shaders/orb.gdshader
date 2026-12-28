shader_type canvas_item;
render_mode unshaded;
// A small live world, or a star, for the panels: it turns, and its clouds, cities and fires are those of the game.
#include "world.gdshaderinc"
uniform bool star; uniform vec3 glow = vec3(.1, .25, .62); uniform float people; uniform float fire; uniform float scar; uniform float lit = 1.; uniform float dim;
void fragment() {
	vec2 q = (UV * 2. - 1.) * 1.22; float r = length(q), px = fwidth(r); vec3 c = vec3(0.); float a = 0.;
	if (star) {
		float ang = atan(q.y, q.x), f = fbm(vec3(cos(ang), sin(ang), TIME * .15) * 2.4, 4); q /= .72; r /= .72;
		vec3 n = vec3(q, sqrt(max(0., 1. - r * r))), o = vec3(n.x * cos(TIME * .12) + n.z * sin(TIME * .12), n.y, n.z * cos(TIME * .12) - n.x * sin(TIME * .12));
		float w = fbm(o * 3. + TIME * .06, 4), heat = (.5 + .8 * ridge(o * 5. + w * 2., 4)) * mix(.6, 1.15, sqrt(n.z)), in_ = smoothstep(1. + px, 1. - px, r), out_ = exp(-(r - 1.) * 5.) * (.4 + f) * smoothstep(1.66, 1.1, r);
		c = mix(glow * out_ * 1.2, mix(glow * glow, mix(glow, vec3(1.), .5), clamp(heat, 0., 1.)) * (.5 + .7 * heat), in_);
		float crust = smoothstep(0., .3, dim) * smoothstep(.98 - dim, 1.28 - dim, fbm(o * 1.8 + 3., 3) * 1.4 + smoothstep(.8, 1., dim)); c = mix(c, mix(vec3(1., .2, .05) * out_ * .5, vec3(1., .22, .04) * pow(clamp(ridge(o * 4. + w, 4), 0., 1.), 3.) * 2. + .02, in_), max(crust * in_, dim * (1. - in_))); a = max(in_, clamp(out_, 0., 1.));
	} else {
		vec3 sun = normalize(vec3(-.62, -.42, .62)); float disc = smoothstep(1. + px, 1. - px, r);
		if (disc > 0.) {
			vec3 n = vec3(q, sqrt(max(0., 1. - r * r))); float t = TIME * .07 + seed.x, cs = cos(t), sn = sin(t); vec3 o = vec3(n.x * cs + n.z * sn, -n.y, n.z * cs - n.x * sn); float h = height(o), wet = water(h);
			t *= 1.25; cs = cos(t); sn = sin(t); float cl = cloud(vec3(n.x * cs + n.z * sn, -n.y, n.z * cs - n.x * sn)), day = smoothstep(-.12, .75, dot(n, sun)), place = places(o, h, wet);
			c = mix(paint(o, h), kind == 6 ? vec3(.72, .62, .30) : kind == 5 ? vec3(.2, .16, .15) : vec3(.93), cl * .9) * day * 1.35 + vec3(1.) * wet * (1. - cl) * pow(max(dot(reflect(-sun, n), vec3(0., 0., 1.)), 0.), 40.) * .6;
			if (kind == 5) c += vec3(1., .32, .06) * place * 1.2;
			c += vec3(1., .66, .3) * smoothstep(1. - people * .8, 1.3 - people * .8, place) * step(.001, people) * (1. - day) * smoothstep(.45, .8, noise3(o * 44.)) * 1.8;
			float hurt = smoothstep(.64 - scar * .24, .72 - scar * .24, noise3(o * 4. + 11.) * .62 + noise3(o * 13. + 4.) * .38) * step(.001, scar) * (1. - wet); c = mix(c, vec3(.05, .04, .04) * day, hurt * .9) + vec3(1., .26, .04) * scar * hurt * (1. - hurt + .8 * pow(1. - min(1., abs(noise3(o * 9.) - .5) * 9.), 3.)) * (.8 + .3 * sin(TIME * 3.));
			c += vec3(1., .3, .05) * fire * smoothstep(.55, .8, noise3(o * 9. + TIME * .2)) * (1.2 + sin(TIME * 8.) * .4);
			c += glow * pow(1. - n.z, 2.5) * (.25 + 1.5 * day) + vec3(.012, .016, .028);
		}
		float air = exp(-max(r - 1., 0.) * 26.) * clamp(.15 + .9 * dot(normalize(vec3(q, .2)), sun), 0., 1.) * step(.001, dot(glow, vec3(1.)));
		c = mix(glow * 1.8, c, disc); a = max(disc, air);
	}
	COLOR = vec4(sqrt(clamp(c, 0., 1.)) * lit, a);
}
