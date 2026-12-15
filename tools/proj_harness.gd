extends Node

var f := 0
var did := {}
var held := {}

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
			if f % 20 == 0: atap("k1_accept"); atap("k2_accept")
	# turn to face left so the projectile spawns away from the dummy at the wall
	if f == 330:
		Input.action_press("k1_left")
		held["k1_left"] = 12
	if f == 350:
		var fg = find_named(r, "0_Fighter_Bilal")
		if fg != null:
			var sm = fg.get_node_or_null("StateManager")
			if sm != null:
				sm.call("PlayState", 62, true)
				print("PROJ: forced 236A facing left")
	if f > 345 and f % 2 == 0:
		var line := []
		for sp in r.find_children("*", "Node", true, false):
			var nm = str(sp.name)
			var isvfx = nm.contains("_Hit_") or nm.contains("_Block_") or nm.contains("_Clash_") or nm.contains("_Armor_")
			if isvfx:
				var vg = sp.get_node_or_null("Graphics")
				if vg != null and vg.visible:
					line.append("VFX " + nm + " pos=" + str(vg.global_position) + " scale=" + str(vg.scale))
		for sp in r.find_children("*Spawnable*", "Node", true, false):
			var sg = sp.get_node_or_null("Graphics")
			if sg != null and (sg.visible or abs(sg.global_position.x) > 0.02):
				line.append(str(sp.name) + " vis=" + str(sg.visible) + " pos=" + str(sg.global_position))
		var fg2 = find_named(r, "0_Fighter_Bilal")
		var fpos = "?"
		if fg2 != null:
			var g2 = fg2.get_node_or_null("Graphics")
			if g2 != null: fpos = str(g2.global_position.x)
		print("PROJ f=", f, " bilalX=", fpos, " ", line)
	if f >= 348 and f <= 362:
		get_viewport().get_texture().get_image().save_png("/tmp/proj_f" + str(f) + ".png")
	if f == 400:
		get_tree().quit()
