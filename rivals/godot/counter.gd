extends Node

static var calls := 0


func _process(_dt: float) -> void:
	calls += 1
