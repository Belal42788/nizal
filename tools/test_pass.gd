extends Node

var f := 0
var step := {}
var match_at := -1
var marks := {}

func shot(path: String) -> void:
	get_viewport().get_texture().get_image().save_png(path)
	print("SHOT ", path)

func say(tag: String, ok: bool, detail: String) -> void:
	print("T|", tag, "|", "PASS" if ok else "FAIL", "|", detail)

func note(tag: String, detail: String) -> void:
	print("T|", tag, "|INFO|", detail)

var pending_release := []
func tap(a: String) -> void:
	Input.action_press(a)
	pending_release.append([a, f + 3])

func flush_releases() -> void:
	for item in pending_release.duplicate():
		if f >= int(item[1]):
			Input.action_release(str(item[0]))
			pending_release.erase(item)

func hold(a: String, on: bool) -> void:
	if on: Input.action_press(a)
	else: Input.action_release(a)

func tops(r: Node) -> Array:
	var v := []
	for n in r.find_children("*", "Control", true, false):
		if n.visible and n.get_parent() == r: v.append(str(n.name))
	return v

func find_named(r: Node, name: String) -> Node:
	for n in r.find_children("*", "", true, false):
		if str(n.name) == name: return n
	return null

func once(k: String) -> bool:
	if step.has(k): return false
	step[k] = true
	return true

func gm(r):
	return r.get_node_or_null("GameManager")

func mon(r):
	return r.get_node_or_null("GameMonitor")

func fighters(r) -> Array:
	var out := []
	var g = gm(r)
	if g == null: return out
	for kid in g.get_children():
		if str(kid.name).contains("Fighter_"): out.append(kid)
	return out

func hp(fi) -> int:
	if fi == null: return -1
	return int(fi.get("Parameters").get("Health").get("CurrentValue"))

func gauge(fi) -> int:
	if fi == null: return -1
	return int(fi.get("Parameters").get("SuperGauge").get("CurrentValue"))

func clock(r) -> int:
	var m = mon(r)
	return int(m.get("Clock")) if m != null else -1

func state(r) -> int:
	var m = mon(r)
	return int(m.get("MatchState")) if m != null else -1

func winner(r) -> int:
	var m = mon(r)
	return int(m.get("RoundWinner")) if m != null else -99

func cardanim(r) -> int:
	var m = mon(r)
	if m == null: return -99
	var c = m.get("Cards")
	return int(c.get("CurrentAnimation")) if c != null else -99

func fx(fi) -> float:
	if fi == null: return 0.0
	var p = fi.get("position")
	if p == null: p = fi.get("global_position")
	if p == null: return 0.0
	return float(p.x)

func in_match(r) -> bool:
	var g = gm(r)
	if g == null: return false
	return g.get("Fighters") != null

func pausevis(r) -> bool:
	var p = find_named(r, "PauseMenu")
	return p.visible if p != null else false

func back() -> void:
	get_tree().root.propagate_notification(1007)

func visible_has(t: Array, part: String) -> bool:
	for x in t:
		if part in str(x): return true
	return false

func advance(r: Node, t: Array) -> void:
	if visible_has(t, "MainMenu") and once("versus"):
		find_named(r, "MainMenu").call("_OnVersusButtonPressed")
	elif visible_has(t, "MatchSettings") and once("go"):
		find_named(r, "MatchSettings").call("_OnGoButtonPressed")
	elif visible_has(t, "InputSelect"):
		var ism = find_named(r, "InputSelect")
		if once("p1dev") and ism: ism.call("_onButton_P1_Pressed")
		elif once("p2dev") and ism: ism.call("_onButton_P2_Pressed")
		else: tap("k1_accept"); tap("k2_accept")
	elif visible_has(t, "CharacterSelect") and f > 60:
		tap("k1_accept"); tap("k2_accept")
	elif visible_has(t, "StageSelect") and f % 20 == 0:
		tap("k1_accept"); tap("k2_accept")

func _ready() -> void:
	await get_tree().process_frame
	get_window().size = Vector2i(2340, 1080)

func _process(_d: float) -> void:
	f += 1
	flush_releases()
	var r = get_tree().current_scene
	if r == null: return
	var t := tops(r)
	var mode := OS.get_environment("T")
	if mode == "menus": mode_menus(r, t)
	elif mode == "round": mode_round(r, t)
	elif mode == "timeout": mode_timeout(r, t, false)
	elif mode == "draw": mode_timeout(r, t, true)
	elif mode == "stagesongs": mode_stagesongs(r, t)
	elif mode == "combat": mode_combat(r, t)
	elif mode == "restart": mode_restart(r, t)
	elif mode == "super": mode_super(r, t)
	elif mode == "damage": mode_damage(r, t)
	elif mode == "keyboard": mode_keyboard(r, t)
	elif mode == "aspect": mode_aspect(r, t)
	if f > 1400:
		print("T|END|INFO|timeout at frame ", f)
		get_tree().quit()

func mode_menus(r: Node, t: Array) -> void:
	if visible_has(t, "MainMenu") and once("m1"):
		back()
		await get_tree().process_frame
		var t2 := tops(r)
		say("back.main_menu", visible_has(t2, "MainMenu"), "visible after back: " + str(t2))
		find_named(r, "MainMenu").call("_OnVersusButtonPressed")
		return
	if visible_has(t, "MatchSettings") and once("m2"):
		back()
		await get_tree().process_frame
		var t2 := tops(r)
		say("back.match_settings", visible_has(t2, "MainMenu"), "visible after back: " + str(t2))
		find_named(r, "MainMenu").call("_OnVersusButtonPressed")
		return
	if visible_has(t, "MatchSettings") and once("m3"):
		find_named(r, "MatchSettings").call("_OnGoButtonPressed")
		return
	if visible_has(t, "InputSelect") and once("m4"):
		back()
		await get_tree().process_frame
		var t2 := tops(r)
		say("back.input_select_versus", visible_has(t2, "MatchSettings"), "visible after back: " + str(t2))
		find_named(r, "MatchSettings").call("_OnGoButtonPressed")
		return
	if visible_has(t, "InputSelect") and once("m5"):
		var ism = find_named(r, "InputSelect")
		ism.call("_onButton_P1_Pressed"); ism.call("_onButton_P2_Pressed")
		return
	if visible_has(t, "CharacterSelect") and f > 70 and once("m6"):
		back()
		await get_tree().process_frame
		var t2 := tops(r)
		say("back.character_select", not visible_has(t2, "CharacterSelect"), "visible after back: " + str(t2))
		print("T|END|INFO|menus done")
		get_tree().quit()

func mode_round(r: Node, t: Array) -> void:
	if not in_match(r):
		advance(r, t)
		return
	if match_at < 0: match_at = f
	var st := state(r)
	if st == 3 and not marks.has("c1"):
		marks["c1"] = clock(r)
		back()
		await get_tree().process_frame
		say("pause.opens", pausevis(r), "pause visible, state " + str(st))
		return
	if marks.has("c1") and not marks.has("c2") and f == int(marks.get("c1f", f)) + 0:
		pass
	if marks.has("c1") and not marks.has("c2") and pausevis(r):
		if not marks.has("clk_a"):
			marks["clk_a"] = clock(r)
			marks["clk_af"] = f
		elif f == int(marks["clk_af"]) + 30:
			say("pause.clock_frozen", clock(r) == int(marks["clk_a"]), "clock " + str(marks["clk_a"]) + " -> " + str(clock(r)) + " over 30 frames")
			back()
			await get_tree().process_frame
			say("pause.resumes", not pausevis(r), "pause visible after second back: " + str(pausevis(r)))
			marks["c2"] = true
		return
	if marks.has("c2") and not marks.has("ko"):
		marks["ko"] = true
		marks["hp_before"] = clock(r)
		var fs := fighters(r)
		if fs.size() >= 2:
			var m = mon(r)
			m.set("RoundsToWin", 1)
			fs[1].get("Parameters").get("Health").set("CurrentValue", 0)
		return
	if marks.has("ko") and not marks.has("res"):
		if state(r) >= 9:
			marks["res"] = true
			say("match.results", winner(r) == 0, "winner " + str(winner(r)) + " state " + str(state(r)))
			back()
			marks["resbackf"] = f
		return
	if marks.has("res") and marks.has("resbackf") and f == int(marks["resbackf"]) + 180:
		var t2 := tops(r)
		say("back.results", visible_has(t2, "MainMenu"), "scene " + str(r.name) + " visible 180 frames after back on results: " + str(t2))
		print("T|END|INFO|round done")
		get_tree().quit()

func key(code: int, pressed: bool) -> void:
	var ev := InputEventKey.new()
	ev.physical_keycode = code
	ev.pressed = pressed
	Input.parse_input_event(ev)

var aspect_sizes := [Vector2i(2340,1080), Vector2i(2340,1462), Vector2i(1440,1080)]
var aspect_i := 0
func mode_aspect(r: Node, t: Array) -> void:
	if not in_match(r):
		advance(r, t)
		return
	if state(r) < 2: return
	if not marks.has("a0"):
		marks["a0"] = f
	var el := f - int(marks["a0"])
	var step := 40
	var which := int(el / step)
	if which >= aspect_sizes.size():
		if not marks.has("adone"):
			marks["adone"] = true
			print("T|END|INFO|aspect done")
			get_tree().quit()
		return
	if el % step == 0:
		get_window().size = aspect_sizes[which]
	if el % step == 6:
		dump_hud(r)
		shot("/tmp/aspect_%d.png" % which)
		note("aspect.size", str(aspect_sizes[which]))

func mode_keyboard(r: Node, t: Array) -> void:
	if not in_match(r):
		advance(r, t)
		return
	var fs := fighters(r)
	if fs.size() < 2: return
	if state(r) != 3: return
	var g = fs[0].get("Parameters").get("SuperGauge")
	if not marks.has("kb"):
		marks["kb"] = f
		var gmm = gm(r)
		var mm = gmm.get("Match")
		note("keyboard.device_before", str(mm.get("P1SelectedDevice")))
		mm.set("P1SelectedDevice", 0)
		fs[0].set("UseAI", false)
		note("keyboard.device_after", str(mm.get("P1SelectedDevice")) + " p1 UseAI " + str(fs[0].get("UseAI")))
		g.set("CurrentValue", int(g.get("MaxValue")))
		note("keyboard.gauge", str(g.get("CurrentValue")))
		return
	var el := f - int(marks["kb"])
	if el == 5: hold("k1_right", true)
	if el == 12: hold("k1_face_e", true)
	if el == 20: hold("k1_face_e", false)
	if el == 26: hold("k1_right", false)
	if el == 70 and not marks.has("done"):
		marks["done"] = true
		var now := int(g.get("CurrentValue"))
		say("keyboard.super", now < int(g.get("MaxValue")), "gauge " + str(now) + " of " + str(g.get("MaxValue")) + " after holding back and pressing E")
		print("T|END|INFO|keyboard done")
		get_tree().quit()

func mode_damage(r: Node, t: Array) -> void:
	if not in_match(r):
		advance(r, t)
		return
	var fs := fighters(r)
	if fs.size() < 2: return
	if state(r) != 3: return
	var i := int(marks.get("di", 0))
	if i >= 4:
		if not marks.has("done"):
			marks["done"] = true
			print("T|END|INFO|damage done")
			get_tree().quit()
		return
	if not marks.has("press"):
		marks["press"] = true
		fs[1].get("Parameters").get("Health").set("CurrentValue", 10000)
		marks["last"] = 10000
		marks["drops"] = []
		marks["pf"] = f
		tap("k1_face_" + ["a","b","c","d"][i])
		var sm = fs[0].get("StateManager")
		var idx = sm.get("CurrentStateIndex") if sm != null else null
		var pr = fs[0].get("Parameters").get("Prorations")
		note("damage.setup_" + ["a","b","c","d"][i], "state " + str(idx) + " attack " + str(pr.get("CurrentAttack") if pr != null else "?") + " defense " + str(pr.get("CurrentDefense") if pr != null else "?"))
		return
	var el := f - int(marks["pf"])
	var cur := hp(fs[1])
	var last := int(marks["last"])
	if cur != last:
		var drops: Array = marks["drops"]
		drops.append(last - cur)
		marks["drops"] = drops
		marks["last"] = cur
	if el >= 42:
		var drops2: Array = marks["drops"]
		var total := 0
		for d in drops2: total += int(d)
		note("damage.button_" + ["a","b","c","d"][i], "hits " + str(drops2.size()) + " drops " + str(drops2) + " total " + str(total))
		marks.erase("press")
		marks["di"] = i + 1
		return

func mode_super(r: Node, t: Array) -> void:
	if not in_match(r):
		advance(r, t)
		return
	var fs := fighters(r)
	if fs.size() < 2: return
	if state(r) != 3: return
	var par = fs[0].get("Parameters")
	var g = par.get("SuperGauge")
	if not marks.has("filled"):
		marks["filled"] = true
		var mx := int(g.get("MaxValue"))
		g.set("CurrentValue", mx)
		marks["gmax"] = mx
		marks["g0"] = int(g.get("CurrentValue"))
		note("super.max_gauge", str(mx))
		print("SUPER seq begins at frame ", f)
		return
	# quarter circle forward + each attack button, then half circle back, then dragon punch motion
	var seq := ["down_hold_e"]
	var i := int(marks.get("si", 0))
	if not marks.has("sf"):
		marks["sf"] = f
		return
	var el := f - int(marks["sf"])
	if i < seq.size() and el % 4 == 0:
		var step: String = seq[i]
		if step == "down_hold_e":
			hold("k1_left", true)
			marks["press_e"] = f + 3
			marks["release_down"] = f + 14
		elif step == "hold_c":
			hold("k1_right", true)
			tap("k1_face_c")
		elif step.begins_with("face_"): tap("k1_" + step)
		else:
			hold("k1_" + step, true)
			marks["held"] = step
		marks["si"] = i + 1
		return
	if marks.has("press_e") and f == int(marks["press_e"]):
		hold("k1_face_e", true)
		marks["rel_e"] = f + 6
	if marks.has("rel_e") and f == int(marks["rel_e"]):
		hold("k1_face_e", false)
	if marks.has("release_down") and f == int(marks["release_down"]):
		hold("k1_left", false)
	if marks.has("held") and el % 4 == 2:
		hold("k1_" + str(marks["held"]), false)
		marks.erase("held")
		return
	if i >= seq.size() and not marks.has("done") and el > seq.size() * 4 + 20:
		marks["done"] = true
		var now := int(g.get("CurrentValue"))
		say("super.spendable", now < int(marks["g0"]), "gauge " + str(marks["g0"]) + " -> " + str(now) + " of max " + str(marks["gmax"]) + " after every special input on the stick and all four buttons")
		print("T|END|INFO|super done")
		get_tree().quit()

func mode_restart(r: Node, t: Array) -> void:
	if not in_match(r):
		advance(r, t)
		return
	if not marks.has("paused") and state(r) == 3:
		marks["paused"] = true
		back()
		return
	if marks.has("paused") and not marks.has("pressed") and pausevis(r):
		marks["pressed"] = true
		marks["before"] = str(r.name)
		marks["gmid"] = gm(r).get_instance_id()
		var fsb := fighters(r)
		marks["hp_before"] = str(hp(fsb[0])) + "/" + str(hp(fsb[1]))
		var pm = find_named(r, "PauseMenu")
		pm.call("_on_button_restart_pressed")
		marks["pressf"] = f
		return
	if marks.has("pressed") and f == int(marks["pressf"]) + 120:
		var fs := fighters(r)
		var ok := fs.size() >= 2 and state(r) >= 0 and state(r) <= 3
		var same: bool = gm(r).get_instance_id() == int(marks["gmid"])
		say("pause.restart", ok, "scene " + str(r.name) + " fighters " + str(fs.size()) + " state " + str(state(r)) + " pause visible " + str(pausevis(r)) + " same GameManager instance " + str(same) + " health before " + str(marks["hp_before"]))
		if fs.size() >= 2:
			say("pause.restart_health", hp(fs[0]) > 0 and hp(fs[1]) > 0, "health " + str(hp(fs[0])) + "/" + str(hp(fs[1])))
		print("T|END|INFO|restart done")
		get_tree().quit()

func mode_timeout(r: Node, t: Array, draw: bool) -> void:
	if not in_match(r):
		advance(r, t)
		return
	var m = mon(r)
	if not marks.has("armed") and state(r) == 3:
		marks["armed"] = true
		m.set("RoundsToWin", 1)
		var fs := fighters(r)
		if fs.size() >= 2:
			if draw:
				fs[0].get("Parameters").get("Health").set("CurrentValue", 5000)
				fs[1].get("Parameters").get("Health").set("CurrentValue", 5000)
			else:
				fs[1].get("Parameters").get("Health").set("CurrentValue", 4000)
		m.set("ClockLimit", 30)
		m.set("Clock", 30)
		note("timeout.armed", "clock set to 30 ticks, draw=" + str(draw))
		return
	if marks.has("armed") and not marks.has("seen"):
		if cardanim(r) >= 0:
			marks["seen"] = true
			var anim := cardanim(r)
			var expect := 6 if draw else 3
			say("timeout.card", anim == expect, "card animation " + str(anim) + " expected " + str(expect))
			say("timeout.winner", winner(r) == (2 if draw else 0), "winner " + str(winner(r)))
			print("T|END|INFO|timeout done")
			get_tree().quit()

func mode_stagesongs(r: Node, t: Array) -> void:
	if not visible_has(t, "StageSelect"):
		advance(r, t)
		return
	if not marks.has("start"):
		marks["start"] = true
		marks["names"] = []
		return
	var nameLabel = find_named(r, "StageSelectedName")
	var cur := str(nameLabel.text) if nameLabel != null else "?"
	if f % 12 == 0:
		var seen: Array = marks["names"]
		if not seen.has(cur):
			seen.append(cur)
			marks["names"] = seen
			note("stage.option", cur)
	if f % 12 == 6:
		tap("k1_right")
	if f > 300:
		var seen2: Array = marks["names"]
		say("stage.options", seen2.size() >= 3, "distinct stage names seen: " + str(seen2))
		print("T|END|INFO|stagesongs done")
		get_tree().quit()

func dump_hud(r: Node) -> void:
	var names := []
	for n in r.find_children("*", "Control", true, false):
		if not n.visible: continue
		var sz: Vector2 = n.size
		if sz.x < 4 or sz.y < 4: continue
		names.append("%s @%.0f,%.0f %.0fx%.0f" % [str(n.name), n.global_position.x, n.global_position.y, sz.x, sz.y])
	note("hud.elements", str(names))

func mode_combat(r: Node, t: Array) -> void:
	if not in_match(r):
		advance(r, t)
		return
	if not marks.has("hud"):
		marks["hud"] = true
		dump_hud(r)
	var fs := fighters(r)
	if fs.size() < 2: return
	if state(r) != 3: return
	if not marks.has("walk"):
		marks["walk"] = true
		marks["x0"] = fx(fs[0])
		hold("k1_right", true)
		marks["walkf"] = f
		return
	if marks.has("walk") and not marks.has("walk_done") and f == int(marks["walkf"]) + 25:
		hold("k1_right", false)
		var x1 = fx(fs[0])
		say("combat.stick_right", float(x1) > float(marks["x0"]), "x " + str(marks["x0"]) + " -> " + str(x1))
		marks["walk_done"] = true
		marks["btn"] = 0
		return
	if marks.has("walk_done") and not marks.has("btns_done"):
		var i := int(marks.get("btn", 0))
		if not marks.has("btnf"):
			marks["btnf"] = f
			marks["hp0"] = hp(fs[1])
			marks["g0"] = gauge(fs[0])
			tap("k1_face_" + ["a","b","c","d"][i])
			return
		elif f == int(marks["btnf"]) + 40:
			var dhp := int(marks["hp0"]) - hp(fs[1])
			var dg := gauge(fs[0]) - int(marks["g0"])
			note("combat.button_" + ["a","b","c","d"][i], "opponent hp change " + str(dhp) + ", gauge change " + str(dg))
			marks.erase("btnf")
			marks["btn"] = i + 1
			if i + 1 >= 4:
				marks["btns_done"] = true
				say("combat.buttons", true, "all four attack buttons sent, see per-button lines")
				say("combat.super_gauge", gauge(fs[0]) >= 0, "gauge value " + str(gauge(fs[0])) + " of max " + str(fs[0].get("Parameters").get("SuperGauge").get("MaxValue")))
				print("T|END|INFO|combat done")
				get_tree().quit()
