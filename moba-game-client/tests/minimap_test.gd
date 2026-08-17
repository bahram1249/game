extends SceneTree
## Verifies minimap world->minimap projection and entity rendering logic.

const MINIMAP := preload("res://scripts/ui/minimap.gd")
var failures := 0

func _initialize() -> void:
	print("=== minimap test ===")
	call_deferred("_run")

func _run() -> void:
	var mm := MINIMAP.new()
	root.add_child(mm)
	mm.configure(Rect2(-75, -75, 150, 150))
	mm.size = Vector2(180, 180)

	# Center maps to center.
	var center := mm._to_minimap(Vector3(0, 0, 0))
	_check(absf(center.x - 90.0) < 0.01 and absf(center.y - 90.0) < 0.01, "center -> minimap center (%.0f,%.0f)" % [center.x, center.y])

	# Corner (-75,-75) -> (0,0)
	var corner := mm._to_minimap(Vector3(-75, 0, -75))
	_check(corner.length() < 0.01, "world -75,-75 -> minimap origin")

	# +75,+75 -> (180,180)
	var pos := mm._to_minimap(Vector3(75, 0, 75))
	_check(absf(pos.x - 180.0) < 0.01 and absf(pos.y - 180.0) < 0.01, "world 75,75 -> minimap 180,180 (%.0f,%.0f)" % [pos.x, pos.y])

	# Out-of-bounds clamps.
	var oob := mm._to_minimap(Vector3(1000, 0, 1000))
	_check(absf(oob.x - 180.0) < 0.01, "out-of-bounds clamps to edge")

	# Entity feed
	mm.set_entities([
		{ "id": "p1", "x": 0.0, "z": 0.0, "team": 0, "type": "hero" },
		{ "id": "mn1", "x": -50.0, "z": -50.0, "team": 1, "type": "minion" },
	], "p1")
	_check(mm._positions.has("p1"), "hero added to minimap")
	_check(mm._positions.has("mn1"), "minion added to minimap")
	_check(mm._positions["p1"]["is_self"] == true, "own hero marked self")

	# Color logic
	_check(mm._color_for(0, "hero") == Color(0.3, 0.9, 0.4, 1.0), "blue hero color")
	_check(mm._color_for(1, "hero") == Color(0.9, 0.3, 0.3, 1.0), "red hero color")

	_finish()

func _check(cond: bool, label: String) -> void:
	if cond:
		print("  PASS: %s" % label)
	else:
		failures += 1
		print("  FAIL: %s" % label)

func _finish() -> void:
	if failures == 0:
		print("ALL MINIMAP TESTS PASSED")
		quit(0)
	else:
		print("%d MINIMAP TEST(S) FAILED" % failures)
		quit(1)
