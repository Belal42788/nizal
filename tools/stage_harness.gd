extends Node

var f := 0
var did := {}
var printed := false
var rights := 0
var match_done := false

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

func stage_label(r: Node) -> String:
	var l = find_named(r, "StageSelectedName")
	return str(l.text) if l != null else "?"

func _ready() -> void:
	await get_tree().process_frame
	print("SH window before=", DisplayServer.window_get_size())
	get_window().size = Vector2i(2340, 1080)
	await get_tree().process_frame
	print("SH window after=", DisplayServer.window_get_size(), " viewport=", get_viewport().get_visible_rect().size)

func _process(_d: float) -> void:
	f += 1
	var r = get_tree().current_scene
	if r == null: return
	var t = tops(r)
	var in_stage : bool = t.any(func(x): return "StageSelect" in x)
	var in_select : bool = t.any(func(x): return "CharacterSelect" in x)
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
	if in_stage and not printed and f > 150:
		printed = true
		var vp := get_viewport().get_visible_rect().size
		print("SH viewport=", vp, " aspect=", vp.x / vp.y)
		for n in r.find_children("*_Portrait", "TextureRect", true, false):
			var gr : Rect2 = n.get_global_rect()
			var inside : bool = gr.position.x >= 0 and gr.end.x <= vp.x and gr.position.y >= 0 and gr.end.y <= vp.y
			print("SH cell ", n.name, " rect=", gr, " fully_on_screen=", inside)
		print("SH selected stage label=", stage_label(r))
		get_viewport().get_texture().get_image().save_png("/tmp/st_stage2340.png")
	# step the stage cursor right three times, printing the label each time
	if in_stage and printed and rights < 3 and f > 160 and (f - 160) % 24 == 0:
		rights += 1
		tap("k1_right")
		print("SH after right #", rights, " label=", stage_label(r))
	if in_stage and rights >= 3 and f > 240 and f % 24 == 0:
		tap("k1_accept"); tap("k2_accept")
	if f > 280 and not match_done:
		var names := []
		for n in r.get_children(): names.append(str(n.name))
		if not t.any(func(x): return "Select" in x) and names.size() > 0:
			match_done = true
			for want in ["Sakuga_Stage_Basic","Cairo_Street","Stage"]:
				var nd = r.find_child(want, true, false)
				if nd != null: print("SH loaded stage: ", nd.name)
			var vp2 := get_viewport().get_visible_rect().size
			print("SH match viewport=", vp2)
			get_viewport().get_texture().get_image().save_png("/tmp/st_match2340.png")
			get_tree().quit()
