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
# is real RoomDiscovery broadcast + join + ack. Three rounds are driven:
#   1. discovery by code, mirror selections, synced match (frame 300)
#   2. rematch voted by the JOINER first, host answers seconds later, the
#      reloaded match syncs again (frame 180) -- the order that used to
#      strand the joiner on the host's old match socket
#   3. both leave to the lobby, discovery again, then the joiner finishes
#      character select and enters the match a full 20s before the host:
#      its dial must still be alive when the host finally arrives (the old
#      fixed attempt budget gave up after ~10s), and the match syncs.
# Markers the shell script greps for:
#   DISCOVERY_OK / MATCH_SYNCED / REMATCH_SYNCED / REJOIN_SYNCED role=<r>
#   NETPLAY_FAIL role=<r> reason=<...>
# Exit code 0 only after REJOIN_SYNCED.

const DISCOVERY_TIMEOUT := 45.0
const PHASE_TIMEOUT := 300.0
const SYNC_FRAME_TARGET := 300
const RESYNC_FRAME_TARGET := 180
const HOST_SELECT_DELAY := 20.0

var role := 0
var room_code := "4242"
var ms = null
var elapsed := 0.0
var phase := 0 # 0 first match, 1 rematch, 2 leave+rejoin
var phase_started := 0.0
var lobby_pressed_at := -1.0
var discovery_done := false
var finished := false
var did := {}
var last_status := ""
var last_scene := ""
var match_scene_id := 0
var select_entered_at := -1.0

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
	print("NETPLAY_FAIL role=", role, " reason=", reason, " phase=", phase,
		" scene=", last_scene, " status='", last_status, "'")
	get_tree().quit(1)

func atap(a: String) -> void:
	Input.action_press(a)
	await get_tree().process_frame
	await get_tree().process_frame
	Input.action_release(a)

func sim_frame(r: Node) -> int:
	var sim := label_text(r, "Simulation_Info")
	if sim.contains("("):
		return int(sim.split(" ")[0])
	return -1

func _process(delta: float) -> void:
	if finished:
		return
	elapsed += delta
	var r = get_tree().current_scene
	if r == null:
		return
	last_scene = str(r.name)
	var t = tops(r)
	var frame := sim_frame(r)

	if elapsed - phase_started > PHASE_TIMEOUT:
		fail("phase_timeout")
		return

	# --- discovery result, both lobby visits: leaving the lobby means
	# Proceed() ran, which here can only happen through discovery.
	if lobby_pressed_at >= 0.0 and not discovery_done:
		var st := lobby_status(r)
		if st != "":
			last_status = st
		if last_scene != "Lobby":
			discovery_done = true
			print("DISCOVERY_OK role=", role, " phase=", phase,
				" scene=", last_scene, " status='", last_status, "'")
		elif elapsed - lobby_pressed_at > DISCOVERY_TIMEOUT:
			fail("discovery_timeout")
			return

	# --- round 1: synced match, then the joiner votes rematch first.
	if phase == 0 and discovery_done and frame >= SYNC_FRAME_TARGET:
		print("MATCH_SYNCED role=", role, " frame=", frame,
			" sim='", label_text(r, "Simulation_Info"), "'")
		phase = 1
		phase_started = elapsed
		match_scene_id = r.get_instance_id()
		print("NETPLAY: rematch round, joiner votes first")
		return

	if phase == 1:
		# Joiner votes at +1s, host answers at +4s: the order that used to
		# connect the joiner to the host's old socket and strand it there.
		var vote_at := 1.0 if role == 1 else 4.0
		if elapsed - phase_started >= vote_at and once("rematch_vote"):
			var gm = find_named(r, "GameManager")
			if gm == null or not gm.has_method("RequestRematch"):
				fail("rematch_method_missing")
				return
			print("NETPLAY: voting rematch role=", role)
			gm.call("RequestRematch")
		# The reloaded match is a new scene instance; its frame counter
		# climbing again proves the rematch session synced.
		if r.get_instance_id() != match_scene_id and frame >= RESYNC_FRAME_TARGET:
			print("REMATCH_SYNCED role=", role, " frame=", frame,
				" sim='", label_text(r, "Simulation_Info"), "'")
			phase = 2
			phase_started = elapsed
			discovery_done = false
			lobby_pressed_at = -1.0
			select_entered_at = -1.0
			did.erase("lobby")
			print("NETPLAY: leaving to lobby for rejoin round")
			var gm2 = find_named(r, "GameManager")
			if gm2 == null or not gm2.has_method("LeaveMatch"):
				fail("leave_method_missing")
				return
			gm2.call("LeaveMatch")
			return

	# --- round 3: rejoin synced after the host's long select delay.
	if phase == 2 and discovery_done and frame >= RESYNC_FRAME_TARGET:
		finished = true
		print("REJOIN_SYNCED role=", role, " frame=", frame,
			" sim='", label_text(r, "Simulation_Info"), "'")
		get_tree().quit(0)
		return

	# --- drive the menus.
	if Engine.get_process_frames() % 10 != 0:
		return
	if phase == 0 and "MainMenu" in t and once("versus"):
		var mm = find_named(r, "MainMenu")
		if mm == null or not mm.has_method("_OnVersusButtonPressed"):
			fail("csharp_assembly_not_loaded")
			return
		mm.call("_OnVersusButtonPressed")
		if ms:
			ms.SelectedMode = 2
	elif phase == 0 and "MatchSettings" in t and once("go"):
		if ms:
			ms.SelectedMode = 2
		find_named(r, "MatchSettings").call("_OnGoButtonPressed")
	elif phase == 0 and t.any(func(x): return "InputSelect" in x):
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
		if edits.size() > 0:
			edits[0].set("text", "")
		if edits.size() > 1:
			edits[1].set("text", room_code)
		var btn = find_named(r, "HostButton" if role == 0 else "JoinButton")
		print("NETPLAY: lobby, pressing ", "HOST" if role == 0 else "JOIN",
			" code=", room_code, " address=<empty> phase=", phase)
		lobby_pressed_at = elapsed
		if btn:
			btn.emit_signal("pressed")
		else:
			fail("lobby_button_missing")
	elif t.any(func(x): return "Select" in x):
		# Mirror choices both rounds. In the rejoin round the host waits
		# HOST_SELECT_DELAY before accepting, so the joiner sits in the match
		# dialling a port nobody listens on yet, well past the old ~10s budget.
		if select_entered_at < 0.0:
			select_entered_at = elapsed
			print("NETPLAY: select entered role=", role, " phase=", phase)
		if phase == 2 and role == 0 and elapsed - select_entered_at < HOST_SELECT_DELAY:
			return
		if Engine.get_process_frames() % 20 == 0:
			atap("k1_accept")
			atap("k2_accept")

	var sim := label_text(r, "Simulation_Info")
	if sim != "" and Engine.get_process_frames() % 90 == 0:
		print("NETPLAY role=", role, " phase=", phase, " scene=", last_scene,
			" sim='", sim, "'")
