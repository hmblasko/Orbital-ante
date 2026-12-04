"""Shared helpers for Orbital Ante's Blender-made models.

Models are built by script, coloured per corner and written to a small ".bytes" file the game reads itself
(Scripts/Runtime/Look/ModelFile.cs). A model may also be drawn with texture pictures: give its pieces a UV map named
TEX, export with export(..., textures="<set>") and write the pictures with save_texture_set() (see both). Run a build script with:

    blender -b -P tools/blender/build_weapons.py

Working space in Blender: X is the model's right, Y is forward (out of the barrel, the ship's nose), Z is up,
in metres. The exporter turns that into the game's space (X right, Y up, Z forward).
"""
import bpy, bmesh, math, struct, os, random
from mathutils import Vector, Matrix, Euler, noise, kdtree
from mathutils.bvhtree import BVHTree
import bmesh


def reset_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def _new_object(name, bm, colour, smooth_angle=40.0, recalc=True):
    mesh = bpy.data.meshes.new(name)
    # Whatever order a closed shape's corners were made in, its faces are turned to look outward.
    # (An open skin has no inside to tell by, so its maker passes recalc=False and orders it by hand.)
    if recalc:
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    bm.normal_update()
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.scene.collection.objects.link(obj)
    obj["oa_colour"] = list(colour)
    obj["oa_smooth"] = smooth_angle
    for p in mesh.polygons:
        p.use_smooth = True
    return obj


def _place(obj, location, rotation=None, scale=None):
    """Moves the piece's points themselves, so every piece stays in the model's own space."""
    m = Matrix.Translation(Vector(location))
    if rotation is not None:
        m = m @ rotation.to_matrix().to_4x4()
    if scale is not None:
        m = m @ Matrix.Diagonal((*scale, 1.0))
    obj.data.transform(m)
    obj.data.update()
    return obj


def box(name, centre, size, colour, bevel=0.004, segments=2, rot=(0, 0, 0)):
    """A box with rounded edges. size is (x, y, z)."""
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    bmesh.ops.scale(bm, vec=Vector(size), verts=bm.verts)
    if bevel > 0:
        b = min(bevel, min(size) * 0.45)
        bmesh.ops.bevel(bm, geom=bm.edges[:], offset=b, segments=segments, profile=0.5, affect='EDGES', clamp_overlap=True)
    obj = _new_object(name, bm, colour)
    return _place(obj, centre, Euler([math.radians(a) for a in rot]))


def cylinder(name, start, end, radius, colour, radius_end=None, segments=20, bevel=0.0, cap=True):
    """A cylinder (or cone) from one point to another."""
    start, end = Vector(start), Vector(end)
    length = (end - start).length
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=cap, cap_tris=False, segments=segments,
                          radius1=radius, radius2=radius if radius_end is None else radius_end, depth=length)
    if bevel > 0 and cap:
        rim = [e for e in bm.edges if abs(e.verts[0].co.z - e.verts[1].co.z) < 1e-6]
        bmesh.ops.bevel(bm, geom=rim, offset=min(bevel, radius * 0.6), segments=2, profile=0.5, affect='EDGES', clamp_overlap=True)
    obj = _new_object(name, bm, colour, 50.0)
    axis = (end - start).normalized()
    return _place(obj, (start + end) * 0.5, Vector((0, 0, 1)).rotation_difference(axis))


def lathe(name, origin, axis, profile, colour, segments=24):
    """Spins a profile round an axis. profile is a list of (distance along the axis, radius)."""
    bm = bmesh.new()
    rings = []
    for along, radius in profile:
        ring = [bm.verts.new((radius * math.cos(2 * math.pi * i / segments), radius * math.sin(2 * math.pi * i / segments), along))
                for i in range(segments)]
        rings.append(ring)
    for a, b in zip(rings, rings[1:]):
        for i in range(segments):
            j = (i + 1) % segments
            bm.faces.new((a[i], a[j], b[j], b[i]))
    bm.faces.new(list(reversed(rings[0])))
    bm.faces.new(rings[-1])
    obj = _new_object(name, bm, colour, 35.0)
    return _place(obj, origin, Vector((0, 0, 1)).rotation_difference(Vector(axis).normalized()))


def slab(name, outline, width, colour, bevel=0.006, segments=3, x=0.0):
    """A flat outline given real thickness and rounded edges: stocks, grips, magazines, fins, panels.

    outline is a list of (forward, up) points going round the shape once, thickened along X.
    """
    bm = bmesh.new()
    front = [bm.verts.new((-width / 2, p[0], p[1])) for p in outline]
    back = [bm.verts.new((width / 2, p[0], p[1])) for p in outline]
    n = len(outline)
    bm.faces.new(front)
    bm.faces.new(list(reversed(back)))
    for i in range(n):
        j = (i + 1) % n
        bm.faces.new((front[j], front[i], back[i], back[j]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    if bevel > 0:
        bmesh.ops.bevel(bm, geom=bm.edges[:], offset=min(bevel, width * 0.45), segments=segments, profile=0.5, affect='EDGES', clamp_overlap=True)
    obj = _new_object(name, bm, colour)
    return _place(obj, (x, 0, 0))


def sphere(name, centre, radius, colour, scale=(1, 1, 1), segments=16):
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=segments, v_segments=segments // 2, radius=radius)
    obj = _new_object(name, bm, colour, 80.0)
    return _place(obj, centre, None, scale)


def turn(obj, degrees, pivot=(0, 0, 0)):
    """Turns a piece about the upright axis through pivot. Positive is clockwise seen from above."""
    m = Matrix.Translation(Vector(pivot)) @ Matrix.Rotation(-math.radians(degrees), 4, 'Z') @ Matrix.Translation(-Vector(pivot))
    obj.data.transform(m)
    obj.data.update()
    return obj


def densify(obj, longest):
    """Cuts long edges so there are enough corners for paint and crumpling to show on big flat faces."""
    bm = bmesh.new()
    bm.from_mesh(obj.data)
    for _ in range(4):
        long_edges = [e for e in bm.edges if e.calc_length() > longest]
        if not long_edges:
            break
        bmesh.ops.subdivide_edges(bm, edges=long_edges, cuts=1, use_grid_fill=True)
    bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 4])
    bm.to_mesh(obj.data)
    bm.free()
    for p in obj.data.polygons:
        p.use_smooth = True
    return obj


def crumple(obj, amount, grain=3.0, seed=0):
    """Pushes corners in and out a little, like foil or beaten metal fitted by hand."""
    bm = bmesh.new()
    bm.from_mesh(obj.data)
    bm.normal_update()
    for v in bm.verts:
        n = noise.noise(v.co * grain + Vector((seed * 7.3, seed * 1.9, 0))) + 0.5 * noise.noise(v.co * grain * 2.7 + Vector((0, 0, seed * 3.3)))
        v.co += v.normal * (n * amount)
    bm.to_mesh(obj.data)
    bm.free()
    return obj


def socket(name, position):
    """A named attachment point (muzzle, hand, magazine)."""
    e = bpy.data.objects.new("socket_" + name, None)
    e.location = position
    bpy.context.scene.collection.objects.link(e)
    return e


# ------------------------------------------------------------------ paint

def _srgb_to_linear(c):
    return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4


def paint(obj, wear=0.5, dirt=0.5, mottle=0.5, seed=0, wear_colour=None, gradient=0.08, grain=9.0):
    """Hand-painted look, worked out per corner and stored in the mesh:
    lighter worn paint on outward edges, darker grime in creases, soft blotches of lighter and darker paint,
    and a slight top-to-bottom gradient. Colours are as seen on screen (not linear).
    """
    mesh = obj.data
    base = Vector(obj["oa_colour"][:3])
    bm = bmesh.new()
    bm.from_mesh(mesh)
    bm.verts.ensure_lookup_table()
    bm.normal_update()
    zs = [v.co.z for v in bm.verts]
    zmin, zmax = min(zs), max(zs)
    values = {}
    for v in bm.verts:
        # How much the surface bulges out (+) or folds in (-) here.
        curve = 0.0
        for e in v.link_edges:
            other = e.other_vert(v)
            d = other.co - v.co
            if d.length > 1e-9:
                curve -= v.normal.dot(d.normalized())
        curve /= max(1, len(v.link_edges))
        world = v.co
        n1 = noise.noise(world * grain + Vector((seed * 3.1, 0, 0)))
        n2 = noise.noise(world * grain * 4.0 + Vector((0, seed * 5.7, 0)))
        height = 0.0 if zmax - zmin < 1e-6 else (world.z - zmin) / (zmax - zmin)
        colour = base.copy()
        colour *= 1.0 + mottle * (0.16 * n1 + 0.08 * n2)
        colour *= 1.0 - gradient + 2.0 * gradient * height
        worn = max(0.0, min(1.0, (curve - 0.07) * 5.0 * (0.7 + 1.2 * n1))) * wear
        target = Vector(wear_colour) if wear_colour else base * 1.55 + Vector((0.08, 0.08, 0.08))
        colour = colour.lerp(target, worn * 0.6)
        grime = max(0.0, min(1.0, (-curve - 0.03) * 5.0)) * dirt
        colour = colour.lerp(base * 0.45, grime * 0.75)
        values[v.index] = [max(0.0, min(1.0, c)) for c in colour]
    bm.free()
    layer = mesh.color_attributes.get("Col") or mesh.color_attributes.new("Col", 'FLOAT_COLOR', 'POINT')
    for i, v in enumerate(mesh.vertices):
        c = values[i]
        # Blender's own renderer wants linear numbers; the exporter turns them back.
        layer.data[i].color = (_srgb_to_linear(c[0]), _srgb_to_linear(c[1]), _srgb_to_linear(c[2]), 1.0)


# ------------------------------------------------------------------ export

def _linear_to_srgb(c):
    c = max(0.0, min(1.0, c))
    return c * 12.92 if c <= 0.0031308 else 1.055 * c ** (1 / 2.4) - 0.055


TEX = "Tex"     # the UV map a textured model's pictures are baked and drawn with (ModelPart.TexCoords in the game)
# Corner layers a far copy's shape may carry: the full shape's shading where each corner lies (see _carry_pictures).
SHADE_NORMAL, SHADE_TANGENT, SHADE_SIGN = "OAShadeN", "OAShadeT", "OAShadeS"


def auto_smooth(mesh, degrees):
    """Edges sharper than this many degrees are drawn as hard edges. Blender 4.0 has it as a mesh setting; from 4.1
    on the edges themselves are marked (the scripts run on either)."""
    if hasattr(mesh, "use_auto_smooth"):
        mesh.use_auto_smooth = True
        mesh.auto_smooth_angle = math.radians(degrees)
    else:
        mesh.set_sharp_from_angle(angle=math.radians(degrees))


def _triangulated(obj):
    """A throwaway copy of a piece's mesh cut into triangles, for working out picture directions (Blender's
    tangents need triangles or quads, and a triangle has only one answer). The caller removes it."""
    mesh = obj.data.copy()
    bm = bmesh.new()
    bm.from_mesh(mesh)
    bmesh.ops.triangulate(bm, faces=bm.faces[:])
    bm.to_mesh(mesh)
    bm.free()
    return mesh


def _part_arrays(objects, textured=False):
    """Corners of several pieces as flat lists in the game's space, sharing corners that are identical.

    With textured=True every piece must have a UV map named TEX; each corner then also carries where it sits on the
    pictures and the direction the pictures run across the surface (Blender's own tangents, worked out from that
    map, so they match the normal map baked from it exactly).
    """
    positions, normals, colours, finishes, uvs, tangents, triangles = [], [], [], [], [], [], []
    index = {}
    for obj in objects:
        mesh = obj.data
        temporary = None
        if textured:
            if mesh.uv_layers.get(TEX) is None:
                raise ValueError("piece %s has no UV map named %r, but the model is textured" % (obj.name, TEX))
            mesh = temporary = _triangulated(obj)
        auto_smooth(mesh, obj.get("oa_smooth", 40.0))
        if textured:
            # Also works out the split normals.
            mesh.calc_tangents(uvmap=TEX)
        elif hasattr(mesh, "calc_normals_split"):
            mesh.calc_normals_split()
        mesh.calc_loop_triangles()
        # A far copy's shape carries the full shape's shading (_carry_pictures): used wherever a corner has it.
        carried = mesh.attributes.get(SHADE_NORMAL) is not None and mesh.attributes.get(SHADE_TANGENT) is not None \
            and mesh.attributes.get(SHADE_SIGN) is not None
        if carried:
            shade_n, shade_t, shade_s = (mesh.attributes[SHADE_NORMAL].data, mesh.attributes[SHADE_TANGENT].data,
                                         mesh.attributes[SHADE_SIGN].data)
        col = mesh.color_attributes.get("Col")
        mat = mesh.color_attributes.get("Mat")      # what the surface is made of: (how smooth, bare metal); see oa_real.made_of
        uv = mesh.uv_layers.get(TEX).data if textured else None
        for tri in mesh.loop_triangles:
            corner = []
            for li in tri.loops:
                loop = mesh.loops[li]
                p = mesh.vertices[loop.vertex_index].co
                n = loop.normal
                own = True
                if carried and shade_n[li].vector.length > 0.5:
                    n, own = shade_n[li].vector, False
                c = col.data[loop.vertex_index].color if col else (0.5, 0.5, 0.5, 1)
                m = mat.data[loop.vertex_index].color if mat else (0.0, 0.0, 0.0, 1)
                # Blender (x right, y forward, z up) to the game (x right, y up, z forward).
                key = (round(p.x, 5), round(p.z, 5), round(p.y, 5), round(n.x, 3), round(n.z, 3), round(n.y, 3),
                       round(_linear_to_srgb(c[0]), 3), round(_linear_to_srgb(c[1]), 3), round(_linear_to_srgb(c[2]), 3),
                       round(max(0.0, min(1.0, m[0])), 2), round(max(0.0, min(1.0, m[1])), 2))
                if textured:
                    t, sign = (loop.tangent, loop.bitangent_sign) if own else (shade_t[li].vector, shade_s[li].value)
                    # Swapping y and z is a mirror, which turns "up the picture" over: Unity works it out as
                    # cross(normal, tangent) * w, Blender as cross(normal, tangent) * sign, so w = -sign.
                    key += (round(uv[li].uv[0], 5), round(uv[li].uv[1], 5),
                            round(t.x, 3), round(t.z, 3), round(t.y, 3), -1.0 if sign > 0 else 1.0)
                i = index.get(key)
                if i is None:
                    i = len(positions) // 3
                    index[key] = i
                    positions.extend(key[0:3])
                    normals.extend(key[3:6])
                    colours.extend(key[6:9])
                    finishes.extend(key[9:11])
                    if textured:
                        uvs.extend(key[11:13])
                        tangents.extend(key[13:17])
                corner.append(i)
            # Swapping two axes mirrors the model, so the order of each triangle's corners is flipped back.
            triangles.extend((corner[0], corner[2], corner[1]))
        if temporary is not None:
            bpy.data.meshes.remove(temporary)
    return positions, normals, colours, finishes, uvs, tangents, triangles


def _write_string(f, text):
    data = text.encode("utf-8")
    f.write(struct.pack("<B", len(data)))
    f.write(data)


def export(path, parts, sockets=(), textures=None):
    """parts: list of (name, [objects]). sockets: Blender empties made with socket(). textures: the name of the
    model's texture set, or None.

    The layout is "OAM1", or "OAM2" when any piece says what its surfaces are made of ("Mat", see oa_real.made_of):
    then two more bytes follow each piece's colours for every corner, how smooth and how far bare metal.
    "OAM3" when textures is given: the set's name follows the header, and after the finish every corner has two
    floats (where it sits on the pictures, from the UV map TEX) and four (the direction the pictures run across the
    surface, and +1 or -1 for which way is up on them). Every piece except the ones ending "Glow" must have the UV map;
    glowing pieces are drawn with their own material and get no place on the pictures. Write the pictures with
    save_texture_set(). A textured model still needs its corner colours ("Col"): they are what the game shows when
    its pictures are missing or shine is switched off, and what far-away paint is averaged from.
    The game reads all three (Scripts/Runtime/Look/ModelFile.cs).
    """
    os.makedirs(os.path.dirname(path), exist_ok=True)
    report = []
    says_finish = textures is not None or any(o.data.color_attributes.get("Mat") is not None for _, objects in parts for o in objects)
    with open(path, "wb") as f:
        f.write(b"OAM3" if textures else b"OAM2" if says_finish else b"OAM1")
        if textures:
            _write_string(f, textures)
        f.write(struct.pack("<i", len(parts)))
        for name, objects in parts:
            textured = bool(textures) and not name.endswith("Glow")
            positions, normals, colours, finishes, uvs, tangents, triangles = _part_arrays(objects, textured)
            count = len(positions) // 3
            if textures and not textured:
                uvs, tangents = [0.0] * (count * 2), [1.0, 0.0, 0.0, 1.0] * count
            _write_string(f, name)
            f.write(struct.pack("<ii", count, len(triangles) // 3))
            f.write(struct.pack("<%df" % len(positions), *positions))
            f.write(struct.pack("<%df" % len(normals), *normals))
            f.write(struct.pack("<%dB" % len(colours), *[int(round(c * 255)) for c in colours]))
            if says_finish:
                f.write(struct.pack("<%dB" % len(finishes), *[int(round(c * 255)) for c in finishes]))
            if textures:
                f.write(struct.pack("<%df" % len(uvs), *uvs))
                f.write(struct.pack("<%df" % len(tangents), *tangents))
            f.write(struct.pack("<%di" % len(triangles), *triangles))
            report.append("%s: %d corners, %d triangles" % (name, count, len(triangles) // 3))
        f.write(struct.pack("<i", len(sockets)))
        for s in sockets:
            # (Blender adds ".001" to a second empty of the same name, as when the far copy is written after the full one.)
            _write_string(f, s.name.replace("socket_", "").split(".")[0])
            f.write(struct.pack("<3f", s.location.x, s.location.z, s.location.y))
    print("OA wrote", path, os.path.getsize(path), "bytes;", "; ".join(report))


def read_model(path):
    """The pieces of a model file written by export(), as {name: (corners, places, triangles)}: corners in Blender's
    space (x right, y forward, z up), places on the pictures (None unless the layout is "OAM3"), and triangles as
    triples of corner numbers. For checking and carrying over, not for building on."""
    with open(path, "rb") as f:
        data = f.read()
    layout = data[3:4].decode()
    at = 4

    def text():
        nonlocal at
        n = data[at]
        value = data[at + 1:at + 1 + n].decode("utf-8")
        at += 1 + n
        return value
    if layout == "3":
        text()
    pieces = {}
    (count,) = struct.unpack_from("<i", data, at)
    at += 4
    for _ in range(count):
        name = text()
        corners, triangles = struct.unpack_from("<ii", data, at)
        at += 8
        flat = struct.unpack_from("<%df" % (corners * 3), data, at)
        at += corners * 12 + corners * 12 + corners * 3          # positions, normals, colours
        if layout in "23":
            at += corners * 2                                  # finish
        places = None
        if layout == "3":
            uv = struct.unpack_from("<%df" % (corners * 2), data, at)
            places = [(uv[i * 2], uv[i * 2 + 1]) for i in range(corners)]
            at += corners * 8 + corners * 16                   # places, tangents
        index = struct.unpack_from("<%di" % (triangles * 3), data, at)
        at += triangles * 12
        positions = [Vector((flat[i * 3], flat[i * 3 + 2], flat[i * 3 + 1])) for i in range(corners)]
        pieces[name] = (positions, places, [tuple(index[k * 3:k * 3 + 3]) for k in range(triangles)])
    return pieces


def pictures_from(path, parts):
    """Gives every triangle of the shapes in `parts` the places on the pictures that the same triangle has in the
    model file at `path` (written by export() when its pictures were baked).

    Building a far copy again without baking (build_creatures.py --far-only) has to unwrap the shapes again, and
    Blender's unwrapping does not lay its patches out the same way every run: in Ralph loop pass 19 a run put the
    Sprinter's head plate on another part of the pictures than the baked one, and its far copy came out with a pale
    patch over its head. The file the pictures were baked for is the truth, so the places are read from it. Every
    triangle must be found there (by its three corners, to a tenth of a millimetre): anything else means the shapes
    have changed since the bake, and the model must be built and baked again, so this refuses."""
    if not os.path.exists(path):
        raise ValueError("%s is missing: the pictures can only be reused with the model file they were baked for" % path)
    model = read_model(path)
    for piece, objects in parts:
        if piece.endswith("Glow"):
            continue
        stored = model.get(piece)
        if stored is None or stored[1] is None:
            raise ValueError("%s has no pictured piece %s: build the model again with its bake" % (path, piece))
        positions, places, triangles = stored
        tree = kdtree.KDTree(len(positions))
        for i, p in enumerate(positions):
            tree.insert(p, i)
        tree.balance()
        holding = {}
        for k, tri in enumerate(triangles):
            for i in tri:
                holding.setdefault(i, set()).add(k)
        missing = 0
        for o in objects:
            mesh = o.data
            layer = mesh.uv_layers.get(TEX) or mesh.uv_layers.new(name=TEX)
            mesh.calc_loop_triangles()
            for t in mesh.loop_triangles:
                spots = [mesh.vertices[v].co for v in t.vertices]
                found = None
                for spot in spots:
                    here = set()
                    for _, i, _ in tree.find_range(spot, 0.0001):
                        here |= holding.get(i, set())
                    found = here if found is None else found & here
                if not found:
                    missing += 1
                    continue
                # A sheet drawn from both sides has two triangles on the same corners: take the one facing the same
                # way (the file's corners are in the game's mirrored space, so its winding reads backwards here).
                def facing(k):
                    a, b, c = (positions[i] for i in triangles[k])
                    return (c - a).cross(b - a).normalized().dot(t.normal)
                corners = triangles[max(sorted(found), key=facing)]
                for li, spot in zip(t.loops, spots):
                    i = min(corners, key=lambda c: (positions[c] - spot).length)
                    layer.data[li].uv = places[i]
        if missing:
            raise ValueError("%d triangles of %s are not in %s: the shapes have changed since the pictures were baked, "
                             "so build the model again with its bake" % (missing, piece, path))
    print("OA places on the pictures read from", path)


# Where the game loads texture pictures from (ModelFile.TextureFolder under Resources).
TEXTURES = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "unity", "Assets", "OrbitalAnte",
                                         "Resources", "Models", "Textures"))


def save_texture_set(name, color, normal, mask, folder=None):
    """Writes a model's three texture pictures where the game loads them (ModelFile.TextureFile):
    <folder>/<name>_Color.png, _Normal.png, _Mask.png. color, normal and mask are Blender images (from a bake, for
    example). Color is sRGB; Normal is tangent space with green up (Blender's default bake, which is OpenGL's and
    Unity's way); Mask holds red = ambient occlusion (1 open, 0 a deep hollow), green = smoothness, blue = bare metal,
    and is linear. Sizes: 2048 for an enemy body, 1024 for a gun (2048 for the guns the player holds), square.
    The mask is written at half the size of the others (it changes slowly and is a quarter of the memory that way).
    Keep cloth, webbing and rubber at 0.06 smoothness or less in the mask: the shine is skipped only at 0.1 or
    below, and compression moves values by a step or two.
    The game's import rules (ModelTextureImportRules.cs) set compression and mip maps by the file name's ending.

    Two traps (19 Nov 2026 review, not yet seen in practice):
    - Bake the normal map on the same triangles the exporter uses: triangulate each low piece first with
      _triangulated()'s call (bmesh.ops.triangulate with its defaults), then bake, then export. Baking on quads that
      the exporter later splits another way gives faint diagonal shading across them.
    - Thinning for the far copy (thin) merges corners across the edges of UV islands; the places on the pictures
      are looked up again afterwards (_carry_pictures, Ralph loop pass 19), so a far copy no longer smears across
      seams. Still judge the far copy with the pictures on, from 5 m, before shipping it.
    """
    folder = folder or TEXTURES
    os.makedirs(folder, exist_ok=True)
    written = []
    if mask.size[0] > 64:
        # In place: a copy of a freshly baked picture comes out black (Blender 4.2).
        mask.scale(max(1, mask.size[0] // 2), max(1, mask.size[1] // 2))
    for suffix, image, colour_space in (("Color", color, "sRGB"), ("Normal", normal, "Non-Color"), ("Mask", mask, "Non-Color")):
        # (Only when it differs: changing it on a freshly baked picture throws the bake away, in Blender 4.2 at least.)
        if image.colorspace_settings.name != colour_space:
            image.colorspace_settings.name = colour_space
        target = os.path.join(folder, "%s_%s.png" % (name, suffix))
        image.filepath_raw = target
        image.file_format = 'PNG'
        image.save()
        written.append(target)
    print("OA wrote texture set", name, ":", ", ".join(written))
    return written


# ------------------------------------------------------------------ far copies

FAR = "Far"     # ModelFile.FarSuffix in the game: the far copy of model X is the file XFar


def _triangle_count(obj):
    obj.data.calc_loop_triangles()
    return len(obj.data.loop_triangles)


def _thinned(obj, ratio, shading=False):
    """A copy of one piece with about `ratio` of its triangles, keeping its shape, paint and how it is shaded.
    With shading=True a thinned copy's corners take the full shape's shading where they lie (_carry_pictures)."""
    copy = obj.copy()
    copy.data = obj.data.copy()
    bpy.context.scene.collection.objects.link(copy)
    if ratio < 0.999:
        mod = copy.modifiers.new("thin", 'DECIMATE')
        mod.decimate_type = 'COLLAPSE'
        mod.ratio = ratio
        graph = bpy.context.evaluated_depsgraph_get()
        mesh = bpy.data.meshes.new_from_object(copy.evaluated_get(graph), preserve_all_data_layers=True, depsgraph=graph)
        copy.modifiers.remove(mod)
        old = copy.data
        copy.data = mesh
        _carry_paint(old, mesh)
        _carry_pictures(old, mesh, obj.get("oa_smooth", 40.0) if shading else None)
        bpy.data.meshes.remove(old)
        for p in copy.data.polygons:
            p.use_smooth = True
    return copy


def _halved(obj, times=1, shading=False):
    """A copy of a shape that is a regular net (an arched plate), with every other row and column taken out
    `times` over. Unlike collapsing, this keeps its edges straight and its curve even, so it never crumples or
    opens; its paint and its places on the pictures are kept."""
    copy = obj.copy()
    copy.data = obj.data.copy()
    bpy.context.scene.collection.objects.link(copy)
    bm = bmesh.new()
    bm.from_mesh(copy.data)
    bmesh.ops.join_triangles(bm, faces=bm.faces[:], cmp_seam=False, cmp_sharp=False, cmp_uvs=True, cmp_vcols=False, cmp_materials=True,
                             angle_face_threshold=3.2, angle_shape_threshold=3.2)
    bm.to_mesh(copy.data)
    bm.free()
    mod = copy.modifiers.new("halve", 'DECIMATE')
    mod.decimate_type = 'UNSUBDIV'
    mod.iterations = 2 * times
    graph = bpy.context.evaluated_depsgraph_get()
    mesh = bpy.data.meshes.new_from_object(copy.evaluated_get(graph), preserve_all_data_layers=True, depsgraph=graph)
    copy.modifiers.remove(mod)
    old = copy.data
    copy.data = mesh
    _carry_paint(old, mesh)
    bm = bmesh.new()
    bm.from_mesh(copy.data)
    bmesh.ops.triangulate(bm, faces=bm.faces[:])
    bm.to_mesh(copy.data)
    bm.free()
    _carry_pictures(old, copy.data, obj.get("oa_smooth", 40.0) if shading else None)
    bpy.data.meshes.remove(old)
    for p in copy.data.polygons:
        p.use_smooth = True
    return copy


_VIEWS = []


def _views():
    """Twenty-four ways of looking out from a surface, spread over the half of the sky above it."""
    if not _VIEWS:
        for ring, (height, count) in enumerate(((80, 1), (55, 6), (30, 8), (10, 9))):
            for k in range(count):
                up, round_ = math.radians(height), 2.0 * math.pi * (k + 0.5 * ring) / count
                _VIEWS.append(Vector((math.cos(up) * math.cos(round_), math.cos(up) * math.sin(round_), math.sin(up))))
    return _VIEWS


def _tree_of(objects):
    """The surfaces of some shapes as one thing to cast rays at, or None if there are none."""
    corners, triangles = [], []
    for o in objects:
        mesh = o.data
        mesh.calc_loop_triangles()
        base = len(corners)
        corners.extend(v.co.copy() for v in mesh.vertices)
        triangles.extend(tuple(base + i for i in t.vertices) for t in mesh.loop_triangles)
    return BVHTree.FromPolygons(corners, triangles) if triangles else None


def _drop_hidden(copies, originals):
    """Takes out of the thinned shapes of one piece the faces nobody can ever see. Changes `copies` in place
    and returns them, with None where nothing of a shape is left.

    A model is shapes laid over and sunk into each other (a plate on a chest, a vest inside a jacket), and most
    of what is underneath is never seen. Thinning moves every surface a little, so in a far copy the shape
    underneath pokes through the one on top in patches of the wrong colour: the first thing that makes a far
    copy look cheap. A face of a thinned shape is taken out if both of these hold:

    - in the FULL model nothing can be seen from its middle in any direction past the other shapes of the same
      piece (it is buried, or it is one of those patches), and
    - taking it out cannot open a hole: in the THINNED model it is buried too, or another shape's surface lies
      just beneath it (which is what a patch poking through its cover looks like from the cover's side).

    The second test matters because a thinned cover does not reach quite as far as the full one did: a belly
    hidden under the skirt of a breastplate is no longer hidden when the skirt has drawn back, and without it
    you would see inside (the preview shows that in magenta).

    Only shapes of the SAME piece hide each other: pieces move against each other in the game (a ball joint
    turns inside a cuff). A face next to one that is kept is kept too, as a margin. And this is done after
    thinning, never before: thinning a shape with holes cut in it eats the edges of the holes back.
    """
    thin_trees = [_tree_of([o for k, o in enumerate(copies) if k != i]) for i in range(len(copies))]
    for i, copy in enumerate(copies):
        full_tree = _tree_of([o for k, o in enumerate(originals) if k != i])
        thin_tree = thin_trees[i]
        if full_tree is None or thin_tree is None:
            continue
        bm = bmesh.new()
        bm.from_mesh(copy.data)
        bm.normal_update()
        keep = set()
        for f in bm.faces:
            n = f.normal
            if not (0.5 < n.length < 1.5):
                keep.update(v.index for v in f.verts)
                continue
            across = n.orthogonal().normalized()
            along = n.cross(across)
            middle = f.calc_center_median()
            ways = [across * d.x + along * d.y + n * d.z for d in _views()]
            # A thinned face is big: its middle can be covered while a corner shows. Look from near each corner too.
            spots = [middle] + [middle.lerp(v.co, 0.7) for v in f.verts]
            starts = [spot + n * 0.0005 for spot in spots]
            if any(full_tree.ray_cast(start, way, 3.0)[0] is None for start in starts for way in ways):
                keep.update(v.index for v in f.verts)       # seen in the full model
                continue
            if all(thin_tree.ray_cast(start, way, 3.0)[0] is not None for start in starts for way in ways):
                continue                                    # buried in the far copy as well

            def covered_beneath(spot):
                hit, normal, _, _ = thin_tree.ray_cast(spot, -n, 0.04)
                return hit is not None and normal.dot(n) > 0.2

            if all(covered_beneath(spot) for spot in spots):
                continue                                    # poking through a cover that lies just beneath
            keep.update(v.index for v in f.verts)           # nothing would be behind it: it stays
        hidden = [f for f in bm.faces if not any(v.index in keep for v in f.verts)]
        if hidden and len(hidden) == len(bm.faces):
            bm.free()
            mesh = copy.data
            bpy.data.objects.remove(copy)
            bpy.data.meshes.remove(mesh)
            copies[i] = None
            continue
        if hidden:
            bmesh.ops.delete(bm, geom=hidden, context='FACES')
            bm.to_mesh(copy.data)
            copy.data.update()
        bm.free()
    return copies


def inside_out_share(objects, rays=4000, seed=7):
    """How often somebody looking at these shapes from outside would see the inside of one: the share of rays
    cast at them from all round whose first hit is the back of a face. The game does not draw backs, so there
    you would see straight through. A far copy should score no worse than its full model."""
    tree_objects = [o for o in objects if o is not None]
    corners, triangles = [], []
    for o in tree_objects:
        mesh = o.data
        mesh.calc_loop_triangles()
        base = len(corners)
        corners.extend(v.co.copy() for v in mesh.vertices)
        triangles.extend(tuple(base + i for i in t.vertices) for t in mesh.loop_triangles)
    if not triangles:
        return 0.0
    tree = BVHTree.FromPolygons(corners, triangles)
    lo = Vector((min(c.x for c in corners), min(c.y for c in corners), min(c.z for c in corners)))
    hi = Vector((max(c.x for c in corners), max(c.y for c in corners), max(c.z for c in corners)))
    middle, reach = (lo + hi) / 2, (hi - lo).length
    rng = random.Random(seed)
    hits = backs = 0
    for _ in range(rays):
        d = Vector((rng.gauss(0, 1), rng.gauss(0, 1), rng.gauss(0, 1))).normalized()
        aim = Vector((rng.uniform(lo.x, hi.x), rng.uniform(lo.y, hi.y), rng.uniform(lo.z, hi.z)))
        start = aim - d * (reach + 1.0)
        hit, normal, _, _ = tree.ray_cast(start, d, 2.0 * reach + 2.0)
        if hit is None:
            continue
        hits += 1
        if normal.dot(d) > 0.0:
            backs += 1
    return backs / float(hits) if hits else 0.0


def inside_out_where(objects, rays=20000, seed=7):
    """Which shapes are seen from inside, and how often (out of `rays`): for finding the hole that
    inside_out_share reports. Returns a list of (name, times), most first."""
    found = {}
    owner, corners, triangles = [], [], []
    for o in objects:
        mesh = o.data
        mesh.calc_loop_triangles()
        base = len(corners)
        corners.extend(v.co.copy() for v in mesh.vertices)
        for t in mesh.loop_triangles:
            triangles.append(tuple(base + i for i in t.vertices))
            owner.append(o.name)
    if not triangles:
        return []
    tree = BVHTree.FromPolygons(corners, triangles)
    lo = Vector((min(c.x for c in corners), min(c.y for c in corners), min(c.z for c in corners)))
    hi = Vector((max(c.x for c in corners), max(c.y for c in corners), max(c.z for c in corners)))
    reach = (hi - lo).length
    rng = random.Random(seed)
    for _ in range(rays):
        d = Vector((rng.gauss(0, 1), rng.gauss(0, 1), rng.gauss(0, 1))).normalized()
        aim = Vector((rng.uniform(lo.x, hi.x), rng.uniform(lo.y, hi.y), rng.uniform(lo.z, hi.z)))
        hit, normal, index, _ = tree.ray_cast(aim - d * (reach + 1.0), d, 2.0 * reach + 2.0)
        if hit is not None and normal.dot(d) > 0.0:
            found[owner[index]] = found.get(owner[index], 0) + 1
    return sorted(found.items(), key=lambda item: -item[1])


def _carry_paint(full, thinned):
    """Gives each corner of the thinned mesh the paint of the full mesh round the same spot.

    Thinning does not carry the paint across reliably, so it is looked up again: the average of the nearest few
    painted corners of the same shape, nearer ones counting for more. Averaging also calms the worn edges and
    grime, which were worked out for corners a far copy no longer has. (Taking the paint from whatever shape
    of the full model shows at that spot was tried and is worse: a corner under a pad takes the pad's colour
    and smears it down the limb.)
    """
    source = full.color_attributes.get("Col")
    if source is None or len(full.vertices) == 0:
        return
    tree = kdtree.KDTree(len(full.vertices))
    for i, v in enumerate(full.vertices):
        tree.insert(v.co, i)
    tree.balance()
    old = thinned.color_attributes.get("Col")
    if old is not None:
        thinned.color_attributes.remove(old)
    layer = thinned.color_attributes.new("Col", 'FLOAT_COLOR', 'POINT')
    for i, v in enumerate(thinned.vertices):
        total, weight = [0.0, 0.0, 0.0], 0.0
        for _, index, distance in tree.find_n(v.co, 4):
            w = 1.0 / (distance + 0.002)
            c = source.data[index].color
            total[0] += c[0] * w; total[1] += c[1] * w; total[2] += c[2] * w
            weight += w
        layer.data[i].color = (total[0] / weight, total[1] / weight, total[2] / weight, 1.0)
    # What the surface is made of is carried the same way, from the nearest corner alone: a finish is a fact
    # about a material, and an average of cloth and metal is neither.
    made = full.color_attributes.get("Mat")
    if made is not None:
        old = thinned.color_attributes.get("Mat")
        if old is not None:
            thinned.color_attributes.remove(old)
        # Removing a layer can move the others in memory, so "Col" is not touched again after this point.
        carried = [tuple(made.data[tree.find(v.co)[1]].color) for v in thinned.vertices]
        layer = thinned.color_attributes.new("Mat", 'FLOAT_COLOR', 'POINT')
        for i, c in enumerate(carried):
            layer.data[i].color = c


def _carry_pictures(full, thinned, smooth=None):
    """Gives each corner of the thinned mesh the place on the pictures that the full mesh has at the same spot.

    Thinning carries the places on the pictures (the UV map TEX) along as it merges corners, and where it merges
    corners from two sides of a seam (two patches of the pictures that are far apart on them) the face it leaves
    spans everything in between: a stripe of other parts of the pictures, squeezed, across the shape (the Roller's
    and the Cave hunter's plates, Ralph loop pass 19). Unsubdividing a net does the same where it meets a seam.
    So the places are looked up again: each face of the thinned mesh takes one patch of the full mesh, the one
    most of it lies over (its middle and three places toward its corners each name the patch of the surface
    there that faces most nearly as the face does, so a plate's top never takes its underside's patch, nor a
    face over a plate's top and part of its rim the rim's), and each of its corners the place on that patch
    nearest to it. A face is never stretched across a
    seam; at worst it is drawn a little short of one. Two faces that meet on a seam each keep their own place, so
    the corner splits there as it does in the full mesh.

    With `smooth` (the shape's smoothing angle, as export() takes it) each corner also takes the full mesh's shading
    at the same spot, from the same triangle: its normal and the way the pictures run across it, which export()
    works out for the full mesh and which its bumps were baked against. A thinned shape worked out its own: its
    faces turn further from each other than the full shape's do, so its light came in steps (a hard edge wherever
    a turn passed the smoothing angle) and the baked bumps lay on the wrong slopes. They are kept in the corner
    layers SHADE_NORMAL, SHADE_TANGENT and SHADE_SIGN, which export() takes in place of its own (Ralph loop pass 19).
    """
    source = full.uv_layers.get(TEX)
    if source is None or thinned.uv_layers.get(TEX) is None or len(full.polygons) == 0:
        return
    work = None
    if smooth is not None:
        # The full shape as export() sees it: cut into triangles, hard where it turns by more than `smooth`.
        work = full.copy()
        bm = bmesh.new()
        bm.from_mesh(work)
        bmesh.ops.triangulate(bm, faces=bm.faces[:])
        bm.to_mesh(work)
        bm.free()
        auto_smooth(work, smooth)
        work.calc_tangents(uvmap=TEX)
        full = work
        source = full.uv_layers.get(TEX)
        for name, kind in ((SHADE_NORMAL, 'FLOAT_VECTOR'), (SHADE_TANGENT, 'FLOAT_VECTOR'), (SHADE_SIGN, 'FLOAT')):
            if thinned.attributes.get(name) is None:
                thinned.attributes.new(name, kind, 'CORNER')
    # Fetched only now: making a layer can move the others in memory.
    target = thinned.uv_layers.get(TEX)
    full.calc_loop_triangles()
    tris = full.loop_triangles
    if len(tris) == 0:
        return
    uv = [tuple(source.data[i].uv) for i in range(len(source.data))]
    corners = [v.co.copy() for v in full.vertices]
    # Patches: triangles joined across an edge whose two ends have the same places on both sides.
    parent = list(range(len(tris)))

    def root(i):
        while parent[i] != i:
            parent[i] = parent[parent[i]]
            i = parent[i]
        return i
    edges = {}
    for k, tri in enumerate(tris):
        for e in range(3):
            a, b = tri.vertices[e], tri.vertices[(e + 1) % 3]
            ua, ub = uv[tri.loops[e]], uv[tri.loops[(e + 1) % 3]]
            key = (a, b) if a < b else (b, a)
            here = (ua, ub) if a < b else (ub, ua)
            for other, there in edges.get(key, ()):
                if abs(here[0][0] - there[0][0]) < 1e-6 and abs(here[0][1] - there[0][1]) < 1e-6 and \
                        abs(here[1][0] - there[1][0]) < 1e-6 and abs(here[1][1] - there[1][1]) < 1e-6:
                    ra, rb = root(k), root(other)
                    if ra != rb:
                        parent[ra] = rb
            edges.setdefault(key, []).append((k, here))
    patch = [root(k) for k in range(len(tris))]
    members = {}
    for k, r in enumerate(patch):
        members.setdefault(r, []).append(k)
    every = BVHTree.FromPolygons(corners, [tuple(t.vertices) for t in tris])
    normals = [t.normal.copy() for t in tris]
    trees = {r: (BVHTree.FromPolygons(corners, [tuple(tris[k].vertices) for k in ks]), ks) for r, ks in members.items()}

    # How far beyond the nearest surface to look for one that faces the same way: about as near first, then further.
    # A thinned corner can lie nearer a thin plate's underside than its top (it may be off by centimetres where
    # the plate is a few millimetres thick), and a place or a shading taken from the underside is the wrong one:
    # the shading would face the other way (Ralph loop pass 19).
    def reaches(d):
        return (d * 2.0 + 0.004, d * 3.0 + 0.02, d * 4.0 + 0.06)

    def nearest(tree, p, facing, keys=None, least=0.0):
        hit = tree.find_nearest(p)
        if hit[0] is None:
            return None, None
        best = (hit[2], hit[0])
        for reach in reaches(hit[3]):
            found = tree.find_nearest_range(p, reach)
            good = [h for h in found if normals[keys[h[2]] if keys else h[2]].dot(facing) > least]
            if good:
                h = min(good, key=lambda h: h[3])
                best = (h[2], h[0])
                break
        k = keys[best[0]] if keys else best[0]
        return k, best[1]

    def facing_most(p, facing):
        # Of the triangles about as near as the nearest, the one that faces most nearly the same way: a thinned
        # face over the top of a plate and part of its rim belongs to the top, not to the rim it is nearer to.
        hit = every.find_nearest(p)
        if hit[0] is None:
            return None
        for reach in reaches(hit[3]):
            found = every.find_nearest_range(p, reach) or [hit]
            best = max(found, key=lambda h: (normals[h[2]].dot(facing), -h[3]))
            if normals[best[2]].dot(facing) > 0.0:
                break
        return best[2]

    from mathutils import geometry
    if work is not None:
        shade_n = [l.normal.copy() for l in full.loops]
        shade_t = [l.tangent.copy() for l in full.loops]
        shade_s = [l.bitangent_sign for l in full.loops]
        normal_out = thinned.attributes[SHADE_NORMAL].data
        tangent_out = thinned.attributes[SHADE_TANGENT].data
        sign_out = thinned.attributes[SHADE_SIGN].data
        corner_weights = (Vector((1.0, 0.0, 0.0)), Vector((0.0, 1.0, 0.0)), Vector((0.0, 0.0, 1.0)))
    for poly in thinned.polygons:
        middle = sum((thinned.vertices[v].co for v in poly.vertices), Vector()) / len(poly.vertices)
        # The patch most of the face lies over: its middle and three places toward its corners each say which.
        votes = {}
        for spot in [middle] + [middle.lerp(thinned.vertices[v].co, 0.6) for v in poly.vertices]:
            k = facing_most(spot, poly.normal)
            if k is not None:
                votes[patch[k]] = votes.get(patch[k], 0) + (1.5 if spot is middle else 1.0)
        if not votes:
            continue
        tree, keys = trees[max(votes, key=votes.get)]
        for li, vi in zip(poly.loop_indices, poly.vertices):
            j, spot = nearest(tree, thinned.vertices[vi].co, poly.normal, keys)
            if j is None:
                continue
            tri = tris[j]
            a, b, c = (corners[v] for v in tri.vertices)
            ua, ub, uc = (Vector((uv[l][0], uv[l][1], 0.0)) for l in tri.loops)
            place = geometry.barycentric_transform(spot, a, b, c, ua, ub, uc)
            if place.x != place.x or place.y != place.y:      # a patch squeezed to nothing (a shape painted from one spot)
                place = ua
            target.data[li].uv = (place.x, place.y)
            if work is not None:
                # The way the pictures run comes from the same patch as the place on them.
                w = geometry.barycentric_transform(spot, a, b, c, *corner_weights)
                if w.x != w.x or w.y != w.y or w.z != w.z:
                    w = Vector((1.0, 0.0, 0.0))
                la, lb, lc = tri.loops
                t = shade_t[la] * w.x + shade_t[lb] * w.y + shade_t[lc] * w.z
                tangent_out[li].vector = t
                sign_out[li].value = shade_s[(la, lb, lc)[max(range(3), key=lambda k: w[k])]]
    if work is not None:
        # The light: the full shape's light does not break where its pictures do, so the normal is looked up on the whole
        # shape, once for each stretch of surface round each corner of the thinned shape (the faces there that meet
        # without folding past a right angle), facing as that stretch faces, and every face of the stretch takes it
        # (looked up face by face, two faces meeting at a seam took normals from two places and the light broke between
        # them). Where the light found is turned more than 60 degrees from the stretch, the stretch may lie across a
        # crease of the full shape (the rim of a plate) and looks up its own side's, which it takes only where the full
        # shape's light really turns there (by more than 30 degrees). The way the pictures run is then squared to the
        # normal.
        def shading(j, spot):
            tri = tris[j]
            a, b, c = (corners[v] for v in tri.vertices)
            w = geometry.barycentric_transform(spot, a, b, c, *corner_weights)
            if w.x != w.x or w.y != w.y or w.z != w.z:
                w = Vector((1.0, 0.0, 0.0))
            la, lb, lc = tri.loops
            n = shade_n[la] * w.x + shade_n[lb] * w.y + shade_n[lc] * w.z
            if n.length < 1e-6:
                n = tri.normal.copy()
            return n.normalized()

        def light_at(p, facing, least=0.0):
            # Where several of the full shape's faces meet at the nearest spot (a corner on the tip of a fin, the rim
            # of a plate), each fan of them lights it its own way: the light that faces most nearly as asked. Taking
            # the first face there that merely looked the right way gave corners light from across their own face.
            # Only the faces that meet at that very spot: one a few millimetres off is lit for where it is, and taking
            # the best-facing light from round about bent the light on every bumpy surface. A face asking for its own
            # light (`least` 0.5) takes one within 60 degrees of it or looks further: on the edge of a thin wing the
            # nearest spot is the rim, whose light faces a little upward and was taken for the top's, so the top and
            # the underside of the wing were lit from the side (the Screamer's wings, Ralph loop pass 19's design review).
            hit = every.find_nearest(p)
            if hit[0] is None:
                return None
            best, most = None, -2.0
            for h in every.find_nearest_range(p, hit[3] + 0.0005) or [hit]:
                n = shading(h[2], h[0])
                if n.dot(facing) > most:
                    best, most = n, n.dot(facing)
            if most > least:
                return best
            if least > 0.0:
                # Further off, the nearest spot lit as asked: by its light, not by its face, because a shape smoothed round
                # a thin edge (the Stalker's tail, a leg's tip) has faces that look the right way lit the edge's way.
                for reach in reaches(hit[3]):
                    lit = [(h[3], shading(h[2], h[0])) for h in every.find_nearest_range(p, reach)]
                    lit = [(d, n) for d, n in lit if n.dot(facing) > least]
                    if lit:
                        return min(lit, key=lambda x: x[0])[1]
            j, spot = nearest(every, p, facing, least=least)      # further off, a surface that faces the same way
            return shading(j, spot) if j is not None else best
        # Corners are taken together by where they are, not by Blender's vertex: a shape is often made of pieces
        # laid edge to edge without being joined (a cap on a tube), and each side of such a seam would otherwise ask
        # with its own faces' facing, find a different side of a thin shape and draw a hard line down the seam.
        spot_of = [(round(v.co.x, 4), round(v.co.y, 4), round(v.co.z, 4)) for v in thinned.vertices]
        polys = thinned.polygons
        spots_of = [set(spot_of[v] for v in poly.vertices) for poly in polys]
        at_spot, where = {}, {}
        for poly in polys:
            for vi in poly.vertices:
                at_spot.setdefault(spot_of[vi], []).append(poly.index)
                where[spot_of[vi]] = thinned.vertices[vi].co
        crease, turned = math.cos(math.radians(60.0)), math.cos(math.radians(30.0))
        light_of = {}
        for spot, here in at_spot.items():
            # The faces round a corner in stretches: two that share an edge here and fold by less than a right angle are
            # one stretch of surface and take one light (lit face by face, the faces fanning to a leg's tip each took
            # another and drew a crease down every edge from it); across a fold past a right angle, the two sides of a
            # wing or a fin, each side is lit its own way.
            group = {p: p for p in here}

            def top(p):
                while group[p] != p:
                    group[p] = group[group[p]]
                    p = group[p]
                return p
            for i, a in enumerate(here):
                for b in here[i + 1:]:
                    if len(spots_of[a] & spots_of[b]) >= 2 and polys[a].normal.dot(polys[b].normal) > 0.0:
                        group[top(a)] = top(b)
            stretches = {}
            for p in here:
                stretches.setdefault(top(p), []).append(p)
            co = where[spot]
            for members in stretches.values():
                facing = sum((polys[p].normal * polys[p].area for p in members), Vector())
                facing = facing.normalized() if facing.length > 1e-12 else polys[members[0]].normal.copy()
                n = light_at(co, facing)
                if n is None or n.dot(facing) < crease:
                    # The light here is turned from the stretch: look for the stretch's own side. Taken only where the
                    # full shape's light really turns there (by more than 30 degrees): a thin feeler cut to three sides
                    # has faces 60 degrees from its round light all along it, and is lit round.
                    own = light_at(co, facing, crease)
                    if n is None or (own is not None and own.dot(n) < turned):
                        n = own or facing.copy()
                for p in members:
                    light_of[(spot, p)] = n
        for poly in polys:
            for li, vi in zip(poly.loop_indices, poly.vertices):
                n = light_of[(spot_of[vi], poly.index)]
                t = Vector(tangent_out[li].vector)
                t = t - n * n.dot(t)
                if t.length < 1e-6:
                    t = n.orthogonal()
                normal_out[li].vector = n
                tangent_out[li].vector = t.normalized()
    if work is not None:
        bpy.data.meshes.remove(work)


_SPREAD = ((1.0 / 3, 1.0 / 3, 1.0 / 3), (0.6, 0.2, 0.2), (0.2, 0.6, 0.2), (0.2, 0.2, 0.6), (0.45, 0.45, 0.1), (0.1, 0.45, 0.45))


def _spots(mesh):
    """Points spread over a mesh's surface, six a triangle, each with its share of the area (as the game's rule tests
    spread them, CreatureFarCopyTests)."""
    mesh.calc_loop_triangles()
    co = [v.co for v in mesh.vertices]
    out = []
    for t in mesh.loop_triangles:
        if t.area <= 1e-12:
            continue
        a, b, c = (co[i] for i in t.vertices)
        for wa, wb, wc in _SPREAD:
            out.append((a * wa + b * wb + c * wc, t.area / 6.0))
    return out


def _surface_tree(mesh):
    mesh.calc_loop_triangles()
    return BVHTree.FromPolygons([v.co.copy() for v in mesh.vertices], [tuple(t.vertices) for t in mesh.loop_triangles])


def _off(spots, tree, share=0.95):
    """How far from a surface (a BVH tree) points spread over another lie: the distance under which `share` of them
    lie, by area."""
    found = sorted((tree.find_nearest(p)[3], w) for p, w in spots)
    if not found:
        return 0.0
    total, below = sum(w for _, w in found), 0.0
    for distance, w in found:
        below += w
        if below >= total * share:
            return distance
    return found[-1][0]


def _decimated(obj, ratio):
    """The mesh decimating `obj` to `ratio` gives, shape only (thrown away by the caller): _thinned cuts exactly the same."""
    copy = obj.copy()
    copy.data = obj.data.copy()
    bpy.context.scene.collection.objects.link(copy)
    mod = copy.modifiers.new("thin", 'DECIMATE')
    mod.decimate_type = 'COLLAPSE'
    mod.ratio = ratio
    graph = bpy.context.evaluated_depsgraph_get()
    mesh = bpy.data.meshes.new_from_object(copy.evaluated_get(graph), depsgraph=graph)
    data = copy.data
    bpy.data.objects.remove(copy)
    bpy.data.meshes.remove(data)
    return mesh


def _cuts(obj, least, most_off):
    """How far a shape can be cut: (share kept, triangles, how far it then lies from itself) for shares from 0.8 down
    by a fifth at a time to `least` triangles, stopping once it lies `most_off` away. How far is the larger of the two
    ways round (the cut's surface to the shape's, and the shape's to the cut's), each the distance 95 in 100 of the
    points spread over it lie within, by area: the same measure the game's rule tests hold a far copy to."""
    n = _triangle_count(obj)
    whole_spots, whole_tree = _spots(obj.data), _surface_tree(obj.data)
    out, ratio, lowest = [], 0.8, max(least / float(max(n, 1)), 0.01)
    while True:
        ratio = max(ratio, lowest)
        mesh = _decimated(obj, ratio)
        mesh.calc_loop_triangles()
        count = len(mesh.loop_triangles)
        off = max(_off(_spots(mesh), whole_tree), _off(whole_spots, _surface_tree(mesh)))
        bpy.data.meshes.remove(mesh)
        out.append((ratio, count, off))
        if ratio <= lowest or off > most_off:
            return out
        ratio *= 0.8


def _half_width(objects):
    """Half the middle one of a piece's three sizes (its width, for a long piece): what its far copy is held to."""
    lo, hi = [1e9] * 3, [-1e9] * 3
    for o in objects:
        for v in o.data.vertices:
            for k in range(3):
                lo[k], hi[k] = min(lo[k], v.co[k]), max(hi[k], v.co[k])
    sizes = sorted(hi[k] - lo[k] for k in range(3))
    return max(sizes[1], 0.0) * 0.5


def thin(parts, target, drop_below=0.035, whole=64, least=24, keep=(), leave_out=(), thin_too=(), halve=(),
         drawn=None, fit=None, shading=False):
    """The far copy of a model: the same pieces by the same names, in about `target` triangles in all.

    parts is a list of (name, [objects]) as export() takes it; the result is another, made of new objects (the
    originals are left alone). Fittings smaller than drop_below across (bolts, studs, rivets: a pixel or less
    from where a far copy is seen) are left out, but no piece is ever left empty. Pieces that shine by
    themselves (named ...Glow) are kept exactly as they are: they are small, and the game switches them by name.

    Faces that can never be seen (a vest inside a jacket, the chest under a plate) are taken out: see
    _drop_hidden.

    A shape of `whole` triangles or fewer (a plate, a strap, a buckle: a box with its edges eased) is kept as it
    is. Thinning one gives a crumpled lump with dark creases across it, which reads as a cheap model from much
    further off than a few saved triangles are worth. So is any shape named in `keep` (the name it was made
    with, without Blender's ".001"): for shapes that cross each other at a shallow angle, a visor let into a
    helmet, where thinning either one turns the clean line between them into a ragged blotch. Everything
    else, the rounded shapes that carry most of the triangles and thin gracefully, is thinned by the same
    share, found by trying, with none taken below `least` triangles. A shape named in `leave_out` is not in
    the far copy at all: for one that barely shows in the full model and pokes through its cover when thinned.
    A shape named in `halve` is a regular net too fine to keep whole and too open to collapse (an arched plate):
    every other row and column is taken out of it (see _halved).
    A shape named in `thin_too` is thinned however small it is: for small rounded things there are many of
    (fingers), which thin without crumpling and would otherwise take the triangles the limbs need.

    The line it prints says how often the far copy is seen from inside (see inside_out_share). It should say
    0.00%, as the full model does: anything else is a hole to go and look for in the preview, in magenta.

    drawn: how many times the game draws each piece ({name: times}; a piece not named is drawn once, a wound none),
    so that `target` counts triangles as drawn. fit=True: cut each shape by the surface it must keep rather than all
    by one share (Ralph loop pass 19): every shape keeps the fewest triangles that leave it within the same share of
    its piece's half-width of itself (_cuts, _half_width), that share as small as `target` allows. One share of the
    triangles starved the thin limbs (an eight-sided leg is cut as hard as a body) while the bulky pieces kept more
    than they needed. shading: the thinned shapes take the full shapes' shading (_carry_pictures).
    """
    keep, leave_out, thin_too, halve = set(keep), set(leave_out), set(thin_too), set(halve)
    drawn = drawn or {}

    def kept_whole(o, n):
        base = o.name.split(".")[0]
        return (n <= whole and base not in thin_too) or base in keep

    def one(o, ratio):
        n = _triangle_count(o)
        if o.name.split(".")[0] in halve:
            return _halved(o, shading=shading)
        return _thinned(o, 1.0 if kept_whole(o, n) else max(ratio, least / float(n)), shading=shading)

    plain, fixed = [], 0
    for name, objects in parts:
        if name.endswith("Glow"):
            fixed += drawn.get(name, 1) * sum(_triangle_count(o) for o in objects)
            continue
        kept = [o for o in objects if max(o.dimensions) >= drop_below and o.name.split(".")[0] not in leave_out]
        if not kept and objects:
            kept = [max(objects, key=lambda o: max(o.dimensions))]
        plain.append((name, kept))

    if fit:
        return _thin_to_fit(parts, plain, fixed, target, drawn, kept_whole, halve, least, shading)

    def made(ratio, keep):
        total, out = fixed, []
        for name, objects in plain:
            copies = [one(o, ratio) for o in objects]
            biggest = max(range(len(objects)), key=lambda k: max(objects[k].dimensions)) if objects else -1
            copies = _drop_hidden(copies, objects)
            if objects and all(c is None for c in copies):
                copies[biggest] = _thinned(objects[biggest], 1.0)     # a piece is never left empty
            copies = [c for c in copies if c is not None]
            total += drawn.get(name, 1) * sum(_triangle_count(c) for c in copies)
            out.append((name, copies))
        if not keep:
            for _, copies in out:
                for c in copies:
                    mesh = c.data
                    bpy.data.objects.remove(c)
                    bpy.data.meshes.remove(mesh)
        return total, out

    low, high = 0.01, 1.0
    for _ in range(8):
        middle = (low + high) / 2
        total, _ = made(middle, keep=False)
        if total > target:
            high = middle
        else:
            low = middle
    total, out = made(low, keep=True)
    by_name = dict(out)
    result = [(name, objects if name.endswith("Glow") else by_name[name]) for name, objects in parts]
    full_share = inside_out_share([o for _, objects in parts for o in objects])
    far_share = inside_out_share([o for _, objects in out for o in objects] + [o for name, objects in parts if name.endswith("Glow") for o in objects])
    print("OA far copy: %d triangles (asked for %d), share %.3f; seen from inside %.2f%% of the time (the full model %.2f%%)"
          % (total, target, low, 100 * far_share, 100 * full_share))
    return result


def _thin_to_fit(parts, plain, fixed, target, drawn, kept_whole, halve, least, shading):
    """thin() with fit=True: each thinned shape is cut by the surface it must keep (see thin)."""
    halves = {name: _half_width(objects) for name, objects in parts if not name.endswith("Glow")}
    choices = {}        # shape -> [(share kept, triangles, how far off)], or a fixed count
    for name, objects in plain:
        for o in objects:
            n = _triangle_count(o)
            if o.name.split(".")[0] in halve:
                copy = _halved(o)
                choices[o.name] = [(None, _triangle_count(copy), 0.0)]
                mesh = copy.data
                bpy.data.objects.remove(copy)
                bpy.data.meshes.remove(mesh)
            elif kept_whole(o, n):
                choices[o.name] = [(1.0, n, 0.0)]
            else:
                choices[o.name] = [(1.0, n, 0.0)] + _cuts(o, least, 0.6 * halves[name])

    def pick(o, most):
        allowed = [c for c in choices[o.name] if c[2] <= most]
        return min(allowed, key=lambda c: c[1]) if allowed else choices[o.name][0]

    def total_at(f):
        return fixed + sum(drawn.get(name, 1) * sum(pick(o, f * halves[name])[1] for o in objects) for name, objects in plain)

    f = 0.0
    if total_at(f) > target:
        low, high = 0.0, 0.6
        for _ in range(16):
            middle = (low + high) / 2
            if total_at(middle) > target:
                low = middle
            else:
                high = middle
        f = high
    # The even cut goes in steps of a fifth, so some of the allowance is left over. It goes to the shapes that lie
    # furthest from themselves, a step at a time while it lasts (Ralph loop pass 19): every piece of a kind changes over
    # at the same distance, so the furthest in millimetres is the furthest in pixels there, and a piece drawn once (a
    # head) costs a sixteenth of a length drawn sixteen times. The Cave hunter's head had come out a box.
    chosen = {o.name: pick(o, f * halves[name]) for name, objects in plain for o in objects}
    times = {o.name: drawn.get(name, 1) for name, objects in plain for o in objects}
    left = target - total_at(f)
    spent = 0
    while True:
        best = None
        for key, now in chosen.items():
            finer = [c for c in choices[key] if c[1] > now[1] and c[2] < now[2]]
            if not finer:
                continue
            step = min(finer, key=lambda c: c[1])
            cost = times[key] * (step[1] - now[1])
            if cost <= left and (best is None or now[2] > best[1][2]):
                best = (key, now, step, cost)
        if best is None:
            break
        chosen[best[0]] = best[2]
        left -= best[3]
        spent += best[3]
    out, total = [], fixed
    for name, objects in plain:
        copies = []
        for o in objects:
            share = chosen[o.name][0]
            copies.append(_halved(o, shading=shading) if share is None else _thinned(o, share, shading=shading))
        biggest = max(range(len(objects)), key=lambda k: max(objects[k].dimensions)) if objects else -1
        copies = _drop_hidden(copies, objects)
        if objects and all(c is None for c in copies):
            copies[biggest] = _thinned(objects[biggest], 1.0, shading=shading)
        copies = [c for c in copies if c is not None]
        count = sum(_triangle_count(c) for c in copies)
        total += drawn.get(name, 1) * count
        worst = max((chosen[o.name][2] for o in objects), default=0.0)
        print("OA   far %-12s %5d -> %4d triangles (drawn %dx), half-width %3.0f mm, shapes within %.3f of it"
              % (name, sum(_triangle_count(o) for o in objects), count, drawn.get(name, 1), halves[name] * 1000,
                 worst / halves[name] if halves[name] > 0 else 0.0))
        out.append((name, copies))
    by_name = dict(out)
    result = [(name, objects if name.endswith("Glow") else by_name[name]) for name, objects in parts]
    full_share = inside_out_share([o for _, objects in parts for o in objects])
    far_share = inside_out_share([o for _, objects in out for o in objects] + [o for name, objects in parts if name.endswith("Glow") for o in objects])
    print("OA far copy: %d triangles as drawn (at most %d), every shape within %.3f of its piece's half-width (%d left over given "
          "to the furthest shapes); seen from inside %.2f%% of the time (the full model %.2f%%)"
          % (total, target, f, spent, 100 * far_share, 100 * full_share))
    if total > target:
        print("OA far copy: WARNING over its allowance even cut as far as it goes")
    return result


# ------------------------------------------------------------------ preview pictures

def render_preview(path, objects, eye, target, lens=50, size=(1100, 700), sun=(50, 20, 35), world=(0.36, 0.5, 0.72), samples=96,
                   glow=(), glow_strength=5.0, sun_energy=3.6, sky=0.7):
    """A picture of the model with soft sun and sky light, showing the per-corner paint. Not the game's shader."""
    scene = bpy.context.scene
    scene.render.engine = 'CYCLES'
    scene.cycles.samples = samples
    scene.cycles.device = 'CPU'
    scene.cycles.use_denoising = False
    scene.render.resolution_x, scene.render.resolution_y = size
    try:
        scene.view_settings.view_transform = 'Filmic'
        scene.view_settings.look = 'Medium High Contrast'
    except Exception:
        pass
    mat = bpy.data.materials.new("oa_preview")
    mat.use_nodes = True
    nodes, links = mat.node_tree.nodes, mat.node_tree.links
    bsdf = nodes["Principled BSDF"]
    attr = nodes.new("ShaderNodeVertexColor")
    attr.layer_name = "Col"
    # A face that is inside out (the game would not draw it) shows up flat magenta to the camera.
    geo = nodes.new("ShaderNodeNewGeometry")
    camera_ray = nodes.new("ShaderNodeLightPath")
    both = nodes.new("ShaderNodeMath")
    both.operation = 'MULTIPLY'
    links.new(geo.outputs["Backfacing"], both.inputs[0])
    links.new(camera_ray.outputs["Is Camera Ray"], both.inputs[1])
    warn = nodes.new("ShaderNodeEmission")
    warn.inputs[0].default_value = (1.0, 0.0, 1.0, 1.0)
    warn.inputs[1].default_value = 2.0
    pick = nodes.new("ShaderNodeMixShader")
    out = nodes["Material Output"]
    links.new(attr.outputs["Color"], bsdf.inputs["Base Color"])
    links.new(both.outputs[0], pick.inputs[0])
    links.new(bsdf.outputs[0], pick.inputs[1])
    links.new(warn.outputs[0], pick.inputs[2])
    links.new(pick.outputs[0], out.inputs["Surface"])
    plain = bpy.data.materials.new("oa_preview_plain")
    plain.use_nodes = True
    pattr = plain.node_tree.nodes.new("ShaderNodeVertexColor")
    pattr.layer_name = "Col"
    plain.node_tree.links.new(pattr.outputs["Color"], plain.node_tree.nodes["Principled BSDF"].inputs["Base Color"])
    plain.node_tree.nodes["Principled BSDF"].inputs["Roughness"].default_value = 0.62
    plain.use_backface_culling = False
    bsdf.inputs["Roughness"].default_value = 0.62
    # Models made for the realistic look say what each surface is made of ("Mat": how smooth, whether bare metal).
    # When any piece in the picture does, the picture shows it; pieces that do not are given the old plain finish.
    if any(o.data.color_attributes.get("Mat") for o in objects):
        for o in objects:
            if not o.data.color_attributes.get("Mat"):
                made = o.data.color_attributes.new("Mat", 'FLOAT_COLOR', 'POINT')
                for d in made.data:
                    d.color = (0.38, 0.0, 0.0, 1.0)
        for m in (mat, plain):
            tree = m.node_tree
            what = tree.nodes.new("ShaderNodeVertexColor")
            what.layer_name = "Mat"
            split = tree.nodes.new("ShaderNodeSeparateColor")
            rough = tree.nodes.new("ShaderNodeMath")
            rough.operation = 'SUBTRACT'
            rough.inputs[0].default_value = 1.0
            tree.links.new(what.outputs["Color"], split.inputs[0])
            tree.links.new(split.outputs[0], rough.inputs[1])
            tree.links.new(rough.outputs[0], tree.nodes["Principled BSDF"].inputs["Roughness"])
            tree.links.new(split.outputs[1], tree.nodes["Principled BSDF"].inputs["Metallic"])
    for o in objects:
        o.data.materials.clear()
        o.data.materials.append(plain if o.get("oa_unchecked") else mat)
        auto_smooth(o.data, o.get("oa_smooth", 40.0))
    if glow:
        shine = bpy.data.materials.new("oa_preview_glow")
        shine.use_nodes = True
        gattr = shine.node_tree.nodes.new("ShaderNodeVertexColor")
        gattr.layer_name = "Col"
        emit = shine.node_tree.nodes.new("ShaderNodeEmission")
        emit.inputs[1].default_value = glow_strength
        shine.node_tree.links.new(gattr.outputs["Color"], emit.inputs[0])
        shine.node_tree.links.new(emit.outputs[0], shine.node_tree.nodes["Material Output"].inputs["Surface"])
        for o in glow:
            o.data.materials.clear()
            o.data.materials.append(shine)
    if scene.world is None:
        scene.world = bpy.data.worlds.new("w")
    scene.world.use_nodes = True
    bg = scene.world.node_tree.nodes["Background"]
    bg.inputs[0].default_value = (*world, 1)
    bg.inputs[1].default_value = sky
    light = bpy.data.lights.new("sun", 'SUN')
    light.energy = sun_energy
    light.color = (1.0, 0.93, 0.8)
    light.angle = math.radians(6)
    lo = bpy.data.objects.new("sun", light)
    lo.rotation_euler = [math.radians(a) for a in sun]
    scene.collection.objects.link(lo)
    cam = bpy.data.cameras.new("cam")
    cam.lens = lens
    co = bpy.data.objects.new("cam", cam)
    co.location = eye
    co.rotation_euler = (Vector(target) - Vector(eye)).to_track_quat('-Z', 'Y').to_euler()
    scene.collection.objects.link(co)
    scene.camera = co
    scene.render.filepath = path
    scene.render.film_transparent = False
    bpy.ops.render.render(write_still=True)
    bpy.data.objects.remove(lo)
    bpy.data.objects.remove(co)
