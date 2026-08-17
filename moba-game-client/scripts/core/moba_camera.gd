extends Camera3D

@export var follow_speed := 8.0

var _base_height := 25.0
var _base_distance := 12.0
var _height := 25.0
var _distance := 12.0

# Data-driven map bounds (set from the map DSL by main.gd).
var hard_bounds: Rect2 = Rect2(-75, -75, 150, 150)
var zoom_min := 0.6
var zoom_max := 2.0
var _zoom := 1.0
var _map_bounds_enabled := true

var _target: Node3D
var _pan_offset := Vector2.ZERO

func _ready() -> void:
	rotation_degrees = Vector3(-60.0, 0.0, 0.0)

func configure(bounds: Rect2, follow_zoom_min: float, follow_zoom_max: float, follow_height: float) -> void:
	if bounds.size.x > 0 and bounds.size.y > 0:
		hard_bounds = bounds
	if follow_height > 0:
		_base_height = follow_height
		_height = follow_height
	zoom_min = follow_zoom_min
	zoom_max = follow_zoom_max
	_map_bounds_enabled = true

func set_zoom(z: float) -> void:
	_zoom = clampf(z, zoom_min, zoom_max)
	_height = _base_height * _zoom
	_distance = _base_distance * _zoom

func _process(delta: float) -> void:
	if _target == null:
		_find_target()
	if _target == null:
		return
	var wanted := Vector3(_target.global_position.x + _pan_offset.x, _height, _target.global_position.z + _distance + _pan_offset.y)
	global_position = global_position.lerp(wanted, clampf(follow_speed * delta, 0.0, 1.0))
	if _map_bounds_enabled:
		_clamp_to_map()

func _clamp_to_map() -> void:
	# Never let the camera expose outside the playable map.
	var view_half := _view_half()
	var min_x := hard_bounds.position.x + view_half
	var max_x := hard_bounds.position.x + hard_bounds.size.x - view_half
	var min_z := hard_bounds.position.y + view_half
	var max_z := hard_bounds.position.y + hard_bounds.size.y - view_half
	var cx := hard_bounds.position.x + hard_bounds.size.x * 0.5
	var cz := hard_bounds.position.y + hard_bounds.size.y * 0.5
	if max_x < min_x:
		min_x = cx
		max_x = cx
	if max_z < min_z:
		min_z = cz
		max_z = cz
	global_position.x = clampf(global_position.x, min_x, max_x)
	global_position.z = clampf(global_position.z, min_z, max_z)

func _view_half() -> float:
	# Approximate world units the viewport covers; scales with zoom.
	var base_half := 6.0
	return base_half / _zoom

func set_map_bounds_enabled(v: bool) -> void:
	_map_bounds_enabled = v

func nudge_pan(offset: Vector2) -> void:
	_pan_offset += offset

func _find_target() -> void:
	var heroes := get_tree().get_nodes_in_group("heroes")
	if not heroes.is_empty():
		_target = heroes[0]
