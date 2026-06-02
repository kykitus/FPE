extends Resource
class_name SectionD

var pos : Vector2i

var id : int
var src : int
var size : int
var rooms : int
var min_dist : float

func _init(i, s, siz, r, md) -> void:
	id = i
	src = s
	size = siz
	rooms = r
	min_dist = md
