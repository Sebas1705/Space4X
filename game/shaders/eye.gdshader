shader_type spatial;
// An eye that can be read from afar: a light ball, a ring of colour and a hole. Green and blue of the corners are the ring and the hole.
uniform vec3 white : source_color = vec3(.93, .92, .86); uniform vec3 iris : source_color = vec3(.9, .5, .1); uniform vec3 hole : source_color = vec3(.01, .01, .015); uniform float shine = .25;
instance uniform vec4 flush : source_color = vec4(1., 1., 1., 0.);
void fragment() {
	float ring = COLOR.g, deep = COLOR.b; vec3 around = mix(white, flush.rgb, flush.a * .35); vec3 c = mix(around, iris * mix(.55, 1.25, smoothstep(0., 1., ring) * (1. - deep)), ring); c = mix(c, hole, deep);
	ALBEDO = c; ROUGHNESS = .12; SPECULAR = .7; CLEARCOAT = 1.; CLEARCOAT_ROUGHNESS = .04; EMISSION = c * shine * (1. - deep) * (1. + flush.a);
}
