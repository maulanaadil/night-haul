#!/usr/bin/env python3
"""Downloads the free art listed below and converts it for URP. Needs ffmpeg. Close Unity first.

Poly Haven files and the Dot Colon fonts are CC0. URP Lit wants metallic in RGB and smoothness in alpha, so each
Poly Haven "arm" map (occlusion, roughness, metallic) is repacked into a *_mask.png.
"""
import concurrent.futures as cf
import io
import json
import pathlib
import subprocess
import sys
import urllib.request
import zipfile

ROOT = pathlib.Path(__file__).resolve().parent.parent
OUT = ROOT / "Assets/NightHaul/Art/ThirdParty/PolyHaven"
AGENT = {"User-Agent": "generic-asset-fetch/1.0"}

# The FBX and glTF files of this model name their material differently; Unity needs the FBX name.
FBX_MATERIAL_NAMES = {"old_tyre": "tire_r13_01"}

# id -> texture size in pixels
MODELS = {
    "ArmChair_01": 1024, "GreenChair_01": 1024, "CoffeeTable_01": 1024, "Rockingchair_01": 1024,
    "wooden_bookshelf_worn": 1024, "GothicCommode_01": 1024, "painted_wooden_cabinet": 1024, "ClassicConsole_01": 1024,
    "ClassicNightstand_01": 512, "GothicBed_01": 1024, "metal_office_desk": 1024, "wooden_table_02": 1024,
    "painted_wooden_chair_01": 512, "electric_stove": 1024, "vintage_grandfather_clock_01": 1024, "ornate_mirror_01": 512,
    "lantern_chandelier_01": 512, "modern_ceiling_lamp_01": 512, "hanging_picture_frame_02": 512,
    "standing_picture_frame_01": 512, "side_table_tall_01": 512, "brass_pan_01": 512, "brass_pot_01": 512,
    "wooden_cutting_board": 512, "wooden_bowl_02": 512, "potted_plant_04": 512, "fern_02": 512, "metal_trash_can": 512,
    "old_tyre": 512, "mantel_clock_01": 1024, "antique_ceramic_vase_01": 1024,
    "fancy_picture_frame_01": 1024, "tea_set_01": 1024, "boombox": 1024,
    "wheelchair_01": 1024, "wooden_crate_01": 512, "cardboard_box_01": 512, "painted_wooden_chair_02": 512,
    "wooden_ladder": 512, "wooden_bucket_01": 512, "television_02": 512,
    "dining_table": 1024, "SchoolDesk_01": 512, "vintage_day_bed": 1024, "painted_wooden_nightstand": 512, "Shelf_01": 512,
    "worn_metal_rack": 512, "wine_barrel_01": 512, "barrel_stove": 512, "trashbag": 512, "ceiling_fan": 512,
    "vintage_suitcase": 512, "rubber_duck_toy": 256, "covered_car": 1024,
}
TEXTURES = [
    "patterned_brick_floor", "asphalt_02", "weathered_planks", "dark_wood",
    "wood_cabinet_worn_long", "kitchen_wood", "marble_01", "grey_roof_tiles", "quatrefoil_jacquard_fabric",
    "velour_velvet", "long_white_tiles", "red_brick_03", "rough_linen",
    "peeling_painted_wall", "damaged_plaster", "worn_plaster_wall", "worn_mossy_plasterwall", "decrepit_wallpaper", "old_planks_02",
    "wood_planks_dirt", "worn_tile_floor", "withered_grass", "concrete_debris",
    "damaged_concrete_floor", "rough_plaster_brick_02", "old_linoleum_flooring_01",
]
# Microsoft Rocketbox (MIT). The ghost's face and hands start from this woman; the rest of her is replaced.
ROCKETBOX = "https://raw.githubusercontent.com/microsoft/Microsoft-Rocketbox/master/Assets/Avatars/Adults/Female_Adult_03"
GHOST_TEXTURES = {"head_diff": "f003_head_color", "head_nor": "f003_head_normal", "hands_diff": "f003_body_color", "hands_nor": "f003_body_normal"}
# Dot Colon fonts (CC0): our file name -> (archive, file inside it)
FONTS = {"Ferrum.otf": ("ferrum_0200", "ferrum.otf"), "Vegur.otf": ("vegur_0701", "Vegur-Bold.otf")}
SKY = "qwantani_moon_noon_puresky"


def get(url):
    with urllib.request.urlopen(urllib.request.Request(url, headers=AGENT), timeout=60) as r:
        return r.read()


def api(path):
    return json.loads(get(f"https://api.polyhaven.com/{path}"))


def ffmpeg(*args):
    subprocess.run(["ffmpeg", "-v", "error", "-y", *map(str, args)], check=True)


def convert(kind, data, target, size, source_suffix=".src"):
    raw = target.with_suffix(source_suffix)
    raw.write_bytes(data)
    try:
        if kind == "mask":
            graph = (f"[0]scale={size}:{size},format=gbrp,split=2[a][b];"
                     "[a]lutrgb=r=0:g=0,colorchannelmixer=rr=0:rb=1:gg=0:gb=1:bb=1[m];"
                     "[b]colorchannelmixer=rr=0:rg=1:gg=1:bg=1:bb=0,negate,format=gray[s];"
                     "[m][s]alphamerge,format=rgba")
            ffmpeg("-i", raw, "-filter_complex", graph, "-frames:v", 1, target)
        else:
            ffmpeg("-i", raw, "-vf", f"scale={size}:{size}", "-q:v", 2, "-frames:v", 1, target)
    finally:
        raw.unlink()


def model(name, size):
    folder = OUT / "Models" / name
    if (folder / "materials.json").exists():
        return name + " (kept)"
    folder.mkdir(parents=True, exist_ok=True)
    files = api(f"files/{name}")
    gltf_entry = files["gltf"]["1k"]["gltf"]
    gltf = json.loads(get(gltf_entry["url"]))
    images = gltf["images"]
    uris = {i: images[t["source"]]["uri"] for i, t in enumerate(gltf["textures"])}
    materials, done = [], {}

    def texture(slot, kind):
        if not slot:
            return ""
        uri = uris[slot["index"]]
        if (uri, kind) not in done:
            source = pathlib.PurePosixPath(uri)
            keep_alpha = kind == "diff" and source.suffix.lower() == ".png"
            suffix = ".png" if kind == "mask" or keep_alpha else ".jpg"
            out = folder / f"{source.stem.replace('_1k', '')}_{kind}{suffix}"
            convert(kind, get(gltf_entry["include"][uri]["url"]), out, size)
            done[(uri, kind)] = out.name
        return done[(uri, kind)]

    for m in gltf["materials"]:
        pbr = m.get("pbrMetallicRoughness", {})
        materials.append({
            "name": FBX_MATERIAL_NAMES.get(m["name"], m["name"]),
            "diffuse": texture(pbr.get("baseColorTexture"), "diff"),
            "mask": texture(pbr.get("metallicRoughnessTexture"), "mask"),
            "normal": texture(m.get("normalTexture"), "nor"),
            "alpha": m.get("alphaMode", "OPAQUE"),
        })
    (folder / f"{name}.fbx").write_bytes(get(files["fbx"]["1k"]["fbx"]["url"]))
    (folder / "materials.json").write_text(json.dumps({"materials": materials}, indent=1))
    return name


def surface(name, info):
    folder = OUT / "Textures" / name
    if (folder / "surface.json").exists():
        return name + " (kept)"
    folder.mkdir(parents=True, exist_ok=True)
    files = api(f"files/{name}")
    for kind, key in (("diff", "Diffuse"), ("mask", "arm"), ("nor", "nor_gl")):
        target = folder / f"{name}_{kind}{'.png' if kind == 'mask' else '.jpg'}"
        convert(kind, get(files[key]["1k"]["jpg"]["url"]), target, 1024)
    metres = [d / 1000 for d in info[name].get("dimensions", [2000, 2000])]
    (folder / "surface.json").write_text(json.dumps({"width": metres[0], "height": metres[1]}))
    return name


def sky():
    target = OUT / "Sky" / f"{SKY}.hdr"
    if not target.exists():
        target.parent.mkdir(parents=True, exist_ok=True)
        target.write_bytes(get(api(f"files/{SKY}")["hdri"]["2k"]["hdr"]["url"]))
    return SKY


def ghost():
    folder = OUT.parent / "Rocketbox"
    folder.mkdir(parents=True, exist_ok=True)
    for name, source in GHOST_TEXTURES.items():
        target = folder / f"{name}.jpg"
        if not target.exists():
            convert(name, get(f"{ROCKETBOX}/Textures/{source}.tga"), target, 1024, ".tga")
    model_file = folder / "Woman.fbx"
    if not model_file.exists():
        model_file.write_bytes(get(f"{ROCKETBOX}/Export/Female_Adult_03.fbx"))
    return "ghost"


def fonts():
    folder = OUT.parent / "DotColon/Resources"
    folder.mkdir(parents=True, exist_ok=True)
    for name, (archive, member) in FONTS.items():
        target = folder / name
        if not target.exists():
            with zipfile.ZipFile(io.BytesIO(get(f"https://dotcolon.net/files/fonts/{archive}.zip"))) as pack:
                inside = next(n for n in pack.namelist() if n.split("/")[-1] == member)
                target.write_bytes(pack.read(inside))
    return "fonts"


def main():
    info = api("assets?t=textures")
    with cf.ThreadPoolExecutor(8) as pool:
        jobs = {pool.submit(model, n, s): n for n, s in MODELS.items()}
        jobs.update({pool.submit(surface, n, info): n for n in TEXTURES})
        jobs[pool.submit(sky)] = SKY
        jobs[pool.submit(ghost)] = "ghost"
        jobs[pool.submit(fonts)] = "fonts"
        failed = 0
        for job in cf.as_completed(jobs):
            try:
                print("ok  ", job.result())
            except Exception as error:  # keep going so one bad asset doesn't hide the others
                failed += 1
                print("FAIL", jobs[job], repr(error))
    sys.exit(1 if failed else 0)


if __name__ == "__main__":
    main()
