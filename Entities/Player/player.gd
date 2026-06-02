extends Node3D

var IsStanding: bool = true

func jump():
	$Body.position = Vector3.ZERO
	position.z -= 7
	

func regain_position():
	pass

func _on_hud_walk() -> void:
	pass
