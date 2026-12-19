#!/usr/bin/env python3
"""
Xuất model custom định dạng RenderWare (.dff + .txd) cho SanAndreasUnity.

File xuất ra tuân theo đúng cấu trúc mà parser của chính project đọc
(Assets/Scripts/Importing/RenderWareStream/*.cs):
  - Header chunk: type u32, size u32, version u32 = 0x10030016
    (để bộ đọc Geometry thấy version 4099 và đọc 3 float ambient/diffuse/specular).
  - DFF: Clump(16) > Struct{atomicCount=1} + FrameList(14) + GeometryList(26)
         + Atomic(20) + Extension(3) rỗng.
  - Geometry(15): Struct{flags, uvCount, faceCount, vertexCount, frameCount,
    ambient/diffuse/spec, UVs, faces (thứ tự ghi v1,v0,flags,v2), boundingSphere,
    hasPositions, hasNormals, positions, normals} + MaterialList(8) + Extension
    chứa MaterialSplitList(1294) (bắt buộc, parser không kiểm tra null).
  - Material(7): Struct{flags, colour, unknown, textureCount, ambient, smoothness,
    1-specular} + Texture(6) + Extension rỗng.
  - TXD: TextureDictionary(22) > Struct{count u16, pad u16} + TextureNative(21):
    PlatformID=8 (D3D8), Format=BGRA8 (0x0500), Compression=None, ảnh BGRA8888 256x256.
  - Hệ trục file: X phải, Y tiến, Z lên (chuẩn RenderWare của GTA SA);
    SanAndreasUnity tự đổi sang Unity (x, z, y) khi nhập.

Chạy: python3 tools/export_custom_models.py
Kết quả: Assets/CustomContent/Models/{sportscar,pickup,customrifle}.{dff,txd}
"""
import math
import pathlib
import struct

VERSION = 0x10030016
ROOT = pathlib.Path(__file__).resolve().parent.parent
OUT_DIR = ROOT / 'Assets' / 'CustomContent' / 'Models'

# ---------------------------------------------------------------- palette/atlas
PALETTE = [
    ('bodyred',    (200, 30, 30, 255)),
    ('pickupblue', (40, 90, 160, 255)),
    ('glass',      (18, 28, 42, 255)),
    ('tire',       (16, 16, 18, 255)),
    ('hub',        (175, 180, 188, 255)),
    ('accent',     (15, 15, 18, 255)),
    ('headlight',  (255, 240, 180, 255)),
    ('taillight',  (230, 30, 30, 255)),
    ('chrome',     (205, 210, 215, 255)),
    ('gunmetal',   (38, 42, 48, 255)),
    ('grip',       (96, 58, 28, 255)),
    ('orange',     (230, 130, 25, 255)),
    ('beddark',    (42, 44, 48, 255)),
    ('white',      (240, 240, 240, 255)),
]
PAL_INDEX = {name: i for i, (name, _) in enumerate(PALETTE)}
ATLAS = 256
CELL = 32


def cell_rect(name):
    ci = PAL_INDEX[name]
    col, row = ci % 8, ci // 8
    x0 = (col * CELL + 2) / ATLAS
    y0 = (row * CELL + 2) / ATLAS
    x1 = (col * CELL + CELL - 2) / ATLAS
    y1 = (row * CELL + CELL - 2) / ATLAS
    return (x0, y0, x1, y1)


def build_atlas_bgra():
    buf = bytearray()
    # nền mặc định xám đậm (BGRA)
    buf += bytes((58, 58, 62, 255)) * (ATLAS * ATLAS)
    for name, (r, g, b, a) in PALETTE:
        ci = PAL_INDEX[name]
        col, row = ci % 8, ci // 8
        for y in range(row * CELL, (row + 1) * CELL):
            base = (y * ATLAS + col * CELL) * 4
            for x in range(CELL):
                o = base + x * 4
                buf[o:o + 4] = bytes((b, g, r, a))
    return bytes(buf)


# ---------------------------------------------------------------- vector helpers
def vadd(a, b): return (a[0] + b[0], a[1] + b[1], a[2] + b[2])
def vsub(a, b): return (a[0] - b[0], a[1] - b[1], a[2] - b[2])
def vmul(a, s): return (a[0] * s, a[1] * s, a[2] * s)
def vcross(a, b): return (a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0])
def vlen(a): return math.sqrt(a[0] * a[0] + a[1] * a[1] + a[2] * a[2])
def vnorm(a):
    l = vlen(a) or 1.0
    return (a[0] / l, a[1] / l, a[2] / l)


def rotate(v, rx=0.0, ry=0.0, rz=0.0):
    x, y, z = v
    cx, sx = math.cos(math.radians(rx)), math.sin(math.radians(rx))
    y, z = y * cx - z * sx, y * sx + z * cx
    cy, sy = math.cos(math.radians(ry)), math.sin(math.radians(ry))
    x, z = x * cy + z * sy, -x * sy + z * cy
    cz, sz = math.cos(math.radians(rz)), math.sin(math.radians(rz))
    x, y = x * cz - y * sz, x * sz + y * cz
    return (x, y, z)


# ---------------------------------------------------------------- mesh builder
class MeshBuilder:
    def __init__(self):
        self.verts = []
        self.normals = []
        self.uvs = []
        self.faces = []        # (v0, v1, v2, color_name) — thứ tự đã hướng ra ngoài
        self.used_colors = []

    def _color_index(self, name):
        if name not in self.used_colors:
            self.used_colors.append(name)
        return name

    def _emit(self, pts, color_name, hint, uvs=None):
        # pts: list toa do da xoay+dich. Tu dong lat thu tu neu normal huong vao trong.
        n = vcross(vsub(pts[1], pts[0]), vsub(pts[-1], pts[0]))
        if vlen(n) < 1e-9:
            return
        if vlen(hint) > 1e-9 and sum(n[i] * hint[i] for i in range(3)) < 0:
            pts = [pts[0]] + list(reversed(pts[1:]))
            if uvs is not None:
                uvs = [uvs[0]] + list(reversed(uvs[1:]))
            n = vcross(vsub(pts[1], pts[0]), vsub(pts[-1], pts[0]))
        n = vnorm(n)
        self._color_index(color_name)
        x0, y0, x1, y1 = cell_rect(color_name)
        corner_uvs = [(x0, y0), (x1, y0), (x1, y1), (x0, y1),
                      ((x0 + x1) / 2, (y0 + y1) / 2)]
        base = len(self.verts)
        for i, p in enumerate(pts):
            self.verts.append(p)
            self.normals.append(n)
            self.uvs.append(uvs[i] if uvs is not None else corner_uvs[min(i, len(corner_uvs) - 1)])
        if len(pts) == 4:
            self.faces.append((base, base + 1, base + 2, color_name))
            self.faces.append((base, base + 2, base + 3, color_name))
        else:
            self.faces.append((base, base + 1, base + 2, color_name))

    def add_box(self, center, size, color_name, euler=(0.0, 0.0, 0.0)):
        hx, hy, hz = size[0] / 2, size[1] / 2, size[2] / 2
        corners = [(-hx, -hy, -hz), (hx, -hy, -hz), (hx, hy, -hz), (-hx, hy, -hz),
                   (-hx, -hy, hz), (hx, -hy, hz), (hx, hy, hz), (-hx, hy, hz)]
        corners = [vadd(rotate(c, *euler), center) for c in corners]
        quads = [[4, 5, 6, 7], [0, 1, 2, 3], [2, 3, 7, 6], [0, 1, 5, 4], [1, 2, 6, 5], [0, 3, 7, 4]]
        for q in quads:
            pts = [corners[i] for i in q]
            cen = tuple(sum(p[i] for p in pts) / 4 for i in range(3))
            hint = vsub(cen, center)
            self._emit(pts, color_name, hint)

    def add_prism(self, center, axis, radius, length, side_color, cap_color, segments=12):
        if axis == 'x':
            a, u, v = (1, 0, 0), (0, 1, 0), (0, 0, 1)
        elif axis == 'y':
            a, u, v = (0, 1, 0), (1, 0, 0), (0, 0, 1)
        else:
            a, u, v = (0, 0, 1), (1, 0, 0), (0, 1, 0)
        rings = []
        for sgn in (-1, 1):
            ring = []
            for i in range(segments):
                ang = 2 * math.pi * i / segments
                off = vadd(vmul(u, math.cos(ang) * radius), vmul(v, math.sin(ang) * radius))
                ring.append(vadd(center, vadd(vmul(a, sgn * length / 2), off)))
            rings.append(ring)
        # mat ben
        for i in range(segments):
            j = (i + 1) % segments
            mid = 2 * math.pi * (i + 0.5) / segments
            hint = vadd(vmul(u, math.cos(mid)), vmul(v, math.sin(mid)))
            pts = [rings[0][i], rings[0][j], rings[1][j], rings[1][i]]
            self._emit(pts, side_color, hint)
        # nap hai dau
        x0, y0, x1, y1 = cell_rect(cap_color)
        cu, cv = (x0 + x1) / 2, (y0 + y1) / 2
        for sgn, ring in ((-1, rings[0]), (1, rings[1])):
            cpt = vadd(center, vmul(a, sgn * length / 2))
            for i in range(segments):
                j = (i + 1) % segments
                def cap_uv(p):
                    if p == cpt:
                        return (cu, cv)
                    d = vsub(p, cpt)
                    du = sum(d[k] * u[k] for k in range(3)) / radius
                    dv = sum(d[k] * v[k] for k in range(3)) / radius
                    return (cu + du * (x1 - x0) * 0.48, cv + dv * (y1 - y0) * 0.48)
                pts = [cpt, ring[i], ring[j]]
                self._emit(pts, cap_color, vmul(a, sgn), uvs=[cap_uv(p) for p in pts])


# ---------------------------------------------------------------- chunk writers
def chunk(tid, payload):
    return struct.pack('<III', tid, len(payload), VERSION) + payload


def data_chunk(payload):
    return chunk(1, payload)


def string_chunk(s):
    return chunk(2, s.encode('utf-8') + b'\0')


def extension_chunk(inner=b''):
    return chunk(3, inner)


def texture_chunk(name):
    payload = data_chunk(struct.pack('<HH', 4, 0)) + string_chunk(name) + string_chunk('')
    return chunk(6, payload)


def material_chunk(color_rgba, texture_name):
    r, g, b, a = color_rgba
    struct_payload = (struct.pack('<I', 0) + bytes((r, g, b, a)) + struct.pack('<II', 0, 1)
                      + struct.pack('<fff', 1.0, 0.5, 0.5))
    payload = data_chunk(struct_payload) + texture_chunk(texture_name) + extension_chunk()
    return chunk(7, payload)


def build_dff(mesh, texture_name):
    verts = mesh.verts
    faces = mesh.faces
    # danh sach material theo thu tu palette toan cuc (loc nhung mau da dung)
    used = [name for name, _ in PALETTE if name in mesh.used_colors]
    mat_index = {name: i for i, name in enumerate(used)}
    pal = dict(PALETTE)

    # --- Geometry struct payload
    flags = 2 | 4 | 16  # VertexTranslation | TexCoords | Normals
    geo_struct = struct.pack('<HBBIII', flags, 1, 0, len(faces), len(verts), 1)
    geo_struct += struct.pack('<fff', 1.0, 1.0, 0.5)  # ambient, diffuse, 1-specular (chi co khi version==4099)
    for (u, v) in mesh.uvs:
        geo_struct += struct.pack('<ff', u, v)
    for (v0, v1, v2, _c) in faces:
        geo_struct += struct.pack('<HHHH', v1, v0, 0, v2)  # thu tu file: v1, v0, flags, v2
    xs = [p[0] for p in verts]; ys = [p[1] for p in verts]; zs = [p[2] for p in verts]
    cen = ((min(xs) + max(xs)) / 2, (min(ys) + max(ys)) / 2, (min(zs) + max(zs)) / 2)
    rad = max(vlen(vsub(p, cen)) for p in verts) if verts else 1.0
    geo_struct += struct.pack('<ffff', cen[0], cen[1], cen[2], rad)
    geo_struct += struct.pack('<II', 1, 1)  # hasPositions, hasNormals
    for p in verts:
        geo_struct += struct.pack('<fff', *p)
    for n in mesh.normals:
        geo_struct += struct.pack('<fff', *n)

    # --- MaterialList
    mats = b''
    for name in used:
        mats += material_chunk((255, 255, 255, 255), texture_name)
    material_list = chunk(8, data_chunk(struct.pack('<I', len(used))) + mats)

    # --- MaterialSplitList (bat buoc trong Extension cua Geometry)
    splits_payload = struct.pack('<III', 0, len(used), len(faces))
    for name in used:
        idxs = []
        for (v0, v1, v2, c) in faces:
            if c == name:
                idxs += [v0, v1, v2]
        splits_payload += struct.pack('<II', len(idxs), mat_index[name])
        splits_payload += struct.pack('<%di' % len(idxs), *idxs)
    split_list = chunk(1294, splits_payload)

    geometry = chunk(15, data_chunk(geo_struct) + material_list + extension_chunk(split_list))
    geometry_list = chunk(26, data_chunk(struct.pack('<I', 1)) + geometry)

    # --- FrameList: 1 frame identity trong he truc file (X phai, Y tien, Z len)
    frame = struct.pack('<ffffffffffff', 1, 0, 0, 0, 1, 0, 0, 0, 1, 0, 0, 0)
    frame += struct.pack('<iI', -1, 0)
    frame_list = chunk(14, data_chunk(struct.pack('<I', 1) + frame) + extension_chunk())

    atomic = chunk(20, data_chunk(struct.pack('<IIII', 0, 0, 5, 0)))
    clump_payload = (data_chunk(struct.pack('<III', 1, 0, 0)) + frame_list
                     + geometry_list + atomic + extension_chunk())
    return chunk(16, clump_payload)


def build_txd(texture_name):
    pixels = build_atlas_bgra()
    name_field = texture_name.encode('utf-8')[:31].ljust(32, b'\0')
    fields = struct.pack('<I', 8)                # PlatformID = 8 (D3D8)
    fields += struct.pack('<H', 4)               # FilterFlags = MipLinear
    fields += bytes((1, 1))                      # WrapV, WrapU = Wrap
    fields += name_field                         # DiffuseName 32
    fields += b'\0' * 32                         # AlphaName 32
    fields += struct.pack('<I', 0x0500)          # Format = BGRA8
    fields += struct.pack('<I', 1)               # Alpha = true
    fields += struct.pack('<HH', ATLAS, ATLAS)   # Width, Height
    fields += bytes((32, 1, 4, 0))               # BPP byte(32), mipmaps=1, rasterType=4, compression=None
    fields += struct.pack('<i', len(pixels))     # ImageDataSize
    native = chunk(21, data_chunk(fields + pixels))
    return chunk(22, data_chunk(struct.pack('<HH', 1, 0)) + native)


# ---------------------------------------------------------------- models
def build_sportscar():
    m = MeshBuilder()
    m.add_box((0, 0, 0.55), (1.8, 4.4, 0.5), 'bodyred')
    m.add_box((0, 1.85, 0.62), (1.7, 1.1, 0.32), 'bodyred')
    m.add_box((0, -0.25, 1.02), (1.5, 2.0, 0.45), 'glass')
    m.add_box((0, -0.30, 1.28), (1.45, 1.7, 0.08), 'bodyred')
    m.add_box((0, 2.22, 0.38), (1.82, 0.12, 0.22), 'accent')
    m.add_box((0, -2.22, 0.38), (1.82, 0.12, 0.22), 'accent')
    m.add_box((0, 0, 0.32), (1.84, 3.4, 0.18), 'accent')
    m.add_box((-0.55, 2.21, 0.68), (0.34, 0.06, 0.16), 'headlight')
    m.add_box((0.55, 2.21, 0.68), (0.34, 0.06, 0.16), 'headlight')
    m.add_box((-0.55, -2.21, 0.72), (0.36, 0.06, 0.14), 'taillight')
    m.add_box((0.55, -2.21, 0.72), (0.36, 0.06, 0.14), 'taillight')
    m.add_box((-0.65, -2.10, 0.90), (0.08, 0.08, 0.30), 'accent')
    m.add_box((0.65, -2.10, 0.90), (0.08, 0.08, 0.30), 'accent')
    m.add_box((0, -2.15, 1.05), (1.7, 0.35, 0.07), 'bodyred')
    m.add_prism((0.6, -2.25, 0.30), 'y', 0.055, 0.25, 'chrome', 'chrome')
    for sx in (-1, 1):
        for sz in (1.45, -1.45):
            m.add_prism((sx * 0.85, sz, 0.34), 'x', 0.34, 0.26, 'tire', 'hub')
    return m


def build_pickup():
    m = MeshBuilder()
    m.add_box((0, 0, 0.65), (2.0, 5.2, 0.6), 'pickupblue')
    m.add_box((0, 0.9, 1.05), (1.9, 1.6, 0.55), 'pickupblue')
    m.add_box((0, 0.9, 1.50), (1.8, 1.5, 0.5), 'glass')
    m.add_box((0, 0.9, 1.78), (1.85, 1.55, 0.08), 'pickupblue')
    m.add_box((0, -1.6, 0.95), (1.9, 2.6, 0.1), 'beddark')
    m.add_box((-0.92, -1.6, 1.25), (0.1, 2.6, 0.6), 'pickupblue')
    m.add_box((0.92, -1.6, 1.25), (0.1, 2.6, 0.6), 'pickupblue')
    m.add_box((0, -2.85, 1.25), (1.9, 0.1, 0.6), 'pickupblue')
    m.add_box((0, -0.35, 1.25), (1.9, 0.1, 0.6), 'pickupblue')
    m.add_box((0, 2.62, 0.5), (2.02, 0.12, 0.25), 'accent')
    m.add_box((0, -2.62, 0.5), (2.02, 0.12, 0.25), 'accent')
    m.add_box((-0.6, 2.61, 0.78), (0.36, 0.06, 0.16), 'headlight')
    m.add_box((0.6, 2.61, 0.78), (0.36, 0.06, 0.16), 'headlight')
    m.add_box((-0.6, -2.61, 0.82), (0.38, 0.06, 0.14), 'taillight')
    m.add_box((0.6, -2.61, 0.82), (0.38, 0.06, 0.14), 'taillight')
    for sx in (-1, 1):
        for sy in (1.7, -1.7):
            m.add_prism((sx * 0.95, sy, 0.42), 'x', 0.42, 0.30, 'tire', 'hub')
    return m


def build_rifle():
    m = MeshBuilder()
    m.add_box((0, 0, 0), (0.09, 0.44, 0.13), 'gunmetal')
    m.add_box((0, 0.28, 0.01), (0.07, 0.22, 0.09), 'gunmetal')
    m.add_prism((0, 0.42, 0.03), 'y', 0.024, 0.34, 'gunmetal', 'gunmetal')
    m.add_prism((0, 0.60, 0.03), 'y', 0.035, 0.08, 'orange', 'orange')
    m.add_box((0, 0.02, -0.14), (0.07, 0.09, 0.16), 'grip', euler=(-20, 0, 0))
    m.add_box((0, 0.20, -0.16), (0.06, 0.10, 0.20), 'orange', euler=(12, 0, 0))
    m.add_box((0, -0.30, 0), (0.07, 0.20, 0.11), 'grip')
    m.add_box((0, 0.02, 0.12), (0.03, 0.12, 0.06), 'orange')
    return m


# ---------------------------------------------------------------- validation (doc lai theo dung parser cua SAU)
def read_header(buf, off):
    tid, size, ver = struct.unpack_from('<III', buf, off)
    return tid, size, ver, off + 12


def validate_dff(data, texture_name):
    assert len(data) >= 12
    tid, size, ver, off = read_header(data, 0)
    assert tid == 16 and size == len(data) - 12, 'clump header sai'
    # struct clump
    tid, size, ver, off = read_header(data, off); assert tid == 1
    ac, lc, cc = struct.unpack_from('<III', data, off); off += size
    assert (ac, lc, cc) == (1, 0, 0)
    # framelist
    tid, size, ver, off = read_header(data, off); assert tid == 14, tid
    end = off + size
    tid2, size2, ver2, off2 = read_header(data, off); assert tid2 == 1
    fc = struct.unpack_from('<I', data, off2)[0]; assert fc == 1
    off = end
    tid, size, ver, off = read_header(data, off); assert tid == 26, tid
    end = off + size
    tid2, size2, ver2, off = read_header(data, off); assert tid2 == 1
    gc = struct.unpack_from('<I', data, off)[0]; off += size2; assert gc == 1
    # geometry
    tid, gsize, gver, off = read_header(data, off); assert tid == 15, tid
    gend = off + gsize
    stid, ssize, sver, off = read_header(data, off); assert stid == 1 and sver == VERSION
    assert (sver & 0xFFFF0000) >> 16 == 4099, 'geometry struct version phai la 4099 (de doc ambient/diffuse/specular)'
    flags, uvcount, _nat, fcount, vcount, frames = struct.unpack_from('<HBBIII', data, off); off += 16
    off += 12  # ambient/diffuse/specular
    assert flags & 2 and flags & 4 and flags & 16, 'thieu flags co ban'
    off += vcount * uvcount * 8
    faces = []
    for _ in range(fcount):
        v1, v0, _f, v2 = struct.unpack_from('<HHHH', data, off); off += 8
        faces.append((v0, v1, v2))
    assert all(0 <= i < vcount for t in faces for i in t), 'index vuot vertex'
    off += 16 + 8  # bounding sphere + hasPos/hasNormals
    off += vcount * 12 * 2  # positions + normals
    # material list
    tid, msize, mver, off = read_header(data, off); assert tid == 8
    mend = off + msize
    tid, ssize, sver, off = read_header(data, off); assert tid == 1
    mcount = struct.unpack_from('<I', data, off)[0]; off += ssize
    for _ in range(mcount):
        tid, size, ver, off = read_header(data, off); assert tid == 7
        mend2 = off + size
        tid, ssize, sver, off = read_header(data, off); assert tid == 1; off += ssize
        tid, tsize, tver, off = read_header(data, off); assert tid == 6
        tend = off + tsize
        tid, ssize, sver, off = read_header(data, off); assert tid == 1
        filt, _u = struct.unpack_from('<HH', data, off); off += 4
        # string texture name + mask
        names = []
        for _s in range(2):
            tid, ssize, sver, off = read_header(data, off); assert tid == 2
            names.append(data[off:off + ssize].split(b'\0')[0].decode())
            off += ssize
        assert names[0] == texture_name, f'texture name {names} != {texture_name}'
        off = tend
        # extension (rong)
        tid, esize, ever, off = read_header(data, off); assert tid == 3 and esize == 0
        off = mend2
    off = mend
    # extension chua split list
    tid, esize, ever, off = read_header(data, off); assert tid == 3
    eend = off + esize
    tid, ssize, sver, off = read_header(data, off); assert tid == 1294, tid
    strip, scount, ftot = struct.unpack_from('<III', data, off); off += 12
    assert strip == 0 and ftot == fcount
    covered = []
    for _ in range(scount):
        icount, midx = struct.unpack_from('<II', data, off); off += 8
        assert midx < mcount
        idxs = struct.unpack_from('<%di' % icount, data, off); off += 4 * icount
        covered += list(idxs)
    assert sorted(covered) == sorted(i for t in faces for i in t), 'split khong phu het cac mat'
    assert off == eend == gend, 'kich thuoc geometry/extension lech'
    print(f'  DFF OK: {vcount} verts, {fcount} faces, {mcount} materials, {scount} splits')
    return True


def validate_txd(data, texture_name):
    tid, size, ver, off = read_header(data, 0)
    assert tid == 22 and size == len(data) - 12
    tid, ssize, sver, off = read_header(data, off); assert tid == 1
    tcount, _pad = struct.unpack_from('<HH', data, off); off += ssize
    assert tcount == 1
    tid, tsize, tver, off = read_header(data, off); assert tid == 21
    tend = off + tsize
    tid, ssize, sver, off = read_header(data, off); assert tid == 1
    platform, = struct.unpack_from('<I', data, off); off += 4
    off += 2 + 1 + 1  # filter + wrapV + wrapU
    dname = data[off:off + 32].split(b'\0')[0].decode(); off += 64
    fmt, alpha = struct.unpack_from('<II', data, off); off += 8
    w, h = struct.unpack_from('<HH', data, off); off += 4
    off += 4  # bpp, mips, rastertype, compression
    idsize, = struct.unpack_from('<i', data, off); off += 4
    assert platform == 8 and fmt == 0x0500, (platform, hex(fmt))
    assert dname == texture_name, (dname, texture_name)
    assert idsize == w * h * 4 and off + idsize == tend, 'data size lech'
    print(f'  TXD OK: texture "{dname}" {w}x{h} BGRA8, {idsize} bytes hinh anh')
    return True


def main():
    OUT_DIR.mkdir(parents=True, exist_ok=True)
    models = [
        ('sportscar', build_sportscar()),
        ('pickup', build_pickup()),
        ('customrifle', build_rifle()),
    ]
    for name, mesh in models:
        dff = build_dff(mesh, name)
        txd = build_txd(name)
        print(f'{name}: {len(mesh.verts)} verts, {len(mesh.faces)} faces, {len(mesh.used_colors)} mau')
        validate_dff(dff, name)
        validate_txd(txd, name)
        (OUT_DIR / (name + '.dff')).write_bytes(dff)
        (OUT_DIR / (name + '.txd')).write_bytes(txd)
        print(f'  da ghi {name}.dff ({len(dff)} bytes) va {name}.txd ({len(txd)} bytes)')
    print('EXPORT_OK ->', OUT_DIR)


if __name__ == '__main__':
    main()
