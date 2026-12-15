extends Node

var f := 0
var did := {}
var down := {}

func key(code: int, pressed: bool) -> void:
	var e := InputEventKey.new()
	e.physical_keycode = code
	e.pressed = pressed
	Input.parse_input_event(e)

func hold(code: int) -> void:
	key(code, true)
	down[code] = 3

func tap(code: int) -> void:
	key(code, true)
	down[code] = 2

func atap(a: String) -> void:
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

#236A with real key events: down(83), down+right(83,68), right(68), then face_e(79)
func motion() -> void:
	tap(83)
	await get_tree().create_timer(0.09).timeout
	tap(83); tap(68)
	await get_tree().create_timer(0.09).timeout
	tap(68)
	await get_tree().create_timer(0.09).timeout
	tap(79)
	print("KEY: 236 + O sent")

func _process(_d: float) -> void:
	f += 1
	for k in down.keys():
		down[k] -= 1
		if down[k] <= 0:
			key(k, false)
			down.erase(k)
	var r = get_tree().current_scene
	if r == null: return
	var t = tops(r)
	if f % 10 == 0:
		if "MainMenu" in t and once("versus"):
			find_named(r, "MainMenu").call("_OnVersusButtonPressed")
		elif "MatchSettings" in t and once("go"):
			find_named(r, "MatchSettings").call("_OnGoButtonPressed")
		elif t.any(func(x): return "InputSelect" in x):
			var ism = find_named(r, "InputSelect")
			if once("p1dev") and ism: ism.call("_onButton_P1_Pressed")
			elif once("p2dev") and ism: ism.call("_onButton_P2_Pressed")
			elif f % 20 == 0: atap("k1_accept"); atap("k2_accept")
		elif t.any(func(x): return "Select" in x):
			if f % 20 == 0: tap(85); tap(73)
	if f == 300: motion()
	if f == 400: motion()
	if f > 290 and f % 4 == 0:
		var line := []
		for sp in r.find_children("*Spawnable*", "Node", true, false):
			var sg = sp.get_node_or_null("Graphics")
			if sg != null and (sg.visible or abs(sg.global_position.x) > 0.01):
				line.append(str(sp.name) + " vis=" + str(sg.visible) + " pos=" + str(sg.global_position))
		print("KEY f=", f, " ", line)
	if f == 340 or f == 344 or f == 348 or f == 352 or f == 440 or f == 444 or f == 448:
		get_viewport().get_texture().get_image().save_png("/tmp/key_f" + str(f) + ".png")
	if f == 520:
		print("KEY: done")
		get_tree().quit()
