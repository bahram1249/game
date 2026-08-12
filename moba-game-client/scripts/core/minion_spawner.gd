extends Node
class_name MinionSpawner

signal wave_spawned(wave_index: int, lane: String, count: int)
signal minion_spawned(minion: Minion)

var wave_id := ""
var first_spawn_time := 15.0
var interval := 30.0
var lanes := {}
var wave_index := 0
var _elapsed := 0.0
var _content: Node
var _lane_paths := {}

func _ready() -> void:
	_content = get_node("/root/Content")

func setup_from_wave(wave_def: Dictionary, lane_paths: Dictionary) -> void:
	wave_id = wave_def.get("id", "")
	first_spawn_time = float(wave_def.get("firstSpawnTime", 15.0))
	interval = float(wave_def.get("interval", 30.0))
	_lane_paths = lane_paths
	for lane_data in wave_def.get("lanes", []):
		lanes[lane_data.get("lane")] = lane_data

func _physics_process(delta: float) -> void:
	_elapsed += delta
	if wave_index == 0 and _elapsed < first_spawn_time:
		return
	if wave_index > 0 and _elapsed < interval:
		return
	_spawn_wave()
	_elapsed = 0.0

func _spawn_wave() -> void:
	for lane_name in lanes:
		var lane_data: Dictionary = lanes[lane_name]
		_spawn_lane(lane_name, lane_data)
	wave_index += 1

func _spawn_lane(lane_name: String, lane_data: Dictionary) -> void:
	for minion_id in lane_data.get("composition", []):
		for faction in ["blue", "red"]:
			_create_minion(minion_id, faction, lane_name)
	wave_spawned.emit(wave_index, lane_name, lane_data.get("composition", []).size())

func _create_minion(minion_id: String, faction: String, lane_name: String) -> Minion:
	var minion := Minion.new()
	minion.minion_id = minion_id
	minion.faction = faction
	minion.name = "Minion_%s_%s_%d" % [faction, lane_name, wave_index]
	var path := _lane_path_for(faction, lane_name)
	minion.lane_path = path
	var scaling: Dictionary = _get_scaling(lane_name)
	minion.apply_wave_scaling(wave_index, float(scaling.get("healthPerWave", 0.0)), float(scaling.get("attackPerWave", 0.0)))
	add_child(minion)
	minion.set_origin_to_path_start()
	minion_spawned.emit(minion)
	return minion

func _lane_path_for(faction: String, lane_name: String) -> Array[Vector3]:
	if not _lane_paths.has(lane_name):
		return []
	var path := _lane_paths[lane_name] as Array
	if faction == "red":
		path = path.duplicate()
		path.reverse()
	var result: Array[Vector3] = []
	for p in path:
		result.append(p)
	return result

func _get_scaling(lane_name: String) -> Dictionary:
	var lane_data: Dictionary = lanes.get(lane_name, {})
	return lane_data.get("scaling", {})
