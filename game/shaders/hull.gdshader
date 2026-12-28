shader_type spatial;
render_mode specular_schlick_ggx;
// Plates of metal. The colours of the corners carry numbers made with the model: red is how open a corner is, green the ridge of an edge
// and blue which piece it belongs to. Each piece and each plate has a finish of its own: paint, bare metal or dark alloy.
uniform sampler2D plates : filter_linear_mipmap_anisotropic, repeat_enable; uniform sampler2D bumps : hint_normal, filter_linear_mipmap_anisotropic, repeat_enable;
uniform vec3 tint : source_color = vec3(.78, .80, .84); uniform vec3 glow : source_color = vec3(0.); uniform float glowing = 0.;
uniform float scale = .55; uniform float bare = .22; // how much of it was never painted
uniform float metal = .12; uniform float rough = .42; uniform float variety = 1.; uniform float rim = 0.; uniform float plated = 1.; // 0: it grew in one piece, without plates or wear
 uniform float age = 1.; // how much wear and dirt it carries
varying vec3 at; varying vec3 way; varying vec3 ax; varying vec3 ay; varying vec3 az;
void vertex() { at = VERTEX * scale; way = NORMAL; ax = MODELVIEW_NORMAL_MATRIX[0]; ay = MODELVIEW_NORMAL_MATRIX[1]; az = MODELVIEW_NORMAL_MATRIX[2]; }
void fragment() {
	vec3 w = pow(abs(way), vec3(6.)); w /= w.x + w.y + w.z; vec2 px = at.zy, py = at.xz, pz = at.xy;
	vec3 d = texture(plates, px).rgb * w.x + texture(plates, py).rgb * w.y + texture(plates, pz).rgb * w.z;
	float block = texture(plates, (w.x > w.y && w.x > w.z ? px : w.y > w.z ? py : pz) * .31 + COLOR.b * 7.).r; // large marks over many plates
	vec2 nx = texture(bumps, px).xy * 2. - 1., ny = texture(bumps, py).xy * 2. - 1., nz = texture(bumps, pz).xy * 2. - 1.;
	vec3 n = normalize(way + .8 * plated * (vec3(0., nx.y, nx.x) * w.x + vec3(ny.x, 0., ny.y) * w.y + vec3(nz.x, nz.y, 0.) * w.z)); vec3 v = normalize(ax * n.x + ay * n.y + az * n.z); NORMAL = FRONT_FACING ? v : -v;
	float open = COLOR.r, gap = plated * smoothstep(.45, .1, d.g), piece = COLOR.b, dirt = d.b;
	float raw = max(step(1. - bare, fract(piece * 3.7)), step(1. - bare * .16, d.r) * .55); // whole pieces, and here and there a plate
	float tone = 1. + variety * (plated * ((d.r - .5) * .12 + (step(.70, block) * -.13)) + (piece - .5) * .34 + (1. - plated) * (dirt - .5) * .5);
	vec3 paint = tint * tone * mix(vec3(1.03, 1., .95), vec3(.95, 1., 1.04), piece), alloy = mix(vec3(.34, .35, .38), vec3(.62, .57, .50), step(.5, fract(piece * 9.1))) * (.85 + .3 * d.r);
	float wear = .85 * age * plated * smoothstep(.5, .9, COLOR.g + (dirt - .5) * 1.3) * smoothstep(.35, .75, open), soot = (1. - open) * .75 + max(0., dirt - .55) * .8 * age;
	vec3 c = mix(paint, alloy, raw); float m = mix(metal, .92, raw), r = mix(rough + plated * (d.r - .5) * .22, .34 + (d.r - .5) * .16, raw);
	c = mix(c, mix(tint * 1.5, vec3(.80, .78, .74), age), wear); m = mix(m, .95, wear); r = mix(r, .28, wear);
	c *= mix(1., .32, clamp(soot, 0., 1.)); c *= 1. - .65 * gap; m *= 1. - .8 * gap;
	ALBEDO = c; METALLIC = m; ROUGHNESS = clamp(r + soot * .35 + gap * .3, .24, 1.); SPECULAR = .5; AO = open; AO_LIGHT_AFFECT = .25;
	EMISSION = glow * glowing * open * (1. - .6 * raw) + tint * rim * pow(1. - clamp(dot(NORMAL, VIEW), 0., 1.), 3.) * .35;
}
