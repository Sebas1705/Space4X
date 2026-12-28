shader_type sky;
// What the metal of a shown model mirrors: a warm window above, a cold one behind and a dark floor. It is never seen itself.
void sky() {
	vec3 d = EYEDIR; float up = d.y * .5 + .5; vec3 c = mix(vec3(.010, .014, .025), vec3(.10, .15, .26), smoothstep(.3, 1., up));
	float key = smoothstep(.72, .86, dot(d, normalize(vec3(.55, .62, .55)))), back = smoothstep(.80, .92, dot(d, normalize(vec3(-.6, .1, -.75)))), band = smoothstep(.10, .0, abs(d.y - .12)) * .35;
	COLOR = c + key * vec3(3.4, 3.0, 2.5) + back * vec3(.5, .9, 1.9) + band * vec3(.35, .5, .8);
}
