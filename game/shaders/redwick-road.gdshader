shader_type canvas_item;

// Both lanes use the repeating straight path. Fade in world space so only the
// ends blend with the packed earth, never the seams between repeated tiles.
varying vec2 ground;

void vertex() {
    ground = (MODEL_MATRIX * vec4(VERTEX, 0.0, 1.0)).xy;
}

void fragment() {
    float distance_to_end = min(distance(ground, vec2(2864.0, 900.0)),
        min(distance(ground, vec2(2200.0, 900.0)), distance(ground, vec2(2300.0, 1300.0))));
    COLOR.a *= smoothstep(48.0, 124.0, distance_to_end);
}
