extends CanvasLayer
class_name HUD

@onready var health_bar: ProgressBar = %HealthBar
@onready var mana_bar: ProgressBar = %ManaBar
@onready var hero_label: Label = %HeroLabel
@onready var q_button: Button = %QButton
@onready var w_button: Button = %WButton
@onready var e_button: Button = %EButton
@onready var r_button: Button = %RButton

var _hero: Node3D = null
var _ability_system: Node = null
var _slot_buttons := {}
var _slot_ability := {}

func _ready() -> void:
	_slot_buttons = {
		"q": q_button, "w": w_button, "e": e_button, "r": r_button,
	}
	for slot in _slot_buttons:
		_slot_buttons[slot].pressed.connect(_on_ability_pressed.bind(slot))

func bind(hero: Node3D, ability_system: Node) -> void:
	_hero = hero
	_ability_system = ability_system
	hero_label.text = "Hero: %s" % hero.hero_id
	_set_ability_labels()
	_update_bars()

func _set_ability_labels() -> void:
	if _hero == null or not _hero.has_method("abilities"):
		return
	var abilities: Array = _hero.abilities
	for i in abilities.size():
		var slot: String = ["q", "w", "e", "r"][i]
		if slot not in _slot_buttons:
			continue
		var ability_id: String = abilities[i]
		var def: Dictionary = _hero.get_ability_definition(slot)
		var label: String = slot.to_upper()
		if not def.is_empty():
			label = "%s\n%.1fs" % [slot.to_upper(), float(def.get("cooldown", 0.0))]
		_slot_buttons[slot].text = label
		_slot_ability[slot] = ability_id

func _process(_delta: float) -> void:
	if _hero == null:
		return
	_update_bars()
	_update_cooldowns()

func _update_bars() -> void:
	if _hero == null:
		return
	health_bar.max_value = _hero.max_health
	health_bar.value = _hero.health
	mana_bar.max_value = _hero.max_mana
	mana_bar.value = _hero.mana

func _update_cooldowns() -> void:
	if _ability_system == null:
		return
	for slot in _slot_buttons:
		var remaining: float = _ability_system.cooldown_remaining(_hero, slot)
		var button: Button = _slot_buttons[slot]
		if remaining > 0.0:
			button.disabled = true
			button.text = "%s\n%.1fs" % [slot.to_upper(), remaining]
		else:
			button.disabled = false
			var def: Dictionary = _hero.get_ability_definition(slot)
			if not def.is_empty():
				button.text = "%s\n%.1fs" % [slot.to_upper(), float(def.get("cooldown", 0.0))]

func _on_ability_pressed(slot: String) -> void:
	if _hero == null or _ability_system == null:
		return
	var targeting: String = _hero.get_ability_definition(slot).get("targeting", "self")
	var target_pos := _hero.global_position + (-_hero.global_transform.basis.z * 5.0)
	_ability_system.cast(_hero, slot, target_pos, null)
