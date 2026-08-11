extends Camera3D

@export var follow_speed := 8.0
@export var height := 25.0
@export var distance := 12.0

var _target: Node3D

func _ready() -> void:
	rotation_degrees = Vector3(-60.0, 0.0, 0.0)

func _process(delta: float) -> void:
	if _target == null:
		_find_target()
	if _target == null:
		return
	var wanted := Vector3(_target.global_position.x, height, _target.global_position.z + distance)
	global_position = global_position.lerp(wanted, clampf(follow_speed * delta, 0.0, 1.0))

func _find_target() -> void:
	var heroes := get_tree().get_nodes_in_group("heroes")
	if not heroes.is_empty():
		_target = heroes[0]
