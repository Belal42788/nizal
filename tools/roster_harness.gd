extends Node

var f := 0
var did := {}
var first_accept := -1
var stage_frame := -1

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

func shot(path: String, r: Node) -> void:
	get_viewport().get_texture().get_image().save_png(path)
	var names := []
	for n in r.find_children("*_Portrait", "TextureRect", true, false):
		if n.visible: names.append(str(n.name))
	print("RH f=", f, " shot ", path, " tops=", tops(r), " portraits=", names)

func _process(_d: float) -> void:
	f += 1
	var r = get_tree().current_scene
	if r == null: return
	var t = tops(r)
	var in_select : bool = t.any(func(x): return "Select" in x)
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
		elif in_select and f >= 160:
			if first_accept < 0: first_accept = f
			tap("k1_accept"); tap("k2_accept")
	if t.any(func(x): return "StageSelect" in x) and stage_frame < 0:
		stage_frame = f
		print("RH select->stage: first accept at f=", first_accept, " stage select at f=", stage_frame, " gap=", stage_frame - first_accept)
	if f == 120 and in_select: shot("/tmp/rh_sel.png", r)
	if f == 150 and in_select: shot("/tmp/rh_sel2.png", r)
	if f == 185: shot("/tmp/rh_mid.png", r)
	if f == 260: shot("/tmp/rh_match.png", r)
	if f == 270:
		for l in r.find_children("*", "CanvasLayer", true, false):
			l.visible = false
		for c in r.find_children("*", "Control", true, false):
			if "HUD" in str(c.name): c.visible = false
		print("RH hud hidden")
	if f == 300: shot("/tmp/rh_clean.png", r)
	if f == 320:
		shot("/tmp/rh_match2.png", r)
		var names := []
		for n in r.find_children("*", "Node", true, false):
			if "Viewer" in str(n.name): names.append(str(n.name))
		print("RH fighters=", names)
		get_tree().quit()
