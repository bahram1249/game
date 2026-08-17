extends Node
class_name SnapshotRenderer

var _content: Node
var _entities := {}
var _hero_id := ""
var _my_player_id := ""

const MINION_CULL_DISTANCE := 45.0
const TOWER_CULL_DISTANCE := 80.0

func _ready() -> void:
	_content = get_node("/root/Content")

func bind_content(content: Node) -> void:
	_content = content

func apply_snapshot(snapshot: Dictionary) -> void:
	var entities: Array = snapshot.get("entities", [])
	var is_full: bool = snapshot.get("full", false)

	if is_full:
		var seen := {}
		for e in entities:
			var id: String = e.get("id", "")
			seen[id] = true
			var node := _get_or_spawn(e)
			_update_node(node, e)
		_remove_missing(seen)
	else:
		for e in entities:
			var id: String = e.get("id", "")
			var node := _get_or_spawn(e)
			_update_node(node, e)
		for removed_id in snapshot.get("removed", []):
			_free_entity(removed_id)

func _get_or_spawn(e: Dictionary) -> Node3D:
	var id: String = e.get("id", "")
	if _entities.has(id):
		var cached: Variant = _entities[id]
		if cached != null and is_instance_valid(cached):
			return cached
		_entities.erase(id)
	var node := _spawn(e)
	_entities[id] = node
	return node

func _spawn(e: Dictionary) -> Node3D:
	var id: String = e.get("id", "")
	var etype: String = e.get("type", "unit")
	var hero_id: String = e.get("heroId", "")
	var faction: String = e.get("faction", "blue")
	var team: int = e.get("team", 0)

	var node: Node3D
	match etype:
		"hero":
			var hero := Hero.new()
			hero.hero_id = hero_id
			hero.faction = faction
			hero.name = "Hero_%s" % id
			if id == _my_player_id:
				_hero_id = id
			node = hero
			_attach_model(node, hero_id, "hero", Color(0.9, 0.4, 0.2), Vector3(1.6, 1.8, 1.6))
		"minion":
			var minion := Minion.new()
			minion.minion_id = hero_id
			minion.faction = faction
			minion.name = "Minion_%s" % id
			node = minion
			_attach_model(node, hero_id, "minion", Color(0.6, 0.6, 0.65), Vector3(1.0, 1.2, 1.0))
			_set_visibility_culling(node, MINION_CULL_DISTANCE)
		"tower":
			var tower := Tower.new()
			tower.tower_id = hero_id
			tower.faction = faction
			tower.name = "Tower_%s" % id
			node = tower
			_attach_model(node, hero_id, "tower", Color(0.6, 0.5, 0.35), Vector3(2.0, 4.0, 2.0))
			_set_visibility_culling(node, TOWER_CULL_DISTANCE)
		"base":
			var base := Base.new()
			base.faction = faction
			base.team = team
			base.name = "Base_%s" % id
			node = base
			_attach_model(node, "", "base", Color(0.3, 0.4, 0.7), Vector3(4.0, 5.0, 4.0))
		_:
			node = Node3D.new()
			node.name = "Entity_%s" % id

	node.position = Vector3(e.get("x", 0.0), 0.0, e.get("z", 0.0))
	add_child(node)
	return node

func _attach_model(node: Node3D, content_id: String, etype: String, color: Color, size: Vector3) -> void:
	var path := ""
	if _content != null:
		match etype:
			"hero":
				path = _content.heroes.get(content_id, {}).get("assets", {}).get("model", "")
			"minion":
				path = _content.minions.get(content_id, {}).get("assets", {}).get("model", "")
			"tower":
				path = _content.towers.get(content_id, {}).get("assets", {}).get("model", "")
	ModelLoader.attach_model(node, path, color, size, 0.9)

func _set_visibility_culling(node: Node3D, distance: float) -> void:
	for child in node.get_children():
		if child is GeometryInstance3D:
			var gi := child as GeometryInstance3D
			gi.visibility_range_begin = distance
			gi.visibility_range_begin_margin = distance * 0.15

func _update_node(node: Node3D, e: Dictionary) -> void:
	if node == null or not is_instance_valid(node):
		return
	var hp := float(e.get("hp", 0.0))
	var max_hp := float(e.get("maxHp", 1.0))
	var is_dead := hp <= 0.0

	if is_dead:
		node.visible = false
	else:
		node.visible = true
		node.position = Vector3(e.get("x", 0.0), 0.0, e.get("z", 0.0))

	if "hp" in node:
		node.hp = hp
	if "max_health" in node:
		node.max_health = max_hp
	if "health" in node:
		node.health = hp
	if node.has_method("_health_bar") or "_health_bar" in node:
		pass
	for child in node.get_children():
		if child is HealthBar:
			child.set_values(hp, max_hp)

func _remove_missing(seen: Dictionary) -> void:
	var to_remove := []
	for id in _entities:
		if not seen.has(id):
			to_remove.append(id)
	for id in to_remove:
		_free_entity(id)

func _free_entity(id: String) -> void:
	var node: Variant = _entities.get(id)
	_entities.erase(id)
	if node != null and is_instance_valid(node):
		node.queue_free()

func my_hero() -> Node3D:
	## The player's own hero node (null until it appears in a snapshot).
	if _hero_id.is_empty():
		return null
	var node: Variant = _entities.get(_hero_id)
	if node is Node3D and is_instance_valid(node):
		return node
	return null