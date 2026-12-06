extends SceneTree
## Use a real --script launch and observe the shutdown autoload's TreeExited signal.


func _initialize() -> void:
	call_deferred("_attach")


func _attach() -> void:
	root.add_child(load("res://SmokeHarnessShutdownProbe.cs").new())
