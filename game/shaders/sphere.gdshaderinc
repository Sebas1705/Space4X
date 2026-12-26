// Longitude and latitude of a direction, without a visible line where the ends of the texture meet.
vec2 globe_uv(vec3 o) {
	float u = atan(o.z, o.x) / TAU, a = fract(u), b = fract(u + .5) - .5;
	return vec2(fwidth(a) <= fwidth(b) + 1e-5 ? a : b, acos(clamp(o.y, -1., 1.)) / PI);
}
