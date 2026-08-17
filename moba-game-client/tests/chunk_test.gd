extends SceneTree
## Verifies the modular map chunk loader assembles chunks from the map DSL
## at their world origins, and falls back when chunks are absent.

const CHUNK_LOADER := preload("res://scripts/core/chunk_loader.gd")
var failures := 0

func _initialize() -> void:
	print("=== chunk loader test ===")
	call_deferred("_run")

func _run() -> void:
	var loader := CHUNK_LOADER.new()
	root.add_child(loader)
	var world := Node3D.new()
	root.add_child(world)
	world.name = "World"

	var map_def := {
		"chunks": {
			"gridSize": 30.0,
			"chunks": [
				{ "id": "base", "regionType": "base_chunk", "origin": { "x": -60, "z": -60 } },
				{ "id": "lane", "regionType": "lane_chunk", "origin": { "x": -30, "z": -60 } },
				{ "id": "jungle", "regionType": "jungle_chunk", "origin": { "x": -30, "z": -30 } },
			]
		},
		"chunkAssets": {
			"base_chunk": "assets/maps/classic_3_lane_v2/chunks/base.glb",
			"lane_chunk": "assets/maps/classic_3_lane_v2/chunks/lane.glb",
			"jungle_chunk": "assets/maps/classic_3_lane_v2/chunks/jungle.glb"
		}
	}

	loader.load_map(map_def, world)
	_check(loader.has_chunks(), "chunks loaded")

	# Verify chunk origins were applied.
	var base := world.get_node_or_null("Chunk_base")
	_check(base != null, "base chunk node created")
	if base != null:
		_check(absf(base.position.x - (-60.0)) < 0.1 and absf(base.position.z - (-60.0)) < 0.1,
			"base chunk at world origin")
	var lane := world.get_node_or_null("Chunk_lane")
	if lane != null:
		_check(absf(lane.position.x - (-30.0)) < 0.1, "lane chunk at x=-30")

	# Fallback: map with no chunks -> no chunks loaded.
	var loader2 := CHUNK_LOADER.new()
	root.add_child(loader2)
	var plain := { "assets": { "environment": "assets/maps/classic_3_lane_v2/environment.glb" } }
	loader2.load_map(plain, world)
	_check(not loader2.has_chunks(), "map without chunks results in no chunk nodes")

	_finish()

func _check(cond: bool, label: String) -> void:
	if cond:
		print("  PASS: %s" % label)
	else:
		failures += 1
		print("  FAIL: %s" % label)

func _finish() -> void:
	if failures == 0:
		print("ALL CHUNK TESTS PASSED")
		quit(0)
	else:
		print("%d CHUNK TEST(S) FAILED" % failures)
		quit(1)
