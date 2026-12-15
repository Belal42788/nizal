@tool
extends MeshInstance3D

# Sizes the painted backdrop to the camera frustum at its own depth and pins the painting's
# ground line to the arena floor (y = 0), so the painted wall rises from the ground the
# fighters stand on and the painting always fills one frame. The camera is pinned to x 0
# (FighterCamera.ConstantFighterScale), so the backdrop never needs to be wider than a frame.
#
# ground_fraction = distance of the painted ground line from the bottom of the texture, as a
# fraction of texture height. A single wall-plus-ground image with a 27% ground band is 0.27.
@export var ground_fraction := 0.266  # painted junction of the new single-image stage
@export var anchor_y := 0.0
@export var margin := 1.0

func _process(_delta: float) -> void:
	var cam := get_viewport().get_camera_3d()
	if cam == null:
		return
	var plane_z := global_position.z
	if cam.global_position.z <= plane_z:
		return
	var vp := get_viewport().get_visible_rect().size
	var lo := Vector2(INF, INF)
	var hi := Vector2(-INF, -INF)
	for corner in [Vector2(0, 0), Vector2(vp.x, 0), Vector2(0, vp.y), Vector2(vp.x, vp.y)]:
		var ro := cam.project_ray_origin(corner)
		var rd := cam.project_ray_normal(corner)
		if absf(rd.z) < 0.00001:
			return
		var hit := ro + rd * ((plane_z - ro.z) / rd.z)
		lo.x = minf(lo.x, hit.x); lo.y = minf(lo.y, hit.y)
		hi.x = maxf(hi.x, hit.x); hi.y = maxf(hi.y, hit.y)
	var need := (hi - lo) * margin
	var base := (mesh as QuadMesh).size
	if base.x <= 0.0 or base.y <= 0.0:
		return
	scale = Vector3(need.x / base.x, need.y / base.y, 1.0)
	global_position.x = (lo.x + hi.x) * 0.5
	global_position.y = anchor_y + (0.5 - ground_fraction) * need.y
