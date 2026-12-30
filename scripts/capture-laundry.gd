extends SceneTree

# Frame the actual laundry cutaway and both sides of the slip in Main.
func _initialize() -> void:
	create_timer(90).timeout.connect(quit.bind(1))
	call_deferred("_capture")


func _capture() -> void:
	var view := SubViewport.new()
	view.size = Vector2i(1280, 720)
	view.render_target_update_mode = SubViewport.UPDATE_ALWAYS
	root.add_child(view)
	var main := (load("res://Main.tscn") as PackedScene).instantiate()
	view.add_child(main)
	var seeker := main.get_node("Seeker") as CharacterBody2D
	seeker.global_position = Vector2(1544, 265)
	main.get_node("Healer").set_physics_process(false)
	seeker.get_node("FollowCamera").enabled = false
	var camera := Camera2D.new()
	view.add_child(camera)
	camera.position = Vector2(1700, 334)
	camera.zoom = Vector2(1.48, 1.48)
	camera.make_current()
	var output := ProjectSettings.globalize_path("res://../artifacts/laundry").simplify_path()
	if DirAccess.make_dir_recursive_absolute(output) != OK:
		quit(1)
		return
	for i in range(8):
		await process_frame
	for node in main.get_children():
		if node is CanvasLayer:
			node.visible = false
	var reader := main.get_node("LaundryTally/Reader") as CanvasLayer
	for shot in ["Basket", "Wash-tally", "Kits-note"]:
		if shot == "Wash-tally":
			var action := InputEventAction.new()
			action.action = "focused_search_start"
			action.pressed = true
			view.push_input(action, true)
		if shot == "Kits-note":
			reader.get_node("Shade/Card/Turn").pressed.emit()
		for i in range(5):
			await process_frame
		RenderingServer.force_draw()
		if reader.visible != (shot != "Basket") or view.get_texture().get_image().save_png(output.path_join(shot + ".png")) != OK:
			quit(1)
			return
	print("PASS: Laundry basket, tally and Kit’s note")
	quit()
