shader_type sky;
// The sky as metal and glass reflect it. Nothing may move here: with TIME, Godot makes all reflections again in every frame, which took 30 ms on a small graphics card.
uniform sampler2D nebula : filter_linear, repeat_enable, hint_default_black; uniform float strength = 1.;
void sky() { vec3 c = texture(nebula, SKY_COORDS).rgb; COLOR = c * c * strength; }
