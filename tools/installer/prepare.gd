extends SceneTree
# Run by tools/package.py. Writes the icon of the installer from game/icon.svg and the licences of the engine.
# godot --headless --script tools/installer/prepare.gd -- <icon.svg> <out.ico> <licences.txt>

func _init() -> void:
	var a := OS.get_cmdline_user_args()
	var svg := FileAccess.get_file_as_string(a[0])
	var pictures: Array[PackedByteArray] = []
	var sizes := [16, 24, 32, 48, 64, 128, 256]
	for size in sizes:
		var image := Image.new()
		if image.load_svg_from_string(svg, size / 256.0) != OK:
			quit(1)
			return
		pictures.append(image.save_png_to_buffer())
	var ico := FileAccess.open(a[1], FileAccess.WRITE)
	ico.store_16(0)
	ico.store_16(1)
	ico.store_16(sizes.size())
	var at := 6 + 16 * sizes.size()
	for i in sizes.size():
		ico.store_8(sizes[i] % 256)
		ico.store_8(sizes[i] % 256)
		ico.store_16(0)
		ico.store_16(1)
		ico.store_16(32)
		ico.store_32(pictures[i].size())
		ico.store_32(at)
		at += pictures[i].size()
	for picture in pictures:
		ico.store_buffer(picture)
	ico.close()
	var text := FileAccess.open(a[2], FileAccess.WRITE)
	text.store_string("Godot Engine\n\n" + Engine.get_license_text() + "\n\nParts of the engine made by others\n")
	for part in Engine.get_copyright_info():
		text.store_string("\n" + part.name + "\n")
		for piece in part.parts:
			for who in piece.copyright:
				text.store_string("  Copyright (c) " + who + "\n")
			text.store_string("  License: " + piece.license + "\n")
	var texts := Engine.get_license_info()
	for id in texts:
		text.store_string("\n---- " + id + " ----\n\n" + texts[id] + "\n")
	text.close()
	quit(0)
