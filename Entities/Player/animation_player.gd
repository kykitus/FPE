extends AnimationPlayer

var StopWalking = false

func animation_finished() -> void:
	if StopWalking:
		pause()


func _on_body_walking() -> void:
	StopWalking = false
	play("bump")

func _on_body_stopped_walking() -> void:
	StopWalking = true
