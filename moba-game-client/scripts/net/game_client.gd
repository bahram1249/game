extends Node
class_name GameClient

signal connected()
signal disconnected()
signal welcome_received(welcome: Dictionary)
signal snapshot_received(snapshot: Dictionary)
signal error_received(message: String)

const RECONNECT_DELAY := 1.0

var host := "127.0.0.1"
var port := 7777
var player_id := ""
var hero_id := ""
var team := 0
var is_connected := false
var _last_seq := 0

var bytes_sent := 0
var bytes_received := 0

var _tcp: StreamPeerTCP
var _buffer := PackedByteArray()
var _tick := 0.0
var _want_connect := false
var _joined := false
var auto_join := true

func _ready() -> void:
	_tcp = StreamPeerTCP.new()

func _process(_delta: float) -> void:
	if not _want_connect:
		return
	_tcp.poll()
	var status := _tcp.get_status()
	if status == StreamPeerTCP.STATUS_CONNECTED:
		if not is_connected:
			is_connected = true
			connected.emit()
			if auto_join:
				send_join(hero_id, team)
		_poll_connected()
	elif status == StreamPeerTCP.STATUS_ERROR or status == StreamPeerTCP.STATUS_NONE:
		_poll_connecting()

func connect_to_server(hostname: String, port_num: int) -> void:
	host = hostname
	port = port_num
	_want_connect = true
	_buffer = PackedByteArray()
	_tcp = StreamPeerTCP.new()
	_tcp.connect_to_host(host, port)

func _poll_connecting() -> void:
	_tcp.poll()
	if _tcp.get_status() == StreamPeerTCP.STATUS_ERROR:
		_tcp.disconnect_from_host()
		_tick += 0.05

func _poll_connected() -> void:
	_tcp.poll()
	var status := _tcp.get_status()
	if status == StreamPeerTCP.STATUS_ERROR or status == StreamPeerTCP.STATUS_NONE:
		_handle_disconnect()
		return
	_read_available()

func _read_available() -> void:
	while _tcp.get_available_bytes() > 0:
		var chunk := _tcp.get_available_bytes()
		var data := _tcp.get_data(mini(chunk, 8192))
		if data[0] != OK:
			_handle_disconnect()
			return
		bytes_received += data[1].size()
		_buffer.append_array(data[1])
		_process_buffer()

func _process_buffer() -> void:
	while true:
		var newline := _buffer.find(10)
		if newline == -1:
			return
		var line_bytes := _buffer.slice(0, newline)
		_buffer = _buffer.slice(newline + 1)
		_handle_line(line_bytes)

func _handle_line(line_bytes: PackedByteArray) -> void:
	var text := line_bytes.get_string_from_utf8().strip_edges()
	if text.is_empty():
		return
	var parsed: Variant = JSON.parse_string(text)
	if parsed is Dictionary:
		_handle_message(parsed)

func _handle_message(msg: Dictionary) -> void:
	match msg.get("type"):
		"welcome":
			player_id = msg.get("playerId", "")
			hero_id = msg.get("heroId", "")
			team = msg.get("team", 0)
			_joined = true
			welcome_received.emit(msg)
		"snapshot":
			snapshot_received.emit(msg)
		"error":
			error_received.emit(msg.get("message", "error"))

func _handle_disconnect() -> void:
	if not is_connected:
		return
	is_connected = false
	_joined = false
	disconnected.emit()

func send_join(join_hero: String, join_team: int) -> void:
	if not is_connected or _joined:
		return
	hero_id = join_hero
	team = join_team
	var join := { "type": "join", "name": "godot_player", "team": join_team }
	if not join_hero.is_empty():
		join["heroId"] = join_hero
	_send_line(JSON.stringify(join))

func send_intent(move: Vector2 = Vector2.ZERO, cast_slot: String = "", cast_target: Vector3 = Vector3.ZERO, attack_target: String = "", buy_item: String = "", rank_slot: String = "", sell_item: String = "") -> void:
	if not is_connected:
		return
	_last_seq += 1
	var intent := { "type": "intent", "seq": _last_seq }
	if move.length() > 0.001:
		intent["move"] = { "x": move.x, "z": move.y }
	if not cast_slot.is_empty():
		intent["cast"] = { "slot": cast_slot, "targetX": cast_target.x, "targetZ": cast_target.z }
	if not attack_target.is_empty():
		intent["attack"] = { "targetId": attack_target }
	if not buy_item.is_empty():
		intent["buy"] = { "itemId": buy_item }
	if not sell_item.is_empty():
		intent["sell"] = { "itemId": sell_item }
	if not rank_slot.is_empty():
		intent["rank"] = { "slot": rank_slot }
	_send_line(JSON.stringify(intent))

func send_buy(item_id: String) -> void:
	send_intent(Vector2.ZERO, "", Vector3.ZERO, "", item_id)

func send_sell(item_id: String) -> void:
	send_intent(Vector2.ZERO, "", Vector3.ZERO, "", "", "", item_id)

func send_rank_up(slot: String) -> void:
	send_intent(Vector2.ZERO, "", Vector3.ZERO, "", "", slot)

func _send_line(text: String) -> void:
	var payload := (text + "\n").to_utf8_buffer()
	bytes_sent += payload.size()
	var err := _tcp.put_data(payload)
	if err != OK:
		_handle_disconnect()

func disconnect_from_server() -> void:
	_want_connect = false
	if _tcp != null:
		_tcp.disconnect_from_host()
