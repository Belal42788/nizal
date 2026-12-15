extends Node3D
# Soft contact shadow laid flat on the floor under the fighter's feet.
# The actor root stays at the origin and the body moves inside it, so this node
# follows the sprite's world x every frame instead of trusting its own parent.
@export var shadow_width := 1.15
@export var shadow_depth := 0.50
@export var shadow_opacity := 0.55
@export var shadow_lift := 0.012
@export var texture_path := "res://Fighters/Shared/contact_shadow.png"

var _sprite: Sprite3D = null

func _ready() -> void:
	var tex := load(texture_path) as Texture2D
	if tex == null:
		push_warning("contact_shadow: missing texture " + texture_path)
		return
	var s := Sprite3D.new()
	s.name = "ContactShadowSprite"
	s.texture = tex
	s.centered = true
	s.billboard = BaseMaterial3D.BILLBOARD_DISABLED
	s.shaded = false
	s.double_sided = true
	s.transparent = true
	s.texture_filter = BaseMaterial3D.TEXTURE_FILTER_LINEAR
	s.pixel_size = shadow_width / float(tex.get_width())
	s.modulate = Color(1.0, 1.0, 1.0, shadow_opacity)
	s.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	s.render_priority = -1
	s.layers = 3
	s.rotation_degrees = Vector3(-90.0, 0.0, 0.0)
	s.position = Vector3(0.0, shadow_lift, 0.0)
	add_child(s)
	for sp in get_parent().find_children("*", "Sprite3D", true, false):
		if str(sp.get_path()).contains("HitboxViewer") or str(sp.get_path()).contains("ContactShadow"):
			continue
		sp.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
		if _sprite == null:
			_sprite = sp

func _find_sprite() -> void:
	for sp in get_parent().find_children("*", "Sprite3D", true, false):
		if str(sp.get_path()).contains("HitboxViewer") or str(sp.get_path()).contains("ContactShadow"):
			continue
		_sprite = sp
		print("contact_shadow bound to ", sp.get_path())
		return

func _process(_delta: float) -> void:
	if _sprite == null or not is_instance_valid(_sprite):
		_find_sprite()
		if _sprite == null:
			return
	global_position = Vector3(_sprite.global_position.x, shadow_lift, _sprite.global_position.z)
