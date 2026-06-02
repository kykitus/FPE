extends Node3D

@export var MAX_WALK_SPEED : float = 0.1
@export var WALK_ACCELERATION : float = 0.2
@export var MAX_HEAD_ROTATION_SPEED : float = 0.55
@export var HEAD_ROTATION_TIME : float = 0.46
@export var APPROACHING_TIME : float = 1.0

@export var SPEED_DROP_RATE : float = 100.0
@export var HEAD_ROTATION_SPEED_DROP_RATE : float = 10.0

@export var APPROACHING_CURVE : Curve
@export var HEAD_TURNING_CURVE : Curve

@export var Animator : AnimationPlayer = null

var Going : bool = false
var TurningH : bool = false
var TiltingH : bool = false
var TurningL : bool = false
var CanGo : bool = true

#
var HDeltaCounter : float = 0.0
var HCounterPercent : float = 0.0
var LDeltaCounter : float = 0.0
var LCounterPercent : float = 0.0

var TPos : Vector3 = Vector3.ZERO
var TRot : float = 0.0
var BasicDirection : Vector3 = Vector3(0, 0, -1)
var HDirection : Vector3 = Vector3.ZERO
var Direction : Vector3 = Vector3.ZERO
var Velocity : float = 0.0
var RVelocity : float = 0.0
var WalkBrake : int = 0

var jobs = 0
 

signal walking
signal stopped_walking
signal turning_head
signal stopped_turning_head
signal turning_legs
signal stopped_turning_legs

var checker : float
@export var DEBUG_TARGET_POSES : Array[Vector3]
var counter = 0

func _ready() -> void:
	set_physics_process(false)


func _physics_process(delta: float) -> void:
	HDeltaCounter += delta * MAX_HEAD_ROTATION_SPEED
	LDeltaCounter = HDeltaCounter
	Velocity = clampf(Velocity + (WALK_ACCELERATION * delta) * WalkBrake, 0.0, MAX_WALK_SPEED)
	
	
	if TurningH:
		HCounterPercent = clamp(HDeltaCounter / HEAD_ROTATION_TIME, 0.0, 1.0)
		$Head.rotation.y = lerp($Head.rotation.y, TRot, HEAD_TURNING_CURVE.sample_baked(HCounterPercent))
		#checker = $Head.rotation_degrees.y
		if round_to_2($Head.rotation.y) == TRot:
			stopped_turning_head.emit()
	
	if TiltingH:
		HCounterPercent = clamp(HDeltaCounter / HEAD_ROTATION_TIME, 0.0, 1.0)
		$Head.rotation = lerp($Head.rotation, HDirection, HEAD_TURNING_CURVE.sample_baked(HCounterPercent))
		if $Head.rotation == HDirection:
			stopped_turning_legs.emit()
	
	if TurningL:
		LCounterPercent = clamp(LDeltaCounter / APPROACHING_TIME, 0.0, 1.0)
		global_position = lerp(global_position, TPos, APPROACHING_CURVE.sample_baked(LCounterPercent))
		if global_position == TPos:
			stopped_turning_legs.emit()
	
	if Going:
		Animator.speed_scale = Velocity / MAX_WALK_SPEED
		global_position = global_position.move_toward(TPos, Velocity)
		if global_position == TPos:
			stopped_walking.emit()
	

func _input(_event: InputEvent) -> void:
	if Input.is_action_just_pressed("ActionLMB"):
		go_here(DEBUG_TARGET_POSES[counter], Vector3.ZERO)
		counter = (counter+1)%6
	
	WalkBrake = -1 if Input.is_action_pressed("SpaceKey") else 1

func go_here(pos : Vector3, post_direction : Vector3):
	pos.y = get_parent().position.y
	get_target_angle(pos)
	turn_head()
	await stopped_turning_head
	TurningH = false
	check_jobs()
	
	get_target_direction(pos)
	walk()
	await stopped_walking
	Going = false
	check_jobs()
	
	get_target_angle(post_direction)
	turn_head()
	await stopped_turning_head
	TurningH = false
	CanGo = true
	check_jobs()

func turn_head():
	HDeltaCounter = 0.0
	turning_head.emit()
	TurningH = true
	add_job()

func turn_legs():
	LDeltaCounter = 0.0
	turning_legs.emit()
	TurningL = true
	add_job()

func walk():
	walking.emit()
	Velocity = 0.0
	Going = true
	CanGo = false
	add_job()


func Tilt_head_towards(pos : Vector3):
	HDirection = (pos - global_position).normalized()
	turning_head.emit()
	TurningH = true
	add_job()
	await stopped_turning_head
	TurningH = false
	check_jobs()

func get_target_angle(src : Vector3):
	var dir = (src - $Head.global_position)
	TRot = round_to_2(atan2(dir.x, dir.z) + PI)
	#BasicDirection = $Head.global_position.direction_to(src)

func get_target_direction(src : Vector3):
	TPos = src
	Direction = (src - global_position).normalized()
	Direction.y = 0

func add_job():
	jobs += 1
	if jobs == 1:
		set_physics_process(true)

func check_jobs():
	if jobs == 0:
		set_physics_process(false)

func round_to_2(num : float) -> float:
	return round(num * 100) / 100
