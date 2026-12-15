extends Node

var f := 0
var match_at := -1
var kill_at := -1
var shot_done := false
var target := 1

func _ready() -> void:
	await get_tree().process_frame
	get_window().size = Vector2i(2340, 1080)
	var ms = load("res://MatchSettings.tres")
	if ms != null:
		ms.set("TimeLimit", 3)
		ms.set("RoundsToWin", 1)
	if OS.get_environment("KILL") != "":
		target = int(OS.get_environment("KILL"))
	print("RES target fighter index ", target)

func tops(r: Node) -> Array:
	var out := []
	for n in r.find_children("*", "", true, false):
		if n.get_parent() == r:
			out.append(str(n.name))
	return out

func shot(p: String) -> void:
	get_viewport().get_texture().get_image().save_png(p)
	print("RES f=", f, " saved ", p)

func health_nodes(r: Node) -> Array:
	var out := []
	for n in r.find_children("*", "", true, false):
		var sc = n.get_script()
		if sc != null and "SakugaHealth" in str(sc.get_global_name()):
			out.append(n)
	return out

func tap(action: String) -> void:
	var ev := InputEventAction.new()
	ev.action = action
	ev.pressed = true
	Input.parse_input_event(ev)
	var up := InputEventAction.new()
	up.action = action
	up.pressed = false
	Input.parse_input_event(up)

func find_named(r: Node, nm: String) -> Node:
	return r.find_child(nm, true, false)

func _process(_d: float) -> void:
	f += 1
	var r = get_tree().current_scene
	if r == null: return
	var t := tops(r)
	var in_select : bool = t.any(func(x): return "CharacterSelect" in x)
	var in_stage : bool = t.any(func(x): return "StageSelect" in x)
	var in_match : bool = t.size() == 0
	if in_match and match_at < 0:
		match_at = f
		print("RES match started f=", match_at)
	if match_at > 0 and kill_at < 0 and f == match_at + 70:
		kill_at = f
		var hs = health_nodes(r)
		print("RES health nodes found: ", hs.size())
		if hs.size() > target:
			var h = hs[target]
			print("RES before: ", h.get("CurrentValue"), " max ", h.get("MaxValue"))
			h.set("CurrentValue", 0)
			h.set("LostValue", h.get("MaxValue"))
			print("RES after: ", h.get("CurrentValue"))
	if kill_at > 0 and not shot_done:
		for nm in ["P1Win", "P2Win", "Draw"]:
			var nd = find_named(r, nm)
			if nd != null and nd.visible:
				shot_done = true
				print("RES results node visible: ", nm, " at f=", f)
				shot("/tmp/res_" + nm + ".png")
	if shot_done and f > kill_at + 40:
		get_tree().quit()
	if f % 8 == 0:
		if f > 40 and "MainMenu" in t:
			if not has_meta("versus"):
				set_meta("versus", true)
				find_named(r, "MainMenu").call("_OnVersusButtonPressed")
		elif f > 40 and "MatchSettings" in t:
			if not has_meta("go"):
				set_meta("go", true)
				find_named(r, "MatchSettings").call("_OnGoButtonPressed")
		elif in_select and not in_stage and f >= 100:
			tap("k1_accept"); tap("k2_accept")
		elif in_stage and f >= 110 and f % 16 == 0:
			tap("k1_accept"); tap("k2_accept")
	if f > 600:
		print("RES timed out at f=", f)
		get_tree().quit()
