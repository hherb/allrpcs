extends SceneTree

var focus_lost := false

# Follow normal ground clicks in Main, without changing the actor or camera position.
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
	root.focus_exited.connect(func(): focus_lost = true)
	var seeker := main.get_node("Seeker") as CharacterBody2D
	var output := ProjectSettings.globalize_path("res://../artifacts/walking").simplify_path()
	if DirAccess.make_dir_recursive_absolute(output) != OK:
		quit(1)
		return
	for i in range(8):
		await physics_frame
	for node in main.get_children():
		if node is CanvasLayer:
			node.visible = false
	var targets := [Vector2(1700, 900), Vector2(1736, 750), Vector2(1770, 620),
		Vector2(1800, 500), Vector2(1846, 395), Vector2(1500, 220)]
	var captures := 0
	for target in targets:
		for tick in range(360):
			# Focus loss cancels walking. Send a fresh click in this offscreen test
			# viewport, never bring the app to the front on the user's desktop.
			if tick == 0 or focus_lost:
				focus_lost = false
				main.propagate_notification(Node.NOTIFICATION_APPLICATION_FOCUS_IN)
				var point: Vector2 = seeker.get_canvas_transform() * target
				for down in [true, false]:
					var click := InputEventMouseButton.new()
					click.button_index = MOUSE_BUTTON_LEFT
					click.position = point
					click.global_position = point
					click.pressed = down
					view.push_input(click, true)
			await physics_frame
			if tick == 5 and (target.y == 395 or target.y == 220):
				var name := "Approach-Kit" if target.y == 395 else "To-the-laundry"
				RenderingServer.force_draw()
				if view.get_texture().get_image().save_png(output.path_join(name + ".png")) != OK:
					quit(1)
					return
				captures += 1
			if seeker.global_position.distance_to(target) <= 1:
				break
		if seeker.global_position.distance_to(target) > 1:
			push_error("Did not reach " + str(target) + " from " + str(seeker.global_position)
				+ " focus=" + str(view.gui_get_focus_owner()) + " velocity=" + str(seeker.velocity)
				+ " processing=" + str(seeker.is_physics_processing()))
			quit(1)
			return
		for i in range(5):
			await physics_frame
	if captures != 2:
		quit(1)
		return
	print("PASS: clicked from spawn to the bridge, north bank and laundry")
	quit()
