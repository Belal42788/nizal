extends Node

var f := 0
var held := {}
var did := {}

func tap(a: String) -> void:
	Input.action_press(a)
	held[a] = 2

func once(key: String) -> bool:
	if did.has(key): return false
	did[key] = true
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

func motion(button: String) -> void:
	tap("k1_down")
	await get_tree().create_timer(0.12).timeout
	tap("k1_down"); tap("k1_right")
	await get_tree().create_timer(0.12).timeout
	tap("k1_right")
	await get_tree().create_timer(0.12).timeout
	tap(button)
	print("OVL: fired 236 with ", button)

func _process(_d: float) -> void:
	f += 1
	for k in held.keys():
		held[k] -= 1
		if held[k] <= 0:
			Input.action_release(k)
			held.erase(k)
	var r = get_tree().current_scene
	if r == null: return
	var t = tops(r)
	if f > 20 and f % 10 == 0:
		if "MainMenu" in t and once("versus"):
			find_named(r, "MainMenu").call("_OnVersusButtonPressed")
		elif "MatchSettings" in t and once("go"):
			find_named(r, "MatchSettings").call("_OnGoButtonPressed")
		elif t.any(func(x): return "InputSelect" in x or "Input" in x):
			var ism = find_named(r, "InputSelect")
			if ism == null: ism = find_named(r, "InputSelectMenu")
			if once("p1dev") and ism != null: ism.call("_onButton_P1_Pressed")
			elif once("p2dev") and ism != null: ism.call("_onButton_P2_Pressed")
			elif f % 20 == 0: tap("k1_accept"); tap("k2_accept")
		elif t.any(func(x): return "Select" in x):
			if once("p1left"): tap("k1_left")
			elif f % 20 == 0: tap("k1_accept"); tap("k2_accept")
	if f == 250:
		Input.action_press("k1_left")
		held["k1_left"] = 150
	if f == 420:
		var fg = find_named(r, "0_Fighter_Bilal")
		if fg != null:
			var pool = fg.get_node_or_null("Pool")
			if pool != null:
				pool.call("SpawnObject", "Spawnable", 1, Vector2i(0, 10000))
				print("OVL: forced spawnable at centre, Travel state")
			else: print("OVL: no pool")
		else: print("OVL: no bilal")
	pass
	pass
	pass
	if f == 200:
		var k := InputEventKey.new()
		k.keycode = KEY_F10
		k.pressed = true
		Input.parse_input_event(k)
	if f > 415:
		var line := []
		for n in r.find_children("*_Fighter_*", "Node", true, false):
			var g = n.get_node_or_null("Graphics")
			line.append(str(n.name) + " gfx=" + str(g.visible if g else "none") + " pos=" + str(g.global_position if g else "none"))
		for sp in r.find_children("*Spawnable*", "Node", true, false):
			var sg = sp.get_node_or_null("Graphics")
			if sg != null:
				line.append("SPAWN " + str(sp.name) + " vis=" + str(sg.visible) + " pos=" + str(sg.global_position))
		print("OVL f=", f, " ", line)
	if f >= 419 and f <= 428:
		get_viewport().get_texture().get_image().save_png("/tmp/ovl_f" + str(f) + ".png")
		print("OVL: shot ", f)
	if f == 520:
		get_tree().quit()
