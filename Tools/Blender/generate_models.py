"""
Generates the YellowFront placeholder-quality low-poly models and exports them as FBX straight into
Assets/_Project/Models/{Units,Buildings}. Edit and re-run any time:

    /Applications/Blender.app/Contents/MacOS/Blender -b --python Tools/Blender/generate_models.py
    (optional) ... -- SovietT34 GermanHQ      # only build these

Conventions (see Assets/_Project/Models/README.md):
 - 1 Blender unit = 1 m, pivot at ground centre, model front points to Unity +Z.
 - The material called "TeamColor" is recoloured per team in game; every other material keeps its colour.
Models are written facing +Y for readability, then turned 180 degrees on export (Blender -Y -> Unity +Z).
"""
import bpy, bmesh, math, os, sys
from mathutils import Matrix, Vector

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT = os.path.join(ROOT, "Assets", "_Project", "Models")


class Model:
    def __init__(self, name, folder, palette):
        self.name, self.folder = name, folder
        self.palette = dict(palette)
        self.palette["TeamColor"] = (0.75, 0.12, 0.10)
        self.names = list(self.palette.keys())
        self.bm = bmesh.new()

    # ---- primitives ----
    def _tag(self, before, mat):
        idx = self.names.index(mat)
        for f in self.bm.faces:
            if f not in before:
                f.material_index = idx

    def box(self, mat, c, s, rz=0.0, rx=0.0):
        before = set(self.bm.faces)
        m = (Matrix.Translation(c) @ Matrix.Rotation(rz, 4, 'Z') @ Matrix.Rotation(rx, 4, 'X')
             @ Matrix.Diagonal(Vector((s[0], s[1], s[2], 1.0))))
        bmesh.ops.create_cube(self.bm, size=1.0, matrix=m)
        self._tag(before, mat)

    def cyl(self, mat, c, r, length, axis='z', segs=12, r2=None):
        before = set(self.bm.faces)
        rot = {'z': Matrix.Identity(4), 'x': Matrix.Rotation(math.pi / 2, 4, 'Y'),
               'y': Matrix.Rotation(math.pi / 2, 4, 'X')}[axis]
        bmesh.ops.create_cone(self.bm, cap_ends=True, cap_tris=False, segments=segs, radius1=r,
                              radius2=r if r2 is None else r2, depth=length, matrix=Matrix.Translation(c) @ rot)
        self._tag(before, mat)

    def extrude(self, mat, pts, plane, lo, hi):
        """Extrude a 2D polygon. plane 'yz' extrudes along x, 'xz' along y, 'xy' along z."""
        before = set(self.bm.faces)

        def p3(pt, t):
            a, b = pt
            return {'yz': (t, a, b), 'xz': (a, t, b), 'xy': (a, b, t)}[plane]
        v0 = [self.bm.verts.new(p3(p, lo)) for p in pts]
        v1 = [self.bm.verts.new(p3(p, hi)) for p in pts]
        n = len(pts)
        self.bm.faces.new(v0)
        self.bm.faces.new(list(reversed(v1)))
        for i in range(n):
            j = (i + 1) % n
            self.bm.faces.new([v0[i], v0[j], v1[j], v1[i]])
        new = [f for f in self.bm.faces if f not in before]
        bmesh.ops.recalc_face_normals(self.bm, faces=new)
        self._tag(before, mat)

    def gable(self, mat, c, w, d, wall_z, h, along='y', over=0.3, thick=0.0):
        """Gable roof over a w (x) by d (y) box whose top is at wall_z. Ridge runs along `along`."""
        cx, cy = c
        if along == 'y':
            hw = w / 2 + over
            self.extrude(mat, [(cx - hw, wall_z), (cx + hw, wall_z), (cx, wall_z + h)], 'xz', cy - d / 2 - over, cy + d / 2 + over)
        else:
            hd = d / 2 + over
            self.extrude(mat, [(cy - hd, wall_z), (cy + hd, wall_z), (cy, wall_z + h)], 'yz', cx - w / 2 - over, cx + w / 2 + over)

    # ---- export ----
    def export(self):
        bmesh.ops.rotate(self.bm, cent=(0, 0, 0), matrix=Matrix.Rotation(math.pi, 3, 'Z'), verts=self.bm.verts)
        bmesh.ops.recalc_face_normals(self.bm, faces=self.bm.faces)
        mesh = bpy.data.meshes.new(self.name)
        self.bm.to_mesh(mesh)
        self.bm.free()
        for n in self.names:
            mat = bpy.data.materials.new(n)
            mat.use_nodes = True
            bsdf = mat.node_tree.nodes.get("Principled BSDF")
            col = self.palette[n]
            bsdf.inputs["Base Color"].default_value = (col[0], col[1], col[2], 1.0)
            bsdf.inputs["Roughness"].default_value = 0.85
            mat.diffuse_color = (col[0], col[1], col[2], 1.0)
            mesh.materials.append(mat)
        obj = bpy.data.objects.new(self.name, mesh)
        bpy.context.scene.collection.objects.link(obj)
        for p in mesh.polygons:
            p.use_smooth = False
        bpy.ops.object.select_all(action='DESELECT')
        obj.select_set(True)
        bpy.context.view_layer.objects.active = obj
        folder = os.path.join(OUT, self.folder)
        os.makedirs(folder, exist_ok=True)
        path = os.path.join(folder, self.name + ".fbx")
        bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={'MESH'},
                                 apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y',
                                 bake_space_transform=True, mesh_smooth_type='FACE', add_leaf_bones=False)
        tris = sum(len(p.vertices) - 2 for p in mesh.polygons)
        print(f"[model] {self.folder}/{self.name}.fbx  tris={tris}")
        bpy.data.objects.remove(obj)
        for mat in list(mesh.materials):          # keep material names clean (no .001 suffixes) across models
            bpy.data.materials.remove(mat)
        bpy.data.meshes.remove(mesh)


def rgb(h):
    h = h.lstrip('#')
    return tuple((int(h[i:i + 2], 16) / 255.0) ** 2.2 for i in (0, 2, 4))


# =====================================================================  UNITS

def infantry(name, soviet):
    if soviet:
        pal = dict(Uniform=rgb('6b6a3c'), Pants=rgb('4f4d2e'), Skin=rgb('c89a76'), Helmet=rgb('4d5a34'),
                   Boots=rgb('231c15'), Wood=rgb('5a3b20'), Metal=rgb('2a2a2a'))
    else:
        pal = dict(Uniform=rgb('6e7468'), Pants=rgb('596058'), Skin=rgb('c89a76'), Helmet=rgb('43484a'),
                   Boots=rgb('1c1816'), Wood=rgb('5a3b20'), Metal=rgb('2a2a2a'))
    m = Model(name, "Units", pal)
    for sx in (-1, 1):
        m.box("Boots", (sx * 0.12, 0.04, 0.07), (0.15, 0.3, 0.14))
        m.box("Pants", (sx * 0.12, 0.0, 0.5), (0.16, 0.2, 0.75))
    m.box("Uniform", (0, 0, 1.16), (0.46, 0.27, 0.58))                # torso
    m.box("Pants", (0, 0, 0.86), (0.44, 0.25, 0.1))                    # belt
    m.cyl("Skin", (0, 0.01, 1.57), 0.095, 0.2, segs=8)                 # head
    if soviet:
        m.cyl("Helmet", (0, 0.01, 1.7), 0.13, 0.13, segs=8, r2=0.085)  # SSh-40
    else:
        m.cyl("Helmet", (0, 0.0, 1.68), 0.16, 0.14, segs=8, r2=0.1)    # Stahlhelm, wider rim
        m.box("Helmet", (0, 0.0, 1.62), (0.3, 0.34, 0.04))
    for sx in (-1, 1):
        m.box("Uniform", (sx * 0.27, 0.12, 1.3), (0.1, 0.4, 0.11), rx=0.5)  # arms forward
    m.box("TeamColor", (0, -0.2, 1.22), (0.34, 0.17, 0.42))            # backpack = team colour
    m.box("Wood", (0.1, 0.35, 1.24), (0.05, 1.05, 0.07))               # rifle
    m.box("Metal", (0.1, 0.95, 1.27), (0.03, 0.3, 0.03))
    if not soviet:                                                      # stick grenade + bread bag
        m.cyl("Wood", (-0.2, 0.15, 0.82), 0.025, 0.3, segs=6)
        m.cyl("Metal", (-0.2, 0.15, 0.99), 0.05, 0.1, segs=6)
        m.box("Uniform", (0.24, -0.1, 0.9), (0.1, 0.2, 0.18))
    m.export()


def t34():
    m = Model("SovietT34", "Units", dict(Armor=rgb('4a5a30'), Dark=rgb('1b1b1a'), Track=rgb('2b2924'),
                                         Metal=rgb('303030')))
    for sx in (-1, 1):
        m.box("Track", (sx * 1.2, 0, 0.45), (0.6, 5.1, 0.9))                     # track block
        m.box("Armor", (sx * 1.2, 0, 1.0), (0.78, 5.3, 0.07))                    # fender
        for y in (-2.0, -1.0, 0.0, 1.0, 2.0):
            m.cyl("Dark", (sx * 1.52, y, 0.42), 0.38, 0.1, axis='x', segs=10)    # road wheels
        m.cyl("Dark", (sx * 1.52, 2.55, 0.62), 0.3, 0.1, axis='x', segs=8)
        m.cyl("Dark", (sx * 1.52, -2.55, 0.62), 0.28, 0.1, axis='x', segs=8)
    m.extrude("Armor", [(-2.6, 0.5), (-2.6, 1.25), (1.4, 1.3), (2.75, 0.8), (2.55, 0.5)], 'yz', -0.95, 0.95)  # sloped hull
    m.box("Metal", (0.45, 2.3, 1.05), (0.12, 0.12, 0.05))                          # hull MG
    for sx in (-1, 1):
        m.cyl("Metal", (sx * 0.6, -2.7, 0.85), 0.09, 0.5, axis='y', segs=6)       # exhausts
    m.cyl("Dark", (0.0, -2.45, 1.45), 0.2, 0.9, axis='x', segs=8)                  # rear fuel drums
    m.cyl("Armor", (0, 0.15, 1.6), 0.98, 0.62, segs=8, r2=0.85)                    # cast turret
    m.box("Armor", (0, 1.15, 1.58), (0.6, 0.45, 0.45))                              # mantlet
    m.cyl("TeamColor", (0, -0.05, 1.93), 0.62, 0.06, segs=8)                        # team roof disc
    m.cyl("Dark", (0.4, -0.35, 2.0), 0.2, 0.1, segs=8)                              # hatch
    m.cyl("Metal", (0, 2.5, 1.58), 0.075, 2.4, axis='y', segs=8)                    # 76 mm gun
    m.box("Armor", (0, -1.0, 1.58), (1.1, 0.5, 0.35))                              # turret bustle
    m.export()


def panzer4():
    m = Model("GermanPanzerIV", "Units", dict(Armor=rgb('555b5e'), Dark=rgb('1b1b1b'), Track=rgb('2a2724'),
                                              Metal=rgb('2c2c2c'), Sand=rgb('7d7556')))
    for sx in (-1, 1):
        m.box("Track", (sx * 1.3, 0, 0.42), (0.5, 4.9, 0.84))
        m.box("Armor", (sx * 1.58, 0.0, 0.85), (0.05, 4.6, 0.62))                  # Schuerzen skirts
        m.box("Armor", (sx * 1.3, 0, 1.18), (0.6, 5.0, 0.06))                       # fender
        for y in (-2.0, -1.2, -0.4, 0.4, 1.2, 2.0):
            m.cyl("Dark", (sx * 1.18, y, 0.38), 0.34, 0.12, axis='x', segs=10)
    m.extrude("Armor", [(-2.7, 0.5), (-2.7, 1.3), (1.9, 1.3), (2.75, 1.0), (2.75, 0.5)], 'yz', -1.1, 1.1)
    m.box("Metal", (0.5, 2.3, 1.36), (0.18, 0.18, 0.08))
    m.box("Metal", (0, -2.78, 1.0), (1.4, 0.1, 0.4))                                # rear plate
    for sx in (-1, 1):
        m.cyl("Metal", (sx * 0.7, -2.95, 0.9), 0.1, 0.4, axis='y', segs=6)
    m.extrude("Armor", [(-0.95, -0.7), (-1.05, 0.5), (-0.6, 1.05), (0.6, 1.05), (1.05, 0.5), (0.95, -0.7)], 'xy', 1.3, 2.0)  # turret
    m.box("Armor", (0, 1.15, 1.65), (0.5, 0.4, 0.45))                               # gun mantlet
    m.box("TeamColor", (0, -0.1, 2.03), (1.0, 0.9, 0.06))                           # team roof panel
    m.cyl("Armor", (0.45, -0.45, 2.15), 0.22, 0.3, segs=8)                          # cupola
    m.cyl("Metal", (0, 2.4, 1.65), 0.07, 2.5, axis='y', segs=8)                     # long 75 mm
    m.box("Metal", (0, 3.7, 1.65), (0.2, 0.35, 0.2))                               # muzzle brake
    for sx in (-1, 1):
        m.box("Armor", (sx * 1.1, 0.0, 1.62), (0.06, 1.6, 0.5))                     # turret skirts
    m.export()


def truck(name, soviet):
    if soviet:
        pal = dict(Body=rgb('4a5530'), Wood=rgb('5a3b20'), Dark=rgb('1c1c1c'), Glass=rgb('1d2a2e'), Metal=rgb('303030'))
    else:
        pal = dict(Body=rgb('59605f'), Wood=rgb('5a3b20'), Dark=rgb('1c1c1c'), Glass=rgb('1d2a2e'), Metal=rgb('303030'))
    m = Model(name, "Units", pal)
    m.box("Metal", (0, -0.2, 0.62), (1.5, 5.6, 0.3))                                # chassis
    for sx in (-1, 1):
        for y in (2.0, -1.5, -2.4):
            m.cyl("Dark", (sx * 1.0, y, 0.45), 0.45, 0.32, axis='x', segs=10)
        m.box("Body", (sx * 1.0, 2.0, 0.95), (0.4, 1.0, 0.1))                        # front fenders
    m.box("Body", (0, 2.0, 1.45), (1.55, 1.5, 0.95))                                # hood
    m.box("Metal", (0, 2.8, 1.35), (1.2, 0.08, 0.6))                                # grille
    m.box("Body", (0, 0.65, 1.7), (1.9, 1.3, 1.35))                                 # cab
    m.box("Glass", (0, 1.31, 1.95), (1.6, 0.05, 0.6))                               # windscreen
    for sx in (-1, 1):
        m.box("Glass", (sx * 0.96, 0.65, 1.95), (0.05, 0.9, 0.55))
    m.box("Wood", (0, -1.7, 1.0), (2.2, 3.4, 0.2))                                  # cargo bed
    for sx in (-1, 1):
        m.box("Wood", (sx * 1.08, -1.7, 1.3), (0.06, 3.4, 0.45))
    m.box("Wood", (0, -3.38, 1.3), (2.2, 0.06, 0.45))
    m.extrude("TeamColor", [(-1.0, 1.1), (1.0, 1.1), (0.85, 2.35), (-0.85, 2.35)], 'xz', -3.3, -0.2)  # tarp
    m.export()


# =====================================================================  BUILDINGS

def windows(m, mat, front_y, xs, zs, w=0.9, h=1.2, side=1):
    for x in xs:
        for z in zs:
            m.box(mat, (x, front_y, z), (w, 0.12, h))


def hq(name, soviet):
    wall = rgb('b8ad8c') if soviet else rgb('8f8a80')
    pal = dict(Wall=wall, Roof=rgb('3a3a3c'), Dark=rgb('1c1d1f'), Stone=rgb('6e6a63'), Wood=rgb('4a3520'), Glass=rgb('22303a'))
    m = Model(name, "Buildings", pal)
    m.box("Stone", (0, 0, 0.25), (13.6, 13.6, 0.5))                                 # plinth
    m.box("Wall", (0, -1.0, 2.9), (11.0, 9.0, 4.8))                                  # main block
    # windows on front, back, sides
    for z in (1.9, 4.0):
        for x in (-4.2, -2.4, 2.4, 4.2):
            m.box("Glass", (x, 3.55, z), (0.9, 0.12, 1.2))
        for x in (-4.2, -1.4, 1.4, 4.2):
            m.box("Glass", (x, -5.55, z), (0.9, 0.12, 1.2))
        for y in (-4.0, -1.0, 2.0):
            for sx in (-1, 1):
                m.box("Glass", (sx * 5.55, y, z), (0.12, 0.9, 1.2))
    # entrance portico
    m.box("Wall", (0, 4.6, 0.7), (7.0, 2.2, 0.4))                                    # steps
    for x in (-2.6, -0.9, 0.9, 2.6):
        m.cyl("Stone", (x, 5.1, 2.4), 0.34, 3.6, segs=10)
    m.box("Stone", (0, 4.7, 4.4), (7.4, 2.3, 0.4))
    m.box("Dark", (0, 3.55, 1.6), (1.8, 0.14, 2.4))                                  # door
    if soviet:
        m.box("Roof", (0, -1.0, 5.45), (11.6, 9.6, 0.5))                              # flat roof
        m.box("Wall", (0, -1.0, 6.2), (5.0, 4.0, 1.0))                                # tower block
        m.box("Roof", (0, -1.0, 6.85), (5.4, 4.4, 0.3))
        m.box("TeamColor", (0, 3.6, 5.0), (11.0, 0.12, 0.45))                         # banner strip on facade
        m.cyl("Dark", (-4.8, -4.0, 7.4), 0.07, 4.0, segs=6)                           # flag pole
        m.box("TeamColor", (-4.8, -3.2, 8.4), (0.05, 1.6, 1.0))                       # flag
        m.box("TeamColor", (0, -1.0, 7.1), (1.2, 1.2, 0.2))                           # star platform
    else:
        m.gable("Roof", (0, -1.0), 11.0, 9.0, 5.3, 3.4, along='x', over=0.5)
        m.box("TeamColor", (0, -1.0, 8.75), (11.8, 0.5, 0.2))                         # ridge cap
        for x in (-3.5, 3.5):
            m.box("Stone", (x, -3.0, 8.0), (0.8, 0.8, 2.0))                           # chimneys
        m.cyl("Dark", (4.9, 4.3, 5.5), 0.07, 6.0, segs=6)                              # flag pole
        m.box("TeamColor", (5.45, 4.3, 7.6), (1.1, 0.05, 2.0))                        # hanging banner
    # sandbags
    for sx in (-1, 1):
        for i in range(3):
            m.box("Stone", (sx * (4.2 + i * 0.1), 6.3, 0.2 + i * 0.35), (1.8 - i * 0.3, 0.7, 0.34))
    m.export()


def barracks(name, soviet):
    wall = rgb('8a6a45') if soviet else rgb('b0a58a')
    pal = dict(Wall=wall, Roof=rgb('3b2f27') if soviet else rgb('5a2f27'), Dark=rgb('1c1c1c'), Glass=rgb('22303a'),
               Stone=rgb('6a665f'), Wood=rgb('4a3520'))
    m = Model(name, "Buildings", pal)
    m.box("Stone", (0, 0, 0.2), (9.4, 6.4, 0.4))
    m.box("Wall", (0, 0, 2.0), (8.6, 5.4, 3.2))
    m.gable("Roof", (0, 0), 8.6, 5.4, 3.6, 2.2, along='x', over=0.45)
    m.box("TeamColor", (0, 0, 5.85), (9.6, 0.45, 0.2))                               # ridge cap
    for x in (-3.0, -1.0, 1.0, 3.0):
        m.box("Glass", (x, 2.75, 2.2), (0.8, 0.12, 1.0))
        m.box("Glass", (x, -2.75, 2.2), (0.8, 0.12, 1.0))
    m.box("Dark", (0, 2.75, 1.4), (1.2, 0.14, 2.0))                                  # door
    m.box("Wood", (0, 3.7, 0.55), (2.6, 1.4, 0.3))                                   # porch
    m.box("TeamColor", (0, 3.9, 2.7), (2.6, 1.6, 0.12), rx=-0.25)                     # awning
    for sx in (-1, 1):
        m.cyl("Wood", (sx * 1.2, 4.5, 1.3), 0.08, 2.0, segs=6)
    m.box("Stone", (3.0, -1.0, 5.2), (0.8, 0.8, 1.6))                                # chimney
    for i in range(3):                                                                # sandbag wall
        m.box("Stone", (-4.2, 3.9, 0.2 + i * 0.34), (1.6 - i * 0.25, 0.7, 0.32))
    m.cyl("Dark", (4.2, 4.2, 2.2), 0.07, 4.0, segs=6)                                 # flag pole
    m.box("TeamColor", (4.2, 4.7, 3.7), (0.05, 1.0, 0.7))
    m.export()


def motorpool(name, soviet):
    wall = rgb('77705f') if soviet else rgb('85857f')
    pal = dict(Wall=wall, Roof=rgb('434345'), Dark=rgb('1a1a1a'), Metal=rgb('4a4a4a'), Stone=rgb('66625b'),
               Barrel=rgb('5a4a2a'), Glass=rgb('22303a'))
    m = Model(name, "Buildings", pal)
    m.box("Stone", (0, 0, 0.2), (11.4, 13.4, 0.4))
    m.box("Wall", (0, 0, 2.4), (10.4, 12.0, 4.0))                                    # hangar body
    m.extrude("Roof", [(-5.5, 4.4), (5.5, 4.4), (4.0, 5.6), (0, 6.2), (-4.0, 5.6)], 'xz', -6.4, 6.4)   # low arched roof
    m.box("TeamColor", (0, 0, 6.3), (1.0, 12.8, 0.15))                                # roof stripe
    m.box("Dark", (0, 6.05, 1.9), (6.4, 0.2, 3.4))                                    # big bay opening
    m.box("TeamColor", (0, 6.12, 3.8), (7.0, 0.2, 0.4))                               # lintel
    for sx in (-1, 1):
        m.box("Metal", (sx * 3.4, 6.2, 1.9), (0.3, 0.3, 3.5))                         # door frame
        for y in (-4.0, -1.0, 2.0):
            m.box("Glass", (sx * 5.25, y, 3.0), (0.12, 1.4, 0.8))                     # clerestory
    # crane / lean-to and clutter
    m.box("Metal", (-5.8, -3.0, 1.6), (0.2, 4.0, 3.2))
    m.box("Roof", (-6.2, -3.0, 3.3), (1.4, 4.4, 0.15), rx=0.0)
    for i in range(4):
        m.cyl("Barrel", (5.9 + 0.0, -5.0 + i * 0.7, 0.9), 0.3, 0.9, segs=8)
    m.box("Barrel", (5.2, 5.0, 0.6), (1.2, 1.0, 1.0))
    m.cyl("Dark", (-4.5, 6.8, 2.5), 0.07, 5.0, segs=6)                               # flag pole
    m.box("TeamColor", (-4.5, 7.4, 4.5), (0.05, 1.2, 0.8))
    m.export()


def depot(name, soviet):
    pal = dict(Wall=rgb('7a6d52') if soviet else rgb('76766f'), Roof=rgb('353535'), Wood=rgb('6a4a28'),
               Barrel=rgb('4a5530') if soviet else rgb('5a5f5c'), Dark=rgb('1a1a1a'), Stone=rgb('625e57'),
               Canvas=rgb('6a6a50'))
    m = Model(name, "Buildings", pal)
    m.box("Stone", (0, 0, 0.1), (7.6, 7.6, 0.2))
    m.box("Wall", (-1.6, -1.6, 1.3), (4.4, 3.6, 2.2))                                # storage shed
    m.gable("Roof", (-1.6, -1.6), 4.4, 3.6, 2.4, 1.1, along='x', over=0.35)
    m.box("TeamColor", (-1.6, -1.6, 3.55), (5.0, 0.3, 0.15))                          # ridge cap
    m.box("Dark", (-1.6, 0.25, 1.1), (1.8, 0.12, 1.8))                                # shed door
    # crate stacks
    for (x, y, s) in ((2.2, -2.6, 1.2), (3.4, -2.2, 1.0), (2.6, -1.2, 1.0), (3.0, -3.3, 0.9)):
        m.box("Wood", (x, y, s / 2 + 0.2), (s, s, s), rz=0.3)
    m.box("Wood", (2.8, -2.2, 1.7), (0.9, 0.9, 0.9), rz=-0.2)
    # fuel barrels
    for i in range(3):
        for j in range(2):
            m.cyl("Barrel", (-3.0 + i * 0.7, 2.6 + j * 0.7, 0.65), 0.3, 0.9, segs=8)
    # tarp-covered pile
    m.extrude("TeamColor", [(-1.0, 0.2), (1.0, 0.2), (0.7, 1.3), (-0.7, 1.3)], 'xz', 1.6, 3.6)
    m.extrude("Canvas", [(-1.0, 0.2), (1.0, 0.2), (0.7, 0.9), (-0.7, 0.9)], 'xz', 1.4, 3.8)
    # sandbag corner
    for i in range(3):
        m.box("Stone", (0.0, 3.4, 0.35 + i * 0.3), (2.2 - i * 0.3, 0.6, 0.3))
    m.cyl("Dark", (3.3, 3.3, 1.8), 0.06, 3.2, segs=6)
    m.box("TeamColor", (3.3, 3.75, 3.0), (0.05, 0.9, 0.6))
    m.export()


BUILDERS = {
    "SovietRifleman": lambda: infantry("SovietRifleman", True),
    "GermanGrenadier": lambda: infantry("GermanGrenadier", False),
    "SovietT34": t34,
    "GermanPanzerIV": panzer4,
    "SovietTruck": lambda: truck("SovietTruck", True),
    "GermanTruck": lambda: truck("GermanTruck", False),
    "SovietHQ": lambda: hq("SovietHQ", True),
    "GermanHQ": lambda: hq("GermanHQ", False),
    "SovietBarracks": lambda: barracks("SovietBarracks", True),
    "GermanBarracks": lambda: barracks("GermanBarracks", False),
    "SovietMotorPool": lambda: motorpool("SovietMotorPool", True),
    "GermanMotorPool": lambda: motorpool("GermanMotorPool", False),
    "SovietDepot": lambda: depot("SovietDepot", True),
    "GermanDepot": lambda: depot("GermanDepot", False),
}

if __name__ == "__main__":
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    for key in (argv or BUILDERS.keys()):
        BUILDERS[key]()
