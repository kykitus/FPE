extends Camera3D

var RotationTarget : float = 0
var PosTarget : int = 0
var BaseRotation : Vector3 = Vector3.ZERO

var turning_engine: Callable = normal_turn

# Called when the node enters the scene tree for the first time.
func _ready() -> void:
	Input.mouse_mode = Input.MOUSE_MODE_CAPTURED

# Called every frame. 'delta' is the elapsed time since the previous frame.
func _physics_process(delta: float) -> void:
	pass


var rotation_speed: float = 0.005
func _input(event: InputEvent) -> void:
	turning_engine.call(event)


func normal_turn(event: InputEvent) -> void:
	if event is InputEventMouseMotion:
		var mouse_motion_event: InputEventMouseMotion = event as InputEventMouseMotion
		rotation.y -= mouse_motion_event.relative.x * rotation_speed
		rotation.x -= mouse_motion_event.relative.y * rotation_speed
		rotation.x = BaseRotation.x + clampf(rotation.x, PI*-0.4, PI*0.4)
		rotation.y = BaseRotation.y + clampf(rotation.y, PI*-0.8, PI*0.8)
