extends Node
class_name AbilitySystem

signal ability_cast(caster: Node3D, ability_id: String, cooldown: float)
signal cooldown_ready(hero: Node3D, slot: String)

const TARGETING_GROUND := "ground"
const TARGETING_UNIT := "unit"
const TARGETING_SELF := "self"
const TARGETING_LINE := "line"
const TARGETING_PROJECTILE := "projectile"

const PROJECTILE_SPEED := 18.0

var _cooldowns := {}
var _content: Node

func _ready() -> void:
	_content = get_node("/root/Content")

func cooldown_remaining(hero: Node3D, slot: String) -> float:
	var key := _key(hero, slot)
	return _cooldowns.get(key, 0.0)

func is_ready(hero: Node3D, slot: String) -> bool:
	return cooldown_remaining(hero, slot) <= 0.0

func cast(hero: Node3D, slot: String, target_pos: Vector3, target_unit: Node3D = null) -> bool:
	var ability := _get_ability(hero, slot)
	if ability.is_empty():
		return false
	if not is_ready(hero, slot):
		return false

	var cost: Dictionary = ability.get("cost", {})
	if hero.has_method("spend_mana"):
		if not hero.spend_mana(float(cost.get("amount", 0.0))):
			return false

	var cooldown := float(ability.get("cooldown", 0.0))
	_set_cooldown(hero, slot, cooldown)
	ability_cast.emit(hero, ability.get("id", ""), cooldown)

	if hero.has_method("play_ability_animation"):
		hero.play_ability_animation(slot)

	_execute(hero, ability, target_pos, target_unit)
	return true

func _get_ability(hero: Node3D, slot: String) -> Dictionary:
	if not hero.has_method("get_ability_definition"):
		return {}
	return hero.get_ability_definition(slot)

func _execute(hero: Node3D, ability: Dictionary, target_pos: Vector3, target_unit: Node3D) -> void:
	var targeting: String = ability.get("targeting", TARGETING_SELF)
	var radius := float(ability.get("radius", 0.0))
	var origin := hero.global_position

	match targeting:
		TARGETING_UNIT:
			if target_unit != null:
				_apply_effects(hero, ability, target_unit.global_position, radius, target_unit)
		TARGETING_SELF:
			_apply_effects(hero, ability, origin, radius, null)
		TARGETING_LINE:
			_spawn_projectile(hero, ability, origin, target_pos, false)
		TARGETING_PROJECTILE:
			_spawn_projectile(hero, ability, origin, target_pos, true)
		_:
			_apply_effects(hero, ability, target_pos, radius, null)

func _spawn_projectile(hero: Node3D, ability: Dictionary, origin: Vector3, target_pos: Vector3, explode_on_impact: bool) -> void:
	var projectile := Area3D.new()
	projectile.name = "Projectile_%s" % ability.get("id", "ability")
	projectile.position = origin
	var parent := get_tree().current_scene if get_tree().current_scene != null else get_tree().root
	parent.add_child(projectile)

	var mesh := MeshInstance3D.new()
	var sphere := SphereMesh.new()
	sphere.radius = 0.25
	sphere.height = 0.5
	mesh.mesh = sphere
	projectile.add_child(mesh)

	var col := CollisionShape3D.new()
	var shape := SphereShape3D.new()
	shape.radius = 0.3
	col.shape = shape
	projectile.add_child(col)

	var speed := PROJECTILE_SPEED
	var dir := (target_pos - origin)
	dir.y = 0.0
	var distance := dir.length()
	if distance < 0.001:
		dir = -hero.global_transform.basis.z
		distance = 10.0
	dir = dir.normalized()

	var lifetime := distance / speed
	var script := GDScript.new()
	script.source_code = _projectile_script()
	projectile.set_script(script)
	projectile.set("dir", dir)
	projectile.set("speed", speed)
	projectile.set("lifetime", lifetime)
	projectile.set("ability", ability)
	projectile.set("caster", hero)
	projectile.set("explode_on_impact", explode_on_impact)
	projectile.set("ability_system", self)

	var lifetime_tween := create_tween()
	lifetime_tween.tween_callback(projectile.free).set_delay(lifetime)

func _apply_effects(hero: Node3D, ability: Dictionary, center: Vector3, radius: float, direct_target: Node3D) -> void:
	var effects: Array = ability.get("effects", [])
	var targets := _units_in_radius(center, radius)
	if direct_target != null and not targets.has(direct_target):
		targets.append(direct_target)

	for target in targets:
		if target == hero or target.is_dead:
			continue
		for effect in effects:
			_apply_effect(hero, target, ability, effect)

func _apply_effect(hero: Node3D, target: Node3D, ability: Dictionary, effect: Dictionary) -> void:
	var etype: String = effect.get("type", "damage")
	var base := float(effect.get("base", 0.0))
	var scaling := float(effect.get("scaling", 0.0))
	var scale_stat := 0.0
	if "attack" in hero:
		scale_stat = float(hero.attack)
	var duration := float(effect.get("duration", 0.0))

	match etype:
		"damage":
			var damage_type: String = effect.get("damageType", "magic")
			var amount := base + scaling * scale_stat
			target.take_damage(amount, damage_type)
		"slow":
			if target.has_method("apply_status"):
				target.apply_status("slow", base, duration)
		"root":
			if target.has_method("apply_status"):
				target.apply_status("root", 0.0, duration)
		"stun":
			if target.has_method("apply_status"):
				target.apply_status("stun", 0.0, duration)
		"burn":
			if target.has_method("apply_status"):
				target.apply_status("burn", base, duration)

func _units_in_radius(center: Vector3, radius: float) -> Array:
	var result := []
	var radius_sq := radius * radius
	for node in get_tree().get_nodes_in_group("units"):
		var n := node as Node3D
		if n != null and n.global_position.distance_squared_to(center) <= radius_sq:
			result.append(n)
	return result

func _key(hero: Node3D, slot: String) -> String:
	return "%d:%s" % [hero.get_instance_id(), slot]

func _set_cooldown(hero: Node3D, slot: String, cooldown: float) -> void:
	var key := _key(hero, slot)
	if cooldown > 0.0:
		_cooldowns[key] = cooldown
		var tw := create_tween()
		tw.tween_method(func(t: float) -> void: _cooldowns[key] = cooldown * (1.0 - t), 0.0, 1.0, cooldown)
		tw.tween_callback(func() -> void:
			_cooldowns[key] = 0.0
			cooldown_ready.emit(hero, slot))

func _projectile_script() -> String:
	return """
extends Area3D

var dir := Vector3.FORWARD
var speed := 18.0
var lifetime := 1.0
var ability := {}
var caster: Node3D
var explode_on_impact := false
var ability_system: Node
var _hit := false

func _physics_process(delta: float) -> void:
	position += dir * speed * delta
	if not explode_on_impact and lifetime >= 0.0:
		lifetime -= delta
		if lifetime <= 0.0:
			_finish(position)
			return
	var bodies := get_overlapping_bodies()
	for b in bodies:
		if b != caster and b.is_in_group("units"):
			_finish(position)
			return

func _finish(impact_pos: Vector3) -> void:
	if _hit:
		return
	_hit = true
	var radius := float(ability.get("radius", 1.5))
	if ability_system != null:
		ability_system._apply_effects(caster, ability, impact_pos, radius, null)
	queue_free()
"""
