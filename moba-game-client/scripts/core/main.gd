extends Node3D

var _hero: Node3D
var _ability_system: Node
var _hud: Node
var _content: Node

func _ready() -> void:
	_content = get_node("/root/Content")
	_ability_system = AbilitySystem.new()
	add_child(_ability_system)

	_spawn_world()

	_hero = _spawn_hero()
	_spawn_dummy()

	_hud = load("res://scenes/ui/hud.tscn").instantiate()
	add_child(_hud)
	if _hud.has_method("bind"):
		_hud.bind(_hero, _ability_system)

	if _content != null:
		_print_content_summary()

func _spawn_world() -> void:
	var ground := StaticBody3D.new()
	ground.name = "Ground"
	var mesh := MeshInstance3D.new()
	var box := BoxMesh.new()
	box.size = Vector3(80, 0.2, 80)
	mesh.mesh = box
	var mat := StandardMaterial3D.new()
	mat.albedo_color = Color(0.22, 0.3, 0.2)
	mesh.material_override = mat
	ground.add_child(mesh)

	var col := CollisionShape3D.new()
	var shape := BoxShape3D.new()
	shape.size = Vector3(80, 0.4, 80)
	col.shape = shape
	ground.add_child(col)
	ground.position.y = -0.1
	add_child(ground)

	_add_lane_marker(Vector3(0, 0.02, 0), Vector3(60, 0.05, 3))
	_add_lane_marker(Vector3(-20, 0.02, 20), Vector3(3, 0.05, 60))
	_add_lane_marker(Vector3(20, 0.02, 20), Vector3(3, 0.05, 60))

func _add_lane_marker(pos: Vector3, size: Vector3) -> void:
	var lane := MeshInstance3D.new()
	var box := BoxMesh.new()
	box.size = size
	lane.mesh = box
	var mat := StandardMaterial3D.new()
	mat.albedo_color = Color(0.45, 0.5, 0.35)
	lane.material_override = mat
	lane.position = pos
	add_child(lane)

func _spawn_hero() -> Node3D:
	var hero := Hero.new()
	hero.name = "Hero"
	hero.hero_id = "hero_fire_mage"
	hero.faction = "blue"
	hero.position = Vector3(-20, 0, -20)
	_add_capsule(hero, Color(0.9, 0.4, 0.2))
	_add_collision(hero)
	add_child(hero)
	return hero

func _spawn_dummy() -> void:
	var dummy := Dummy.new()
	dummy.name = "Dummy"
	dummy.position = Vector3(15, 0, 15)
	dummy.faction = "red"
	_add_capsule(dummy, Color(0.6, 0.6, 0.65))
	_add_collision(dummy)
	add_child(dummy)

func _add_capsule(node: Node3D, color: Color) -> void:
	var mesh := MeshInstance3D.new()
	var capsule := CapsuleMesh.new()
	capsule.radius = 0.4
	capsule.height = 1.8
	mesh.mesh = capsule
	var mat := StandardMaterial3D.new()
	mat.albedo_color = color
	mesh.material_override = mat
	mesh.position.y = 0.9
	node.add_child(mesh)

func _add_collision(node: Node3D) -> void:
	var col := CollisionShape3D.new()
	var shape := CapsuleShape3D.new()
	shape.radius = 0.4
	shape.height = 1.8
	col.shape = shape
	col.position.y = 0.9
	node.add_child(col)

func _unhandled_input(event: InputEvent) -> void:
	if _hero == null:
		return
	if event is InputEventMouseButton and event.pressed and event.button_index == MOUSE_BUTTON_LEFT:
		_handle_click(event.position)

func _handle_click(screen_pos: Vector2) -> void:
	var camera := get_viewport().get_camera_3d()
	if camera == null:
		return
	var from := camera.project_ray_origin(screen_pos)
	var dir := camera.project_ray_normal(screen_pos)
	var hit := _raycast_units(from, dir)
	if hit != null:
		_hero.set_target(hit)
	else:
		var ground_hit: Variant = _raycast_ground(from, dir)
		if ground_hit != null:
			_hero.target = null
			_hero.global_position = ground_hit

func _raycast_units(from: Vector3, dir: Vector3) -> Node3D:
	var query := PhysicsRayQueryParameters3D.create(from, from + dir * 1000.0)
	query.collide_with_areas = false
	query.collide_with_bodies = true
	query.exclude = [_hero]
	var result := get_world_3d().direct_space_state.intersect_ray(query)
	if result.is_empty():
		return null
	var collider: Variant = result.get("collider")
	if collider is Node3D and collider.is_in_group("units") and collider != _hero:
		return collider
	return null

func _raycast_ground(from: Vector3, dir: Vector3) -> Variant:
	var plane := Plane(Vector3.UP, 0.0)
	return plane.intersects_ray(from, dir)

func _unhandled_key_input(event: InputEvent) -> void:
	if event is InputEventKey and event.pressed and not event.echo:
		var slot: String = _key_to_slot(event.keycode)
		if slot != "" and _hero != null:
			var target_pos := _hero.global_position + (-_hero.global_transform.basis.z * 8.0)
			_ability_system.cast(_hero, slot, target_pos, null)

func _key_to_slot(keycode: Key) -> String:
	match keycode:
		KEY_Q: return "q"
		KEY_W: return "w"
		KEY_E: return "e"
		KEY_R: return "r"
	return ""

func _print_content_summary() -> void:
	print("Content loaded: heroes=%d abilities=%d items=%d minions=%d towers=%d maps=%d styles=%d" % [
		_content.heroes.size(), _content.abilities.size(), _content.items.size(),
		_content.minions.size(), _content.towers.size(), _content.maps.size(), _content.styles.size(),
	])
