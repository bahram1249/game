extends Node
class_name AnimationController
## Reusable semantic-animation controller for generated MOBA models.
## Plays the 13-animation contract baked into factory GLBs and rotates the
## model to face movement direction / target. Works with any model that has an
## AnimationPlayer with semantic animation names (idle/walk/run/basic_attack/
## hit/death/q/w/e/r).

## The model root to rotate + animate (the MeshInstance3D container).
var model_root: Node3D = null
## True if a walk cycle should blend into run at high speed.
var enable_run := true
var _ap: AnimationPlayer = null
var _current_state := "idle"
var _last_facing := Vector3.FORWARD
var _rotating := false
var _velocity := Vector3.ZERO

const RUN_THRESHOLD := 4.5
const FACE_DEADZONE := 0.1

func setup(model: Node3D) -> void:
	## Attach to a model root; find its AnimationPlayer.
	if model == null:
		return
	model_root = model
	_ap = _find_animation_player(model)
	if _ap != null:
		_play("idle", true)

func has_animations_bound() -> bool:
	return _ap != null

func refresh() -> void:
	## Re-find the AnimationPlayer if a model was attached later.
	if _ap == null and model_root != null:
		_ap = _find_animation_player(model_root)
		if _ap != null:
			_play("idle", true)

func _find_animation_player(node: Node) -> AnimationPlayer:
	if node is AnimationPlayer:
		return node
	for c in node.get_children():
		var found := _find_animation_player(c)
		if found != null:
			return found
	return null

func has_animation(name: String) -> bool:
	return _ap != null and _ap.has_animation(name)

func play(name: String) -> void:
	## Public override; used for explicit one-shots (respawn etc).
	_play(name)

func _play(name: String, loop_override: bool = false) -> void:
	if _ap == null or not _ap.has_animation(name):
		return
	_ap.play(name)
	_ap.animation_set_next(name, name)
	_current_state = name

## Called each physics frame from the owning unit.
func update(velocity: Vector3, delta: float) -> void:
	if model_root == null:
		return
	_velocity = velocity
	_rotate_toward_velocity(delta)
	_update_movement_animation()

func _horizontal(v: Vector3) -> Vector3:
	return Vector3(v.x, 0.0, v.z)

func _rotate_toward_velocity(delta: float) -> void:
	var h := _horizontal(_velocity)
	if h.length() < FACE_DEADZONE:
		return
	var dir := h.normalized()
	var forward := -model_root.global_transform.basis.z
	var target := dir
	# smooth rotate around Y toward movement dir
	var angle := forward.signed_angle_to(target, Vector3.UP)
	var turn_speed := 12.0
	model_root.rotate_y(clampf(angle, -turn_speed * delta, turn_speed * delta))

func _update_movement_animation() -> void:
	var speed := _horizontal(_velocity).length()
	var state := "idle"
	if speed > FACE_DEADZONE:
		if enable_run and speed >= RUN_THRESHOLD:
			state = "run"
		else:
			state = "walk"
	if state != _current_state:
		_play(state)

func set_facing(dir: Vector3) -> void:
	## Force the model to face a direction (e.g. attack target).
	if model_root == null:
		return
	var h := _horizontal(dir)
	if h.length() < FACE_DEADZONE:
		return
	var angle := model_root.global_transform.basis.z.signed_angle_to(-h.normalized(), Vector3.UP)
	model_root.rotate_y(angle)
	_last_facing = h.normalized()

func play_basic_attack() -> void:
	if has_animation("basic_attack"):
		_play("basic_attack")
		_queue_return()

func play_hit() -> void:
	if has_animation("hit"):
		_play("hit")
		_queue_return()

func play_death() -> void:
	if has_animation("death"):
		_play("death")

func play_ability(slot: String) -> void:
	if slot in ["q", "w", "e", "r"] and has_animation(slot):
		_play(slot)
		_queue_return()

func _queue_return() -> void:
	## After a one-shot, resume idle/walk via next-animation loop.
	if _ap != null and _current_state in ["basic_attack", "hit", "q", "w", "e", "r", "death"]:
		_ap.animation_set_next(_current_state, "idle")
