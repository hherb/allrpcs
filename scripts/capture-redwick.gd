extends SceneTree

# Capture the production landscape and character paint without overlay controls.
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
	seeker.set_physics_process(false)
	main.get_node("Healer").set_physics_process(false)
	seeker.get_node("FollowCamera").enabled = false
	var camera := Camera2D.new()
	view.add_child(camera)
	camera.make_current()
	var output := ProjectSettings.globalize_path("res://../artifacts/redwick").simplify_path()
	if DirAccess.make_dir_recursive_absolute(output) != OK:
		quit(1)
		return
	for shot in [["market", Vector2(2770, 756), 1.52, Vector2(2774, 914)],
			["road", Vector2(2560, 908), 1.0, Vector2(2470, 900)]]:
		camera.position = shot[1]
		camera.zoom = Vector2.ONE * shot[2]
		seeker.global_position = shot[3]
		for i in range(12):
			await process_frame
		for child in main.get_children():
			if child is CanvasLayer:
				child.visible = false
		RenderingServer.force_draw()
		if view.get_texture().get_image().save_png(output.path_join("Redwick-" + shot[0] + ".png")) != OK:
			quit(1)
			return
	print("PASS: Redwick market and east road")
	quit()
