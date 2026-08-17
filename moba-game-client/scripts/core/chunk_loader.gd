extends Node
class_name ChunkLoader
## Loads modular map chunk GLBs from the map DSL (chunks + chunkAssets) and
## assembles them at their world origins. Used instead of a single monolithic
## environment GLB when the map defines chunks.

var _loaded := {}

func load_map(map_def: Dictionary, parent: Node3D) -> void:
	if map_def.is_empty():
		return
	var chunks: Dictionary = map_def.get("chunks", {})
	var chunk_list: Array = chunks.get("chunks", [])
	var chunk_assets: Dictionary = map_def.get("chunkAssets", {})
	if chunk_list.is_empty() or chunk_assets.is_empty():
		return
	for chunk in chunk_list:
		var region_type: String = chunk.get("regionType", "decorative_chunk")
		var asset_path: String = chunk_assets.get(region_type, "")
		if asset_path.is_empty():
			continue
		var full := "res://content/%s" % asset_path.trim_prefix("/")
		if not ResourceLoader.exists(full):
			continue
		var scene: PackedScene = load(full)
		if scene == null:
			continue
		var inst := scene.instantiate()
		if inst is not Node3D:
			inst.queue_free()
			continue
		var origin: Dictionary = chunk.get("origin", {})
		(inst as Node3D).position = Vector3(
			float(origin.get("x", 0.0)),
			0.0,
			float(origin.get("z", 0.0)))
		inst.name = "Chunk_%s" % chunk.get("id", "chunk")
		parent.add_child(inst)
		_loaded[chunk.get("id", "")] = inst

func has_chunks() -> bool:
	return not _loaded.is_empty()
