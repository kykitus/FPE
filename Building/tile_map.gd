extends GridMap

var mapref : CellMap = CellMap.new()

var MapCircleRadius : int = 100

@export var min_room_dist : int = 8
@export var draw_obstacles : bool = false
@export var obstacle_dist : float = 4
@export var WALL_MAP : GridMap = null

# Called when the node enters the scene tree for the first time.
func _ready() -> void:
	mapref.setup()
	mapref.set_WallMap(WALL_MAP)
	
	var data : Array[SectionD] = read_yaml_config()
	gen_sections(data, false)
	for section in data:
		#gen_obstacles(section.pos, section.size, draw_obstacles)
		gen_rooms(section.pos, section.size, section.rooms, section.min_dist, true)
		gen_sec_hallways(true)
	return


func in_Circle(point: Vector2, cpos : Vector2i, radius : int) -> bool:
	return Geometry2D.is_point_in_circle(point, cpos, radius)
	

func draw_layer(id : int) -> void:
	for i in mapref.get_poses(id):
		set_cell_item(Vector3(i.x, 0, i.y), 6, 1)

func gen_sections(sections : Array[SectionD], draww : bool = false) -> void:
	var data : Array[Vector2i] = PoissonDiskSampler.generate_dynamic_sized_points(Rect2i(Vector2i(-100, -100), Vector2i(200, 200)), sections, 30, in_Circle.bind(Vector2i(0, 0), MapCircleRadius))
	mapref.emplace_sections(data)
	if draww:
		draw_layer(0)

func gen_obstacles(center : Vector2i, radius : int, draww : bool = false) -> void:
	mapref.emplace_points(PoissonDiskSampler.generate_points(Rect2i(center, Vector2i(radius, radius)), obstacle_dist, 20, in_Circle.bind(center, radius)))
	if draww:
		draw_layer(1)

func gen_rooms(center : Vector2i, radius : int, rooms : int, min_dist : float, draww : bool = false) -> void:
	mapref.emplace_rooms(PoissonDiskSampler.generate_specified_amount_of_points(Rect2i(center, Vector2i(radius, radius)), rooms, min_dist, 20, in_Circle.bind(center, radius)))
	if draww:
		draw_layer(2)

func gen_sec_hallways(draww : bool = false) -> void:
	mapref.connect_rooms()
	if draww:
		draw_layer(3)
		draw_layer(4)

func gen_doors() -> void:
	pass

func read_yaml_config() -> Array[SectionD]:
	var result : Array[SectionD]
	
	var yamler = YAML.load_file("Debug/map.yaml")
	var data = yamler.get_data()
	
	for i in data.sections:
		result.append(SectionD.new(i["id"], i["src"], i["size"], i["rooms"], i["min_dist"]))
	
	return result
