extends SceneTree

# #494: the greybox approach-boundary strokes and the clearing's gate-opening polygon around the
# closed forest gate stay Visible (older checks pin that) but draw nothing; collision is unchanged.
const SOURCE := "OpeningRegionClosedForestPathSceneSource/ApproachBoundaries/ApproachBoundary%d"
const OPENING := "OpeningRegionWoodlandClearingSceneSource/ClosedForestPathOpening"


func _initialize() -> void:
	call_deferred("_check")


func _check() -> void:
	var scene: Node2D = load("res://Main.tscn").instantiate()
	root.add_child(scene)
	await process_frame
	for index in [1, 2]:
		var body := scene.get_node(SOURCE % index) as StaticBody2D
		var line := body.get_node("Line2D") as Line2D
		var shape := body.get_node("CollisionShape2D") as CollisionShape2D
		if not line.visible or line.self_modulate.a != 0.0 or line.points.size() < 2:
			return _fail("ApproachBoundary%d stroke must stay visible, configured and draw nothing" % index)
		if shape.disabled or shape.shape == null:
			return _fail("ApproachBoundary%d lost its collision" % index)
	var opening := scene.get_node(OPENING) as Polygon2D
	if not opening.visible or opening.self_modulate.a != 0.0 or opening.polygon.size() != 4:
		return _fail("ClosedForestPathOpening must stay visible and configured but draw nothing")
	print("PASS: forest gate greybox strokes and opening draw nothing; visibility and collision unchanged")
	quit(0)


func _fail(message: String) -> void:
	push_error(message)
	print("FAIL: " + message)
	quit(1)
