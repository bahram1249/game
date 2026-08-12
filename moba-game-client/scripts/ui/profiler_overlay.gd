extends CanvasLayer
class_name ProfilerOverlay

const COLOR_TEXT := Color(1, 1, 1, 0.9)
const COLOR_GOOD := Color(0.4, 0.9, 0.4, 1)
const COLOR_BAD := Color(0.95, 0.35, 0.3, 1)

var _label: Label
var _client: Node = null
var _interval := 0.5
var _elapsed := 0.0
var _fps_history := []

func _ready() -> void:
	layer = 100
	_label = Label.new()
	_label.position = Vector2(16, 16)
	_label.add_theme_font_size_override("font_size", 14)
	add_child(_label)

func _process(delta: float) -> void:
	_elapsed += delta
	if _elapsed < _interval:
		return
	_elapsed = 0.0
	_update_label()

func _update_label() -> void:
	var fps := Performance.get_monitor(Performance.TIME_FPS) as float
	var draw_calls := Performance.get_monitor(Performance.RENDER_TOTAL_DRAW_CALLS_IN_FRAME) as int
	var mem := Performance.get_monitor(Performance.MEMORY_STATIC) as int

	var net := ""
	if _client != null:
		net = "net up %d KB / down %d KB" % [_client.bytes_sent / 1024, _client.bytes_received / 1024]

	_label.text = "FPS %d | draws %d | mem %.1f MB\n%s" % [int(fps), draw_calls, mem / 1048576.0, net]
	_label.add_theme_color_override("font_color", COLOR_GOOD if fps >= 30 else COLOR_BAD)

func set_client(client: Node) -> void:
	_client = client
