extends Node

var f := 0
var did := {}
var got_settings := false
var got_select := false
var got_stage := false
var stage_at := -1
var match_at := -1
var paused_at := -1
var unpaused := false
var got_win := false
var msres = null
var rr_at := -1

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

func rect_hash(r: Node) -> int:
	var parts := []
	for n in r.find_children("*", "Control", true, false):
		parts.append("%s|%.1f,%.1f|%.1f,%.1f" % [str(n.get_path()), n.position.x, n.position.y, n.size.x, n.size.y])
	parts.sort()
	return str(parts).hash()

func layout_runs(r: Node) -> int:
	for n in r.find_children("*", "", true, false):
		if n.get("LayoutRuns") != null: return int(n.get("LayoutRuns"))
	return -1

func sel_tick() -> void:
	var r = get_tree().current_scene
	if r == null: return
	var t := tops(r)
	if f == 70:
		print("SEL tops at 70: ", t)
	if "MainMenu" in t and not has_meta("versus"):
		set_meta("versus", true)
		find_named(r, "MainMenu").call("_OnVersusButtonPressed")
	elif "MatchSettings" in t and not has_meta("go"):
		set_meta("go", true)
		find_named(r, "MatchSettings").call("_OnGoButtonPressed")
	elif t.any(func(x): return "InputSelect" in x):
		var ism = find_named(r, "InputSelect")
		if once("p1dev") and ism: ism.call("_onButton_P1_Pressed")
		elif once("p2dev") and ism: ism.call("_onButton_P2_Pressed")
		else: tap("k1_accept"); tap("k2_accept")
	elif t.any(func(x): return "CharacterSelect" in x):
		if not has_meta("char_at"): set_meta("char_at", f)
		var c := int(get_meta("char_at"))
		if f == c + 40 or f == c + 160:
			print("SEL char f=", f, " runs=", layout_runs(r), " hash=", rect_hash(r))
			shot("/tmp/sel_char_%d.png" % (f - c))
		if f == c + 170:
			tap("k1_accept"); tap("k2_accept")
	elif t.any(func(x): return "StageSelect" in x):
		if not has_meta("stage_at"): set_meta("stage_at", f)
		var g := int(get_meta("stage_at"))
		if f == g + 40 or f == g + 160:
			print("SEL stage f=", f, " runs=", layout_runs(r), " hash=", rect_hash(r))
			shot("/tmp/sel_stage_%d.png" % (f - g))
		if f == g + 200:
			get_tree().quit()

var insel_back_at := -1
func insel_tick() -> void:
	var r = get_tree().current_scene
	if r == null: return
	var t := tops(r)
	if f == 30:
		find_named(r, "MainMenu").call("_OnVersusButtonPressed")
	elif f == 45 and "MatchSettings" in t:
		find_named(r, "MatchSettings").call("_OnGoButtonPressed")
	elif t.any(func(x): return "InputSelect" in x) and insel_back_at < 0:
		insel_back_at = f
	elif insel_back_at > 0 and f == insel_back_at + 20:
		print("INSEL before back, visible: ", t)
		get_tree().root.propagate_notification(1007)
	elif insel_back_at > 0 and f == insel_back_at + 40:
		print("INSEL after back, visible: ", tops(r))
		get_tree().quit()

func tops(r: Node) -> Array:
	var vis := []
	for n in r.find_children("*", "Control", true, false):
		if n.visible and n.get_parent() == r:
			vis.append(str(n.name))
	return vis

func shot(path: String) -> void:
	get_viewport().get_texture().get_image().save_png(path)
	print("SHH f=", f, " saved ", path)

func _ready() -> void:
	await get_tree().process_frame
	get_window().size = Vector2i(2340, 1080)
	var ms = load("res://MatchSettings.tres")
	msres = ms
	if ms != null:
		ms.set("TimeLimit", 3)
		ms.set("RoundsToWin", 1)
		print("SHH match settings: timelimit=", ms.get("TimeLimit"), " rounds=", ms.get("RoundsToWin"))
	await get_tree().process_frame
	print("SHH window=", DisplayServer.window_get_size())

func _process(_d: float) -> void:
	f += 1
	if OS.get_environment("SEL") != "":
		sel_tick()
		return
	if OS.get_environment("INSEL") != "":
		insel_tick()
		return
	var r = get_tree().current_scene
	if r == null: return
	var t := tops(r)
	var in_stage : bool = t.any(func(x): return "StageSelect" in x)
	var in_select : bool = t.any(func(x): return "CharacterSelect" in x)
	var in_match : bool = t.size() == 0
	if f == 15:
		shot("/tmp/ship_menu.png")
	if "MatchSettings" in t and not got_settings and f > 20:
		got_settings = true
		shot("/tmp/ship_settings.png")
	if in_select and not got_select and f > 60:
		got_select = true
		shot("/tmp/ship_select.png")
	if in_select and f in [82, 90, 98, 106, 114]:
		shot("/tmp/ship_select_%d.png" % f)
	if in_stage and not got_stage:
		got_stage = true; stage_at = f
	if in_stage and f == stage_at + 10:
		shot("/tmp/ship_stage.png")
	if in_match and match_at < 0:
		match_at = f
		print("SHH match started at f=", match_at)
	if match_at > 0 and OS.get_environment("RESULT") != "" and not has_meta("killed") and f == match_at + 60:
		set_meta("killed", true)
		set_meta("killed_at", f)
		var target := int(OS.get_environment("KILL"))
		var gm2 = r.get_node_or_null("GameManager")
		if gm2 != null:
			var live2 = gm2.get("Match")
			if live2 != null: live2.set("TimeLimit", 5)
			for kid in gm2.get_children():
				var want := "%d_Fighter_Bilal" % target
				if str(kid.name) != want: continue
				var par = kid.get("Parameters")
				if par == null: continue
				var hp = par.get("Health")
				if hp == null: continue
				print("SHH zeroing ", kid.name, " health was ", hp.get("CurrentValue"))
				hp.set("CurrentValue", 0)
				hp.set("LostValue", hp.get("MaxValue"))
				print("SHH zeroed, now ", hp.get("CurrentValue"))
		#The default mode clamps a fighter back to 1 HP, so a forced KO needs CanKO on for this run only.
		#The match manager is at Root/GameManager; its Match resource is the live one the round reads.
		var gm = r.get_node_or_null("GameManager")
		print("SHH GameManager node: ", gm)
		if gm != null:
			var live = gm.get("Match")
			print("SHH live Match: ", live)
			if live != null:
				var gms = live.get("SelectedModeSettings")
				if gms != null:
					gms.set("CanKO", true)
					var mon0 = r.get_node_or_null("GameMonitor")
					if mon0 != null:
						mon0.set("RoundsToWin", 1)
						print("SHH live RoundsToWin=", mon0.get("RoundsToWin"))
					print("SHH live CanKO=", gms.get("CanKO"))
		var hs := []
		for n in r.find_children("*", "", true, false):
			var sc = n.get_script()
			if sc != null and "SakugaHealth" in str(sc.get_global_name()):
				hs.append(n)
		print("SHH health nodes: ", hs.size(), " target ", target)
		if hs.size() > target:
			print("SHH health before ", hs[target].get("CurrentValue"))
			hs[target].set("CurrentValue", 0)
			hs[target].set("LostValue", hs[target].get("MaxValue"))
	if match_at > 0 and f == match_at + 20 and OS.get_environment("TREE") != "":
		for n in r.find_children("*", "", true, false):
			var sc2 = n.get_script()
			var cls = str(sc2.get_global_name()) if sc2 != null else ""
			if cls != "":
				print("TREE ", n.get_path(), " :: ", cls)
	if has_meta("killed") and f < int(get_meta("killed_at")) + 200:
		var mon2 = r.get_node_or_null("GameMonitor")
		if mon2 != null:
			var cards2 = mon2.get("Cards")
			print("TRACE f=", f, " state=", mon2.get("MatchState"), " winner=", mon2.get("RoundWinner"), " round=", mon2.get("CurrentRound"), " rtw=", mon2.get("RoundsToWin"), " vc=", mon2.get("VictoryCounter"), " anim=", cards2.get("CurrentAnimation") if cards2 else "?", " cframe=", cards2.get("Frame") if cards2 else "?")
			var st2 := int(mon2.get("MatchState"))
			if cards2 != null and int(cards2.get("CurrentAnimation")) >= 0 and not has_meta("kocard"):
				set_meta("kocard", f)
				print("SHH round card animation ", cards2.get("CurrentAnimation"), " at f=", f)
			if has_meta("kocard") and not has_meta("kocard_shot") and f == int(get_meta("kocard")) + 10:
				set_meta("kocard_shot", true)
				shot("/tmp/ship_kocard_" + OS.get_environment("KILL") + ".png")
			if st2 == 9 and not has_meta("state9_at"):
				set_meta("state9_at", f)
			if has_meta("state9_at") and not has_meta("results_shot") and f == int(get_meta("state9_at")) + 30:
				set_meta("results_shot", true)
				print("SHH results screen at f=", f)
				shot("/tmp/ship_results_" + OS.get_environment("KILL") + ".png")
			if st2 >= 8 and not has_meta("outro_shot"):
				set_meta("outro_shot", f)
				print("SHH match outro/results at f=", f, " state=", st2)
				shot("/tmp/ship_match_end.png")
	if match_at > 0 and f == match_at + 95:
		var gm3 = r.get_node_or_null("GameManager")
		if gm3 != null:
			for kid in gm3.get_children():
				if str(kid.name) != "%d_Fighter_Bilal" % int(OS.get_environment("KILL")): continue
				var hp3 = kid.get("Parameters").get("Health")
				print("SHH health 35 frames later: ", hp3.get("CurrentValue"))
		var mon = r.get_node_or_null("GameMonitor")
		if mon != null:
			print("SHH monitor state=", mon.get("MatchState"), " winner=", mon.get("RoundWinner"), " clock=", mon.get("Clock"))
	if in_stage and stage_at > 0 and f == stage_at + 30:
		var frame = find_named(r, "StageCardFrame")
		var art = find_named(r, "StagePortrait")
		if art == null:
			for cand in r.find_children("*", "TextureRect", true, false):
				if "StageSelectedRender" in str(cand.name) or str(cand.name) == "StagePortrait": art = cand
		print("CARD frame=", frame.global_position if frame else "?", " size=", frame.size if frame else "?", " art=", art.global_position if art else "?", " size=", art.size if art else "?")
	if match_at > 0:
		var gm5 = r.get_node_or_null("GameMonitor")
		if gm5 != null and int(gm5.get("MatchState")) == 3 and rr_at < 0: rr_at = f
	if rr_at > 0 and f == rr_at + 10 and not has_meta("back1"):
		set_meta("back1", true)
		get_tree().root.propagate_notification(1007)
		await get_tree().process_frame
		var pm1 = find_named(r, "PauseMenu")
		print("BACK1 pause visible=", pm1.visible if pm1 else "no node", " state=", r.get_node("GameMonitor").get("MatchState"))
	if rr_at > 0 and f == rr_at + 25 and not has_meta("hpchk"):
		set_meta("hpchk", true)
		var gmx = r.get_node_or_null("GameManager")
		if gmx != null:
			var hp := []
			for kid in gmx.get_children():
				if str(kid.name).contains("Fighter_"):
					hp.append(str(kid.get("Parameters").get("Health").get("CurrentValue")) + "/" + str(kid.get("Parameters").get("Health").get("MaxValue")))
			print("HITS health after 25 frames of fight: ", hp)
	if rr_at > 0 and f == rr_at + 25 and not has_meta("back2"):
		set_meta("back2", true)
		get_tree().root.propagate_notification(1007)
		await get_tree().process_frame
		var pm2 = find_named(r, "PauseMenu")
		print("BACK2 pause visible=", pm2.visible if pm2 else "no node")
	if match_at > 0 and f == match_at + 50:
		shot("/tmp/ship_match.png")
	if match_at > 0 and OS.get_environment("RESULT") == "" and paused_at < 0 and f == match_at + 80:
		paused_at = f
		tap("pause")
	if paused_at > 0 and f == paused_at + 10:
		var pm = find_named(r, "PauseMenu")
		print("SHH pause menu visible=", pm.visible if pm else "no node")
		shot("/tmp/ship_pause.png")
	if paused_at > 0 and not unpaused and f == paused_at + 16:
		unpaused = true
		tap("pause")
	if match_at > 0 and not has_meta("win_at"):
		var mon4 = r.get_node_or_null("GameMonitor")
		if mon4 != null:
			var cards4 = mon4.get("Cards")
			if cards4 != null:
				var anim := int(cards4.get("CurrentAnimation"))
				if anim == 4 or anim == 5:
					set_meta("win_at", f)
					set_meta("win_name", "P1WinCard" if anim == 4 else "P2WinCard")
					print("SHH win card animation ", anim, " started at f=", f)
	if has_meta("win_at") and f == int(get_meta("win_at")) + 40:
		got_win = true
		shot("/tmp/ship_win.png")
	if has_meta("results_shot") and f == int(get_meta("results_shot")) + 20:
		get_tree().quit()
	if f % 8 == 0:
		if f > 40 and "MainMenu" in t and once("versus"):
			find_named(r, "MainMenu").call("_OnVersusButtonPressed")
		elif f > 40 and "MatchSettings" in t and once("go"):
			var mset = find_named(r, "MatchSettings")
			var op = mset.get("TimeLimitOp")
			var gm0 = r.get_node_or_null("GameManager")
			var mres = gm0.get("Match") if gm0 != null else null
			for idx in [0, 3, 4, 5, 6]:
				op.set("selected", idx)
				mset.call("_OnGoButtonPressed")
				print("TL idx=", idx, " text=", op.get_item_text(idx), " -> TimeLimit=", msres.get("TimeLimit") if msres != null else "?")
				mset.set("visible", true)
			op.set("selected", 4)
			mset.call("_OnGoButtonPressed")
		elif t.any(func(x): return "InputSelect" in x):
			var ism = find_named(r, "InputSelect")
			if once("p1dev") and ism: ism.call("_onButton_P1_Pressed")
			elif once("p2dev") and ism: ism.call("_onButton_P2_Pressed")
			else: tap("k1_accept"); tap("k2_accept")
		elif in_select and not in_stage and f >= 100:
			if not has_meta("pal2"):
				var ssel = null
				for cand in r.find_children("*", "", true, false):
					if "CharacterSelect" in str(cand.name): ssel = cand
				if ssel != null:
					ssel.set("P2ColorSelected", 1)
					set_meta("pal2", true)
					print("SHH P2 palette index=", ssel.get("P2ColorSelected"))
			tap("k1_accept"); tap("k2_accept")
		elif in_stage and f >= stage_at + 20 and f % 16 == 0:
			tap("k1_accept"); tap("k2_accept")
	if f > 900:
		print("SHH timed out at f=", f)
		get_tree().quit()
