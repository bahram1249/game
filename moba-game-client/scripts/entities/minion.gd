extends CharacterBody3D
class_name Minion

const ANIMATION_CONTROLLER_SCRIPT := preload("res://scripts/core/animation_controller.gd")

signal minion_died(minion: Minion, reward_gold: float, reward_xp: float)

var minion_id := ""
var minion_type := "melee"
var display_name := "Minion"
var faction := "blue"
var stats := {}

var max_health := 100.0
var health := 100.0
var attack := 10.0
var armor := 0.0
var magic_resist := 0.0
var move_speed := 3.0
var attack_range := 1.5
var attack_interval := 1.0
var gold_reward := 18.0
var xp_reward := 25.0

var lane_path: Array[Vector3] = []
var _path_index := 0
var is_dead := false
var _attack_timer := 0.0
var _current_target: Node3D = null
var _content: Node
var _health_bar: HealthBar
var _animation: Node = null

func _setup_animation() -> void:
	if _animation == null:
		for child in get_children():
			if child.get_script() != null and child.get_script().resource_path == "res://scripts/core/animation_controller.gd":
				_animation = child
				break
	if _animation == null:
		_animation = ANIMATION_CONTROLLER_SCRIPT.new()
		add_child(_animation)
	if _animation.has_method("has_animations_bound") and not _animation.has_animations_bound():
		_animation.setup(self)

func _ready() -> void:
	add_to_group("units")
	add_to_group("minions")
	_content = get_node("/root/Content")
	_setup_from_content()
	_setup_health_bar()
	_add_collision()

func _add_collision() -> void:
	var col := CollisionShape3D.new()
	var shape := CapsuleShape3D.new()
	shape.radius = 0.35
	shape.height = 1.4
	col.shape = shape
	col.position.y = 0.7
	add_child(col)

func _setup_from_content() -> void:
	if _content == null:
		return
	var def: Dictionary = _content.minions.get(minion_id, {})
	if def.is_empty():
		return
	minion_type = def.get("minionType", minion_type)
	stats = def.get("stats", {})
	max_health = float(stats.get("health", 100.0))
	health = max_health
	attack = float(stats.get("attack", 10.0))
	armor = float(stats.get("armor", 0.0))
	magic_resist = float(stats.get("magicResist", 0.0))
	move_speed = float(stats.get("moveSpeed", 3.0))
	attack_range = float(stats.get("attackRange", 1.5))
	attack_interval = float(stats.get("attackInterval", 1.0))
	gold_reward = float(stats.get("goldReward", 18.0))
	xp_reward = float(stats.get("xpReward", 25.0))

func apply_wave_scaling(wave_index: int, health_per_wave: float, attack_per_wave: float) -> void:
	var bonus_health := health_per_wave * wave_index
	var bonus_attack := attack_per_wave * wave_index
	max_health += bonus_health
	health = max_health
	attack += bonus_attack

func _setup_health_bar() -> void:
	_health_bar = HealthBar.new()
	_health_bar.set_offset(2.0)
	add_child(_health_bar)
	_health_bar.set_values(health, max_health)

func _physics_process(delta: float) -> void:
	if is_dead:
		return
	_setup_animation()
	_acquire_target()
	if _current_target != null and is_instance_valid(_current_target):
		var dist := global_position.distance_to(_current_target.global_position)
		if dist <= attack_range:
			velocity = Vector3.ZERO
			if _animation != null:
				_animation.set_facing(_current_target.global_position - global_position)
			_attack_timer += delta
			if _attack_timer >= attack_interval:
				_attack_timer = 0.0
				_attack()
		else:
			_move_towards(_current_target.global_position, delta)
	else:
		_follow_path(delta)

	if _animation != null:
		_animation.update(velocity, delta)

func _acquire_target() -> void:
	var target := _nearest_enemy()
	if target != _current_target:
		_current_target = target

func _nearest_enemy() -> Node3D:
	var best: Node3D = null
	var best_dist := INF
	for node in get_tree().get_nodes_in_group("units"):
		if node == self or node.is_dead:
			continue
		var n := node as Node3D
		if n == null:
			continue
		if _is_enemy(n):
			var d := global_position.distance_squared_to(n.global_position)
			if d < best_dist:
				best_dist = d
				best = n
	return best

func _is_enemy(node: Node3D) -> bool:
	if "faction" not in node:
		return false
	var f: String = node.faction
	return f != "" and f != faction and f != "neutral" and f != "dummy"

func _attack() -> void:
	if _current_target == null or not is_instance_valid(_current_target):
		return
	if _animation != null:
		_animation.play_basic_attack()
	var damage := attack * (100.0 / (100.0 + maxf(_current_target.armor, 0.0)))
	_current_target.take_damage(damage, "physical")

func _move_towards(point: Vector3, _delta: float) -> void:
	var dir := global_position.direction_to(point)
	dir.y = 0.0
	velocity = dir * move_speed
	move_and_slide()

func _follow_path(_delta: float) -> void:
	if lane_path.is_empty():
		velocity = Vector3.ZERO
		return
	if _path_index >= lane_path.size():
		velocity = Vector3.ZERO
		return
	var waypoint := lane_path[_path_index]
	var dist := global_position.distance_to(waypoint)
	if dist < 1.0:
		_path_index += 1
		return
	_move_towards(waypoint, _delta)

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
	if health <= 0.0:
		die()
	elif _animation != null:
		_animation.play_hit()
	return amount

func die() -> void:
	if is_dead:
		return
	is_dead = true
	health = 0.0
	_health_bar.set_values(0.0, max_health)
	minion_died.emit(self, gold_reward, xp_reward)
	queue_free()

func set_origin_to_path_start() -> void:
	if lane_path.is_empty():
		return
	_path_index = 0
	if is_inside_tree():
		global_position = lane_path[0]
	else:
		position = lane_path[0]
