extends Control

signal turn_left
signal turn_right
signal walk


func _on_left_button_down() -> void:
	turn_left.emit()


func _on_right_button_up() -> void:
	turn_right.emit()


func _on_front_button_down() -> void:
	walk.emit()
