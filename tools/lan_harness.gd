extends Node

# Drives two instances of the game into an online match over loopback so the LAN wiring
# (lobby -> addresses -> rollback manager) can be tested on one machine.
# NIZAL_ROLE=0 hosts (port 7001), NIZAL_ROLE=1 joins (port 7002).

var f := 0
var did := {}
var role := 0
var ms = null

func _ready() -> void:
	role = int(OS.get_environment("NIZAL_ROLE"))
	ms = load("res://MatchSettings.tres")
	var stage = OS.get_environment("NIZAL_STAGE")
	if stage != "" and ms != null:
		ms.SelectedStage = load(stage)
		print("LAN: stage overridden to ", stage)
	print("LAN: role=", role, " mode=", ms.SelectedMode if ms else -1)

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

func find_type(root: Node, ty: String) -> Node:
	var all = root.find_children("*", ty, true, false)
	return all[0] if all.size() > 0 else null

func tops(r: Node) -> Array:
	var vis := []
	for n in r.find_children("*", "Control", true, false):
		if n.visible and n.get_parent() == r:
			vis.append(str(n.name))
	return vis

func label_text(root: Node, nm: String) -> String:
	var n = find_named(root, nm)
	if n == null: return ""
	return str(n.get("text"))

func _process(_d: float) -> void:
	f += 1
	var r = get_tree().current_scene
	if r == null: return
	var t = tops(r)

	if f % 10 == 0:
		if "MainMenu" in t and once("versus"):
			find_named(r, "MainMenu").call("_OnVersusButtonPressed")
			if ms: ms.SelectedMode = 2
		elif "MatchSettings" in t and once("go"):
			if ms: ms.SelectedMode = 2
			find_named(r, "MatchSettings").call("_OnGoButtonPressed")
		elif t.any(func(x): return "InputSelect" in x):
			if once("devs"):
				var ism = find_named(r, "InputSelect")
				if ism:
					ism.call("_onButton_P1_Pressed")
					ism.call("_onButton_P2_Pressed")
			elif f % 20 == 0:
				atap("k1_accept")
				atap("k2_accept")
		elif str(r.name) == "Lobby" and once("lobby"):
			var edits = r.find_children("*", "LineEdit", true, false)
			var addr = OS.get_environment("NIZAL_ADDR")
			if addr == "": addr = "127.0.0.1"
			if edits.size() > 0: edits[0].set("text", addr)
			var room = OS.get_environment("NIZAL_ROOM")
			if edits.size() > 1 and room != "": edits[1].set("text", room)
			var btn = find_named(r, "HostButton" if role == 0 else "JoinButton")
			print("LAN: lobby found, pressing ", "HOST" if role == 0 else "JOIN")
			if btn: btn.emit_signal("pressed")
		elif t.any(func(x): return "Select" in x):
			if f % 20 == 0:
				atap("k1_accept")
				atap("k2_accept")

	if f in [190, 210, 240, 280]:
		var img = get_viewport().get_texture().get_image()
		img.save_png("/tmp/lan_match_%d_%d.png" % [role, f])
		print("LAN: screenshot f=", f, " role=", role)
	if f % 15 == 0:
		var sim = label_text(r, "Simulation_Info")
		var ping = label_text(r, "PingInfo")
		var rb = label_text(r, "RollbackInfo")
		print("LAN f=", f, " scene=", str(r.name), " sim='", sim, "' ping='", ping, "' rb='", rb, "'")
