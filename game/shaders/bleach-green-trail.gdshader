shader_type canvas_item;

// Straight-path tiles are authored vertically. Line2D advances U along
// the trail in units of texture width, not the length of the painted tile.
void fragment() {
    float aspect = TEXTURE_PIXEL_SIZE.y / TEXTURE_PIXEL_SIZE.x;
    vec4 earth = texture(TEXTURE, vec2(UV.y, UV.x * aspect * aspect));
    COLOR = earth * vec4(0.91, 0.95, 0.84, 0.86);
}
