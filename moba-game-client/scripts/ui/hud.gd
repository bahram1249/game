extends CanvasLayer
class_name HUD

signal rank_pressed(slot: String)
signal shop_buy(item_id: String)
signal shop_sell(item_id: String)

@onready var health_bar: ProgressBar = %HealthBar
@onready var mana_bar: ProgressBar = %ManaBar
@onready var hero_label: Label = %HeroLabel
@onready var gold_label: Label = %GoldLabel
@onready var xp_label: Label = %XpLabel
@onready var match_timer: Label = %MatchTimer
@onready var inventory_label: Label = %InventoryLabel
@onready var shop_panel: PanelContainer = %ShopPanel
@onready var item_list: VBoxContainer = %ItemList
@onready var victory_label: Label = %VictoryLabel
@onready var scoreboard_label: Label = %ScoreboardLabel
@onready var q_button: Button = %QButton
@onready var w_button: Button = %WButton
@onready var e_button: Button = %EButton
@onready var r_button: Button = %RButton
@onready var rank_q_button: Button = %RankQ
@onready var rank_w_button: Button = %RankW
@onready var rank_e_button: Button = %RankE
@onready var rank_r_button: Button = %RankR
@onready var ability_points_label: Label = %AbilityPointsLabel
@onready var reward_toast: Label = %RewardToast
@onready var minimap: Control = %Minimap

var _hero: Node3D = null
var _ability_system: Node = null
var _match: Node = null
var _rank_buttons := {}
var _slot_buttons := {}
var _toast_tween: Tween = null
var _ability_points := 0
var _ability_ranks := {}
var _last_gold := -1

func _ready() -> void:
	_slot_buttons = {
		"q": q_button, "w": w_button, "e": e_button, "r": r_button,
	}
	_rank_buttons = {
		"q": rank_q_button, "w": rank_w_button, "e": rank_e_button, "r": rank_r_button,
	}
	for slot in _slot_buttons:
		_slot_buttons[slot].pressed.connect(_on_ability_pressed.bind(slot))
	for slot in _rank_buttons:
		_rank_buttons[slot].pressed.connect(_on_rank_pressed.bind(slot))
	reward_toast.visible = false

func bind(hero: Node3D, ability_system: Node, match: Node) -> void:
	_hero = hero
	_ability_system = ability_system
	_match = match
	hero_label.text = "Hero: %s" % hero.hero_id
	_set_ability_labels()
	_update_bars()
	_update_economy()
	_update_shop()
	_update_inventory()
	_setup_match_signals()

func _setup_match_signals() -> void:
	if _match == null:
		return
	_match.gold_changed.connect(func(_g: int) -> void: _update_economy())
	_match.xp_changed.connect(func(_x: int, _l: int) -> void: _update_economy())
	_match.inventory_changed.connect(func(_i: Array) -> void: _update_inventory())
	_match.shop_toggled.connect(func(open: bool) -> void:
		shop_panel.visible = open)
	_match.victory.connect(func(team: int) -> void:
		victory_label.visible = true
		victory_label.text = "TEAM %d WINS" % (team + 1))

func configure_minimap(bounds: Rect2) -> void:
	if minimap != null and minimap.has_method("configure"):
		minimap.configure(bounds)

func _set_ability_labels() -> void:
	if _hero == null or not _hero.has_method("abilities"):
		return
	var abilities: Array = _hero.abilities
	for i in abilities.size():
		var slot: String = ["q", "w", "e", "r"][i]
		if slot not in _slot_buttons:
			continue
		var def: Dictionary = _hero.get_ability_definition(slot)
		var label: String = slot.to_upper()
		if not def.is_empty():
			label = "%s\n%.1fs" % [slot.to_upper(), float(def.get("cooldown", 0.0))]
		_slot_buttons[slot].text = label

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

func _update_economy() -> void:
	if _match == null:
		return
	gold_label.text = "Gold: %d" % _match.gold
	xp_label.text = "Level %d  XP: %d/%d" % [_match.level, _match.xp, _match.xp_to_next()]

func _update_inventory() -> void:
	if _match == null:
		return
	inventory_label.text = "Items: %s" % (", ".join(_match.inventory) if not _match.inventory.is_empty() else "none")

func _update_shop() -> void:
	if _match == null or not _match.has_method("get_shop_items"):
		return
	for child in item_list.get_children():
		child.queue_free()
	for item in _match.get_shop_items():
		var row := HBoxContainer.new()
		var info := Label.new()
		var item_id: String = item.get("id", "?")
		var price: int = item.get("price", 0)
		info.text = "%s  (%d gold)" % [item_id, price]
		row.add_child(info)
		var buy := Button.new()
		buy.text = "Buy"
		buy.pressed.connect(_on_buy.bind(item_id))
		row.add_child(buy)
		var sell := Button.new()
		sell.text = "Sell"
		sell.pressed.connect(_on_sell.bind(item_id))
		row.add_child(sell)
		item_list.add_child(row)

func _on_buy(item_id: String) -> void:
	shop_buy.emit(item_id)
	if _match != null:
		_match.buy_item(item_id)

func _on_sell(item_id: String) -> void:
	shop_sell.emit(item_id)
	if _match != null:
		_match.sell_item(item_id)

func _update_cooldowns() -> void:
	if _ability_system == null or _hero == null:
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

func update_from_snapshot(snapshot: Dictionary, my_player_id: String) -> void:
	var new_gold := int(snapshot.get("gold", 0))
	if _last_gold >= 0 and new_gold > _last_gold:
		show_reward("+%d gold" % (new_gold - _last_gold))
	_last_gold = new_gold

	gold_label.text = "Gold: %d" % new_gold
	xp_label.text = "Level %d  XP: %d" % [int(snapshot.get("level", 1)), int(snapshot.get("xp", 0))]
	hero_label.text = "Online  (%s)" % my_player_id

	var time_left := float(snapshot.get("matchTimeLeft", 600.0))
	match_timer.text = _format_time(time_left)

	var my_ap := 0
	var my_ranks := {}
	for e in snapshot.get("entities", []):
		if e.get("id", "") == my_player_id:
			health_bar.max_value = e.get("maxHp", 1.0)
			health_bar.value = e.get("hp", 0.0)
			mana_bar.max_value = e.get("maxMana", 1.0)
			mana_bar.value = e.get("mana", 0.0)
			my_ap = int(e.get("abilityPoints", 0))
			var ranks_raw: Variant = e.get("abilityRanks", {})
			if ranks_raw is String:
				ranks_raw = JSON.parse_string(ranks_raw)
			my_ranks = ranks_raw if ranks_raw is Dictionary else {}
			break
	update_ability_ranks(my_ap, my_ranks)

	# Minimap: feed entity positions from the snapshot.
	if minimap != null and minimap.has_method("set_entities"):
		minimap.set_entities(snapshot.get("entities", []), my_player_id)

	var victory := int(snapshot.get("victory", -1))
	if victory >= 0:
		var reason: String = snapshot.get("victoryReason", "base_destroyed")
		victory_label.visible = true
		if reason == "time_expired":
			victory_label.text = "TIME EXPIRED — TEAM %d WINS" % (victory + 1)
		else:
			victory_label.text = "TEAM %d WINS" % (victory + 1)
		_build_scoreboard(snapshot)

func _build_scoreboard(snapshot: Dictionary) -> void:
	var lines := ["", "=== SCOREBOARD ===", "  Team Blue                     Team Red"]
	var heroes := {}
	for e in snapshot.get("entities", []):
		if e.get("type", "") != "hero":
			continue
		var team := int(e.get("team", 0))
		var kills := int(e.get("kills", 0))
		var deaths := int(e.get("deaths", 0))
		var hero_id: String = e.get("heroId", "?")
		heroes[team] = heroes.get(team, []) + ["%s  %d/%d" % [hero_id, kills, deaths]]
	var blue: Array = heroes.get(0, [])
	var red: Array = heroes.get(1, [])
	for i in range(maxf(blue.size(), red.size())):
		var b: String = blue[i] if i < blue.size() else ""
		var r: String = red[i] if i < red.size() else ""
		lines.append("  %-24s  %s" % [b, r])
	scoreboard_label.text = "\n".join(lines)
	scoreboard_label.visible = true

func _format_time(seconds: float) -> String:
	var s := int(ceil(seconds))
	if s < 0:
		s = 0
	return "%d:%02d" % [s / 60, s % 60]

func _on_ability_pressed(slot: String) -> void:
	if _hero == null or _ability_system == null:
		return
	var targeting: String = _hero.get_ability_definition(slot).get("targeting", "self")
	var target_pos := _hero.global_position + (-_hero.global_transform.basis.z * 5.0)
	_ability_system.cast(_hero, slot, target_pos, null)

func _on_rank_pressed(slot: String) -> void:
	rank_pressed.emit(slot)
	if _match != null and _match.has_method("rank_up"):
		_match.rank_up(slot)

func show_reward(text: String) -> void:
	reward_toast.text = text
	reward_toast.visible = true
	if _toast_tween != null:
		_toast_tween.kill()
	_toast_tween = create_tween()
	_toast_tween.tween_interval(2.0)
	_toast_tween.tween_callback(func() -> void: reward_toast.visible = false)

func update_ability_ranks(points: int, ranks: Dictionary) -> void:
	_ability_points = points
	_ability_ranks = ranks
	ability_points_label.text = "Upgrade points: %d" % points
	for slot in _rank_buttons:
		var rank: int = int(ranks.get(slot, 1))
		_rank_buttons[slot].text = "+%s (%d)" % [slot.to_upper(), rank]
		_rank_buttons[slot].disabled = points <= 0
