extends Node

var f := 0
var did := {}
var got_settings := false
var got_select := false
var got_stage := false
var stage_at := -1
var match_at := -1
var paused_at := -1
var unpaused := false
var got_win := false

func tap(a: String) -> void:
	Input.action_press(a)
	await get_tree().process_frame
	Input.action_release(a)

func once(k: String) -> bool:
	if did.has(k): return false
	did[k] = true
	return true

func find_named(root: Node, nm: String) -> Node:
	for n in root.find_children("*", "", true, false):
		if n.name == nm:
			return n
	return null

func tops(r: Node) -> Array:
	var vis := []
	for n in r.find_children("*", "Control", true, false):
		if n.visible and n.get_parent() == r:
			vis.append(str(n.name))
	return vis

func shot(path: String) -> void:
	get_viewport().get_texture().get_image().save_png(path)
	print("SHH f=", f, " saved ", path)

func _ready() -> void:
	await get_tree().process_frame
	get_window().size = Vector2i(2340, 1080)
	var ms = load("res://MatchSettings.tres")
	if ms != null:
		ms.set("TimeLimit", 3)
		ms.set("RoundsToWin", 1)
		print("SHH match settings: timelimit=", ms.get("TimeLimit"), " rounds=", ms.get("RoundsToWin"))
	await get_tree().process_frame
	print("SHH window=", DisplayServer.window_get_size())

func _process(_d: float) -> void:
	f += 1
	var r = get_tree().current_scene
	if r == null: return
	var t := tops(r)
	var in_stage : bool = t.any(func(x): return "StageSelect" in x)
	var in_select : bool = t.any(func(x): return "CharacterSelect" in x)
	var in_match : bool = t.size() == 0
	if f == 15:
		shot("/tmp/ship_menu.png")
	if "MatchSettings" in t and not got_settings and f > 20:
		got_settings = true
		shot("/tmp/ship_settings.png")
	if in_select and not got_select and f > 60:
		got_select = true
		shot("/tmp/ship_select.png")
	if in_stage and not got_stage:
		got_stage = true; stage_at = f
	if in_stage and f == stage_at + 10:
		shot("/tmp/ship_stage.png")
	if in_match and match_at < 0:
		match_at = f
		print("SHH match started at f=", match_at)
	if match_at > 0 and f == match_at + 50:
		shot("/tmp/ship_match.png")
	if match_at > 0 and paused_at < 0 and f == match_at + 80:
		paused_at = f
		tap("pause")
	if paused_at > 0 and f == paused_at + 10:
		var pm = find_named(r, "PauseMenu")
		print("SHH pause menu visible=", pm.visible if pm else "no node")
		shot("/tmp/ship_pause.png")
	if paused_at > 0 and not unpaused and f == paused_at + 16:
		unpaused = true
		tap("pause")
	if match_at > 0 and not got_win:
		for nm in ["P1Win","P2Win","Draw"]:
			var nd = find_named(r, nm)
			if nd != null and nd.visible:
				got_win = true
				print("SHH results node visible: ", nm, " at f=", f)
				shot("/tmp/ship_win.png")
	if f % 8 == 0:
		if f > 40 and "MainMenu" in t and once("versus"):
			find_named(r, "MainMenu").call("_OnVersusButtonPressed")
		elif f > 40 and "MatchSettings" in t and once("go"):
			find_named(r, "MatchSettings").call("_OnGoButtonPressed")
		elif t.any(func(x): return "InputSelect" in x):
			var ism = find_named(r, "InputSelect")
			if once("p1dev") and ism: ism.call("_onButton_P1_Pressed")
			elif once("p2dev") and ism: ism.call("_onButton_P2_Pressed")
			else: tap("k1_accept"); tap("k2_accept")
		elif in_select and not in_stage and f >= 100:
			tap("k1_accept"); tap("k2_accept")
		elif in_stage and f >= stage_at + 20 and f % 16 == 0:
			tap("k1_accept"); tap("k2_accept")
	if got_win and f > match_at + 140:
		get_tree().quit()
	if f > 900:
		print("SHH timed out at f=", f)
		get_tree().quit()
