extends SceneTree

# Frame Main at the north bridge. Read the actual slip to unlock the follow-up.
func _initialize() -> void:
	create_timer(90).timeout.connect(quit.bind(1))
	call_deferred("_capture")


func _press(view: SubViewport, action: String) -> void:
	for down in [true, false]:
		var event := InputEventAction.new()
		event.action = action
		event.pressed = down
		view.push_input(event, true)
	for i in range(4):
		await process_frame


func _capture() -> void:
	var view := SubViewport.new()
	view.size = Vector2i(1280, 720)
	view.render_target_update_mode = SubViewport.UPDATE_ALWAYS
	root.add_child(view)
	var main := (load("res://Main.tscn") as PackedScene).instantiate()
	view.add_child(main)
	var seeker := main.get_node("Seeker") as CharacterBody2D
	var bank := Vector2(1790, 398)
	seeker.global_position = bank
	main.get_node("Healer").set_physics_process(false)
	seeker.get_node("FollowCamera").enabled = false
	var camera := Camera2D.new()
	view.add_child(camera)
	camera.position = Vector2(1820, 435)
	camera.zoom = Vector2(1.45, 1.45)
	camera.make_current()
	var output := ProjectSettings.globalize_path("res://../artifacts/kit").simplify_path()
	if DirAccess.make_dir_recursive_absolute(output) != OK:
		quit(1)
		return
	for i in range(8):
		await process_frame
	for node in main.get_children():
		if node is CanvasLayer:
			node.visible = false
	var panel := main.get_node("KitNorthBank/Conversation") as CanvasLayer
	for shot in ["North-bank", "Meet-Kit", "Nells-wages"]:
		if shot == "Meet-Kit":
			await _press(view, "focused_search_start")
		if shot == "Nells-wages":
			await _press(view, "ui_accept")
			await _press(view, "ui_cancel")
			seeker.global_position = Vector2(1530, 235)
			await process_frame
			await _press(view, "focused_search_start")
			await _press(view, "ui_accept")
			await _press(view, "ui_cancel")
			seeker.global_position = bank
			await process_frame
			await _press(view, "focused_search_start")
			if not panel.get_node("Shade/Card/Topics/Pay").has_focus():
				quit(1)
				return
			await _press(view, "ui_accept")
		for i in range(5):
			await process_frame
		RenderingServer.force_draw()
		if panel.visible != (shot != "North-bank") or view.get_texture().get_image().save_png(output.path_join(shot + ".png")) != OK:
			quit(1)
			return
	print("PASS: North bank, Kit and the wage question")
	quit()
