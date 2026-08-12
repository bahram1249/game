extends Node3D
class_name Tower

signal tower_destroyed(tower: Tower)
signal tower_damaged(tower: Tower, current: float, max: float)

var tower_id := ""
var tower_type := "outer"
var display_name := "Tower"
var faction := "blue"
var stats := {}
var socket_name := ""

var max_health := 2800.0
var health := 2800.0
var attack := 120.0
var armor := 15.0
var magic_resist := 0.0
var range := 8.0
var attack_interval := 0.9
var is_destroyed := false
var is_dead: bool:
	get: return is_destroyed

var _attack_timer := 0.0
var _current_target: Node3D = null
var _content: Node
var _health_bar: HealthBar

func _ready() -> void:
	add_to_group("towers")
	add_to_group("units")
	_content = get_node("/root/Content")
	_setup_from_content()
	_setup_health_bar()
	_add_collision()

func _add_collision() -> void:
	var col := CollisionShape3D.new()
	var shape := BoxShape3D.new()
	shape.size = Vector3(2.0, 4.0, 2.0)
	col.shape = shape
	col.position.y = 2.0
	add_child(col)

func _setup_from_content() -> void:
	if _content == null:
		return
	var def: Dictionary = _content.towers.get(tower_id, {})
	if def.is_empty():
		return
	tower_type = def.get("towerType", tower_type)
	stats = def.get("stats", {})
	max_health = float(stats.get("health", 2800.0))
	health = max_health
	attack = float(stats.get("damage", 120.0))
	armor = float(stats.get("armor", 15.0))
	magic_resist = float(stats.get("magicResist", 0.0))
	range = float(stats.get("range", 8.0))
	attack_interval = float(stats.get("attackInterval", 0.9))

func _setup_health_bar() -> void:
	_health_bar = HealthBar.new()
	_health_bar.set_offset(3.2)
	add_child(_health_bar)
	_health_bar.set_values(health, max_health)

func _physics_process(delta: float) -> void:
	if is_destroyed:
		return
	_acquire_target()
	if _current_target == null or not is_instance_valid(_current_target):
		return
	var dist := global_position.distance_to(_current_target.global_position)
	if dist > range:
		_current_target = null
		return
	_attack_timer += delta
	if _attack_timer >= attack_interval:
		_attack_timer = 0.0
		_attack()

func _acquire_target() -> void:
	_current_target = _select_target()

func _select_target() -> Node3D:
	var minions := _enemies_in_range("minions")
	if not minions.is_empty():
		return _nearest(minions)
	var units := _enemies_in_range("units")
	var filtered: Array[Node3D] = []
	for u in units:
		if not u.is_in_group("towers"):
			filtered.append(u)
	return _nearest(filtered)

func _enemies_in_range(group: String) -> Array[Node3D]:
	var result: Array[Node3D] = []
	for node in get_tree().get_nodes_in_group(group):
		if node == null or node.is_dead:
			continue
		var n := node as Node3D
		if n == null:
			continue
		if "faction" not in n:
			continue
		var f: String = n.faction
		if f == "" or f == faction or f == "neutral" or f == "dummy":
			continue
		if global_position.distance_to(n.global_position) <= range:
			result.append(n)
	return result

func _nearest(candidates: Array[Node3D]) -> Node3D:
	var best: Node3D = null
	var best_dist := INF
	for n in candidates:
		var d := global_position.distance_squared_to(n.global_position)
		if d < best_dist:
			best_dist = d
			best = n
	return best

func _attack() -> void:
	if _current_target == null or not is_instance_valid(_current_target):
		return
	var damage := attack * (100.0 / (100.0 + maxf(_current_target.armor, 0.0)))
	_current_target.take_damage(damage, "physical")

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
	tower_damaged.emit(self, health, max_health)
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
	tower_destroyed.emit(self)
