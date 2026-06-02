class_name PoissonDiskSampler extends Node


const SQRT_TWO = sqrt(2)

static func generate_points(bounds: Rect2, min_dist: float, attempts: int, _is_valid_point: Callable) -> Array[Vector2i]:
	var cell_size: float = min_dist / SQRT_TWO
	var grid_size: Vector2 = Vector2(
		max(floor(bounds.size.x / cell_size), 1.0),
		max(floor(bounds.size.y / cell_size), 1.0))
	var real_cell_size: Vector2 = bounds.size / grid_size
	
	var grid: Dictionary = {}

	var points: Array[Vector2i] = []
	var active_points: Array[int] = []

	var start_point: Vector2 = Vector2(0.0, 0.0)
	while true:
		start_point = get_random_start_point(bounds)
		if _is_valid_point.call(start_point):
			break
	active_points.append(insert_sample(grid, points, start_point, real_cell_size))

	while !active_points.is_empty():
		var rand_index: int = 0 #randi() % active_points.size()
		var active_point: Vector2 = points[active_points[rand_index]]
		var point_found = false
		for _k in attempts:
			var rand_angle: float = 2.0 * PI * randf()
			var sample_point: Vector2 = active_point + Vector2(cos(rand_angle), sin(rand_angle)) * lerpf(min_dist, min_dist, randf())
			if _is_valid_point.call(sample_point):
				var sample_cell_index: Vector2i = get_grid_cell_index(sample_point, real_cell_size)
				if !is_point_nearby(sample_point, points, min_dist):
					active_points.append(insert_sample(grid, points, sample_point, sample_cell_index))
					point_found = true
		if !point_found:
			active_points.remove_at(rand_index)
	return points

static func get_random_start_point(bounds: Rect2) -> Vector2:
	return Vector2(
			lerpf(bounds.position.x, bounds.end.x, randf()),
			lerpf(bounds.position.y, bounds.end.y, randf()))

static func insert_sample(grid: Dictionary, points: Array[Vector2i], point: Vector2i, cell_index: Vector2i) -> int:
	points.append(point)
	var new_index: int = points.size() - 1
	grid[cell_index] = new_index
	return new_index

static func get_grid_cell_index(point: Vector2, real_cell_size: Vector2) -> Vector2i:
	return Vector2i(int(point.x / real_cell_size.x), int(point.y / real_cell_size.y))

static func is_point_nearby(point: Vector2, points: Array[Vector2i], min_dist: float):
	var min_dist_squared: float = min_dist * min_dist
	for temp_point in points:
		if point.distance_squared_to(temp_point) < min_dist_squared:
			return true
	return false

static func is_near_grid_point(point: Vector2, nearby_index: Vector2i, points: Array[Vector2], grid: Dictionary, min_dist_squared: float):
	return grid.has(nearby_index) && point.distance_squared_to(points[grid[nearby_index]]) < min_dist_squared




## FOR GRAPH-LIKE STRUCTURES E.G SECTIONS

static func generate_dynamic_sized_points(bounds: Rect2, list : Array[SectionD], attempts: int, _is_valid_point: Callable) -> Array[Vector2i]:
	var cell_size: float = 1 / SQRT_TWO
	var grid_size: Vector2 = Vector2(
		max(floor(bounds.size.x / cell_size), 1.0),
		max(floor(bounds.size.y / cell_size), 1.0))
	var real_cell_size: Vector2 = bounds.size / grid_size
	var grid: Dictionary = {}
	
	var appendables : Dictionary = {}
	
	var points: Array[Vector2i] = []

	list[0].pos = Vector2(0.0, 0.0)
	appendables[list[0].id] = list[0]
	insert_sample(grid, points, list[0].pos, real_cell_size)
	
	if list.size() < 2:
		return points
	
	for i in range(1, list.size()): # It needs to loop like that in order to skip the first element
		
		var rand_index: int = 0
		var active_point: SectionD = appendables[list[i].src]
		var point_found = false
		
		for _k in attempts:
			var rand_angle: float = 2.0 * PI * randf()
			var sample_point: Vector2 = Vector2(active_point.pos) + Vector2(cos(rand_angle), sin(rand_angle)) * (list[i].size + active_point.size) #lerpf(i.size + active_point.size, 1.1 * (i.size + active_point.size), randf())
			sample_point += sample_point.normalized() * 7
			if _is_valid_point.call(sample_point):
				var sample_cell_index: Vector2i = get_grid_cell_index(sample_point, real_cell_size)
				if !is_point_nearby(sample_point, points, active_point.size + list[i].size):
					list[i].pos = sample_point
					point_found = true
					if appendables.has(list[i].id):
						if randi()%3 == 0:
							appendables[list[i].id] = list[i]
					else:
						appendables[list[i].id] = list[i]
					insert_sample(grid, points, sample_point, sample_cell_index)
					break
	return points



## PLACE VARIABLE NUMBER OF POINTS
static func generate_specified_amount_of_points(bounds: Rect2, amount : int, min_dist: float, attempts: int, _is_valid_point: Callable) -> Array[Vector2i]:
	var cell_size: float = min_dist / SQRT_TWO
	var grid_size: Vector2 = Vector2(
		max(floor(bounds.size.x / cell_size), 1.0),
		max(floor(bounds.size.y / cell_size), 1.0))
	var real_cell_size: Vector2 = bounds.size / grid_size

	var grid: Dictionary = {}

	var points: Array[Vector2i] = []
	var active_points: Array[int] = []

	var rand_angle: float = 2.0 * PI * randf()
	var start_point: Vector2 = bounds.position + Vector2(cos(rand_angle), sin(rand_angle)) * 5
	active_points.append(insert_sample(grid, points, start_point, real_cell_size))

	while points.size() < amount && !active_points.is_empty():
		var rand_index: int = 0 #randi() % active_points.size()
		var active_point: Vector2 = points[active_points[rand_index]]
		var point_found = false
		for _k in attempts:
			rand_angle = 2.0 * PI * randf()
			var sample_point: Vector2 = active_point + Vector2(cos(rand_angle), sin(rand_angle)).normalized() * Vector2(min_dist, min_dist) #Vector2(cos(rand_angle), sin(rand_angle)) * lerpf(min_dist, 1.3 * min_dist, randf())
			if _is_valid_point.call(sample_point):
				var sample_cell_index: Vector2i = get_grid_cell_index(sample_point, real_cell_size)
				if !is_point_nearby(sample_point, points, min_dist):
					active_points.append(insert_sample(grid, points, sample_point, sample_cell_index))
					point_found = true
					break
		if !point_found:
			active_points.remove_at(rand_index)
	return points
