extends Node
class_name MatchController

signal gold_changed(gold: int)
signal xp_changed(xp: int, level: int)
signal inventory_changed(items: Array)
signal victory(team: int)
signal shop_toggled(open: bool)

const BASE_XP_TO_LEVEL := 100
const XP_PER_LEVEL := 60
const MAX_ITEMS := 6
const MAX_SKILL_POINTS := 12

var gold := 0
var xp := 0
var level := 1
var ability_points := 0
var ability_ranks := { "q": 1, "w": 1, "e": 1, "r": 1 }
var inventory: Array[String] = []
var team := 0
var is_over := false
var _shop_open := false
var _content: Node

func _ready() -> void:
	_content = get_node("/root/Content")

func grant_gold(amount: float) -> void:
	if is_over:
		return
	gold += int(amount)
	gold_changed.emit(gold)

func grant_xp(amount: float) -> void:
	if is_over:
		return
	xp += int(amount)
	while xp >= xp_to_next():
		xp -= xp_to_next()
		level += 1
		ability_points += 1
	xp_changed.emit(xp, level)

func rank_up(slot: String) -> void:
	if is_over or ability_points <= 0:
		return
	var max_rank := 5 if slot in ["q", "w", "e"] else 3
	if int(ability_ranks.get(slot, 1)) >= max_rank:
		return
	var ranks: Dictionary = ability_ranks.duplicate()
	ranks[slot] = int(ranks.get(slot, 1)) + 1
	ability_ranks = ranks
	ability_points -= 1

func xp_to_next() -> int:
	return BASE_XP_TO_LEVEL + XP_PER_LEVEL * (level - 1)

func can_afford(item_id: String) -> bool:
	var def := _item_def(item_id)
	if def.is_empty():
		return false
	return gold >= int(def.get("price", 0))

func buy_item(item_id: String) -> bool:
	if is_over or inventory.size() >= MAX_ITEMS:
		return false
	var def := _item_def(item_id)
	if def.is_empty():
		return false
	var price := int(def.get("price", 0))
	if gold < price:
		return false
	gold -= price
	inventory.append(item_id)
	gold_changed.emit(gold)
	inventory_changed.emit(inventory)
	return true

func sell_item(item_id: String) -> bool:
	if not inventory.has(item_id):
		return false
	var def := _item_def(item_id)
	var sell := int(def.get("sellPrice", 0)) if not def.is_empty() else 0
	inventory.erase(item_id)
	gold += sell
	gold_changed.emit(gold)
	inventory_changed.emit(inventory)
	return true

func item_stats(item_id: String) -> Dictionary:
	var def := _item_def(item_id)
	return def.get("stats", {})

func _item_def(item_id: String) -> Dictionary:
	if _content == null:
		return {}
	return _content.items.get(item_id, {})

func get_shop_items() -> Array:
	if _content == null:
		return []
	return _content.items.values()

func toggle_shop() -> void:
	_shop_open = not _shop_open
	shop_toggled.emit(_shop_open)

func shop_open() -> bool:
	return _shop_open

func declare_victory(winning_team: int) -> void:
	if is_over:
		return
	is_over = true
	victory.emit(winning_team)

func on_minion_died(_minion: Node, gold_reward: float, xp_reward: float) -> void:
	grant_gold(gold_reward)
	grant_xp(xp_reward)
