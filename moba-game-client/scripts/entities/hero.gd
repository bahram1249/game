extends CharacterBody3D
class_name Hero

const ANIMATION_CONTROLLER_SCRIPT := preload("res://scripts/core/animation_controller.gd")

signal attack_landed(target: Node3D, damage: float)

const DAMAGE_TYPE := "physical"
const INPUT_DEADZONE := 0.2
const BASIC_ATTACK_RANGE_FACTOR := 0.5

var hero_id := ""
var role := "fighter"
var lane := ""
var stats := {}
var abilities := []
var ability_nodes := {}
var display_name := "Hero"
var faction := "blue"
var is_dead := false

var max_health := 100.0
var health := 100.0
var max_mana := 0.0
var mana := 0.0
var attack := 10.0
var armor := 0.0
var magic_resist := 0.0
var move_speed := 5.0

var _attack_range := 2.5
var _attack_interval := 0.9
var _attack_timer := 0.0

var target: Node3D = null

var _content: Node
var _health_bar: HealthBar
var _base_stats := {}
var touch_velocity := Vector2.ZERO
var _animation: Node = null
var _last_velocity := Vector3.ZERO

func _ready() -> void:
	add_to_group("units")
	add_to_group("heroes")
	_content = get_node("/root/Content")
	_setup_from_content()
	_setup_health_bar()

func _setup_animation() -> void:
	if _animation == null:
		for child in get_children():
			if child.get_script() != null and child.get_script().resource_path == "res://scripts/core/animation_controller.gd":
				_animation = child
				break
	if _animation == null:
		_animation = ANIMATION_CONTROLLER_SCRIPT.new()
		add_child(_animation)
	# Rebind if the model (with AnimationPlayer) arrived after the first setup.
	if _animation.has_method("has_animations_bound") and not _animation.has_animations_bound():
		_animation.setup(self)

func _setup_from_content() -> void:
	if _content == null:
		return
	var hero_def: Dictionary = _content.heroes.get(hero_id, {})
	if hero_def.is_empty():
		push_warning("Hero: no content definition for '%s'" % hero_id)
		return
	display_name = hero_def.get("id", hero_id)
	role = hero_def.get("role", role)
	lane = hero_def.get("lane", lane)
	stats = hero_def.get("stats", {})
	_base_stats = stats.duplicate()
	abilities = hero_def.get("abilities", [])
	_apply_stats()

func _apply_stats() -> void:
	max_health = float(stats.get("health", 100.0))
	health = clampf(health, 0.0, max_health)
	if health <= 0.0:
		health = max_health
	max_mana = float(stats.get("mana", 0.0))
	mana = clampf(mana, 0.0, max_mana)
	attack = float(stats.get("attack", 10.0))
	armor = float(stats.get("armor", 0.0))
	magic_resist = float(stats.get("magicResist", 0.0))
	move_speed = float(stats.get("moveSpeed", 5.0))
	_attack_range = float(stats.get("attackRange", 2.5))
	_attack_interval = float(stats.get("attackInterval", 0.9))

func reset_to_base_stats() -> void:
	stats = _base_stats.duplicate()
	_apply_stats()

func apply_item_stats(item_stats: Dictionary) -> void:
	for key in item_stats:
		stats[key] = float(stats.get(key, 0.0)) + float(item_stats[key])
	_apply_stats()

func _setup_health_bar() -> void:
	_health_bar = HealthBar.new()
	_health_bar.set_offset(2.2)
	add_child(_health_bar)
	_health_bar.set_values(health, max_health)

func _physics_process(delta: float) -> void:
	_setup_animation()
	var moved := false
	if target != null and is_instance_valid(target):
		var dist := global_position.distance_to(target.global_position)
		if dist <= _attack_range:
			velocity = Vector3.ZERO
			_attack_timer += delta
			if _attack_timer >= _attack_interval:
				_attack_timer = 0.0
				_basic_attack()
		else:
			var dir := global_position.direction_to(target.global_position)
			velocity = Vector3(dir.x, 0.0, dir.z) * move_speed
			move_and_slide()
			moved = true
			if _animation != null:
				_animation.set_facing(dir)
	else:
		moved = _move_from_input(delta)

	if _animation != null:
		_animation.update(velocity if not is_dead else Vector3.ZERO, delta)

func _move_from_input(delta: float) -> bool:
	var input := touch_velocity
	if input == Vector2.ZERO:
		input = Input.get_vector("move_left", "move_right", "move_forward", "move_back")
	if input.length() > 1.0:
		input = input.normalized()
	if input.length() >= INPUT_DEADZONE:
		var direction := Vector3(input.x, 0.0, input.y).normalized()
		velocity.x = direction.x * move_speed
		velocity.z = direction.z * move_speed
		move_and_slide()
		if _animation != null:
			_animation.set_facing(direction)
		return true
	return false

func _basic_attack() -> void:
	if target == null or not is_instance_valid(target):
		return
	if _animation != null:
		_animation.play_basic_attack()
	var damage := _compute_attack_damage(target)
	var dealt: float = target.take_damage(damage, DAMAGE_TYPE)
	attack_landed.emit(target, dealt)

func _compute_attack_damage(t: Node3D) -> float:
	if t.has_method("armor"):
		return attack * (100.0 / (100.0 + maxf(t.armor, 0.0)))
	return attack

func set_target(node: Node3D) -> void:
	target = node

func _on_health_changed(current: float, max_value: float) -> void:
	if _health_bar != null:
		_health_bar.set_values(current, max_value)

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
	_on_health_changed(health, max_health)
	if health <= 0.0:
		is_dead = true
		if _animation != null:
			_animation.play_death()
	elif _animation != null:
		_animation.play_hit()
	return amount

func _on_mana_changed(current: float, max_value: float) -> void:
	pass

func get_ability_definition(slot: String) -> Dictionary:
	var idx := slot_to_index(slot)
	if idx < 0 or idx >= abilities.size():
		return {}
	var ability_id: String = abilities[idx]
	return _content.abilities.get(ability_id, {})

func slot_to_index(slot: String) -> int:
	match slot:
		"q": return 0
		"w": return 1
		"e": return 2
		"r": return 3
	return -1

func play_ability_animation(slot: String) -> void:
	if _animation != null:
		_animation.play_ability(slot)

func respawn() -> void:
	is_dead = false
	health = max_health
	_on_health_changed(health, max_health)
	if _animation != null:
		_animation.update(Vector3.ZERO, 0.0)
		_animation.play("idle")
