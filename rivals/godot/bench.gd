# Runs one case in a release player and writes its times as JSON, as rivals/unity/Assets/Runtime/Bench.cs does.
#   speed.x86_64 [--headless] -- -case <name> -out <file.json> [-seconds 5] [-picture <file.png>] [-time 10] [-view close]
# A case with `frames` runs exactly that many physics steps, so each run does the same work.
extends Node

const Cases = preload("res://cases.gd")

var args := {}
var run: Dictionary
var frame := PackedFloat64Array()
var script_ms := PackedFloat64Array()
var main := PackedFloat64Array()
var gpu := PackedFloat64Array()
var measuring := false
var done := false
var stepped := 0
var seconds := 5.0
var began := 0
var start := 0
var last := 0
var physics_usec := 0  # the first physics step of this main-loop iteration, 0 when none ran
var process_usec := 0
var pre_draw_usec := 0
var end_usec := 0      # the end of the work of the last iteration
var headless := DisplayServer.get_name() == "headless"


func _ready() -> void:
	var line := OS.get_cmdline_user_args()
	for i in line.size() - 1:
		if line[i].begins_with("-"):
			args[line[i]] = line[i + 1]
	if not args.has("-case"):
		return
	seconds = float(args.get("-seconds", "5"))
	process_priority = -1000
	DisplayServer.window_set_vsync_mode(DisplayServer.VSYNC_DISABLED)
	Engine.max_fps = 0
	# A headless main loop cannot draw, so it sleeps this long after each frame: 6900 µs by default.
	OS.low_processor_usage_mode_sleep_usec = 0
	get_viewport().msaa_3d = Viewport.MSAA_4X
	RenderingServer.viewport_set_measure_render_time(get_viewport().get_viewport_rid(), true)
	run = Cases.build(args["-case"], self)
	if run.is_empty():
		push_error("No case %s" % args["-case"])
		get_tree().quit(3)
		return
	get_tree().physics_frame.connect(func(): if physics_usec == 0: physics_usec = Time.get_ticks_usec())
	get_tree().process_frame.connect(func(): process_usec = Time.get_ticks_usec())
	RenderingServer.frame_pre_draw.connect(func(): pre_draw_usec = Time.get_ticks_usec())
	RenderingServer.frame_post_draw.connect(drawn)
	began = Time.get_ticks_usec()
	if args.has("-picture"):
		done = true
		picture()


func picture() -> void:
	var at := float(args.get("-time", "10"))
	for i in 6:
		if run.has("freeze"):
			run.freeze.call(at)
		await get_tree().process_frame
	await RenderingServer.frame_post_draw
	get_viewport().get_texture().get_image().save_png(args["-picture"])
	write({"built": run.built.call(), "graphics": RenderingServer.get_video_adapter_name()})


## The main thread of a drawn frame: physics and process up to the draw, then the renderer's own CPU time.
## The wait for the GPU is not in it, as in Unity's cpuMainThreadFrameTime.
func drawn() -> void:
	if not measuring or done:
		return
	var vp := get_viewport().get_viewport_rid()
	var game := (pre_draw_usec - (physics_usec if physics_usec > 0 else process_usec)) / 1000.0
	main.append(game + RenderingServer.viewport_get_measured_render_time_cpu(vp) + RenderingServer.get_frame_setup_time_cpu())
	var t := RenderingServer.viewport_get_measured_render_time_gpu(vp)
	if t > 0:
		gpu.append(t)
	physics_usec = 0


func _process(_dt: float) -> void:
	if done or run.is_empty():
		return
	var now := Time.get_ticks_usec()
	var delta := (now - last) / 1000.0
	last = now
	var steps: int = run.get("frames", 0)
	var step: Callable = run.get("step", Callable())
	if not measuring:
		# Warm up: shaders, caches and the first frames of the scene are not measured.
		if now - began < 3_000_000 or Engine.get_process_frames() < 100:
			if steps == 0 and step.is_valid():
				step.call(stepped)
				stepped += 1
			finish_frame.call_deferred()
			return
		measuring = true
		start = now
		if run.has("measure"):
			run.measure.call()
		if steps > 0:
			finish_frame.call_deferred()
			return
	else:
		frame.append(delta)
		if steps > 0:
			# The physics step ran in this iteration, between the end of the last one and process_frame.
			script_ms.append((process_usec - end_usec) / 1000.0)
		if headless:
			main.append(delta)
		if (script_ms.size() >= steps) if steps > 0 else (now - start >= seconds * 1_000_000 and frame.size() >= 300):
			finish((now - start) / 1000.0)
			return
	if step.is_valid():
		var t := Time.get_ticks_usec()
		step.call(stepped)
		stepped += 1
		script_ms.append((Time.get_ticks_usec() - t) / 1000.0)
	finish_frame.call_deferred()


func finish_frame() -> void:
	end_usec = Time.get_ticks_usec()
	if headless:
		physics_usec = 0


func stat(values: PackedFloat64Array) -> Variant:
	if values.is_empty():
		return null
	var s := values.duplicate()
	s.sort()
	if s[-1] == 0:
		return null
	return {"p50": s[mini(s.size() - 1, int(0.5 * s.size()))], "p95": s[mini(s.size() - 1, int(0.95 * s.size()))]}


func finish(elapsed: float) -> void:
	done = true
	var size := get_viewport().get_visible_rect().size
	write({"case": args["-case"], "frames": frame.size(), "fps": 1000.0 * frame.size() / elapsed, "frame": stat(frame),
		"script": stat(script_ms), "main": stat(main), "render": null, "gpu": stat(gpu),
		"godot": Engine.get_version_info().string, "backend": "GDScript",
		"graphics": "headless" if headless else RenderingServer.get_video_adapter_name() + " Vulkan",
		"screen": "%dx%d" % [size.x, size.y], "built": run.built.call()})


func write(row: Dictionary) -> void:
	var file := FileAccess.open(args["-out"], FileAccess.WRITE)
	file.store_string(JSON.stringify(row) + "\n")
	file.close()
	get_tree().quit()
