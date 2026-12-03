"""Render the hinged Daily Gift chest on a transparent background with Blender 4.5."""
import math
import os
from pathlib import Path

import bpy
from bpy_extras.object_utils import world_to_camera_view
from mathutils import Matrix, Vector


OUT = Path(os.environ["HOTR_GIFT_CHEST_RENDER"])
PAINT = Path(__file__).with_name("ChestPaint.png")
FRAMES = 30


def linear(value):
    return value / 12.92 if value <= 0.04045 else ((value + 0.055) / 1.055) ** 2.4


def rgb(hex_color):
    return tuple(linear(int(hex_color[index:index + 2], 16) / 255) for index in (0, 2, 4))


def material(name, color, metallic=0, roughness=.35, grain=None, glow=0):
    mat = bpy.data.materials.new(name)
    mat.diffuse_color = (*rgb(color), 1)
    mat.use_nodes = True
    shader = mat.node_tree.nodes.get("Principled BSDF")
    shader.inputs["Base Color"].default_value = mat.diffuse_color
    shader.inputs["Metallic"].default_value = metallic
    shader.inputs["Roughness"].default_value = roughness
    if glow:
        shader.inputs["Emission Color"].default_value = (*rgb(color), 1)
        shader.inputs["Emission Strength"].default_value = glow
    if grain:
        nodes = mat.node_tree.nodes
        links = mat.node_tree.links
        tex = nodes.new("ShaderNodeTexCoord")
        direction = nodes.new("ShaderNodeVectorMath")
        direction.operation = "MULTIPLY"
        direction.inputs[1].default_value = (1.5, 6, 18)
        noise = nodes.new("ShaderNodeTexNoise")
        noise.inputs["Scale"].default_value = 2.7
        noise.inputs["Detail"].default_value = 3
        ramp = nodes.new("ShaderNodeValToRGB")
        ramp.color_ramp.elements[0].position = .12
        ramp.color_ramp.elements[0].color = (*rgb(grain), 1)
        ramp.color_ramp.elements[1].position = .88
        ramp.color_ramp.elements[1].color = mat.diffuse_color
        bump = nodes.new("ShaderNodeBump")
        bump.inputs["Strength"].default_value = .11
        bump.inputs["Distance"].default_value = .017
        links.new(tex.outputs["Object"], direction.inputs[0])
        links.new(direction.outputs["Vector"], noise.inputs["Vector"])
        links.new(noise.outputs["Fac"], ramp.inputs["Fac"])
        links.new(noise.outputs["Fac"], bump.inputs["Height"])
        links.new(ramp.outputs["Color"], shader.inputs["Base Color"])
        links.new(bump.outputs["Normal"], shader.inputs["Normal"])
    return mat


def finish(obj, name, mat, parent=None, bevel=0):
    obj.name = name
    obj.data.materials.append(mat)
    if parent:
        obj.parent = parent
        obj.location -= parent.location
    if bevel:
        edges = obj.modifiers.new("Rounded cast edges", "BEVEL")
        edges.width = bevel
        edges.segments = 4
        edges.harden_normals = True
        obj.modifiers.new("Weighted face normals", "WEIGHTED_NORMAL")
    return obj


def block(name, loc, size, mat, bevel=.04, parent=None):
    bpy.ops.mesh.primitive_cube_add(size=1, location=loc)
    obj = bpy.context.object
    obj.dimensions = size
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    return finish(obj, name, mat, parent, bevel)


def dome(name, x, width, radius, base, rise, mat, parent):
    profile = [(-radius,base-.034)]
    profile += [(-radius*math.cos(step*math.pi/24),base+rise*math.sin(step*math.pi/24))
                for step in range(25)]
    profile.append((radius,base-.034))
    count = len(profile)
    vertices = [(side,y,z) for side in (x-width/2, x+width/2) for y,z in profile]
    faces = [tuple(range(count)),tuple(range(2*count-1,count-1,-1))]
    faces += [(i,i+count,(i+1)%count+count,(i+1)%count) for i in range(count)]
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(vertices,[],faces)
    mesh.update()
    for face in mesh.polygons[3:-2]:
        face.use_smooth = True
    obj = bpy.data.objects.new(name,mesh)
    bpy.context.collection.objects.link(obj)
    return finish(obj,name,mat,parent,.014)


def corner_foot(x,y,mat):
    rings = [(0.064,.400,.377),(.166,.420,.395),(.358,.272,.253)]
    vertices = [(x+dx*width/2,y+dy*depth/2,z)
                for z,width,depth in rings for dx,dy in ((-1,-1),(1,-1),(1,1),(-1,1))]
    faces = [(3,2,1,0),(8,9,10,11)]
    faces += [(layer+i,layer+(i+1)%4,layer+(i+1)%4+4,layer+i+4)
              for layer in (0,4) for i in range(4)]
    mesh = bpy.data.meshes.new("Flared corner foot")
    mesh.from_pydata(vertices,[],faces)
    mesh.update()
    obj = bpy.data.objects.new("Flared corner foot",mesh)
    bpy.context.collection.objects.link(obj)
    return finish(obj,obj.name,mat,bevel=.049)


def plate(name, outline, center, depth, mat, bevel=.015):
    cx, cy, cz = center
    vertices = [(cx+x,cy-offset,cz+z) for offset in (-depth/2, depth/2) for x, z in outline]
    n = len(outline)
    faces = [tuple(range(n-1, -1, -1)), tuple(range(n, 2*n))]
    faces += [(i, (i+1) % n, (i+1) % n+n, i+n) for i in range(n)]
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(vertices, [], faces)
    mesh.update()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    return finish(obj, name, mat, bevel=bevel)


def chest():
    gold = material("Polished rain-gold", "FFBE51", .65, .25)
    light_gold = material("Bright gold leaf", "FFE191", .48, .24)
    bronze = material("Recessed bronze", "A15C24", .49, .31)
    blue = material("Blue lacquer over carved oak", "266EBD", .22, .32, "133562")
    deep = material("Deep blue enamel", "184576", .25, .31, "101F48")
    interior = material("Amber velvet", "652E1C", .03, .68)
    lining = material("Golden lining", "D6A06C", .04, .58, glow=.16)
    jewel = material("Faceted sapphire", "19B5EC", .27, .18)
    pale_jewel = material("Sapphire reflection", "83DDFF", .32, .19)

    lid = bpy.data.objects.new("Lid hinge", None)
    bpy.context.collection.objects.link(lid)
    lid.location = (0, .965, 1.455)

    # Solid floor and four walls leave an actual opening above the tray.
    block("Lacquered floor", (0, 0, .215), (3.08, 1.94, .29), deep, .10)
    for y in (-.913, .913):
        block("Solid long side", (0, y, .858), (3.05, .204, 1.16), blue, .075)
        block("Recessed panel", (0, y*1.107, .827), (2.65, .061, .79), deep, .027)
        block("Blue carved inset", (0, y*1.138, .827), (2.55, .058, .692), blue, .022)
    for x in (-1.428, 1.428):
        block("Solid short side", (x, 0, .858), (.202, 1.83, 1.16), blue, .065)
        block("Short panel", (x*1.068, 0, .827), (.057, 1.58, .79), deep, .025)
        block("Short carved inset", (x*1.085, 0, .827), (.044, 1.48, .692), blue, .022)
    for y in (-.949, .949):
        block("Brass rim long", (0, y, 1.381), (3.15, .175, .152), gold)
        block("Brass base long", (0, y, .319), (3.16, .178, .172), gold)
        block("Rim highlight long", (0, y*1.097, 1.419), (2.98, .031, .030), light_gold, .014)
    for x in (-1.491, 1.491):
        block("Brass rim short", (x, 0, 1.381), (.183, 1.88, .152), gold)
        block("Brass base short", (x, 0, .319), (.186, 1.87, .172), gold)
        block("Rim highlight short", (x*1.063, 0, 1.419), (.031, 1.77, .030), light_gold, .014)
        for y in (-.961, .961):
            block("Rounded corner brace", (x, y, .840), (.294, .281, 1.116), gold, .066)
            corner_foot(x,y,gold)
            block("Top corner cap", (x, y, 1.29), (.373, .345, .266), gold, .074)

    block("Padded tray", (0, 0, .885), (2.66, 1.68, .228), interior, .105)
    block("Satin tray lining", (0, 0, .995), (2.54, 1.58, .122), lining, .090)
    for y in (-.802, .802):
        block("Long velvet lining", (0, y, 1.215), (2.61, .060, .284), lining, .028)
    for x in (-1.303, 1.303):
        block("Short velvet lining", (x, 0, 1.215), (.060, 1.61, .284), lining, .028)
    for y in (-.745, .745):
        block("Roll of velvet along rim", (0, y, 1.069), (2.55, .09, .09), lining, .040)
    for x in (-1.243, 1.243):
        block("Roll of velvet along rim", (x, 0, 1.069), (.09, 1.51, .09), lining, .040)

    # The lid completely covers the body rim. All attached details and the
    # underside turn with it on a single rigid hinge.
    block("Lid lower gilded edge", (0, 0, 1.532), (3.174, 2.073, .154), bronze, .063, lid)
    block("Lid gilded frame", (0, 0, 1.629), (3.196, 2.084, .200), gold, .086, lid)
    dome("Solid arched blue lid",0,3.126,.985,1.687,.513,blue,lid)
    dome("Central gold strap",0,.215,1.016,1.688,.544,gold,lid)
    for side in (-1, 1):
        dome("Arched end band",side*1.407,.367,1.014,1.688,.551,gold,lid)
        dome("Gold end panel recess",side*1.594,.045,.821,1.721,.406,bronze,lid)
        dome("Blue enamel end panel",side*1.626,.059,.746,1.728,.348,deep,lid)

    block("Velvet lid underside", (0, .019, 1.480), (2.75, 1.66, .072), interior, .037, lid)
    for y in (-.68, .71):
        block("Underside stitch long", (0, y, 1.443), (2.40, .026, .016), lining, .007, lid)
    for x in (-1.20, 1.20):
        block("Underside stitch short", (x, .015, 1.443), (.026, 1.39, .016), lining, .007, lid)
    for x in (-.91, .91):
        block("Hinge supports", (x, .996, 1.405), (.278, .161, .223), bronze, .037)
        block("Hinge leaves", (x, 1.017, 1.548), (.272, .141, .133), gold, .034, lid)

    diamond = [(-.325, 0), (0, -.365), (.325, 0), (0, .370)]
    plate("Brass clasp housing", diamond, (0, -1.055, 1.269), .117, gold, bevel=.046)
    plate("Dark enamel under the jewel", [(x*.76, z*.74) for x, z in diamond],
          (0, -1.117, 1.268), .025, deep, bevel=.014)
    drop = [(0, -.143), (.088, -.112), (.12, -.046), (.109, .022),
            (.067, .092), (.001, .181), (-.067, .092), (-.109, .022),
            (-.12, -.046), (-.088, -.112)]
    plate("Sapphire raindrop", [(x*1.16,z*1.16) for x,z in drop],
          (0, -1.145, 1.261), .066, jewel, bevel=.024)
    plate("Sapphire facet", [(-.064, -.048), (.002, .113), (.021, -.065), (-.026, -.096)],
          (0, -1.181, 1.265), .012, pale_jewel, bevel=.006)
    return lid


def aim(obj, point):
    obj.rotation_euler = (Vector(point) - obj.location).to_track_quat("-Z", "Y").to_euler()


def light(name, location, energy, color, size, target):
    data = bpy.data.lights.new(name, "AREA")
    data.energy = energy
    data.color = color
    data.shape = "DISK"
    data.size = size
    obj = bpy.data.objects.new(name, data)
    bpy.context.collection.objects.link(obj)
    obj.location = location
    aim(obj, target)
    return data


def paint_exterior(scene, lid):
    painting = bpy.data.images.load(str(PAINT))
    front_rail = [(32,146),(166,177),(168,244)]
    side_rail = [(166,177),(224,146),(168,244)]
    painted_front = [(220,436),(969,583),(960,974)]
    painted_side = [(969,583),(1298,417),(960,974)]

    def affine(source, target):
        coordinates = Matrix([(x,y,1) for x,y in source]).inverted()
        return tuple(coordinates @ Vector(axis) for axis in zip(*target))

    outer = (
        affine(front_rail,painted_front),
        affine(side_rail,painted_side),
        affine([(32,146),(166,177),(74,86)],[(220,436),(969,583),(443,76)]),
        affine([(166,177),(224,146),(195,120)],[(969,583),(1298,417),(1130,230)])
    )
    inset = (
        affine([(45,166),(156,192),(44,201)],[(339,535),(843,635),(341,742)]),
        affine([(175,191),(215,163),(175,219)],[(1045,627),(1224,526),(1055,822)])
    )

    def painted_material(material, property_color):
        mat = material.copy()
        mat.name = material.name + " with hand-painted finish"
        nodes, links = mat.node_tree.nodes, mat.node_tree.links
        output = nodes.get("Material Output")
        previous = output.inputs["Surface"].links[0].from_socket
        uv = nodes.new("ShaderNodeUVMap")
        uv.uv_map = "Closed chest painting"
        image = nodes.new("ShaderNodeTexImage")
        image.image = painting
        image.extension = "CLIP"
        links.new(uv.outputs["UV"],image.inputs["Vector"])
        painted = nodes.new("ShaderNodeEmission")
        painted.inputs["Strength"].default_value = 1.0
        links.new(image.outputs["Color"],painted.inputs["Color"])
        blend = nodes.new("ShaderNodeMixShader")
        factor = image.outputs["Alpha"]
        if property_color == "gold":
            # Keep the gold casting gold where painted highlights cross the
            # edge of an enamel panel in the source illustration.
            channels = nodes.new("ShaderNodeSeparateColor")
            links.new(image.outputs["Color"],channels.inputs["Color"])
            bias = nodes.new("ShaderNodeMath")
            bias.operation = "SUBTRACT"
            links.new(channels.outputs["Red"],bias.inputs[0])
            links.new(channels.outputs["Blue"],bias.inputs[1])
            key = nodes.new("ShaderNodeMapRange")
            key.inputs["From Min"].default_value = -.055
            key.inputs["From Max"].default_value = .075
            links.new(bias.outputs[0],key.inputs["Value"])
            mask = nodes.new("ShaderNodeMath")
            mask.operation = "MULTIPLY"
            links.new(key.outputs["Result"],mask.inputs[0])
            links.new(factor,mask.inputs[1])
            factor = mask.outputs[0]
        links.new(factor,blend.inputs[0])
        links.new(previous,blend.inputs[1])
        links.new(painted.outputs[0],blend.inputs[2])
        links.new(blend.outputs[0],output.inputs["Surface"])
        return mat

    # Project the illustration to closed-pose UVs. These UVs are attached to
    # the geometry, so the blue panels and brass move with the rear hinge.
    colors = {}
    toward_camera = scene.camera.matrix_world.to_quaternion() @ Vector((0,0,1))
    bpy.context.view_layer.update()
    for obj in bpy.context.scene.objects:
        name = obj.name.split(".")[0]
        if obj.type != "MESH":
            continue
        source = obj.data.materials[0]
        painting_lid = obj.parent == lid
        enamel = name in {"Blue carved inset","Short carved inset","Solid arched blue lid","Blue enamel end panel"}
        gold = name in {"Brass rim long","Brass rim short",
                        "Brass base long","Brass base short","Lid lower gilded edge","Lid gilded frame","Central gold strap",
                        "Arched end band","Gold end panel recess"}
        if not (enamel or gold):
            continue
        uv = obj.data.uv_layers.new(name="Closed chest painting")
        art_size = painting.size
        for polygon in obj.data.polygons:
            visible = polygon.normal.dot(toward_camera) > .052
            side = polygon.normal.x > .58
            transform = (outer[int(side)+2] if painting_lid else
                         inset[int(side)] if enamel else outer[int(side)])
            for index in polygon.loop_indices:
                vert = obj.data.vertices[obj.data.loops[index].vertex_index]
                projected = world_to_camera_view(scene,scene.camera,obj.matrix_world @ vert.co)
                point = Vector((projected.x*256,(1-projected.y)*256,1))
                uv.data[index].uv = (transform[0].dot(point)/art_size[0],
                                     1-transform[1].dot(point)/art_size[1]) if visible else (-1,-1)
        key = (source.name, "gold" if gold else "enamel")
        if key not in colors:
            colors[key] = painted_material(source,key[1])
        obj.data.materials[0] = colors[key]


def render():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    lid = chest()
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_EEVEE_NEXT"
    scene.render.film_transparent = True
    scene.render.resolution_x = scene.render.resolution_y = 256
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = "PNG"
    scene.render.image_settings.color_mode = "RGBA"
    scene.view_settings.view_transform = "Standard"
    scene.view_settings.exposure = 0

    camera = bpy.data.cameras.new("Decal camera")
    scene.camera = bpy.data.objects.new("Decal camera", camera)
    bpy.context.collection.objects.link(scene.camera)
    scene.camera.location = (5.8, -9.4, 6.84)
    aim(scene.camera, (0, 0, 1.83))
    camera.type = "ORTHO"
    camera.ortho_scale = 5.02
    light("Soft golden key", (-3.7,-4.6,6.6), 940, (1,.81,.56), 4, (0,0,1.3))
    light("Cool studio fill", (2.8,-5.2,3.8), 520, (.65,.83,1), 3.2, (0,0,1.5))
    light("Golden rim", (2.6,3.1,5.7), 1200, (1,.76,.44), 3.3, (0,0,1.5))
    light("Overhead rig", (-.3,-.25,7.5), 365, (.88,.94,1), 4.5, (0,0,1.5))
    gift_light = light("Light inside the gift", (0,-.33,1.49), 0, (1,.62,.20), 1.0, (0,.29,1.03))
    bpy.context.view_layer.update()
    paint_exterior(scene,lid)

    OUT.mkdir(parents=True, exist_ok=True)
    frames = (0, 14, FRAMES-1) if os.getenv("HOTR_GIFT_CHEST_DRAFT") else range(FRAMES)
    if os.getenv("HOTR_GIFT_CHEST_DRAFT"):
        scene.render.resolution_x = scene.render.resolution_y = 512
    for frame in frames:
        progress = frame/(FRAMES-1)
        lid.rotation_euler.x = math.radians(-96)*progress
        gift_light.energy = math.sin(progress*math.pi/2)*44
        scene.render.filepath = str(OUT / f"{frame:02d}.png")
        bpy.ops.render.render(write_still=True)


if __name__ == "__main__":
    render()
