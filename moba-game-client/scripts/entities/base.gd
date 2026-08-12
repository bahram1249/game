extends Node3D
class_name Base

signal base_destroyed(base: Base)
signal base_damaged(base: Base, current: float, max: float)

var faction := "blue"
var team := 0
var display_name := "Base"
var max_health := 5000.0
var health := 5000.0
var armor := 25.0
var magic_resist := 15.0
var is_destroyed := false
var is_dead: bool:
	get: return is_destroyed

var _health_bar: HealthBar

func _ready() -> void:
	add_to_group("bases")
	add_to_group("units")
	_setup_health_bar()
	_add_collision()

func _add_collision() -> void:
	var col := CollisionShape3D.new()
	var shape := BoxShape3D.new()
	shape.size = Vector3(4.0, 5.0, 4.0)
	col.shape = shape
	col.position.y = 2.5
	add_child(col)

func _setup_health_bar() -> void:
	_health_bar = HealthBar.new()
	_health_bar.set_offset(4.0)
	add_child(_health_bar)
	_health_bar.set_values(health, max_health)

func take_damage(amount: float, damage_type: String) -> float:
	if is_destroyed or amount <= 0.0:
		return 0.0
	match damage_type:
		"magic":
			amount = amount * (100.0 / (100.0 + maxf(magic_resist, 0.0)))
		"true":
			pass
		_:
			amount = amount * (100.0 / (100.0 + maxf(armor, 0.0)))
	health = clampf(health - amount, 0.0, max_health)
	_health_bar.set_values(health, max_health)
	base_damaged.emit(self, health, max_health)
	if health <= 0.0:
		destroy()
	return amount

func destroy() -> void:
	if is_destroyed:
		return
	is_destroyed = true
	health = 0.0
	_health_bar.set_values(0.0, max_health)
	visible = false
	base_destroyed.emit(self)
