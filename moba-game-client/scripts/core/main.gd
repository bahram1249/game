extends Node3D

var _hero: Node3D
var _ability_system: Node
var _hud: Node
var _content: Node
var _match: MatchController
var _spawner: MinionSpawner
var _map_def := {}

var _lane_paths := {}

var _online := false
var _client: GameClient
var _renderer: SnapshotRenderer
var _my_player_id := ""
var _online_hero_id := ""
var _server_host := "127.0.0.1"
var _server_port := 7777
var _pending_move := Vector2.ZERO
var _last_send := 0.0
var _hero_override := ""
var _profile := false
var _profiler: ProfilerOverlay
var _touch_move := Vector2.ZERO
var _touch_mode := false
var _joy: Control

func _ready() -> void:
	_content = get_node("/root/Content")
	_parse_args()

	if _online:
		_setup_online()
	else:
		_setup_offline()

func _parse_args() -> void:
	for arg in OS.get_cmdline_user_args():
		if arg == "--online":
			_online = true
		elif arg.begins_with("--host="):
			_server_host = arg.trim_prefix("--host=")
		elif arg.begins_with("--port="):
			_server_port = int(arg.trim_prefix("--port="))
		elif arg.begins_with("--hero="):
			_hero_override = arg.trim_prefix("--hero=")
		elif arg == "--profile":
			_profile = true
		elif arg == "--touch":
			_touch_mode = true

func _setup_touch() -> void:
	if not _touch_mode:
		return
	var joy_script: GDScript = load("res://scripts/ui/virtual_joystick.gd")
	var joy: Control = joy_script.new()
	add_child(joy)
	joy.z_index = 10
	joy.moved.connect(func(v: Vector2) -> void:
		_touch_move = v)
	_joy = joy

func _setup_offline() -> void:
	_ability_system = AbilitySystem.new()
	add_child(_ability_system)

	_match = MatchController.new()
	add_child(_match)
	_match.team = 0

	_spawn_world()
	_hero = _spawn_hero()
	_spawn_structures()
	# Re-apply map-driven camera config now that _map_def is parsed (structures phase).
	_configure_camera_from_map()

	_spawner = MinionSpawner.new()
	add_child(_spawner)
	_setup_spawner()

	_hud = load("res://scenes/ui/hud.tscn").instantiate()
	add_child(_hud)
	if _hud.has_method("bind"):
		_hud.bind(_hero, _ability_system, _match)
	_configure_camera_from_map()  # also configure minimap bounds now that HUD exists

	_connect_hero()
	_connect_structures()
	_print_content_summary()
	_setup_profiler()
	_setup_touch()

func _setup_online() -> void:
	print("[NET] connecting to %s:%d" % [_server_host, _server_port])
	_renderer = SnapshotRenderer.new()
	add_child(_renderer)
	_renderer.bind_content(_content)

	_client = GameClient.new()
	add_child(_client)
	_client.auto_join = false
	_client.hero_id = _hero_override if _content.heroes.has(_hero_override) else ""
	_client.connect_to_server(_server_host, _server_port)
	_client.welcome_received.connect(_on_welcome)
	_client.snapshot_received.connect(_on_snapshot)
	_client.connected.connect(func() -> void: print("[NET] connected"))

	_parse_map_data(_get_map_def())
	_spawn_world()

	_hud = load("res://scenes/ui/hud.tscn").instantiate()
	add_child(_hud)
	_setup_profiler()
	_setup_touch()
	_configure_camera_from_map()  # configure camera + minimap bounds from map
	_hud.rank_pressed.connect(func(slot: String) -> void:
		_client.send_rank_up(slot))
	_hud.shop_buy.connect(func(item_id: String) -> void:
		if _client.is_connected:
			_client.send_buy(item_id))
	_hud.shop_sell.connect(func(item_id: String) -> void:
		if _client.is_connected:
			_client.send_sell(item_id))

	if _client.hero_id.is_empty():
		_show_hero_select()

func _show_hero_select() -> void:
	var select: CanvasLayer = load("res://scenes/ui/hero_select.tscn").instantiate()
	add_child(select)
	select.ready_pressed.connect(func(hero_id: String, team: int) -> void:
		_client.send_join(hero_id, team)
		select.queue_free())

func _on_welcome(welcome: Dictionary) -> void:
	_my_player_id = welcome.get("playerId", "")
	_online_hero_id = welcome.get("heroId", "")
	print("[NET] joined as %s hero=%s team=%d" % [_my_player_id, _online_hero_id, welcome.get("team", 0)])

func _on_snapshot(snapshot: Dictionary) -> void:
	if _renderer != null:
		_renderer.apply_snapshot(snapshot)
		# Bind _hero to the player's own hero once it appears in a snapshot.
		if _hero == null:
			_hero = _renderer.my_hero()
	if _hud != null and _hud.has_method("update_from_snapshot"):
		_hud.update_from_snapshot(snapshot, _my_player_id)

func _physics_process(delta: float) -> void:
	if _touch_mode:
		_process_touch_move(delta)
	elif _online and _client != null and _client.is_connected:
		_last_send += delta
		if _last_send >= 1.0 / 20.0:
			_last_send = 0.0
			var input := _effective_move()
			if input != _pending_move:
				_pending_move = input
				_client.send_intent(input, "", Vector3.ZERO, "", "")

func _effective_move() -> Vector2:
	if _touch_mode:
		return _touch_move
	return Input.get_vector("move_left", "move_right", "move_forward", "move_back")

func _process_touch_move(_delta: float) -> void:
	var input := _touch_move
	if input.length() > 1.0:
		input = input.normalized()
	if _online and _client != null and _client.is_connected:
		_last_send += 1.0 / 20.0
		if _last_send >= 1.0 / 20.0 or input != _pending_move:
			_last_send = 0.0
			_pending_move = input
			_client.send_intent(input, "", Vector3.ZERO, "", "")
	elif _hero != null:
		_hero.touch_velocity = input

func _spawn_world() -> void:
	_add_lighting()
	_configure_camera_from_map()

	# Collision plane (authoritative ground for movement) — always present.
	var ground := StaticBody3D.new()
	ground.name = "Ground"
	var col := CollisionShape3D.new()
	var shape := BoxShape3D.new()
	shape.size = Vector3(80, 0.4, 80)
	col.shape = shape
	ground.add_child(col)
	ground.position.y = -0.1
	add_child(ground)

	# Visual map environment: prefer the generated map GLB, fall back to a flat box.
	if not _attach_map_environment():
		var mesh := MeshInstance3D.new()
		var box := BoxMesh.new()
		box.size = Vector3(80, 0.2, 80)
		mesh.mesh = box
		var mat := StandardMaterial3D.new()
		mat.albedo_color = Color(0.28, 0.38, 0.26)
		mat.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
		mesh.material_override = mat
		ground.add_child(mesh)

	_add_lane_marker(Vector3(0, 0.02, 0), Vector3(60, 0.05, 3))
	_add_lane_marker(Vector3(-20, 0.02, 20), Vector3(3, 0.05, 60))
	_add_lane_marker(Vector3(20, 0.02, 20), Vector3(3, 0.05, 60))

func _configure_camera_from_map() -> void:
	## Drive camera bounds + zoom from the map DSL (v2 bounds block), with a
	## sensible 56m fallback so the camera is always constrained.
	var camera := get_node_or_null("Camera")
	if camera == null or not camera.has_method("configure"):
		return
	var cam_bounds := Rect2(-28, -28, 56, 56)
	var zoom_min := 0.6
	var zoom_max := 2.0
	var height := 25.0
	var bounds: Dictionary = _map_def.get("bounds", {})
	if not bounds.is_empty():
		var world: Dictionary = bounds.get("world", {})
		if not world.is_empty():
			cam_bounds = Rect2(
				float(world.get("minX", -28)), float(world.get("minZ", -28)),
				float(world.get("maxX", 28)) - float(world.get("minX", -28)),
				float(world.get("maxZ", 28)) - float(world.get("minZ", -28)))
		var cam: Dictionary = bounds.get("camera", {})
		if not cam.is_empty():
			zoom_min = float(cam.get("minZoom", zoom_min))
			zoom_max = float(cam.get("maxZoom", zoom_max))
			height = float(cam.get("followHeight", height))
	camera.configure(cam_bounds, zoom_min, zoom_max, height)
	if _hud != null and _hud.has_method("configure_minimap"):
		_hud.configure_minimap(cam_bounds)

func _attach_map_environment() -> bool:
	## Load the map. Prefer modular chunks (chunkAssets) if defined; otherwise
	## fall back to the monolithic environment GLB (vector factory output).
	var map_def := _get_map_def()
	var chunks: Dictionary = map_def.get("chunks", {})
	if not chunks.is_empty():
		var loader := preload("res://scripts/core/chunk_loader.gd").new()
		add_child(loader)
		loader.load_map(map_def, self)
		if loader.has_chunks():
			return true
		loader.queue_free()

	var env_path: String = map_def.get("assets", {}).get("environment", "")
	if env_path.is_empty():
		return false
	var full := "res://content/%s" % env_path.trim_prefix("/")
	if not ResourceLoader.exists(full):
		return false
	var scene: PackedScene = load(full)
	if scene == null:
		return false
	var inst := scene.instantiate()
	if inst is not Node3D:
		inst.queue_free()
		return false
	inst.name = "MapEnvironment"
	add_child(inst)
	return true

func _add_lane_marker(pos: Vector3, size: Vector3) -> void:
	var lane := MeshInstance3D.new()
	var box := BoxMesh.new()
	box.size = size
	lane.mesh = box
	var mat := StandardMaterial3D.new()
	mat.albedo_color = Color(0.5, 0.55, 0.4)
	mat.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
	lane.material_override = mat
	lane.position = pos
	add_child(lane)

func _add_lighting() -> void:
	var env := WorldEnvironment.new()
	var environment := Environment.new()
	environment.background_mode = Environment.BG_COLOR
	environment.background_color = Color(0.13, 0.16, 0.2, 1)
	environment.ambient_light_source = Environment.AMBIENT_SOURCE_COLOR
	environment.ambient_light_color = Color(0.7, 0.75, 0.8, 1)
	environment.ambient_light_energy = 1.2
	env.environment = environment
	add_child(env)

	var sun := DirectionalLight3D.new()
	sun.name = "Sun"
	sun.rotation_degrees = Vector3(-55, 30, 0)
	sun.light_color = Color(1, 0.97, 0.9)
	sun.light_energy = 2.0
	add_child(sun)

func _spawn_hero() -> Node3D:
	var hero := Hero.new()
	hero.name = "Hero"
	hero.hero_id = _hero_override if _content.heroes.has(_hero_override) else "hero_fire_mage"
	hero.faction = "blue"
	var spawn_pos := _hero_spawn_for_team(0)
	hero.position = Vector3(spawn_pos.x, 0, spawn_pos.y)
	var hero_def: Dictionary = _content.heroes.get(hero.hero_id, {})
	var model_path: String = hero_def.get("assets", {}).get("model", "")
	ModelLoader.attach_model(hero, model_path, Color(0.9, 0.4, 0.2), Vector3(1.6, 1.8, 1.6), 0.9)
	_add_collision(hero)
	add_child(hero)
	return hero

## Per-map hero spawn (map.heroSpawnPoints -> gameplay.spawnPoints -> classic corner).
func _hero_spawn_for_team(team: int) -> Vector2:
	var map_def := _get_map_def()
	if not map_def.is_empty():
		var overrides: Dictionary = map_def.get("heroSpawnPoints", {})
		var key := str(team)
		if overrides.has(key):
			var parts := String(overrides[key]).split(",")
			if parts.size() == 2:
				return Vector2(float(parts[0]), float(parts[1]))
		var gameplay: Dictionary = map_def.get("gameplay", {})
		for spawn_str in gameplay.get("spawnPoints", []):
			var parts := String(spawn_str).split(":")
			if parts.size() == 2:
				var is_blue: bool = parts[0].contains("blue")
				if (team == 0) == is_blue:
					var xy := parts[1].split(",")
					if xy.size() == 2:
						return Vector2(float(xy[0]), float(xy[1]))
	return Vector2(-22, -22) if team == 0 else Vector2(22, 22)

func _spawn_structures() -> void:
	var map_def := _get_map_def()
	_parse_map_data(map_def)
	_spawn_towers()
	_spawn_bases()

func _get_map_def() -> Dictionary:
	if _content == null:
		return {}
	if _content.maps.is_empty():
		return {}
	for id in _content.maps:
		return _content.maps[id]
	return {}

func _parse_map_data(map_def: Dictionary) -> void:
	_map_def = map_def
	var gameplay: Dictionary = map_def.get("gameplay", {})
	for lane_path_str in gameplay.get("lanePaths", []):
		var parts := String(lane_path_str).split(":")
		if parts.size() != 2:
			continue
		var lane_name := parts[0]
		var coords := parts[1].split("|")
		var path: Array[Vector3] = []
		for coord in coords:
			var xy := coord.split(",")
			if xy.size() == 2:
				path.append(Vector3(float(xy[0]), 0.0, float(xy[1])))
		_lane_paths[lane_name] = path

func _spawn_towers() -> void:
	var gameplay: Dictionary = _map_def.get("gameplay", {})
	for socket_str in gameplay.get("towerSockets", []):
		var parts := String(socket_str).split(":")
		if parts.size() != 2:
			continue
		var socket_name := parts[0]
		var xy := parts[1].split(",")
		if xy.size() != 2:
			continue
		var pos := Vector3(float(xy[0]), 0.0, float(xy[1]))
		var faction := "blue" if socket_name.ends_with("_blue") else "red"
		var tower_type := "base"
		if socket_name.contains("inner"):
			tower_type = "inner"
		elif socket_name.contains("outer"):
			tower_type = "outer"
		_spawn_tower(socket_name, tower_type, faction, pos)

func _spawn_tower(socket_name: String, tower_type: String, faction: String, pos: Vector3) -> void:
	var tower := Tower.new()
	tower.name = "Tower_%s" % socket_name
	tower.tower_id = _tower_id_for_type(tower_type)
	tower.faction = faction
	tower.socket_name = socket_name
	tower.position = pos
	var tower_def: Dictionary = _content.towers.get(tower.tower_id, {})
	var model_path: String = tower_def.get("assets", {}).get("model", "")
	ModelLoader.attach_model(tower, model_path, Color(0.6, 0.5, 0.35) if faction == "blue" else Color(0.5, 0.3, 0.3), Vector3(2.0, 4.0, 2.0), 2.0)
	add_child(tower)

func _tower_id_for_type(tower_type: String) -> String:
	match tower_type:
		"inner": return "tower_inner_v1"
		"base": return "tower_base_v1"
		_: return "tower_outer_v1"

func _spawn_bases() -> void:
	var gameplay: Dictionary = _map_def.get("gameplay", {})
	for spawn_str in gameplay.get("spawnPoints", []):
		var parts := String(spawn_str).split(":")
		if parts.size() != 2:
			continue
		var name := parts[0]
		var xy := parts[1].split(",")
		if xy.size() != 2:
			continue
		var pos := Vector3(float(xy[0]), 0.0, float(xy[1]))
		var faction := "blue" if name.contains("blue") else "red"
		var base := Base.new()
		base.name = "Base_%s" % faction
		base.faction = faction
		base.team = 0 if faction == "blue" else 1
		base.position = pos
		_add_box(base, Vector3(4.0, 5.0, 4.0), Color(0.3, 0.4, 0.7) if faction == "blue" else Color(0.7, 0.3, 0.3))
		add_child(base)

func _setup_spawner() -> void:
	if _content == null or _content.waves.is_empty():
		return
	for id in _content.waves:
		_spawner.setup_from_wave(_content.waves[id], _lane_paths)
		return

func _connect_hero() -> void:
	_spawner.minion_spawned.connect(func(minion: Minion) -> void:
		minion.minion_died.connect(func(_m: Minion, gold: float, xp: float) -> void:
			_match.grant_gold(gold)
			_match.grant_xp(xp)))
	_match.inventory_changed.connect(func(_items: Array) -> void:
		_reapply_item_stats())

func _reapply_item_stats() -> void:
	if _hero == null or not _hero.has_method("reset_to_base_stats"):
		return
	_hero.reset_to_base_stats()
	for item_id in _match.inventory:
		_hero.apply_item_stats(_match.item_stats(item_id))

func _connect_structures() -> void:
	for node in get_tree().get_nodes_in_group("bases"):
		var base := node as Base
		if base != null:
			base.base_destroyed.connect(func(destroyed: Base) -> void:
				_match.declare_victory(1 - destroyed.team))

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

func _add_box(node: Node3D, size: Vector3, color: Color) -> void:
	var mesh := MeshInstance3D.new()
	var box := BoxMesh.new()
	box.size = size
	mesh.mesh = box
	var mat := StandardMaterial3D.new()
	mat.albedo_color = color
	mesh.material_override = mat
	mesh.position.y = size.y * 0.5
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
	if event is InputEventMouseButton and event.pressed and event.button_index == MOUSE_BUTTON_LEFT:
		_handle_click(event.position)
	if event is InputEventKey and event.pressed and not event.echo:
		if event.keycode == KEY_B:
			if _online:
				if _client != null:
					_client.send_intent(Vector2.ZERO, "", Vector3.ZERO, "", "item_warblade")
			else:
				_match.toggle_shop()
		var slot: String = _key_to_slot(event.keycode)
		if slot != "":
			if _online:
				var target_pos := Vector3.ZERO
				var current_move := _effective_move()
				if _hero != null:
					target_pos = _hero.global_position + (-_hero.global_transform.basis.z * 8.0)
					if _hero.has_method("play_ability_animation"):
						_hero.play_ability_animation(slot)
				# Send cast WITH the current move so a held key isn't dropped.
				_client.send_intent(current_move, slot, target_pos, "", "")
			elif _hero != null and _ability_system != null:
				var target_pos := _hero.global_position + (-_hero.global_transform.basis.z * 8.0)
				_ability_system.cast(_hero, slot, target_pos, null)

func _handle_click(screen_pos: Vector2) -> void:
	var camera := get_viewport().get_camera_3d()
	if camera == null:
		return
	var from := camera.project_ray_origin(screen_pos)
	var dir := camera.project_ray_normal(screen_pos)
	var hit := _raycast_units(from, dir)
	if hit != null:
		if _online:
			if _client != null:
				# Online: target attack via intent (server entity id from node name).
				var entity_id := _entity_id_from_node(hit)
				if not entity_id.is_empty():
					_client.send_intent(Vector2.ZERO, "", Vector3.ZERO, entity_id)
			return
		if _hero != null:
			_hero.set_target(hit)
	else:
		var ground_hit: Variant = _raycast_ground(from, dir)
		if ground_hit != null:
			if _online:
				# Online: move toward the clicked point (direction intent).
				if _hero != null and _client != null:
					var to_click := Vector3(ground_hit) - _hero.global_position
					to_click.y = 0.0
					if to_click.length() > 0.5:
						var d := to_click.normalized()
						_client.send_intent(Vector2(d.x, d.z), "", Vector3.ZERO, "", "")
				return
			if _hero != null:
				_hero.target = null
				_hero.global_position = ground_hit

func _entity_id_from_node(node: Node) -> String:
	## Snapshot renderer names nodes "Hero_<id>", "Minion_<id>", "Tower_<id>".
	if node == null:
		return ""
	var name: String = node.name
	var idx := name.find("_")
	if idx == -1:
		return ""
	return name.substr(idx + 1)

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

func _key_to_slot(keycode: Key) -> String:
	match keycode:
		KEY_Q: return "q"
		KEY_W: return "w"
		KEY_E: return "e"
		KEY_R: return "r"
	return ""

func _print_content_summary() -> void:
	print("Content loaded: heroes=%d abilities=%d items=%d minions=%d towers=%d maps=%d waves=%d styles=%d" % [
		_content.heroes.size(), _content.abilities.size(), _content.items.size(),
		_content.minions.size(), _content.towers.size(), _content.maps.size(),
		_content.waves.size(), _content.styles.size(),
	])

func _setup_profiler() -> void:
	if not _profile:
		return
	_profiler = ProfilerOverlay.new()
	add_child(_profiler)
	if _online and _client != null:
		_profiler.set_client(_client)
