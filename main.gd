extends Node3D

var car: CharacterBody3D
var speed := 0.0
var steer := 0.0
var road_length := 500.0
var ui_speed: Label

func _ready() -> void:
	_register_controls()
	_setup_world()
	_build_track()
	_build_car()
	_setup_camera()
	_setup_hud()

func _register_controls() -> void:
	for action in ["accelerate", "brake", "steer_left", "steer_right"]:
		if not InputMap.has_action(action):
			InputMap.add_action(action)
	var keys := {"accelerate": KEY_W, "brake": KEY_S, "steer_left": KEY_A, "steer_right": KEY_D}
	for action in keys:
		var event := InputEventKey.new()
		event.physical_keycode = keys[action]
		InputMap.action_add_event(action, event)

func _process(delta: float) -> void:
	var throttle := Input.get_action_strength("accelerate")
	var braking := Input.get_action_strength("brake")
	var turn := Input.get_action_strength("steer_right") - Input.get_action_strength("steer_left")
	speed = move_toward(speed, throttle * 48.0 - braking * 24.0, delta * (22.0 if throttle > 0.0 else 34.0))
	steer = move_toward(steer, turn, delta * 3.0)
	car.rotation.y -= steer * delta * clamp(abs(speed) / 18.0, 0.0, 1.4)
	var forward := -car.global_transform.basis.z
	car.velocity = forward * speed
	car.velocity.y = 0.0
	car.move_and_slide()
	car.position.x = clamp(car.position.x, -13.0, 13.0)
	if car.position.z < -road_length:
		car.position.z = 0.0
	if ui_speed:
		ui_speed.text = str(int(abs(speed) * 3.6)) + " KM/H"

func _setup_world() -> void:
	var world := WorldEnvironment.new()
	var env := Environment.new()
	env.background_mode = Environment.BG_SKY
	var sky := Sky.new()
	var sky_mat := ProceduralSkyMaterial.new()
	sky_mat.sky_top_color = Color(0.10, 0.20, 0.34)
	sky_mat.sky_horizon_color = Color(0.72, 0.77, 0.78)
	sky_mat.ground_bottom_color = Color(0.12, 0.15, 0.12)
	sky_mat.ground_horizon_color = Color(0.42, 0.46, 0.38)
	sky.sky_material = sky_mat
	env.sky = sky
	env.tonemap_mode = Environment.TONE_MAPPER_FILMIC
	env.ambient_light_source = Environment.AMBIENT_SOURCE_COLOR
	env.ambient_light_color = Color(0.55, 0.62, 0.72)
	env.ambient_light_energy = 0.65
	world.environment = env
	add_child(world)
	var sun := DirectionalLight3D.new()
	sun.rotation_degrees = Vector3(-42, -28, 0)
	sun.light_energy = 1.35
	sun.shadow_enabled = true
	sun.directional_shadow_max_distance = 90.0
	add_child(sun)
	var ground := _box(Vector3(0, -0.65, -220), Vector3(260, 1, 560), Color(0.19, 0.25, 0.17))
	add_child(ground)

func _build_track() -> void:
	var asphalt := StandardMaterial3D.new()
	asphalt.albedo_color = Color(0.105, 0.115, 0.12)
	asphalt.roughness = 0.92
	var road := _box(Vector3(0, -0.05, -220), Vector3(22, 0.3, 560), Color.WHITE)
	road.material_override = asphalt
	add_child(road)
	for side in [-1, 1]:
		var shoulder := _box(Vector3(side * 11.6, 0.02, -220), Vector3(1.2, 0.35, 560), Color(0.72, 0.68, 0.53))
		add_child(shoulder)
	for z in range(-500, 40, 12):
		var stripe := _box(Vector3(0, 0.12, z), Vector3(0.22, 0.035, 5.0), Color(0.92, 0.88, 0.70))
		add_child(stripe)
	for z in range(-490, 40, 24):
		for side in [-1, 1]:
			var tree := _make_tree()
			tree.position = Vector3(side * randf_range(19.0, 38.0), 0, z + randf_range(-5, 5))
			add_child(tree)
	for z in range(-480, 20, 80):
		for side in [-1, 1]:
			var rock := _box(Vector3(side * randf_range(15, 25), 0.5, z), Vector3(randf_range(1, 3), randf_range(1, 2), randf_range(1, 3)), Color(0.28, 0.29, 0.27))
			rock.rotation.y = randf() * 2.0
			add_child(rock)

func _make_tree() -> Node3D:
	var root := Node3D.new()
	var trunk := _cylinder(0.0, 0.45, 5.0, Color(0.20, 0.13, 0.08))
	trunk.position.y = 2.5
	root.add_child(trunk)
	for i in range(3):
		var crown := _sphere(Color(0.12 + randf() * 0.08, 0.22 + randf() * 0.12, 0.12))
		crown.scale = Vector3(2.2 - i * 0.35, 2.0, 2.0 - i * 0.25)
		crown.position.y = 4.3 + i * 1.25
		root.add_child(crown)
	return root

func _build_car() -> void:
	car = CharacterBody3D.new()
	car.position = Vector3(0, 0.65, 8)
	add_child(car)
	var body := _box(Vector3(0, 0, 0), Vector3(2.15, 0.72, 4.2), Color(0.68, 0.055, 0.035))
	body.position.y = 0.0
	car.add_child(body)
	var cabin := _box(Vector3(0, 0.68, 0.25), Vector3(1.65, 0.85, 1.95), Color(0.055, 0.10, 0.14))
	car.add_child(cabin)
	var roof := _box(Vector3(0, 1.14, 0.25), Vector3(1.5, 0.12, 1.7), Color(0.72, 0.08, 0.045))
	car.add_child(roof)
	for x in [-1.12, 1.12]:
		for z in [-1.35, 1.35]:
			var wheel := _cylinder(0.0, 0.42, 0.28, Color(0.025, 0.025, 0.028))
			wheel.rotation.z = PI / 2
			wheel.position = Vector3(x, -0.25, z)
			car.add_child(wheel)
	var collision := CollisionShape3D.new()
	var shape := BoxShape3D.new()
	shape.size = Vector3(2.0, 1.2, 4.0)
	collision.shape = shape
	car.add_child(collision)

func _setup_camera() -> void:
	var camera := Camera3D.new()
	camera.position = Vector3(0, 5.3, 11.5)
	camera.rotation_degrees = Vector3(-17, 0, 0)
	camera.fov = 72
	car.add_child(camera)
	camera.current = true

func _setup_hud() -> void:
	var layer := CanvasLayer.new()
	add_child(layer)
	var panel := ColorRect.new()
	panel.color = Color(0.015, 0.025, 0.035, 0.72)
	panel.position = Vector2(24, 22)
	panel.size = Vector2(250, 76)
	layer.add_child(panel)
	ui_speed = Label.new()
	ui_speed.position = Vector2(42, 37)
	ui_speed.add_theme_font_size_override("font_size", 30)
	ui_speed.add_theme_color_override("font_color", Color(1, 0.82, 0.35))
	ui_speed.text = "0 KM/H"
	panel.add_child(ui_speed)
	_add_touch_button(layer, "◀", "steer_left", Vector2(34, -132))
	_add_touch_button(layer, "▶", "steer_right", Vector2(132, -132))
	_add_touch_button(layer, "BRAKE", "brake", Vector2(-236, -128), Vector2(105, 76))
	_add_touch_button(layer, "GAS", "accelerate", Vector2(-120, -128), Vector2(105, 76))

func _add_touch_button(layer: CanvasLayer, caption: String, action: String, offset: Vector2, size := Vector2(88, 88)) -> void:
	var button := Button.new()
	button.text = caption
	button.size = size
	button.anchor_left = 1.0 if offset.x < 0 else 0.0
	button.anchor_right = button.anchor_left
	button.anchor_top = 1.0
	button.anchor_bottom = 1.0
	button.position = offset
	button.add_theme_font_size_override("font_size", 22)
	button.modulate = Color(1, 1, 1, 0.88)
	layer.add_child(button)
	button.button_down.connect(func(): Input.action_press(action))
	button.button_up.connect(func(): Input.action_release(action))

func _box(pos: Vector3, dimensions: Vector3, color: Color) -> MeshInstance3D:
	var node := MeshInstance3D.new()
	var mesh := BoxMesh.new()
	mesh.size = dimensions
	node.mesh = mesh
	node.position = pos
	var mat := StandardMaterial3D.new()
	mat.albedo_color = color
	mat.roughness = 0.78
	node.material_override = mat
	return node

func _cylinder(bottom: float, top: float, height: float, color: Color) -> MeshInstance3D:
	var node := MeshInstance3D.new()
	var mesh := CylinderMesh.new()
	mesh.bottom_radius = top
	mesh.top_radius = bottom
	mesh.height = height
	node.mesh = mesh
	var mat := StandardMaterial3D.new()
	mat.albedo_color = color
	node.material_override = mat
	return node

func _sphere(color: Color) -> MeshInstance3D:
	var node := MeshInstance3D.new()
	node.mesh = SphereMesh.new()
	var mat := StandardMaterial3D.new()
	mat.albedo_color = color
	mat.roughness = 0.9
	node.material_override = mat
	return node
