shader_type canvas_item;

// Cursed swamp water: a wobbling bright surface line, darker depths and slow rising bubbles.
uniform vec4 water_color : source_color = vec4(0.325, 0.49, 0.157, 1.0);
uniform vec2 size = vec2(128.0, 48.0);

float hash(vec2 p) {
	return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453);
}

void fragment() {
	vec2 px = floor(UV * size); // pixel-snapped coordinates
	float t = TIME;
	float surface = 1.5 + sin(px.x * 0.18 + t * 2.0) * 1.2 + sin(px.x * 0.05 - t * 1.3) * 1.0;
	if (px.y < surface) {
		discard;
	}
	float depth = clamp((px.y - surface) / max(size.y, 1.0), 0.0, 1.0);
	vec3 col = mix(water_color.rgb * 1.15, water_color.rgb * 0.35, depth);
	// Foam line at the surface.
	if (px.y < surface + 2.0) {
		col = mix(water_color.rgb, vec3(0.75, 0.95, 0.45), 0.55);
	}
	// Rising bubbles: one column every 9 px, some of them active.
	float column = floor(px.x / 9.0);
	float seed = hash(vec2(column, 3.0));
	if (seed > 0.55 && mod(px.x, 9.0) < 2.0) {
		float y = size.y - mod(t * (6.0 + seed * 10.0) + seed * 50.0, size.y + 8.0);
		if (abs(px.y - y) < 1.0) {
			col = vec3(0.8, 1.0, 0.55);
		}
	}
	COLOR = vec4(col, 0.92);
}
