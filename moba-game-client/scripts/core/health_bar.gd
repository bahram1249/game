extends Node3D
class_name HealthBar

const FILL_SIZE := 0.96

var _background: MeshInstance3D
var _fill: MeshInstance3D

func _ready() -> void:
	var bg_mesh := QuadMesh.new()
	bg_mesh.size = Vector2(1.0, 0.14)
	bg_mesh.material = _make_material(Color(0.0, 0.0, 0.0, 0.6))
	_background = MeshInstance3D.new()
	_background.mesh = bg_mesh
	add_child(_background)

	var fill_mesh := QuadMesh.new()
	fill_mesh.size = Vector2(FILL_SIZE, 0.1)
	fill_mesh.material = _make_material(Color(0.2, 0.85, 0.3, 1.0))
	_fill = MeshInstance3D.new()
	_fill.mesh = fill_mesh
	add_child(_fill)

	set_values(1.0, 1.0)

func _make_material(color: Color) -> StandardMaterial3D:
	var mat := StandardMaterial3D.new()
	mat.albedo_color = color
	mat.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
	mat.billboard_mode = BaseMaterial3D.BILLBOARD_ENABLED
	mat.no_depth_test = true
	return mat

func set_values(current: float, max_value: float) -> void:
	if _fill == null or max_value <= 0.0:
		return
	var ratio := clampf(current / max_value, 0.0, 1.0)
	_fill.scale.x = ratio
	_fill.position.x = -(1.0 - ratio) * FILL_SIZE * 0.5
	_fill.material_override = _make_material(Color(0.2, 0.85, 0.3, 1.0) if ratio > 0.3 else Color(0.9, 0.3, 0.2, 1.0))

func set_offset(height: float) -> void:
	position.y = height
