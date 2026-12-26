shader_type sky;
#include "noise.gdshaderinc"
uniform sampler2D nebula : filter_linear, repeat_enable, hint_default_black; uniform float strength = 1.;
void sky() {
	vec3 d = EYEDIR, c = texture(nebula, SKY_COORDS).rgb; c *= c * strength;
	for (int k = 0; k < 3; k++) {
		vec3 q = d * (90. + float(k) * 85.), i = floor(q); float r = hash3(i + float(k) * 31.); vec3 at = i + .5 + .35 * (vec3(hash3(i + 3.), hash3(i + 5.), hash3(i + 9.)) - .5);
		float far = length(q - at), b = smoothstep(.986, 1., r); c += b * b * 2.2 * exp(-far * far * 70.) * mix(vec3(1., .72, .5), vec3(.65, .8, 1.), hash3(i + 12.)) * (.8 + .2 * sin(TIME * (1. + r * 40.)));
	}
	COLOR = c;
}
