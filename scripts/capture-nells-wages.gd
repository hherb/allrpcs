extends SceneTree

# Stock Main, synthetic input and a disposable viewport. No saves or external model.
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
	var output := ProjectSettings.globalize_path("res://../artifacts/nells-wages").simplify_path()
	if DirAccess.make_dir_recursive_absolute(output) != OK:
		quit(1)
		return
	for point in [Vector2(1550, 222), Vector2(1790, 398)]:
		seeker.global_position = point
		for i in range(6):
			await physics_frame
		await _press(view, "focused_search_start")
		await _press(view, "ui_accept")
		await _press(view, "ui_cancel")
	seeker.global_position = Vector2(2180, 950)
	seeker.get_node("FollowCamera").reset_smoothing()
	for i in range(16):
		await physics_frame
	await _press(view, "sage_consult")
	var panel := main.get_node("NellWages") as CanvasLayer
	for shot in ["Witness-choice", "Orins-promise"]:
		if shot == "Orins-promise":
			await _press(view, "ui_right")
			await _press(view, "ui_right")
			await _press(view, "ui_accept")
		var expected := "Not entered" if shot == "Witness-choice" else "Orin"
		if not panel.visible or panel.get_node("Shade/Card/Slip/Witness").text != expected:
			push_error("Missing wage-book state: " + expected)
			quit(1)
			return
		RenderingServer.force_draw()
		if view.get_texture().get_image().save_png(output.path_join(shot + ".png")) != OK:
			quit(1)
			return
	print("PASS: wage-book question and Orin’s promise")
	quit()
