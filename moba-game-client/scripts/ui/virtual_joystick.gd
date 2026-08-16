extends Control
class_name TouchJoystick

signal moved(vector: Vector2)

const RADIUS := 80.0

var _center := Vector2(130, 0)
var _touch_id := -1
var _base_pos := Vector2.ZERO
var _knob: ColorRect

func _ready() -> void:
	set_anchors_preset(Control.PRESET_FULL_RECT)
	mouse_filter = Control.MOUSE_FILTER_STOP

	var bg := ColorRect.new()
	bg.color = Color(1, 1, 1, 0.15)
	bg.size = Vector2(RADIUS * 2, RADIUS * 2)
	bg.position = Vector2(-RADIUS, -RADIUS)
	bg.position += _center
	add_child(bg)

	_knob = ColorRect.new()
	_knob.color = Color(1, 1, 1, 0.5)
	_knob.size = Vector2(50, 50)
	_knob.position = Vector2(-25, -25)
	_knob.position += _center
	add_child(_knob)

func _gui_input(event: InputEvent) -> void:
	if event is InputEventScreenTouch:
		if event.pressed and _touch_id == -1:
			_touch_id = event.index
			_base_pos = event.position
			_knob.position = _base_pos - _knob.size * 0.5
		elif not event.pressed and event.index == _touch_id:
			_touch_id = -1
			_knob.position = _center - _knob.size * 0.5
			moved.emit(Vector2.ZERO)
	elif event is InputEventScreenDrag and event.index == _touch_id:
		var delta: Vector2 = event.position - _base_pos
		if delta.length() > RADIUS:
			delta = delta.normalized() * RADIUS
		_knob.position = _base_pos + delta - _knob.size * 0.5
		moved.emit(delta / RADIUS)

func _process(_delta: float) -> void:
	if _touch_id == -1:
		return
	var mouse := get_viewport().get_mouse_position()
	if Input.is_mouse_button_pressed(MOUSE_BUTTON_LEFT):
		var delta := mouse - _base_pos
		if delta.length() > RADIUS:
			delta = delta.normalized() * RADIUS
		_knob.position = _base_pos + delta - _knob.size * 0.5
		moved.emit(delta / RADIUS)

func center_of(screen_size: Vector2) -> Vector2:
	return Vector2(130, screen_size.y - 160)
