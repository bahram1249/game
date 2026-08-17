extends Control
class_name Minimap

## 2D minimap that projects world positions onto a small panel using the map
## bounds. Fed by the snapshot (online) or the scene (offline).

var map_bounds: Rect2 = Rect2(-75, -75, 150, 150)
var _positions := {}  # id -> { pos: Vector3, team: int, type: String }

func configure(bounds: Rect2) -> void:
	if bounds.size.x > 0 and bounds.size.y > 0:
		map_bounds = bounds

signal icon_selected(world_pos: Vector3)

func set_entities(entities: Array, my_player_id: String, _self_id := "") -> void:
	## From a snapshot: entities = [{id,x,z,team,type,heroId}]
	clear()
	for e in entities:
		var id: String = e.get("id", "")
		_positions[id] = {
			"pos": Vector3(e.get("x", 0.0), 0.0, e.get("z", 0.0)),
			"team": int(e.get("team", 0)),
			"type": e.get("type", "unit"),
			"is_self": id == my_player_id,
		}
	queue_redraw()

func add_world_unit(id: String, pos: Vector3, team: int, unit_type: String, is_self := false) -> void:
	_positions[id] = { "pos": pos, "team": team, "type": unit_type, "is_self": is_self }
	queue_redraw()

func update_unit_pos(id: String, pos: Vector3) -> void:
	if _positions.has(id):
		_positions[id]["pos"] = pos
		queue_redraw()

func clear() -> void:
	_positions.clear()
	queue_redraw()

func _to_minimap(pos: Vector3) -> Vector2:
	var nx := (pos.x - map_bounds.position.x) / map_bounds.size.x
	var nz := (pos.z - map_bounds.position.y) / map_bounds.size.y
	return Vector2(clampf(nx, 0.0, 1.0) * size.x, clampf(nz, 0.0, 1.0) * size.y)

func _color_for(team: int, unit_type: String) -> Color:
	if unit_type == "hero":
		return Color(0.3, 0.9, 0.4, 1.0) if team == 0 else Color(0.9, 0.3, 0.3, 1.0)
	if unit_type == "tower":
		return Color(0.3, 0.5, 1.0, 1.0) if team == 0 else Color(1.0, 0.4, 0.4, 1.0)
	if unit_type == "base":
		return Color(0.2, 0.3, 0.9, 1.0) if team == 0 else Color(0.9, 0.2, 0.2, 1.0)
	return Color(0.8, 0.8, 0.8, 1.0)  # minions/monsters

func _draw() -> void:
	# background
	draw_rect(Rect2(Vector2.ZERO, size), Color(0.08, 0.1, 0.13, 0.9))
	draw_rect(Rect2(Vector2.ZERO, size), Color(0.3, 0.4, 0.5, 0.6), false, 1.0)
	for id in _positions:
		var e: Dictionary = _positions[id]
		var p := _to_minimap(e["pos"] as Vector3)
		var r := 2.0 if e["type"] != "hero" else 3.5
		if e["is_self"]:
			r = 4.5
		draw_circle(p, r, _color_for(e["team"], e["type"]))
		if e["is_self"]:
			draw_arc(p, r + 1.5, 0.0, TAU, 12, Color(1, 1, 1, 1), 1.0)

func _gui_input(event: InputEvent) -> void:
	if event is InputEventMouseButton and event.pressed and event.button_index == MOUSE_BUTTON_LEFT:
		var m := (event as InputEventMouseButton).position
		var nx := m.x / maxf(size.x, 1.0)
		var nz := m.y / maxf(size.y, 1.0)
		var world := Vector3(
			map_bounds.position.x + nx * map_bounds.size.x,
			0.0,
			map_bounds.position.y + nz * map_bounds.size.y)
		icon_selected.emit(world)
