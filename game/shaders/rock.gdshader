shader_type spatial;
// Stone that was not poured: layers, cracks, and dust on what looks up. The colours of the corners tell how open they are.
uniform sampler2D grain : filter_linear_mipmap_anisotropic, repeat_enable; uniform sampler2D bumps : hint_normal, filter_linear_mipmap_anisotropic, repeat_enable;
uniform vec3 low : source_color = vec3(.20, .16, .13); uniform vec3 mid : source_color = vec3(.42, .35, .28); uniform vec3 dust : source_color = vec3(.62, .57, .50);
uniform float scale = .9; uniform float layers = 1.; uniform float shine = .1;
varying vec3 at; varying vec3 way; varying vec3 ax; varying vec3 ay; varying vec3 az;
void vertex() { at = VERTEX * scale; way = NORMAL; ax = MODELVIEW_NORMAL_MATRIX[0]; ay = MODELVIEW_NORMAL_MATRIX[1]; az = MODELVIEW_NORMAL_MATRIX[2]; }
float three(vec3 p, vec3 w) { return texture(grain, p.zy).r * w.x + texture(grain, p.xz).r * w.y + texture(grain, p.xy).r * w.z; }
void fragment() {
	vec3 w = pow(abs(way), vec3(5.)); w /= w.x + w.y + w.z; float big = three(at * .45, w), fine = three(at * 2.6, w), open = COLOR.r;
	vec2 nx = texture(bumps, at.zy).xy * 2. - 1., ny = texture(bumps, at.xz).xy * 2. - 1., nz = texture(bumps, at.xy).xy * 2. - 1.;
	vec3 n = normalize(way + 1.5 * (vec3(0., nx.y, nx.x) * w.x + vec3(ny.x, 0., ny.y) * w.y + vec3(nz.x, nz.y, 0.) * w.z)); vec3 v = normalize(ax * n.x + ay * n.y + az * n.z); NORMAL = FRONT_FACING ? v : -v;
	float band = .5 + .5 * sin((at.y + at.x * .25) * 13. + big * 9.), crack = smoothstep(.05, .0, abs(big - .52)) * smoothstep(.35, .6, fine);
	vec3 c = mix(low, mid, clamp(fine * .75 + band * .45 * layers - .08, 0., 1.)); c = mix(c, dust, smoothstep(.45, .95, n.y) * smoothstep(.3, .7, big) * .7 + smoothstep(.9, 1., open) * fine * .18);
	ALBEDO = c * mix(.30, 1., open) * (1. - .6 * crack); ROUGHNESS = .92 - shine * 3. * fine; METALLIC = shine; AO = open; AO_LIGHT_AFFECT = .25;
}
