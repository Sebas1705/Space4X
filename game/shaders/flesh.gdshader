shader_type spatial;
// The skin of a body that bends. The corners tell how open they are, how dark the pattern is and how pale the skin; the texture coordinates keep where each point was at rest, so that nothing slides over it.
uniform sampler2D grain : filter_linear_mipmap_anisotropic, repeat_enable; uniform sampler2D bumps : hint_normal, filter_linear_mipmap_anisotropic, repeat_enable;
uniform vec3 base : source_color = vec3(.5); uniform vec3 mark : source_color = vec3(.2); uniform vec3 pale : source_color = vec3(.8); uniform vec3 inner : source_color = vec3(.2, .05, .02);
uniform float scale = 1.6; uniform float rough = .6; uniform float bump = .8; uniform float wet = .1; uniform float blood = 1.; uniform float burning = 0.; // burning: the dark pattern is fire
instance uniform vec4 flush : source_color = vec4(1., 1., 1., 0.); // the blood that rises: its colour and how much
varying vec3 rest; varying vec3 way; varying vec3 ax; varying vec3 ay; varying vec3 az;
void vertex() { rest = vec3(UV.x, UV.y, UV2.x) * scale; way = NORMAL; ax = MODELVIEW_NORMAL_MATRIX[0]; ay = MODELVIEW_NORMAL_MATRIX[1]; az = MODELVIEW_NORMAL_MATRIX[2]; }
void fragment() {
	vec3 w = pow(abs(normalize(way)), vec3(4.)); w /= w.x + w.y + w.z; float fine = texture(grain, rest.zy).r * w.x + texture(grain, rest.xz).r * w.y + texture(grain, rest.xy).r * w.z, big = texture(grain, rest.xy * .23 + rest.z * .17).r;
	vec2 nx = texture(bumps, rest.zy).xy * 2. - 1., ny = texture(bumps, rest.xz).xy * 2. - 1., nz = texture(bumps, rest.xy).xy * 2. - 1.;
	vec3 n = normalize(way + bump * (vec3(0., nx.y, nx.x) * w.x + vec3(ny.x, 0., ny.y) * w.y + vec3(nz.x, nz.y, 0.) * w.z)); vec3 v = normalize(ax * n.x + ay * n.y + az * n.z); NORMAL = FRONT_FACING ? v : -v;
	float open = mix(.35, 1., COLOR.r), dark = clamp(COLOR.g, 0., 1.), soft = clamp(COLOR.b, 0., 1.), rim = pow(1. - clamp(dot(NORMAL, VIEW), 0., 1.), 3.);
	vec3 c = mix(base, pale, soft * .75) * mix(.72, 1.22, fine) * mix(.85, 1.12, big); c = mix(c, mark, dark * (1. - burning)); c = mix(c, flush.rgb, flush.a * blood * (.45 + .4 * dark + .5 * soft));
	ALBEDO = c * open; ROUGHNESS = clamp(rough + (fine - .6) * .3, .08, 1.); SPECULAR = .45; AO = open; AO_LIGHT_AFFECT = .3; CLEARCOAT = wet; CLEARCOAT_ROUGHNESS = .3; BACKLIGHT = inner * .6;
	EMISSION = inner * (.10 + rim * .8) * open + flush.rgb * flush.a * blood * (.06 + .25 * rim) + burning * dark * vec3(1.6, .22, .02) * (.7 + 1.5 * flush.a);
}
