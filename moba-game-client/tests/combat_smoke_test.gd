extends SceneTree

var failures := 0

func _init() -> void:
	pass

func _initialize() -> void:
	print("=== MOBA combat smoke test ===")
	call_deferred("_run")

func _run() -> void:
	_test_dummy_damage()
	_test_hero_abilities()
	_test_cooldown()
	_test_projectile()
	_test_respawn()

	if failures == 0:
		print("ALL TESTS PASSED")
		quit(0)
	else:
		print("%d TEST(S) FAILED" % failures)
		quit(1)

func _check(cond: bool, label: String) -> void:
	if cond:
		print("  PASS: %s" % label)
	else:
		failures += 1
		print("  FAIL: %s" % label)

func _make_dummy() -> Dummy:
	var dummy := Dummy.new()
	root.add_child(dummy)
	return dummy

func _make_hero() -> Hero:
	var hero := Hero.new()
	hero.hero_id = "hero_fire_mage"
	root.add_child(hero)
	return hero

func _test_dummy_damage() -> void:
	print("-- damage --")
	var dummy := _make_dummy()
	var before := dummy.health
	var dealt: float = dummy.take_damage(100.0, "physical")
	_check(dealt > 0.0 and dummy.health < before, "dummy takes physical damage")
	_check(dummy.health == maxf(before - dealt, 0.0), "health reduced by dealt amount")
	root.remove_child(dummy)
	dummy.queue_free()

func _test_hero_abilities() -> void:
	print("-- hero stats/abilities from content --")
	var hero := _make_hero()
	_check(hero.max_health > 0.0, "hero has max health from DSL")
	_check(hero.abilities.size() == 4, "hero has exactly 4 abilities")
	var def: Dictionary = hero.get_ability_definition("q")
	_check(not def.is_empty(), "Q ability definition loaded")
	_check(def.get("cooldown", 0.0) > 0.0, "Q has cooldown")
	root.remove_child(hero)
	hero.queue_free()

func _test_cooldown() -> void:
	print("-- cooldown --")
	var hero := _make_hero()
	var sys := AbilitySystem.new()
	root.add_child(sys)
	var dummy := _make_dummy()
	dummy.position = hero.global_position + Vector3(3, 0, 0)

	var cast := sys.cast(hero, "q", dummy.global_position, dummy)
	_check(cast, "Q cast succeeds")
	_check(not sys.is_ready(hero, "q"), "Q on cooldown after cast")
	var second := sys.cast(hero, "q", dummy.global_position, dummy)
	_check(not second, "second cast blocked while on cooldown")
	root.remove_child(hero)
	root.remove_child(sys)
	root.remove_child(dummy)
	hero.queue_free()
	sys.queue_free()
	dummy.queue_free()

func _test_projectile() -> void:
	print("-- projectile --")
	var hero := _make_hero()
	var sys := AbilitySystem.new()
	root.add_child(sys)
	var dummy := _make_dummy()
	dummy.position = hero.global_position + Vector3(8, 0, 0)

	var def: Dictionary = hero.get_ability_definition("w")
	var cast := sys.cast(hero, "w", dummy.global_position, dummy)
	_check(cast, "line ability casts (spawns projectile)")
	_check(root.get_node_or_null("Projectile_ability_fire_wall") != null, "projectile spawned")
	root.remove_child(hero)
	root.remove_child(sys)
	root.remove_child(dummy)
	hero.queue_free()
	sys.queue_free()
	dummy.queue_free()

func _test_respawn() -> void:
	print("-- respawn --")
	var dummy := _make_dummy()
	dummy.take_damage(999999.0, "true")
	_check(dummy.is_dead, "dummy dies at 0 health")
	_check(dummy.health <= 0.0, "dummy health reaches 0")
	dummy.respawn()
	_check(not dummy.is_dead and dummy.health == dummy.max_health, "dummy respawns to full health")
	root.remove_child(dummy)
	dummy.queue_free()
