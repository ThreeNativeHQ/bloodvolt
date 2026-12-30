# The stress scene of ThreeBlood (.tools/threeblood/examples/stress) in Godot: the same seeded layout, motion,
# camera path, colors and shadow cascades. Copied from João's rivals/godot/stress.gd of threerust, with its
# numbers and random call order. bench.gd drives it and measures it. Trees and rocks are MultiMeshes in 45 m
# cells so that Godot can cull them, and the static town is MultiMeshes too.
# three.js and Godot are both Y up, right-handed and in metres, and Euler XYZ is Rx * Ry * Rz in both: no conversion.
extends Node3D

const CELL := 45.0
const COUNTS := {"trees": 4000, "rocks": 6000, "houses": 120, "props": 600, "crowd": 120}
const WORLD := 180.0
const TOWN := 45.0
const ORBIT := {"radius": 70.0, "height": 24.0, "seconds": 40.0}
const SUN_DIRECTION := Vector3(0.555, 0.742, 0.38)  # toward the sun
# three.js light units read as Godot energy / PI: Godot multiplies a non-physical energy by PI, three does not.
const SUN_LUX := 3.0
const SUN_COLOR := Color(1.0, 0xF2 / 255.0, 0xE0 / 255.0)
const AMBIENT := 0.6
const BACKGROUND := Color(0x8F / 255.0, 0xB4 / 255.0, 0xD9 / 255.0)
const LOOK := {
	"Ground": [0x5D6B3A, 0.95], "Trunk": [0x5A4030, 0.9], "Canopy": [0x2F5A2A, 0.8], "Rock": [0x7C7A74, 0.85],
	"Wall": [0xC9B99A, 0.9], "Roof": [0x8A3B2C, 0.7],
}

var state := 4242
var camera: Camera3D
var walkers: Array = []
var began := 0
var close := false
var built := {}


func random() -> float:
	state = (1664525 * state + 1013904223) & 0xFFFFFFFF
	return float(state) / 4294967296.0


func spot(avoid_town: bool) -> Vector2:
	while true:
		var x := (random() * 2.0 - 1.0) * WORLD
		var z := (random() * 2.0 - 1.0) * WORLD
		if not avoid_town or absf(x) > TOWN or absf(z) > TOWN:
			return Vector2(x, z)
	return Vector2.ZERO


func xform(position: Vector3, rotation: Vector3 = Vector3.ZERO, scale: Vector3 = Vector3.ONE) -> Transform3D:
	return Transform3D(Basis.from_euler(rotation, EULER_ORDER_XYZ).scaled_local(scale), position)


func lit(color: Color, roughness: float) -> StandardMaterial3D:
	var material := StandardMaterial3D.new()
	material.albedo_color = color
	material.roughness = roughness
	material.metallic = 0.0
	material.diffuse_mode = BaseMaterial3D.DIFFUSE_LAMBERT
	return material


## three.js r188 Color.setHSL works in the linear working space. A Godot albedo colour is sRGB, so convert.
func hsl(h: float, s: float, l: float) -> Color:
	var q := l * (1.0 + s) if l <= 0.5 else l + s - l * s
	var p := 2.0 * l - q
	var hue := func(t: float) -> float:
		t = fposmod(t, 1.0)
		if t < 1.0 / 6.0: return p + (q - p) * 6.0 * t
		if t < 0.5: return q
		if t < 2.0 / 3.0: return p + (q - p) * 6.0 * (2.0 / 3.0 - t)
		return p
	return Color(hue.call(h + 1.0 / 3.0), hue.call(h), hue.call(h - 1.0 / 3.0)).linear_to_srgb()


## One MultiMesh for each ground cell. `colors` gives a color for each instance.
func multimesh(mesh: Mesh, material: Material, transforms: Array[Transform3D], shadow := true, colors: Array = []) -> void:
	var cells := {}
	for i in transforms.size():
		var at := transforms[i].origin
		var key := Vector2i(floori(at.x / CELL), floori(at.z / CELL))
		if not cells.has(key):
			cells[key] = PackedInt32Array()
		cells[key].append(i)
	for key in cells:
		var group: PackedInt32Array = cells[key]
		var multi := MultiMesh.new()
		multi.transform_format = MultiMesh.TRANSFORM_3D
		multi.use_colors = not colors.is_empty()
		multi.mesh = mesh
		multi.instance_count = group.size()
		for j in group.size():
			multi.set_instance_transform(j, transforms[group[j]])
			if multi.use_colors:
				multi.set_instance_color(j, colors[group[j]])
		var node := MultiMeshInstance3D.new()
		node.multimesh = multi
		node.material_override = material
		node.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_ON if shadow else GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
		if not close:
			add_child(node)
		else:
			node.free()


func mesh_node(mesh: Mesh, material: Material, transform: Transform3D, parent: Node3D = self) -> MeshInstance3D:
	var node := MeshInstance3D.new()
	node.mesh = mesh
	node.material_override = material
	node.transform = transform
	parent.add_child(node)
	return node


func _ready() -> void:
	var library: Node = load("res://meshes.glb").instantiate()
	var mesh := {}
	for name in ["Ground", "Trunk", "Canopy", "Rock", "House", "Roof", "Crate", "Barrel"]:
		var found := library.find_child(name, true, false) as MeshInstance3D
		if found == null:
			push_error("STRESS meshes.glb has no mesh %s" % name)
			get_tree().quit(1)
			return
		mesh[name] = found.mesh
	library.free()
	var mat := {}
	for name in LOOK:
		mat[name] = lit(Color.hex((LOOK[name][0] << 8) | 0xFF), LOOK[name][1])

	setup_look()

	mesh_node(mesh["Ground"], mat["Ground"], xform(Vector3.ZERO, Vector3.ZERO, Vector3(WORLD * 2, 1, WORLD * 2))) \
		.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	var trunks: Array[Transform3D] = []
	var canopies: Array[Transform3D] = []
	for i in COUNTS.trees:
		var at := spot(true)
		var height := 5.0 + random() * 7.0
		var spin := random() * PI * 2.0
		trunks.append(xform(Vector3(at.x, 0, at.y), Vector3(0, spin, 0), Vector3(1, height * 0.45, 1)))
		canopies.append(xform(Vector3(at.x, height * 0.3, at.y), Vector3(0, spin, 0),
			Vector3(height * 0.28, height * 0.75, height * 0.28)))
	multimesh(mesh["Trunk"], mat["Trunk"], trunks)
	multimesh(mesh["Canopy"], mat["Canopy"], canopies)
	built.trees = trunks.size()

	var rocks: Array[Transform3D] = []
	for i in COUNTS.rocks:
		var at := spot(false)
		var s := 0.3 + random() * 1.6
		var rx := random() * 3.0
		var ry := random() * 3.0
		rocks.append(xform(Vector3(at.x, s * 0.2, at.y), Vector3(rx, ry, 0), Vector3(s, s * 0.7, s)))
	multimesh(mesh["Rock"], mat["Rock"], rocks)
	built.rocks = rocks.size()

	var walls: Array[Transform3D] = []
	var roofs: Array[Transform3D] = []
	var columns := ceili(sqrt(COUNTS.houses))
	for i in COUNTS.houses:
		var w := 4.0 + random() * 4.0
		var h := 3.0 + random() * 4.0
		var span := float(columns - 1) if columns > 1 else 1.0
		var cx := (float(i % columns) / span - 0.5) * TOWN * 1.8
		var cz := (float(i / columns) / span - 0.5) * TOWN * 1.8
		var hx := cx + (random() - 0.5) * 3.0
		var hz := cz + (random() - 0.5) * 3.0
		var house := xform(Vector3(hx, 0, hz), Vector3(0, floorf(random() * 4.0) * (PI / 2.0), 0))
		walls.append(house * xform(Vector3.ZERO, Vector3.ZERO, Vector3(w, h, w * 0.8)))
		roofs.append(house * xform(Vector3(0, h, 0), Vector3.ZERO, Vector3(w * 0.9, w * 0.5, w * 0.75)))
	multimesh(mesh["House"], mat["Wall"], walls)
	multimesh(mesh["Roof"], mat["Roof"], roofs)
	built.houses = walls.size()

	# 600 colors and 5 roughness values: one MultiMesh material for each mesh and roughness, the color per instance.
	var groups := {}
	for i in COUNTS.props:
		var color := hsl(fmod(i * 0.137, 1.0), 0.45, 0.45)
		var s := 0.5 + random() * 0.6
		var x := (random() * 2.0 - 1.0) * TOWN
		var z := (random() * 2.0 - 1.0) * TOWN
		var turn := random() * PI
		var key := Vector2i(i % 2, i % 5)
		if not groups.has(key):
			var transforms: Array[Transform3D] = []
			groups[key] = {"at": transforms, "colors": []}
		groups[key].at.append(xform(Vector3(x, s / 2.0, z), Vector3(0, turn, 0), Vector3(s, s, s)))
		groups[key].colors.append(color)
	var placed := 0
	for key in groups:
		var material := lit(Color.WHITE, 0.6 + key.y * 0.06)
		material.vertex_color_use_as_albedo = true
		material.vertex_color_is_srgb = true
		multimesh(mesh["Crate"] if key.x == 0 else mesh["Barrel"], material, groups[key].at, true, groups[key].colors)
		placed += groups[key].at.size()
	built.props = placed

	var mannequin := load("res://mannequin.glb").instantiate() as Node3D
	var player := mannequin.find_children("*", "AnimationPlayer", true, false)[0] as AnimationPlayer
	# The importer takes the "_Loop" of a clip name as "it loops" and drops it from the name: Walk_Loop is "Walk".
	for i in COUNTS.crowd:
		var holder := Node3D.new()
		var character := mannequin.duplicate() as Node3D
		holder.add_child(character)
		add_child(holder)
		var clip := character.find_children("*", "AnimationPlayer", true, false)[0] as AnimationPlayer
		clip.play("Walk")
		clip.seek(fmod(i * 0.137, 1.0) * clip.current_animation_length, true)
		var radius := 6.0 + random() * (TOWN - 8.0)
		var speed := 1.2 + random() * 0.4
		var phase := random() * PI * 2.0
		walkers.append({"holder": holder, "radius": radius, "speed": speed, "phase": phase,
			"clip": clip, "offset": fmod(i * 0.137, 1.0) * clip.current_animation_length})
	mannequin.free()
	built.crowd = walkers.size()
	built.randomState = state

	camera = Camera3D.new()
	camera.fov = 60.0  # vertical, as PerspectiveCamera(60)
	camera.near = 0.1
	camera.far = 600.0
	add_child(camera)
	camera.make_current()
	began = Time.get_ticks_usec()
	pose(0.0)


func setup_look() -> void:
	# No tone curve, sky, glow, exposure or screen-space effects: only what the three.js r188 reference draws.
	var env := Environment.new()
	env.background_mode = Environment.BG_COLOR
	env.background_color = BACKGROUND
	env.ambient_light_source = Environment.AMBIENT_SOURCE_COLOR
	env.ambient_light_color = Color.WHITE
	env.ambient_light_energy = AMBIENT / PI
	env.reflected_light_source = Environment.REFLECTION_SOURCE_DISABLED
	env.tonemap_mode = Environment.TONE_MAPPER_LINEAR
	var world := WorldEnvironment.new()
	world.environment = env
	add_child(world)

	var sun := DirectionalLight3D.new()
	sun.light_color = SUN_COLOR
	sun.light_energy = SUN_LUX / PI
	sun.shadow_enabled = true
	# The same four splits as the reference, 2048² each in a 4096² atlas (project.godot).
	sun.directional_shadow_mode = DirectionalLight3D.SHADOW_PARALLEL_4_SPLITS
	sun.directional_shadow_max_distance = 160.0
	sun.directional_shadow_split_1 = 16.0 / 160.0
	sun.directional_shadow_split_2 = 48.0 / 160.0
	sun.directional_shadow_split_3 = 96.0 / 160.0
	add_child(sun)
	sun.look_at_from_position(SUN_DIRECTION.normalized() * 30.0, Vector3.ZERO, Vector3.UP)


## The camera and the walkers at `clock` seconds. The animation players play the clips.
func pose(clock: float) -> void:
	for walker in walkers:
		var angle: float = walker.phase + clock * walker.speed / walker.radius
		walker.holder.position = Vector3(cos(angle) * walker.radius, 0, sin(angle) * walker.radius)
		walker.holder.rotation.y = -angle
	if close:
		var at: Vector3 = walkers[0].holder.position
		camera.look_at_from_position(Vector3(at.x + 1.5, 1.4, at.z + 2.5), Vector3(at.x, 0.9, at.z))
	else:
		var orbit := clock / ORBIT.seconds * PI * 2.0
		camera.look_at_from_position(
			Vector3(cos(orbit) * ORBIT.radius, ORBIT.height + sin(orbit * 2.0) * 4.0, sin(orbit) * ORBIT.radius), Vector3(0, 2, 0))


## An exact pose for the picture.
func freeze(time: float) -> void:
	for walker in walkers:
		walker.clip.speed_scale = 0.0
		walker.clip.seek(fmod(walker.offset + time, walker.clip.current_animation_length), true)
	pose(time)


static func build(root: Node, close_view: bool) -> Dictionary:
	var scene = load("res://stress.gd").new()
	scene.close = close_view
	root.add_child(scene)
	return {"step": func(_frame: int): scene.pose((Time.get_ticks_usec() - scene.began) / 1e6),
		"freeze": scene.freeze, "built": func(): return scene.built}
