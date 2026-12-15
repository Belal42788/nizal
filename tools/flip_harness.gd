extends Node

var f := 0
var did := {}
var got_select := false
var got_stage := false
var stage_at := -1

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

func _ready() -> void:
	await get_tree().process_frame
	get_window().size = Vector2i(2340, 1080)
	await get_tree().process_frame
	print("FH window=", DisplayServer.window_get_size())

func _process(_d: float) -> void:
	f += 1
	var r = get_tree().current_scene
	if r == null: return
	var t := tops(r)
	var in_stage : bool = t.any(func(x): return "StageSelect" in x)
	var in_select : bool = t.any(func(x): return "CharacterSelect" in x)
	if in_select and not got_select and f > 70:
		got_select = true
		get_viewport().get_texture().get_image().save_png("/tmp/fh_select.png")
		var p2 = find_named(r, "P2SelectedRender")
		var p1 = find_named(r, "P1SelectedRender")
		print("FH select p1 flip=", p1.flip_h if p1 else "?", " p2 flip=", p2.flip_h if p2 else "?")
	if in_stage and not got_stage:
		got_stage = true; stage_at = f
	if in_stage and got_stage and f == stage_at + 8:
		get_viewport().get_texture().get_image().save_png("/tmp/fh_stage.png")
		var p2 = find_named(r, "P2SelectedRender")
		print("FH stage p2 flip=", p2.flip_h if p2 else "?", " p2 visible=", p2.visible if p2 else "?")
	if f % 8 == 0:
		if "MainMenu" in t and once("versus"):
			find_named(r, "MainMenu").call("_OnVersusButtonPressed")
		elif "MatchSettings" in t and once("go"):
			find_named(r, "MatchSettings").call("_OnGoButtonPressed")
		elif t.any(func(x): return "InputSelect" in x):
			var ism = find_named(r, "InputSelect")
			if once("p1dev") and ism: ism.call("_onButton_P1_Pressed")
			elif once("p2dev") and ism: ism.call("_onButton_P2_Pressed")
			else: tap("k1_accept"); tap("k2_accept")
		elif in_select and not in_stage and f >= 120:
			tap("k1_accept"); tap("k2_accept")
		elif in_stage and f >= stage_at + 24 and f % 24 == 0:
			tap("k1_accept"); tap("k2_accept")
	if f > stage_at + 60 and stage_at > 0:
		var names := []
		for n in r.get_children(): names.append(str(n.name))
		if not t.any(func(x): return "Select" in x) and names.size() > 0:
			get_viewport().get_texture().get_image().save_png("/tmp/fh_match.png")
			var plate := []
			for n in r.find_children("*", "TextureRect", true, false):
				if "Portrait" in str(n.name): plate.append(str(n.name) + " flip=" + str(n.flip_h))
			print("FH match plates=", plate)
			get_tree().quit()
