# The micro cases of rivals/unity/Assets/Runtime/Cases.cs: the same counts, sizes and work.
# Unity is left-handed, Godot right-handed: each Z of a Unity position is negated here.
# build() gives {built: Callable} and optionally step(frame), frames (physics steps), freeze(time), measure().

const Counter = preload("res://counter.gd")
const Stress = preload("res://stress.gd")
const BACKGROUND := Color(0x8F / 255.0, 0xB4 / 255.0, 0xD9 / 255.0)


static func camera(root: Node, at: Vector3, look: Vector3) -> Camera3D:
	var env := Environment.new()
	env.background_mode = Environment.BG_COLOR
	env.background_color = BACKGROUND
	var world := WorldEnvironment.new()
	world.environment = env
	root.add_child(world)
	var cam := Camera3D.new()
	cam.fov = 60.0
	cam.near = 0.1
	cam.far = 600.0
	root.add_child(cam)
	cam.look_at_from_position(at, look)
	cam.make_current()
	return cam


## Unity's Quaternion.Euler(50, -30, 0) sun, mirrored, without shadows.
static func sun(root: Node) -> void:
	var light := DirectionalLight3D.new()
	root.add_child(light)
	light.look_at_from_position(Vector3.ZERO, Vector3(-0.3214, -0.766, -0.5567))


static func box_mesh(size := Vector3.ONE) -> BoxMesh:
	var mesh := BoxMesh.new()
	mesh.size = size
	mesh.material = StandardMaterial3D.new()
	return mesh


static func view(mesh: Mesh, at: Vector3, parent: Node) -> void:
	var node := MeshInstance3D.new()
	node.mesh = mesh
	node.position = at
	parent.add_child(node)


static func solid(size: Vector3, at: Vector3, parent: Node) -> StaticBody3D:
	var body := StaticBody3D.new()
	var shape := CollisionShape3D.new()
	shape.shape = BoxShape3D.new()
	shape.shape.size = size
	body.add_child(shape)
	body.position = at
	parent.add_child(body)
	return body


static func build(name: String, root: Node) -> Dictionary:
	match name:
		"empty":
			camera(root, Vector3(0, 10, 30), Vector3.ZERO)
			return {"built": func(): return {}}
		"transforms1": return transforms(root, 1)
		"transforms8": return transforms(root, 8)
		"updates": return updates(root)
		"cubes": return cubes(root)
		"boxes": return boxes(root)
		"characters": return characters(root)
		"particles": return particles(root)
		"agents": return agents(root)
		"stress": return Stress.build(root, OS.get_cmdline_user_args().has("close"))
	return {}


static func transforms(root: Node, depth: int) -> Dictionary:
	camera(root, Vector3(0, 10, 30), Vector3.ZERO)
	var all: Array[Node3D] = []
	all.resize(10000)
	for i in all.size():
		all[i] = Node3D.new()
		(all[i - 1] if i % depth != 0 else root).add_child(all[i])
	var sum := [Vector3.ZERO]
	var step := func(frame: int):
		var y := (frame % 60) * 0.01
		for i in all.size():
			all[i].position = Vector3(i % 100 if i % depth == 0 else 0.1, y, -0.01 * (i % 97))
		var total := Vector3.ZERO
		for node in all:
			total += node.global_position
		sum[0] += total
	return {"step": step, "built": func(): return {"transforms": all.size(), "depth": depth, "sum": int(sum[0].length_squared() > 0)}}


static func updates(root: Node) -> Dictionary:
	camera(root, Vector3(0, 10, 30), Vector3.ZERO)
	for i in 10000:
		var node := Node.new()
		node.set_script(Counter)
		root.add_child(node)
	return {"built": func(): return {"scripts": 10000, "called": int(Counter.calls >= 10000)}}


## 10,000 cubes: one MultiMesh, one buffer upload per frame.
static func cubes(root: Node) -> Dictionary:
	camera(root, Vector3(0, 60, 110), Vector3.ZERO)
	sun(root)
	var multi := MultiMesh.new()
	multi.transform_format = MultiMesh.TRANSFORM_3D
	multi.mesh = box_mesh()
	multi.instance_count = 10000
	var buffer := multi.buffer
	var phase := PackedFloat32Array()
	for i in 10000:
		buffer[i * 12] = 1.0
		buffer[i * 12 + 3] = (i % 100) * 1.5 - 74
		buffer[i * 12 + 5] = 1.0
		buffer[i * 12 + 10] = 1.0
		buffer[i * 12 + 11] = -((i / 100) * 1.5 - 74)
		phase.append((i % 100 + i / 100) * 0.2)
	var node := MultiMeshInstance3D.new()
	node.multimesh = multi
	root.add_child(node)
	# The buffer is a value: the closure needs a holder to change it in place.
	var held := [buffer]
	var move := func(time: float):
		var data: PackedFloat32Array = held[0]
		held[0] = null
		for i in 10000:
			data[i * 12 + 7] = sin(time + phase[i]) * 2
		multi.buffer = data
		held[0] = data
	move.call(0.0)
	return {"step": func(frame: int): move.call(frame / 60.0), "freeze": move, "built": func(): return {"cubes": multi.instance_count}}


## 1,000 boxes of 1 m and 1 kg fall on a plane: 500 physics steps of 0.02 s (the gate runs --fixed-fps 50).
static func boxes(root: Node) -> Dictionary:
	camera(root, Vector3(0, 25, 40), Vector3(0, 5, 0))
	sun(root)
	Engine.physics_ticks_per_second = 50
	PhysicsServer3D.set_active(false)
	# The friction of a default Unity collider.
	var surface := PhysicsMaterial.new()
	surface.friction = 0.6
	solid(Vector3(200, 1, 200), Vector3(0, -0.5, 0), root).physics_material_override = surface
	var mesh := box_mesh()
	var shape := BoxShape3D.new()
	var bodies: Array[RigidBody3D] = []
	for i in 1000:
		var x := i % 10
		var y := i / 100
		var z := i / 10 % 10
		var body := RigidBody3D.new()
		body.mass = 1.0
		body.can_sleep = false
		body.physics_material_override = surface
		# Each layer is shifted, so the stacks fall over.
		body.position = Vector3((x - 4.5) * 1.2 + (y % 3) * 0.3, 1 + y * 1.4, -((z - 4.5) * 1.2 + (y % 2) * 0.3))
		var collider := CollisionShape3D.new()
		collider.shape = shape
		body.add_child(collider)
		view(mesh, Vector3.ZERO, body)
		root.add_child(body)
		bodies.append(body)
	var built := func():
		var top := 0.0
		var awake := 0
		for body in bodies:
			if not PhysicsServer3D.body_get_state(body.get_rid(), PhysicsServer3D.BODY_STATE_SLEEPING):
				awake += 1
			var at: Transform3D = PhysicsServer3D.body_get_state(body.get_rid(), PhysicsServer3D.BODY_STATE_TRANSFORM)
			top = maxf(top, at.origin.y)
		return {"bodies": bodies.size(), "awake": awake, "top": snappedf(top, 0.01)}
	return {"frames": 500, "measure": func(): PhysicsServer3D.set_active(true), "built": built}


static func walker(root: Node, offset: float) -> Dictionary:
	var body: Node3D = load("res://mannequin.glb").instantiate()
	root.add_child(body)
	var player: AnimationPlayer = body.find_children("*", "AnimationPlayer", true, false)[0]
	# The importer takes the "_Loop" of a clip name as "it loops" and drops it from the name: Walk_Loop is "Walk".
	player.play("Walk")
	player.seek(offset * player.current_animation_length, true)
	return {"body": body, "clip": player, "offset": offset * player.current_animation_length}


static func characters(root: Node) -> Dictionary:
	camera(root, Vector3(0, 7, 15), Vector3(0, 0, 1))
	sun(root)
	var all: Array = []
	for i in 120:
		var one := walker(root, fmod(i * 0.137, 1.0))
		one.body.position = Vector3((i % 12 - 5.5) * 1.5, 0, -(i / 12 - 4.5) * 1.5)
		all.append(one)
	var freeze := func(time: float):
		for one in all:
			one.clip.speed_scale = 0.0
			one.clip.seek(fmod(one.offset + time, one.clip.current_animation_length), true)
	return {"freeze": freeze, "built": func(): return {"characters": all.size()}}


static func particles(root: Node) -> Dictionary:
	camera(root, Vector3(0, 10, 40), Vector3(0, 5, 0))
	var process := ParticleProcessMaterial.new()
	process.emission_shape = ParticleProcessMaterial.EMISSION_SHAPE_BOX
	process.emission_box_extents = Vector3(10, 0.5, 10)
	# Start speed 1 along the box, plus 2 up over the life.
	process.direction = Vector3(0, 2, -1).normalized()
	process.spread = 0.0
	process.initial_velocity_min = sqrt(5.0)
	process.initial_velocity_max = sqrt(5.0)
	process.gravity = Vector3.ZERO
	var ramp := Gradient.new()
	ramp.set_color(0, Color(1, 0.92, 0.016, 1))
	ramp.set_color(1, Color(1, 0, 0, 0))
	var colors := GradientTexture1D.new()
	colors.gradient = ramp
	process.color_ramp = colors
	var shrink := Curve.new()
	shrink.add_point(Vector2(0, 1), -1, -1, Curve.TANGENT_LINEAR, Curve.TANGENT_LINEAR)
	shrink.add_point(Vector2(1, 0), -1, -1, Curve.TANGENT_LINEAR, Curve.TANGENT_LINEAR)
	var sizes := CurveTexture.new()
	sizes.curve = shrink
	process.scale_curve = sizes
	var material := StandardMaterial3D.new()
	material.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
	# Opaque as the material of the Unity case: a new Particles/Standard Unlit does not blend (test/speed/unity).
	material.billboard_mode = BaseMaterial3D.BILLBOARD_PARTICLES
	material.vertex_color_use_as_albedo = true
	var quad := QuadMesh.new()
	quad.size = Vector2(0.1, 0.1)
	quad.material = material
	var system := GPUParticles3D.new()
	system.amount = 100000
	system.lifetime = 5.0
	system.preprocess = 5.0
	system.fixed_fps = 0
	system.use_fixed_seed = true
	system.seed = 4242
	system.process_material = process
	system.draw_pass_1 = quad
	system.visibility_aabb = AABB(Vector3(-20, -5, -30), Vector3(40, 30, 60))
	root.add_child(system)
	# Godot gives no live count of GPU particles. With preprocess = lifetime all of them are alive.
	return {"built": func(): return {"particles": system.amount}}


static func agents(root: Node) -> Dictionary:
	camera(root, Vector3(0, 80, 70), Vector3.ZERO)
	sun(root)
	var random := RandomNumberGenerator.new()
	random.seed = 4242
	var spread := func(half: float) -> float: return random.randf_range(-half, half)
	var region := NavigationRegion3D.new()
	root.add_child(region)
	view(box_mesh(Vector3(100, 1, 100)), Vector3.ZERO, solid(Vector3(100, 1, 100), Vector3(0, -0.5, 0), region))
	var obstacle := box_mesh(Vector3(3, 2, 3))
	for i in 100:
		var at := Vector3((i % 10 - 4.5) * 9 + spread.call(2), 1, -((i / 10 - 4.5) * 9 + spread.call(2)))
		view(obstacle, Vector3.ZERO, solid(Vector3(3, 2, 3), at, region))
	var mesh := NavigationMesh.new()
	mesh.geometry_parsed_geometry_type = NavigationMesh.PARSED_GEOMETRY_STATIC_COLLIDERS
	mesh.agent_radius = 0.5
	mesh.agent_height = 2.0
	region.navigation_mesh = mesh
	region.bake_navigation_mesh(false)
	var map: RID = root.get_viewport().world_3d.navigation_map
	var capsule := CapsuleMesh.new()
	capsule.material = StandardMaterial3D.new()
	var all: Array = []
	for i in 300:
		var body := Node3D.new()
		view(capsule, Vector3(0, 1, 0), body)
		var agent := NavigationAgent3D.new()
		agent.radius = 0.5
		agent.height = 2.0
		agent.max_speed = 3.5
		agent.target_desired_distance = 1.0
		agent.avoidance_enabled = true
		body.add_child(agent)
		root.add_child(body)
		agent.velocity_computed.connect(func(v: Vector3):
			body.position += v * root.get_physics_process_delta_time())
		all.append({"body": body, "agent": agent, "placed": false})
	var point := func() -> Vector3:
		return NavigationServer3D.map_get_closest_point(map, Vector3(spread.call(48), 0, spread.call(48)))
	var step := func(_frame: int):
		# The navigation map syncs at the first physics step. Before that there is no path.
		if NavigationServer3D.map_get_iteration_id(map) == 0:
			return
		for one in all:
			var agent: NavigationAgent3D = one.agent
			if not one.placed:
				one.placed = true
				one.body.position = point.call()
				agent.target_position = point.call()
			elif agent.is_navigation_finished():
				agent.target_position = point.call()
			var next := agent.get_next_path_position()
			agent.velocity = (next - one.body.global_position).limit_length(1.0) * 3.5
	var built := func():
		var moving := 0
		for one in all:
			if one.agent.velocity.length_squared() > 0.01:
				moving += 1
		return {"agents": all.size(), "moving": moving}
	return {"step": step, "built": built}
