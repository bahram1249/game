extends Node

const CONTENT_DIR := "res://content"

var heroes := {}
var abilities := {}
var items := {}
var minions := {}
var towers := {}
var maps := {}
var waves := {}
var styles := {}

func _ready() -> void:
	if not DirAccess.dir_exists_absolute(CONTENT_DIR):
		push_warning("ContentLoader: content dir not found at %s" % CONTENT_DIR)
		return
	_load_dir(CONTENT_DIR)
	_validate()

func _load_dir(dir_path: String) -> void:
	var da := DirAccess.open(dir_path)
	if da == null:
		return
	da.list_dir_begin()
	var entry := da.get_next()
	while entry != "":
		if da.current_is_dir():
			if entry != "." and entry != ".." and entry != ".godot":
				_load_dir("%s/%s" % [dir_path, entry])
		elif entry.ends_with(".json"):
			_ingest("%s/%s" % [dir_path, entry])
		entry = da.get_next()

func _ingest(path: String) -> void:
	var file := FileAccess.open(path, FileAccess.READ)
	if file == null:
		return
	var data: Dictionary = JSON.parse_string(file.get_as_text())
	if data.is_empty():
		return

	match data.get("type"):
		"hero":
			heroes[data.id] = data
		"ability":
			abilities[data.id] = data
		"item":
			items[data.id] = data
		"minion":
			minions[data.id] = data
		"tower":
			towers[data.id] = data
		"map":
			maps[data.id] = data
		"wave":
			waves[data.id] = data
		_:
			if data.has("id") and data.has("version"):
				styles[data.id] = data

func _validate() -> void:
	for hero_id in heroes:
		var hero: Dictionary = heroes[hero_id]
		for ability_ref in hero.get("abilities", []):
			if not abilities.has(ability_ref):
				push_warning("ContentLoader: hero '%s' references unknown ability '%s'" % [hero_id, ability_ref])
