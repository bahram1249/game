extends CanvasLayer
class_name HeroSelect

signal ready_pressed(hero_id: String, team: int)

var _selected_hero := "hero_fire_mage"
var _selected_team := 0
var _content: Node

func _ready() -> void:
	_content = get_node("/root/Content")
	var heroes: Array = _content.heroes.keys()
	heroes.sort()
	var grid := get_node("Root/Panel/VBox/HeroGrid")
	for i in range(grid.get_child_count()):
		var btn: Button = grid.get_child(i)
		if i < heroes.size():
			var hero_id: String = heroes[i]
			var def: Dictionary = _content.heroes[hero_id]
			btn.text = "%s\n%s / %s" % [hero_id, def.get("role", "?"), def.get("lane", "?")]
			btn.pressed.connect(_on_hero.bind(hero_id))

	get_node("Root/Panel/VBox/TeamRow/Team0").pressed.connect(_on_team.bind(0))
	get_node("Root/Panel/VBox/TeamRow/Team1").pressed.connect(_on_team.bind(1))
	get_node("Root/Panel/VBox/Ready").pressed.connect(_on_ready)
	_highlight_selected()

func _on_hero(hero_id: String) -> void:
	_selected_hero = hero_id
	_highlight_selected()

func _on_team(team: int) -> void:
	_selected_team = team
	_highlight_selected()

func _on_ready() -> void:
	ready_pressed.emit(_selected_hero, _selected_team)

func _highlight_selected() -> void:
	var grid := get_node("Root/Panel/VBox/HeroGrid")
	var team0: Button = get_node("Root/Panel/VBox/TeamRow/Team0")
	var team1: Button = get_node("Root/Panel/VBox/TeamRow/Team1")
	for i in range(grid.get_child_count()):
		var btn: Button = grid.get_child(i)
		btn.modulate = Color(1.0, 1.0, 1.0, 1.0)
		if btn.text.begins_with(_selected_hero):
			btn.modulate = Color(0.4, 1.0, 0.4, 1.0)
	team0.modulate = Color(1.0, 1.0, 1.0, 1.0)
	team1.modulate = Color(1.0, 1.0, 1.0, 1.0)
	if _selected_team == 0:
		team0.modulate = Color(0.4, 0.7, 1.0, 1.0)
	else:
		team1.modulate = Color(1.0, 0.4, 0.4, 1.0)
