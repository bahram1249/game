extends SceneTree

var failures := 0
var _victory_team := -1

func _init() -> void:
	pass

func _initialize() -> void:
	print("=== MOBA combat smoke test ===")
	call_deferred("_run")

func _run() -> void:
	_test_dummy_damage()
	_test_hero_abilities()
	_test_all_heroes()
	_test_cooldown()
	_test_projectile()
	_test_respawn()
	_test_minion_stats()
	_test_minion_damage_and_reward()
	_test_tower_stats_and_damage()
	_test_economy()
	_test_shop()
	_test_victory()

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

func _make_minion(minion_id: String, faction: String) -> Minion:
	var minion := Minion.new()
	minion.minion_id = minion_id
	minion.faction = faction
	root.add_child(minion)
	return minion

func _make_tower(faction: String) -> Tower:
	var tower := Tower.new()
	tower.tower_id = "tower_outer_v1"
	tower.faction = faction
	root.add_child(tower)
	return tower

func _make_match() -> MatchController:
	var match := MatchController.new()
	root.add_child(match)
	return match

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

func _test_all_heroes() -> void:
	print("-- all heroes load from content --")
	var content := get_root().get_node_or_null("Content")
	_check(content != null, "Content autoload present")
	if content == null:
		return
	var hero_ids: Array = content.heroes.keys()
	_check(hero_ids.size() == 5, "exactly 5 heroes defined")
	for hero_id in hero_ids:
		var hd: Dictionary = content.heroes[hero_id]
		var abilities: Array = hd.get("abilities", [])
		if abilities.size() != 4:
			_check(false, "%s has exactly 4 abilities" % hero_id)
		else:
			var all_resolve := true
			for ability_id in abilities:
				if not content.abilities.has(ability_id):
					all_resolve = false
			_check(all_resolve, "%s ability references resolve" % hero_id)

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

func _test_minion_stats() -> void:
	print("-- minion stats from DSL --")
	var melee := _make_minion("minion_melee_v1", "blue")
	_check(melee.max_health > 0.0, "melee minion has health from DSL")
	_check(melee.gold_reward > 0.0, "melee minion has gold reward")
	var ranged := _make_minion("minion_ranged_v1", "blue")
	_check(ranged.attack_range > melee.attack_range, "ranged minion has longer range than melee")
	var siege := _make_minion("minion_siege_v1", "blue")
	_check(siege.max_health > melee.max_health, "siege minion tankier than melee")
	root.remove_child(melee)
	root.remove_child(ranged)
	root.remove_child(siege)
	melee.queue_free()
	ranged.queue_free()
	siege.queue_free()

func _test_minion_damage_and_reward() -> void:
	print("-- minion damage + reward --")
	var minion := _make_minion("minion_melee_v1", "blue")
	var dummy := _make_dummy()
	dummy.faction = "red"
	dummy.position = minion.global_position + Vector3(1, 0, 0)
	minion.lane_path = [minion.global_position, dummy.global_position]

	var before := dummy.health
	minion._acquire_target()
	minion._current_target = dummy
	minion._attack()
	_check(dummy.health < before, "minion attacks enemy in range")

	var base_health := minion.max_health
	var base_attack := minion.attack
	minion.apply_wave_scaling(3, 25.0, 3.0)
	_check(is_equal_approx(minion.max_health, base_health + 75.0), "wave scaling adds health per wave")
	_check(is_equal_approx(minion.attack, base_attack + 9.0), "wave scaling adds attack per wave")

	var rewards: Dictionary = {}
	minion.minion_died.connect(func(_m: Minion, g: float, x: float) -> void:
		rewards["gold"] = g
		rewards["xp"] = x)
	minion.take_damage(999999.0, "true")
	_check(is_dead_soon(minion), "minion dies")
	_check(rewards.get("gold", 0.0) > 0.0, "minion death emits gold reward")
	root.remove_child(minion)
	root.remove_child(dummy)
	minion.queue_free()
	dummy.queue_free()

func is_dead_soon(minion: Minion) -> bool:
	return minion.is_dead

func _test_tower_stats_and_damage() -> void:
	print("-- tower stats + damage --")
	var tower := _make_tower("blue")
	_check(tower.max_health > 0.0, "tower has health from DSL")
	_check(tower.attack > 0.0, "tower has attack from DSL")
	var enemy := _make_minion("minion_melee_v1", "red")
	enemy.position = tower.global_position + Vector3(2, 0, 0)
	var before := enemy.health
	tower._current_target = enemy
	tower._attack()
	_check(enemy.health < before, "tower damages enemy minion")
	root.remove_child(tower)
	root.remove_child(enemy)
	tower.queue_free()
	enemy.queue_free()

func _test_economy() -> void:
	print("-- economy --")
	var mc := _make_match()
	mc.grant_gold(100.0)
	mc.grant_gold(50.0)
	_check(mc.gold == 150, "gold accumulates")
	mc.grant_xp(100.0)
	_check(mc.level > 1, "level up from XP")
	_check(mc.level == 2, "level 2 after 100 XP")
	root.remove_child(mc)
	mc.queue_free()

func _test_shop() -> void:
	print("-- shop --")
	var mc := _make_match()
	mc.grant_gold(5000.0)
	var bought := mc.buy_item("item_warblade")
	_check(bought, "can buy item with enough gold")
	_check(mc.gold == 5000 - 1300, "gold deducted on purchase")
	_check(mc.inventory.has("item_warblade"), "item added to inventory")
	var second := mc.buy_item("item_aegis")
	_check(second, "can buy second item")
	_check(not mc.can_afford("item_ember_staff"), "cannot afford item above remaining gold")
	var refund := mc.sell_item("item_warblade")
	_check(refund, "sell succeeds")
	_check(mc.gold == (5000 - 1300 - 1800 + 910), "selling refunds sell price")
	_check(not mc.inventory.has("item_warblade"), "sold item removed from inventory")
	root.remove_child(mc)
	mc.queue_free()

func _test_victory() -> void:
	print("-- victory --")
	var mc := _make_match()
	mc.victory.connect(func(_team: int) -> void: _victory_team = _team)
	mc.declare_victory(1)
	_check(_victory_team == 1, "victory signal fires with winning team")
	_check(mc.is_over, "match marked over")
	mc.declare_victory(0)
	_check(_victory_team == 1, "second victory ignored once over")
	root.remove_child(mc)
	mc.queue_free()
