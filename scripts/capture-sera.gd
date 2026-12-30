extends SceneTree

# Frame the real encounter in Main. No title flow, provider calls or disk saves.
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
	seeker.global_position = Vector2(2880, 908)
	main.get_node("Healer").set_physics_process(false)
	seeker.get_node("FollowCamera").enabled = false
	var camera := Camera2D.new()
	view.add_child(camera)
	camera.position = Vector2(2786, 884)
	camera.zoom = Vector2(1.56, 1.56)
	camera.make_current()
	var output := ProjectSettings.globalize_path("res://../artifacts/sera").simplify_path()
	if DirAccess.make_dir_recursive_absolute(output) != OK:
		quit(1)
		return
	for i in range(8):
		await process_frame
	for node in main.get_children():
		if node is CanvasLayer:
			node.visible = false
	var action := InputEventAction.new()
	action.action = "focused_search_start"
	action.pressed = true
	var popup := main.get_node("SeraEncounter/Encounter") as CanvasLayer
	for attempt in range(60):
		if popup.visible:
			break
		view.push_input(action, true)
		await process_frame
	if not popup.visible:
		push_error("Sera did not receive focus at " + str(seeker.global_position))
		quit(1)
		return
	for shot in ["Sera-at-Redwick", "Sera-notebook"]:
		if shot == "Sera-notebook":
			popup.get_node("Shade/Card/Options/Examine").pressed.emit()
		for i in range(5):
			await process_frame
		RenderingServer.force_draw()
		if not popup.visible or view.get_texture().get_image().save_png(output.path_join(shot + ".png")) != OK:
			quit(1)
			return
	print("PASS: Sera at Redwick and the open notebook")
	quit()
