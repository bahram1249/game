extends CharacterBody3D
class_name Unit

signal health_changed(current: float, max: float)
signal mana_changed(current: float, max: float)
signal died(unit: Unit)
signal respawned(unit: Unit)

const DAMAGE_TYPE_PHYSICAL := "physical"
const DAMAGE_TYPE_MAGIC := "magic"
const DAMAGE_TYPE_TRUE := "true"

var unit_id := ""
var display_name := "Unit"
var faction := "neutral"
var team := 0
var stats := {}
var max_health := 1.0
var health := 1.0
var max_mana := 0.0
var mana := 0.0
var attack := 1.0
var armor := 0.0
var magic_resist := 0.0
var move_speed := 4.0
var attack_range := 2.0
var attack_interval := 1.0
var is_dead := false
var statuses := {}

var _attack_timer := 0.0

func _ready() -> void:
	add_to_group("units")

func _process(delta: float) -> void:
	_tick_statuses(delta)

func _tick_statuses(delta: float) -> void:
	if statuses.is_empty():
		return
	var expired := []
	for name in statuses:
		var status: Dictionary = statuses[name]
		status["timeLeft"] = maxf(status.get("timeLeft", 0.0) - delta, 0.0)
		if status.get("timeLeft", 0.0) <= 0.0:
			expired.append(name)
	for name in expired:
		statuses.erase(name)

func apply_status(name: String, amount: float, duration: float) -> void:
	if duration <= 0.0:
		return
	var existing: Dictionary = statuses.get(name, {})
	existing["amount"] = amount
	existing["timeLeft"] = duration
	statuses[name] = existing

func is_stunned() -> bool:
	return statuses.has("stun")

func get_move_speed_multiplier() -> float:
	var mult := 1.0
	for name in statuses:
		var status: Dictionary = statuses[name]
		if name == "slow":
			mult -= clampf(status.get("amount", 0.0), 0.0, 1.0)
		elif name == "root":
			mult = 0.0
	return maxf(mult, 0.0)

func setup_from_stats(data: Dictionary) -> void:
	unit_id = data.get("id", "")
	display_name = data.get("displayName", display_name)
	stats = data.get("stats", {})
	max_health = float(stats.get("health", 100.0))
	health = max_health
	max_mana = float(stats.get("mana", 0.0))
	mana = max_mana
	attack = float(stats.get("attack", 10.0))
	armor = float(stats.get("armor", 0.0))
	magic_resist = float(stats.get("magicResist", 0.0))
	move_speed = float(stats.get("moveSpeed", 4.0))
	attack_range = float(stats.get("attackRange", 2.0))
	attack_interval = float(stats.get("attackInterval", 1.0))
	health_changed.emit(health, max_health)
	mana_changed.emit(mana, max_mana)

func damage_taken(amount: float, damage_type: String) -> float:
	match damage_type:
		DAMAGE_TYPE_TRUE:
			return amount
		DAMAGE_TYPE_MAGIC:
			return amount * (100.0 / (100.0 + maxf(magic_resist, 0.0)))
		_:
			return amount * (100.0 / (100.0 + maxf(armor, 0.0)))

func take_damage(amount: float, damage_type: String) -> float:
	if is_dead or amount <= 0.0:
		return 0.0
	var dealt := damage_taken(amount, damage_type)
	health = clampf(health - dealt, 0.0, max_health)
	health_changed.emit(health, max_health)
	if health <= 0.0:
		die()
	return dealt

func heal(amount: float) -> void:
	if is_dead:
		return
	health = clampf(health + amount, 0.0, max_health)
	health_changed.emit(health, max_health)

func spend_mana(amount: float) -> bool:
	if amount <= 0.0:
		return true
	if mana < amount:
		return false
	mana -= amount
	mana_changed.emit(mana, max_mana)
	return true

func die() -> void:
	if is_dead:
		return
	is_dead = true
	died.emit(self)

func respawn() -> void:
	if not is_dead:
		return
	is_dead = false
	health = max_health
	mana = max_mana
	health_changed.emit(health, max_health)
	mana_changed.emit(mana, max_mana)
	respawned.emit(self)
