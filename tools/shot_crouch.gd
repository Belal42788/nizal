extends Node
var f := 0
var step := {}
var match_at := -1
func once(k: String) -> bool:
	if step.has(k): return false
	step[k] = true
	return true
func find_named(r: Node, name: String) -> Node:
	for n in r.find_children("*", "", true, false):
		if str(n.name) == name: return n
	return null
func tops(r: Node) -> Array:
	var v := []
	for n in r.find_children("*", "Control", true, false):
		if n.visible and n.get_parent() == r: v.append(str(n.name))
	return v
func tap(a: String) -> void:
	var ev := InputEventAction.new(); ev.action = a; ev.pressed = true; Input.parse_input_event(ev)
	var up := InputEventAction.new(); up.action = a; up.pressed = false; Input.parse_input_event(up)
func shot(p: String) -> void:
	get_viewport().get_texture().get_image().save_png(p)
	print("SHOT ", p)
func _ready() -> void:
	await get_tree().process_frame
	get_window().size = Vector2i(2340, 1080)
func _process(_d: float) -> void:
	f += 1
	var r = get_tree().current_scene
	if r == null: return
	var t := tops(r)
	var gm = r.get_node_or_null("GameManager")
	var in_match := gm != null and gm.get("Fighters") != null
	if not in_match:
		if "MainMenu" in t and once("versus"): find_named(r, "MainMenu").call("_OnVersusButtonPressed")
		elif "MatchSettings" in t and once("go"): find_named(r, "MatchSettings").call("_OnGoButtonPressed")
		elif t.any(func(x): return "InputSelect" in x):
			var ism = find_named(r, "InputSelect")
			if once("p1") and ism: ism.call("_onButton_P1_Pressed")
			elif once("p2") and ism: ism.call("_onButton_P2_Pressed")
			else: tap("k1_accept"); tap("k2_accept")
		elif t.any(func(x): return "CharacterSelect" in x) and f > 60: tap("k1_accept"); tap("k2_accept")
		elif t.any(func(x): return "StageSelect" in x) and f % 20 == 0: tap("k1_accept"); tap("k2_accept")
		return
	if match_at < 0: match_at = f
	var fs = gm.get("Fighters")
	var el := f - match_at
	if el > 20:
		# freeze both fighters apart on the same ground line, no AI, no gravity
		var p0 = fs[0].get("Body").get("FixedPosition")
		var p1 = fs[1].get("Body").get("FixedPosition")
		var mid = (int(p0.x) + int(p1.x)) / 2
		var y = int(p0.y)
		fs[0].get("Body").set("FixedPosition", Vector2i(mid - 3500, y))
		fs[1].get("Body").set("FixedPosition", Vector2i(mid + 3500, y))
		fs[0].set("UseAI", false); fs[1].set("UseAI", false)
		if el < 60: fs[1].get("StateManager").call("PlayState", 12, true)
		elif el < 100: fs[0].get("StateManager").call("PlayState", 12, true); fs[1].get("StateManager").call("PlayState", 0, true)
	if el == 55: shot("/tmp/cr_p2_crouch.png")
	if el == 95: shot("/tmp/cr_p1_crouch.png")
	if el == 130:
		fs[1].get("StateManager").call("PlayState", 11, true)
	if el == 136: shot("/tmp/cr_enter.png")
	if el == 145: get_tree().quit()
