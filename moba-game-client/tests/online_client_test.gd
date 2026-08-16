extends SceneTree

var failures := 0
var _client: GameClient
var _got_welcome := false
var _got_snapshot := false
var _timed_out := false
var _observed: Array = []

func _initialize() -> void:
	print("=== online client test ===")
	call_deferred("_run")

func _run() -> void:
	var host := "127.0.0.1"
	var port := 7777
	for arg in OS.get_cmdline_user_args():
		if arg.begins_with("--host="):
			host = arg.trim_prefix("--host=")
		elif arg.begins_with("--port="):
			port = int(arg.trim_prefix("--port="))

	_client = GameClient.new()
	root.add_child(_client)
	_client.connect_to_server(host, port)
	_client.welcome_received.connect(func(_w: Dictionary) -> void: _got_welcome = true)
	_client.snapshot_received.connect(_on_snapshot)

	await create_timer(5.0).timeout

	_check(_got_welcome, "received welcome after join")
	_check(_got_snapshot, "received at least one snapshot")
	_check(_client.is_connected, "connection stays open")

	if _got_snapshot:
		print("  player_id=%s hero=%s" % [_client.player_id, _client.hero_id])
		_client.send_intent(Vector2(1, 0))
		print("  sent move intent, seq=%d" % _client._last_seq)
		_client.send_rank_up("q")
		print("  sent rank intent for q, seq=%d" % _client._last_seq)

	await create_timer(2.0).timeout
	var rank_seen := false
	var rank_seq_seen := false
	for msg in _observed:
		if msg.get("level", 0) > 0 or msg.has("abilityRanks"):
			rank_seen = true
		if msg.has("abilityPoints"):
			rank_seq_seen = true
	_check(rank_seen and rank_seq_seen, "snapshot carries ability ranks + points")

	_observed.clear()
	_client.send_buy("item_speed_boots")
	print("  sent buy intent for item_speed_boots, seq=%d" % _client._last_seq)
	await create_timer(2.0).timeout
	var gold_after_buy := 0
	for msg in _observed:
		gold_after_buy = maxi(gold_after_buy, int(msg.get("gold", 0)))
	print("  gold visible after buy=%d" % gold_after_buy)

	if failures == 0:
		print("ALL ONLINE TESTS PASSED")
		quit(0)
	else:
		print("%d ONLINE TEST(S) FAILED" % failures)
		quit(1)

func _on_snapshot(snapshot: Dictionary) -> void:
	_got_snapshot = true
	var entities: Array = snapshot.get("entities", [])
	_observed.append(snapshot)
	print("  snapshot tick=%d entities=%d gold=%d" % [snapshot.get("tick", 0), entities.size(), snapshot.get("gold", 0)])

func _check(cond: bool, label: String) -> void:
	if cond:
		print("  PASS: %s" % label)
	else:
		failures += 1
		print("  FAIL: %s" % label)
