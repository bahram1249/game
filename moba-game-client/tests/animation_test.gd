extends SceneTree
## Verifies the runtime animation controller drives generated GLBs:
## - finds the AnimationPlayer with semantic animations
## - plays walk/idle based on velocity
## - rotates the model toward movement direction
## - triggers basic_attack / hit / death / ability animations

var failures := 0

func _initialize() -> void:
	print("=== animation controller test ===")
	call_deferred("_run")

func _run() -> void:
	var model := load("res://content/assets/heroes/fire_mage/model.glb")
	_check(model != null, "generated hero GLB loads")

	var hero := Hero.new()
	hero.hero_id = "hero_fire_mage"
	root.add_child(hero)
	await process_frame

	var model_inst = load("res://content/assets/heroes/fire_mage/model.glb").instantiate()
	hero.add_child(model_inst)
	await process_frame

	hero._setup_animation()
	_check(hero._animation != null, "hero has animation controller")
	if hero._animation == null:
		_finish()
		return

	var anim := hero._animation
	_check(anim.has_animation("idle"), "has idle animation")
	_check(anim.has_animation("walk"), "has walk animation")
	_check(anim.has_animation("run"), "has run animation")
	_check(anim.has_animation("basic_attack"), "has basic_attack animation")
	_check(anim.has_animation("death"), "has death animation")
	_check(anim.has_animation("q") and anim.has_animation("w") and anim.has_animation("e") and anim.has_animation("r"), "has q/w/e/r animations")

	# walk on velocity
	anim.update(Vector3(3.0, 0, 0), 0.016)
	_check(anim._current_state == "walk", "walk plays when moving (got %s)" % anim._current_state)

	# idle when stopped
	anim.update(Vector3.ZERO, 0.016)
	_check(anim._current_state == "idle", "idle when stopped (got %s)" % anim._current_state)

	# run at high speed
	anim.update(Vector3(6.0, 0, 0), 0.016)
	_check(anim._current_state == "run", "run at high speed (got %s)" % anim._current_state)

	# facing rotation
	var before := hero.rotation.y
	anim.update(Vector3(0, 0, 1.0), 0.016)
	var after := hero.rotation.y
	_check(absf(after - before) > 0.01, "model rotates toward movement (%.3f -> %.3f)" % [before, after])

	# one-shot triggers
	anim.play_basic_attack()
	_check(anim._current_state == "basic_attack", "basic_attack plays (got %s)" % anim._current_state)
	anim.play_hit()
	_check(anim._current_state == "hit", "hit plays (got %s)" % anim._current_state)
	anim.play_ability("q")
	_check(anim._current_state == "q", "q plays (got %s)" % anim._current_state)
	anim.play_death()
	_check(anim._current_state == "death", "death plays (got %s)" % anim._current_state)

	# hero.death triggers death animation through take_damage
	var other := Hero.new()
	other.hero_id = "hero_fire_mage"
	root.add_child(other)
	await process_frame
	var other_model = load("res://content/assets/heroes/fire_mage/model.glb").instantiate()
	other.add_child(other_model)
	await process_frame
	other._setup_animation()
	other.take_damage(9999.0, "true")
	_check(other._animation._current_state == "death", "take_damage triggers death (got %s)" % other._animation._current_state)

	_finish()

func _check(cond: bool, label: String) -> void:
	if cond:
		print("  PASS: %s" % label)
	else:
		failures += 1
		print("  FAIL: %s" % label)

func _finish() -> void:
	if failures == 0:
		print("ALL ANIMATION TESTS PASSED")
		quit(0)
	else:
		print("%d ANIMATION TEST(S) FAILED" % failures)
		quit(1)
