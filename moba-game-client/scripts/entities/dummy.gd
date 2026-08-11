extends CharacterBody3D
class_name Dummy

var max_health := 1000.0
var health := 1000.0
var armor := 0.0
var magic_resist := 0.0
var is_dead := false
var respawn_delay := 3.0
var display_name := "Training Dummy"
var faction := "red"

var _health_bar: HealthBar
var _respawn_timer := 0.0
var _tick := 0

func _ready() -> void:
	add_to_group("units")
	_health_bar = HealthBar.new()
	_health_bar.set_offset(2.4)
	add_child(_health_bar)
	_health_bar.set_values(health, max_health)

func _process(delta: float) -> void:
	if not is_dead:
		return
	_respawn_timer += delta
	if _respawn_timer >= respawn_delay:
		respawn()

func take_damage(amount: float, damage_type: String) -> float:
	if is_dead or amount <= 0.0:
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
	_tick += 1
	if _tick % 20 == 0:
		print("Dummy health: %d / %d" % [int(health), int(max_health)])
	if health <= 0.0:
		die()
	return amount

func die() -> void:
	if is_dead:
		return
	is_dead = true
	health = 0.0
	_health_bar.set_values(0.0, max_health)
	visible = false
	_respawn_timer = 0.0
	print("Dummy defeated. Respawning in %.1fs" % respawn_delay)

func respawn() -> void:
	if not is_dead:
		return
	is_dead = false
	health = max_health
	visible = true
	_health_bar.set_values(health, max_health)
	print("Dummy respawned")
