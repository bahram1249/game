extends SceneTree
## Verifies the MOBA camera is constrained to the map bounds (hard rule:
## the player must never see outside the playable map), reacts to zoom, and
## clamps in all four corners.

const MOBA_CAMERA := preload("res://scripts/core/moba_camera.gd")

var failures := 0

func _initialize() -> void:
	print("=== camera bounds test ===")
	call_deferred("_run")

func _run() -> void:
	var cam := MOBA_CAMERA.new()
	root.add_child(cam)
	cam.configure(Rect2(-75, -75, 150, 150), 0.6, 2.0, 40.0)

	# Create a target (hero) to follow.
	var target := Node3D.new()
	target.add_to_group("heroes")
	root.add_child(target)
	target.global_position = Vector3.ZERO

	# Let the camera settle on the target at center.
	for i in 100:
		cam._process(0.05)
	_check(_inside(cam, Rect2(-75, -75, 150, 150)), "center camera inside bounds")

	# Move target to each corner; camera must clamp and never leave bounds.
	var corners := [Vector3(-65, 0, -65), Vector3(65, 0, 65), Vector3(-65, 0, 65), Vector3(65, 0, -65)]
	for c in corners:
		target.global_position = c
		for i in 120:
			cam._process(0.05)
		_check(_inside(cam, Rect2(-75, -75, 150, 150)), "camera clamped at corner %s" % str(c))

	# Zoom in / out keeps inside bounds.
	cam.set_zoom(0.6)
	for c in corners:
		target.global_position = c
		for i in 80:
			cam._process(0.05)
		_check(_inside(cam, Rect2(-75, -75, 150, 150)), "camera inside after zoom-out at %s" % str(c))
	cam.set_zoom(2.0)
	for c in corners:
		target.global_position = c
		for i in 80:
			cam._process(0.05)
		_check(_inside(cam, Rect2(-75, -75, 150, 150)), "camera inside after zoom-in at %s" % str(c))

	_check(cam._zoom == 2.0, "zoom-in loop left at max")
	cam.set_zoom(0.3)
	_check(cam._zoom == 0.6, "zoom clamps to min")
	cam.set_zoom(10.0)
	_check(cam._zoom == 2.0, "zoom clamps to max")

	_finish()

func _inside(cam: Node, bounds: Rect2) -> bool:
	var margin := 0.1
	return cam.global_position.x >= bounds.position.x - margin \
		and cam.global_position.x <= bounds.position.x + bounds.size.x + margin \
		and cam.global_position.z >= bounds.position.y - margin \
		and cam.global_position.z <= bounds.position.y + bounds.size.y + margin

func _check(cond: bool, label: String) -> void:
	if cond:
		print("  PASS: %s" % label)
	else:
		failures += 1
		print("  FAIL: %s" % label)

func _finish() -> void:
	if failures == 0:
		print("ALL CAMERA TESTS PASSED")
		quit(0)
	else:
		print("%d CAMERA TEST(S) FAILED" % failures)
		quit(1)
