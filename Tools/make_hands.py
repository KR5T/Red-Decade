"""
RedDecade silah elleri - Blender (headless) ile sifirdan uretilir.
Calistir:  blender --background --python Tools/make_hands.py
Cikti:     Assets/Resources/WeaponHands/*.fbx  (+ Tools/preview/*.png)

Koordinat: X sag, Y silah ileri, Z yukari. Kavrama ekseni = Z (dikey sap), orijin = sap ekseni.
Malzemeler: "Skin" (ten), "Sleeve" (kumas kol).
"""
import bpy, bmesh, math, os, sys
from mathutils import Vector, Matrix

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, "Assets", "Resources", "WeaponHands")
PREV = os.path.join(ROOT, "Tools", "preview")
os.makedirs(OUT, exist_ok=True)
os.makedirs(PREV, exist_ok=True)

R = 0.0265          # parmak merkez cizgisinin sap eksenine uzakligi
FR = [0.0095, 0.0088, 0.0080, 0.0070]   # parmak yaricaplari (MCP..uc)


def mirror(p, side):
    return Vector((p[0] * side, p[1], p[2]))


def add_sphere(bm, c, r, seg=14):
    bmesh.ops.create_uvsphere(bm, u_segments=seg, v_segments=max(8, seg // 2), radius=r,
                              matrix=Matrix.Translation(c))


def add_ellipsoid(bm, c, sx, sy, sz, rotz=0.0):
    m = Matrix.Translation(c) @ Matrix.Rotation(rotz, 4, 'Z') @ Matrix.Diagonal((sx, sy, sz, 1.0))
    bmesh.ops.create_uvsphere(bm, u_segments=20, v_segments=12, radius=1.0, matrix=m)


def add_capsule(bm, p0, p1, r0, r1, seg=14, caps=True):
    d = p1 - p0
    L = d.length
    if L < 1e-6:
        return
    rot = Vector((0, 0, 1)).rotation_difference(d.normalized()).to_matrix().to_4x4()
    m = Matrix.Translation((p0 + p1) * 0.5) @ rot
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=seg,
                          radius1=r0, radius2=r1, depth=L, matrix=m)
    if caps:
        add_sphere(bm, p0, r0, seg)
        add_sphere(bm, p1, r1, seg)


def arc_points(theta0, length, radius, z, step_deg=22.0):
    """Sap etrafinda, theta0'dan baslayip 'length' (yay boyu) kadar giden noktalar."""
    total = length / radius
    n = max(1, int(math.ceil(math.degrees(total) / step_deg)))
    pts = []
    for i in range(n + 1):
        th = theta0 + total * i / n
        pts.append((th, Vector((radius * math.cos(th), radius * math.sin(th), z))))
    return pts


def build_finger_wrap(bm, z, scale, side, radius_scale=1.0):
    """Sapi saran parmak: MCP arkada-sagda, uc one-solda. Donus: son aci."""
    th = math.radians(-75)
    phal = [0.045 * scale, 0.028 * scale, 0.024 * scale]
    last = None
    pts_all = []
    for k, L in enumerate(phal):
        pts = arc_points(th, L, R, z)
        for i, (t, p) in enumerate(pts):
            if i == 0 and k > 0:
                continue
            pts_all.append(p)
        th = pts[-1][0]
    # yaricap: MCP -> uc
    n = len(pts_all)
    for i in range(n - 1):
        f0 = i / (n - 1); f1 = (i + 1) / (n - 1)
        r0 = (FR[0] + (FR[3] - FR[0]) * f0) * radius_scale
        r1 = (FR[0] + (FR[3] - FR[0]) * f1) * radius_scale
        add_capsule(bm, mirror(pts_all[i], side), mirror(pts_all[i + 1], side), r0, r1, 12)
    # eklem (boğum) kabartilari
    for idx in (0, len(pts_all) // 3, 2 * len(pts_all) // 3):
        f = idx / (n - 1)
        add_sphere(bm, mirror(pts_all[idx], side), (FR[0] + (FR[3] - FR[0]) * f) * radius_scale * 1.08, 12)


def build_finger_straight(bm, side):
    """Tetik parmagi (isaret): one dogru uzanir, sap'in sag yuzunde."""
    z = 0.034
    pts = [Vector((0.021, -0.020, z)), Vector((0.024, 0.016, z + 0.001)),
           Vector((0.022, 0.044, z + 0.002)), Vector((0.017, 0.067, z + 0.003))]
    rs = [FR[0], FR[1], FR[2], FR[3]]
    for i in range(3):
        add_capsule(bm, mirror(pts[i], side), mirror(pts[i + 1], side), rs[i], rs[i + 1], 12)
    for i in (0, 1, 2):
        add_sphere(bm, mirror(pts[i], side), rs[i] * 1.08, 12)


def build_hand_skin(side, trigger=False, thumb_over=True):
    bm = bmesh.new()
    zs = [0.033, 0.011, -0.011, -0.033]
    scales = [1.0, 1.05, 0.97, 0.80]
    for i, (z, s) in enumerate(zip(zs, scales)):
        if i == 0 and trigger:
            build_finger_straight(bm, side)
        else:
            build_finger_wrap(bm, z, s, side)

    # avuc (ellipsoid), bilekten MCP sirasina
    W = Vector((0.040, -0.100, 0.0))
    M = Vector((0.0065, -0.0248, 0.0))
    ctr = (W + M) * 0.5
    ang = math.atan2(-(M - W).x, (M - W).y)
    add_ellipsoid(bm, mirror(ctr, side), 0.015, 0.052, 0.045, ang * side)
    # el sirti kemigi / kopru
    add_ellipsoid(bm, mirror(Vector((0.0235, -0.045, 0.0)), side), 0.0155, 0.035, 0.040, ang * side)

    # basparmak: avuc tabaninda baslar, sapin solundan one gider
    T = [Vector((0.020, -0.078, 0.028)), Vector((-0.008, -0.060, 0.049)),
         Vector((-0.030, -0.033, 0.056)), Vector((-0.033, -0.003, 0.056)), Vector((-0.032, 0.026, 0.054))]
    tr = [0.0135, 0.0115, 0.0105, 0.0095, 0.0085]
    for i in range(4):
        add_capsule(bm, mirror(T[i], side), mirror(T[i + 1], side), tr[i], tr[i + 1], 14)
    add_sphere(bm, mirror(T[2], side), tr[2] * 1.08, 14)
    # basparmak kasi (thenar)
    add_ellipsoid(bm, mirror(Vector((0.020, -0.066, 0.024)), side), 0.018, 0.030, 0.022, ang * side)

    # bilek + kol basi (ten)
    d = Vector((0.40, -0.88, -0.25)).normalized()
    Wm = mirror(W, side)
    dm = mirror(d, side)
    add_capsule(bm, Wm, Wm + dm * 0.060, 0.027, 0.031, 18)

    me = bpy.data.meshes.new("HandSkinMesh")
    bm.to_mesh(me)
    bm.free()
    ob = bpy.data.objects.new("HandSkin", me)
    bpy.context.collection.objects.link(ob)
    return ob, W, d


def build_sleeve(side, W, d):
    bm = bmesh.new()
    p0 = mirror(W + d * 0.040, side)
    p1 = mirror(W + d * 0.300, side)
    dm = (p1 - p0)
    # kol: manset agzindan genisleyen tek govde (dikissiz, duzgun yuzey)
    add_capsule(bm, p0, p1, 0.0385, 0.056, 28, caps=False)
    me = bpy.data.meshes.new("SleeveMesh")
    bm.to_mesh(me)
    bm.free()
    ob = bpy.data.objects.new("HandSleeve", me)
    bpy.context.collection.objects.link(ob)
    return ob


def make_mat(name, rgba, rough):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    b = m.node_tree.nodes.get("Principled BSDF")
    b.inputs["Base Color"].default_value = rgba
    b.inputs["Roughness"].default_value = rough
    m.diffuse_color = rgba
    return m


def select_only(ob):
    bpy.ops.object.select_all(action='DESELECT')
    ob.select_set(True)
    bpy.context.view_layer.objects.active = ob


def remesh_smooth(ob, voxel=0.0036, target_tris=4200):
    select_only(ob)
    ob.data.remesh_voxel_size = voxel
    bpy.ops.object.voxel_remesh()
    # yumusat
    sm = ob.modifiers.new("Smooth", 'SMOOTH')
    sm.factor = 0.6
    sm.iterations = 6
    bpy.ops.object.modifier_apply(modifier=sm.name)
    # poligon sayisini dusur
    tris = len(ob.data.polygons)
    if tris > target_tris:
        dec = ob.modifiers.new("Dec", 'DECIMATE')
        dec.ratio = target_tris / tris
        bpy.ops.object.modifier_apply(modifier=dec.name)
    bpy.ops.object.shade_smooth()


def build_hand(side, trigger, name):
    skin_ob, W, d = build_hand_skin(side, trigger)
    remesh_smooth(skin_ob)
    sleeve_ob = build_sleeve(side, W, d)
    select_only(sleeve_ob)
    bpy.ops.object.shade_smooth()
    skin_ob.data.materials.append(MAT_SKIN)
    sleeve_ob.data.materials.append(MAT_SLEEVE)
    bpy.ops.object.select_all(action='DESELECT')
    skin_ob.select_set(True)
    sleeve_ob.select_set(True)
    bpy.context.view_layer.objects.active = skin_ob
    bpy.ops.object.join()
    ob = bpy.context.view_layer.objects.active
    ob.name = name
    ob.data.name = name + "Mesh"
    return ob


def export(ob, fname):
    select_only(ob)
    bpy.ops.export_scene.fbx(
        filepath=os.path.join(OUT, fname), use_selection=True, object_types={'MESH'},
        global_scale=1.0, apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL',
        axis_forward='-Z', axis_up='Y', bake_space_transform=True,
        mesh_smooth_type='FACE', add_leaf_bones=False, path_mode='COPY', embed_textures=False)


def preview(ob, tag):
    sc = bpy.context.scene
    sc.render.engine = 'BLENDER_WORKBENCH'
    sc.display.shading.light = 'STUDIO'
    sc.display.shading.color_type = 'MATERIAL'
    sc.render.resolution_x = 640
    sc.render.resolution_y = 640
    cam_d = bpy.data.cameras.new("c")
    cam = bpy.data.objects.new("cam", cam_d)
    bpy.context.collection.objects.link(cam)
    sc.camera = cam
    cam_d.type = 'ORTHO'
    cam_d.ortho_scale = 0.46
    views = {"right": ((1.0, 0, 0.0), (0, 0, 0.0)), "back": ((0.0, -1.0, 0.0), (0, 0, 0.0)),
             "top": ((0.0, 0.0, 1.0), (0, 0, 0.0)), "left": ((-1.0, 0.0, 0.0), (0, 0, 0))}
    for vn, (dirv, _) in views.items():
        dv = Vector(dirv)
        cam.location = dv * 1.0 + Vector((0, -0.10, 0))
        if vn == "top":
            cam.location = Vector((0, -0.10, 1.0))
            cam.rotation_euler = (0, 0, 0)
        else:
            look = (Vector((0, -0.10, 0)) - cam.location).to_track_quat('-Z', 'Z')
            cam.rotation_euler = look.to_euler()
        sc.render.filepath = os.path.join(PREV, "%s_%s.png" % (tag, vn))
        bpy.ops.render.render(write_still=True)
    bpy.data.objects.remove(cam)


# -------------------------------------------------------------------- calistir
bpy.ops.wm.read_factory_settings(use_empty=True)
MAT_SKIN = make_mat("Skin", (0.80, 0.60, 0.48, 1.0), 0.55)
MAT_SLEEVE = make_mat("Sleeve", (0.10, 0.11, 0.13, 1.0), 0.9)

only = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []

hands = {}
hands["Hand_R_Trigger"] = build_hand(+1, True, "Hand_R_Trigger")
hands["Hand_R_Grip"] = build_hand(+1, False, "Hand_R_Grip")
hands["Hand_L_Grip"] = build_hand(-1, False, "Hand_L_Grip")
sup = build_hand(-1, False, "Hand_L_Support")
# destek eli: namlunun altindan kavrar (z ekseni -> ileri eksen)
sup.rotation_euler = (math.radians(90), 0, 0)
select_only(sup)
bpy.ops.object.transform_apply(location=False, rotation=True, scale=False)
hands["Hand_L_Support"] = sup

# yerlestir ve onizle
x = 0.0
for k, ob in hands.items():
    ob.location = (0, 0, 0)
for k, ob in hands.items():
    for o in hands.values():
        o.hide_render = (o is not ob)
    preview(ob, k)
for o in hands.values():
    o.hide_render = False
    o.location = (0, 0, 0)

for k, ob in hands.items():
    export(ob, k + ".fbx")
    print("EXPORT", k, len(ob.data.polygons), "faces", len(ob.data.vertices), "verts")
