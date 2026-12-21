extends Node

# Two-peer LAN netplay test harness (CI only, lives under tools/ so the APK
# export excludes it; the CI script registers it as an autoload in a scratch
# copy and removes tools/* from the export exclude filter there).
#
# One instance per peer, role from the environment:
#   NIZAL_ROLE=0  host   (game port 7001)
#   NIZAL_ROLE=1  joiner (game port 7002)
#   NIZAL_ROOM=4242      fixed room code both sides use
#
# The address field is left EMPTY on purpose: the only way out of the lobby
# is real RoomDiscovery broadcast + join + ack. Markers the shell script
# greps for:
#   DISCOVERY_OK role=<r> status='<lobby status text>'
#   MATCH_SYNCED role=<r> frame=<n> sim='<Simulation_Info text>'
#   NETPLAY_FAIL role=<r> reason=<...>
# Exit code 0 only after MATCH_SYNCED.

const DISCOVERY_TIMEOUT := 45.0
const MATCH_TIMEOUT := 240.0
const SYNC_FRAME_TARGET := 300

var role := 0
var room_code := "4242"
var ms = null
var elapsed := 0.0
var lobby_pressed_at := -1.0
var discovery_done := false
var finished := false
var did := {}
var last_status := ""
var last_scene := ""

func _ready() -> void:
	role = int(OS.get_environment("NIZAL_ROLE"))
	var env_code := OS.get_environment("NIZAL_ROOM")
	if env_code != "":
		room_code = env_code
	ms = load("res://MatchSettings.tres")
	print("NETPLAY: start role=", role, " room=", room_code)

func once(key: String) -> bool:
	if did.has(key):
		return false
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

func label_text(root: Node, nm: String) -> String:
	var n = find_named(root, nm)
	if n == null:
		return ""
	return str(n.get("text"))

func lobby_status(r: Node) -> String:
	# Status label is unnamed; take the label whose text mentions the room,
	# hosting, searching, joining or the fallback wording.
	for n in r.find_children("*", "Label", true, false):
		var t := str(n.get("text"))
		if t.contains("Hosting room") or t.contains("Searching for room") \
				or t.contains("Found room") or t.contains("Player joined") \
				or t.contains("not found") or t.contains("did not answer") \
				or t.contains("Could not open"):
			return t
	return ""

func fail(reason: String) -> void:
	if finished:
		return
	finished = true
	print("NETPLAY_FAIL role=", role, " reason=", reason,
		" scene=", last_scene, " status='", last_status, "'")
	get_tree().quit(1)

func atap(a: String) -> void:
	Input.action_press(a)
	await get_tree().process_frame
	await get_tree().process_frame
	Input.action_release(a)

func _process(delta: float) -> void:
	if finished:
		return
	elapsed += delta
	var r = get_tree().current_scene
	if r == null:
		return
	last_scene = str(r.name)
	var t = tops(r)

	# --- discovery result: leaving the lobby means Proceed() ran, which in
	# this harness can only happen through discovery (address left empty).
	if lobby_pressed_at >= 0.0 and not discovery_done:
		var st := lobby_status(r)
		if st != "":
			last_status = st
		if last_scene != "Lobby":
			discovery_done = true
			print("DISCOVERY_OK role=", role, " scene=", last_scene,
				" status='", last_status, "'")
		elif elapsed - lobby_pressed_at > DISCOVERY_TIMEOUT:
			fail("discovery_timeout")
			return

	if discovery_done and elapsed > MATCH_TIMEOUT:
		fail("match_timeout")
		return

	# --- drive the menus the same way tools/lan_harness.gd does, except the
	# lobby step types only the room code.
	if int(elapsed * 10.0) % 1 == 0 and Engine.get_process_frames() % 10 == 0:
		if "MainMenu" in t and once("versus"):
			var mm = find_named(r, "MainMenu")
			if mm == null or not mm.has_method("_OnVersusButtonPressed"):
				fail("csharp_assembly_not_loaded")
				return
			mm.call("_OnVersusButtonPressed")
			if ms:
				ms.SelectedMode = 2
		elif "MatchSettings" in t and once("go"):
			if ms:
				ms.SelectedMode = 2
			find_named(r, "MatchSettings").call("_OnGoButtonPressed")
		elif t.any(func(x): return "InputSelect" in x):
			var ism = find_named(r, "InputSelect")
			if ism == null:
				ism = find_named(r, "InputSelectMenu")
			if once("devs"):
				if ism:
					ism.call("_onButton_P1_Pressed")
					ism.call("_onButton_P2_Pressed")
			elif Engine.get_process_frames() % 20 == 0:
				atap("k1_accept")
				atap("k2_accept")
		elif last_scene == "Lobby" and once("lobby"):
			var edits = r.find_children("*", "LineEdit", true, false)
			# edits[0] = address fallback: MUST stay empty.
			if edits.size() > 0:
				edits[0].set("text", "")
			if edits.size() > 1:
				edits[1].set("text", room_code)
			var btn = find_named(r, "HostButton" if role == 0 else "JoinButton")
			print("NETPLAY: lobby, pressing ", "HOST" if role == 0 else "JOIN",
				" code=", room_code, " address=<empty>")
			lobby_pressed_at = elapsed
			if btn:
				btn.emit_signal("pressed")
			else:
				fail("lobby_button_missing")
		elif t.any(func(x): return "Select" in x):
			# Mirror choices: both peers accept the default fighter/stage so
			# the match fingerprint matches on both sides.
			if Engine.get_process_frames() % 20 == 0:
				atap("k1_accept")
				atap("k2_accept")

	# --- match evidence: Simulation_Info shows
	# "<frame> (<remote frame> | <advantage> | <remote advantage>) || ..."
	# online. Frame advancing past the target with a remote frame present
	# means the rollback session is exchanging inputs, not running offline.
	var sim := label_text(r, "Simulation_Info")
	if sim != "" and Engine.get_process_frames() % 30 == 0:
		print("NETPLAY role=", role, " scene=", last_scene, " sim='", sim, "'")
	if discovery_done and sim.contains("("):
		var frame := int(sim.split(" ")[0])
		if frame >= SYNC_FRAME_TARGET:
			finished = true
			print("MATCH_SYNCED role=", role, " frame=", frame, " sim='", sim, "'")
			get_tree().quit(0)
