extends Node
var f := 0
func _ready() -> void:
	await get_tree().process_frame
	get_window().size = Vector2i(2340, 1080)
func _process(_d: float) -> void:
	f += 1
	if f == 15:
		get_viewport().get_texture().get_image().save_png("/tmp/menu_shot.png")
		print("MENU shot at f=", f)
	if f == 25:
		get_tree().quit()
