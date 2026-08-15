extends Node
class_name ModelLoader

const ASSET_ROOT := "res://content"
const TARGET_HEIGHT := 1.8
const TARGET_WIDTH := 1.2

static func attach_model(parent: Node3D, asset_path: String, fallback_color: Color, fallback_size: Vector3, y_offset: float) -> Node3D:
	var instance := _load_glb(asset_path, fallback_size)
	if instance != null:
		parent.add_child(instance)
		instance.position = Vector3(0, 0, 0)
		return instance

	var mesh := MeshInstance3D.new()
	var box := BoxMesh.new()
	box.size = fallback_size
	mesh.mesh = box
	var mat := StandardMaterial3D.new()
	mat.albedo_color = fallback_color
	mat.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
	mesh.material_override = mat
	mesh.position.y = y_offset
	parent.add_child(mesh)
	return mesh

static func _load_glb(asset_path: String, fallback_size: Vector3) -> Node3D:
	if asset_path.is_empty():
		return null
	var rel := asset_path.trim_prefix("/")
	var full := "%s/%s" % [ASSET_ROOT, rel]
	if not ResourceLoader.exists(full):
		return null
	var scene: PackedScene = load(full)
	if scene == null:
		return null
	var root := scene.instantiate()
	if root is not Node3D:
		root.queue_free()
		return null

	var aabb := _compute_aabb(root as Node3D)
	if aabb.size.length() < 0.001:
		root.queue_free()
		return null

	_force_unshaded(root as Node3D)
	_normalize(root as Node3D, aabb, fallback_size)
	return root as Node3D

static func _force_unshaded(node: Node3D) -> void:
	var stack := [node]
	while not stack.is_empty():
		var n: Node = stack.pop_back()
		if n is MeshInstance3D:
			var mi := n as MeshInstance3D
			if mi.mesh:
				for i in range(mi.mesh.get_surface_count()):
					var mat := mi.mesh.surface_get_material(i)
					if mat is StandardMaterial3D:
						var sm := mat as StandardMaterial3D
						sm.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
			for c in n.get_children():
				stack.append(c)

static func _compute_aabb(node: Node3D) -> AABB:
	var all := AABB()
	var first := true
	var stack := [node]
	while not stack.is_empty():
		var n: Node = stack.pop_back()
		if n is MeshInstance3D:
			var mi := n as MeshInstance3D
			if mi.mesh:
				var local := mi.mesh.get_aabb()
				var lo := Vector3(minf(local.position.x, local.position.x + local.size.x),
					minf(local.position.y, local.position.y + local.size.y),
					minf(local.position.z, local.position.z + local.size.z))
				var hi := Vector3(maxf(local.position.x, local.position.x + local.size.x),
					maxf(local.position.y, local.position.y + local.size.y),
					maxf(local.position.z, local.position.z + local.size.z))
				var a := AABB(lo, hi - lo)
				all = a if first else all.merge(a)
				first = false
		for c in n.get_children():
			stack.append(c)
	return all

static func _normalize(node: Node3D, aabb: AABB, fallback_size: Vector3) -> void:
	var model_height := maxf(aabb.size.y, 0.001)
	var model_width := maxf(maxf(aabb.size.x, aabb.size.z), 0.001)

	var target_h := maxf(fallback_size.y, TARGET_HEIGHT)
	var scale := target_h / model_height
	scale = clampf(scale, 0.0001, 1000.0)

	var center := aabb.get_center()
	var offset := Vector3(-center.x, -aabb.position.y, -center.z)

	var container := Node3D.new()
	container.name = "Model_%s" % node.name
	for child in node.get_children():
		node.remove_child(child)
		container.add_child(child)
	node.add_child(container)

	container.position = offset
	container.scale = Vector3.ONE * scale
