shader_type spatial;
render_mode blend_add, unshaded, cull_disabled, depth_draw_never;
// The mist of the galaxy: a painted picture (haze_bake) that swims slowly.
uniform sampler2D mist : filter_linear, repeat_disable, hint_default_black;
void fragment() {
	vec2 swim = vec2(sin(TIME * .11 + UV.y * 21.), cos(TIME * .09 + UV.x * 17.)) * .0035; vec3 c = texture(mist, UV + swim).rgb, far = texture(mist, UV.yx * .5 + .25 + swim.yx * 2.).rgb;
	ALBEDO = c * c * (.85 + .6 * far.b);
}
