import argparse
import concurrent.futures
import math
import os
import shutil
import sys
import time
import zipfile

from PIL import Image
import UnityPy
from UnityPy.enums import BuildTarget, TextureFormat
from UnityPy.export import Texture2DConverter

STEAM_DEFAULT_DIR = (
    r"C:\Program Files (x86)\Steam\STEAM\steamapps\common"
    r"\Steven Universe Unleash the Light\utl_Data\StreamingAssets"
    r"\AssetBundles\StandaloneWindows"
)
BACKUP_DEFAULT_DIR = r"D:\utlaa\AssetBundles_backup\StandaloneWindows"
DST_DEFAULT_DIR = r"D:\utlaa\AssetBundles_android"

DXT_RGB_ONLY_FORMATS = {10, 28}  # DXT1, DXT1Crunched
DXT_ALPHA_FORMATS = {12, 25, 26, 27, 29}  # DXT5, BC7, BC4, BC5, DXT5Crunched
PC_ONLY_DXT_FORMATS = DXT_RGB_ONLY_FORMATS | DXT_ALPHA_FORMATS
UNCOMP_RGB_ONLY_FORMATS = {3, 7}  # RGB24, RGB565
UNCOMP_ALPHA_FORMATS = {4, 5, 14}  # RGBA32, ARGB32, BGRA32
CONVERTIBLE_FORMATS = PC_ONLY_DXT_FORMATS | UNCOMP_RGB_ONLY_FORMATS | UNCOMP_ALPHA_FORMATS
UI_SKIP_TOKENS = (
    "spriteatlas", "font", "sdf", "cursor", "gradient", "lut",
    "bonus_star", "precision-outline", "falloff", "reticle", "perfect",
    "star_glow", "starburst", "shadow", "particle", "circle_", "target_",
    "cone", "icon", "badge", "keepsake", "charm", "portrait",
    "ui_", "gui_", "hud_", "button", "panel",
)


def round_up_4(val):
    return max(4, ((val + 3) // 4) * 4)


def patch_serialized_target(f):
    changed = False
    if hasattr(f, "_m_target_platform"):
        f._m_target_platform = int(BuildTarget.Android)
        changed = True
    if hasattr(f, "target_platform"):
        try:
            f.target_platform = BuildTarget.Android
            changed = True
        except Exception:
            pass
    if changed and hasattr(f, "mark_changed"):
        f.mark_changed()


def collect_ui_texture_ids(env):
    ui_tex_ids = set()
    for obj in env.objects:
        if obj.type.name not in ("Sprite", "SpriteAtlas"):
            continue
        try:
            d = obj.read()
            if hasattr(d, "m_RD") and hasattr(d.m_RD, "texture"):
                pid = getattr(d.m_RD.texture, "path_id", 0)
                if pid:
                    ui_tex_ids.add(pid)
            if hasattr(d, "m_RenderDataMap"):
                for _, rd in d.m_RenderDataMap:
                    pid = getattr(getattr(rd, "texture", None), "path_id", 0)
                    if pid:
                        ui_tex_ids.add(pid)
        except Exception:
            pass
    return ui_tex_ids


def is_opaque_image(img, fmt_val):
    if fmt_val in DXT_RGB_ONLY_FORMATS or fmt_val in UNCOMP_RGB_ONLY_FORMATS:
        return True
    if img.mode != "RGBA":
        return True
    try:
        alpha_min = img.getextrema()[3][0]
        return alpha_min >= 254
    except Exception:
        return False


def write_etc2_with_full_mipmaps(d, img, target_fmt, want_mipmaps):
    w, h = img.size
    is_pow2 = (w > 0 and (w & (w - 1)) == 0) and (h > 0 and (h & (h - 1)) == 0)
    use_mips = bool(want_mipmaps and is_pow2 and min(w, h) >= 256)

    if not use_mips:
        d.set_image(img, target_format=target_fmt, mipmap_count=1)
        ts = getattr(d, "m_TextureSettings", None)
        if ts is not None and getattr(ts, "m_FilterMode", 1) == 2:
            ts.m_FilterMode = 1
        return False

    platform = d.object_reader.platform if d.object_reader is not None else 0
    platform_blob = getattr(d, "m_PlatformBlob", None)
    full_mips = int(math.log2(max(w, h))) + 1
    chunks = []
    mw, mh = w, h
    out_fmt = target_fmt
    for m in range(full_mips):
        cur = img if m == 0 else img.resize((mw, mh), Image.Resampling.LANCZOS)
        enc, out_fmt = Texture2DConverter.image_to_texture2d(cur, target_fmt, platform, platform_blob)
        chunks.append(enc)
        if mw == 1 and mh == 1:
            break
        mw = max(1, mw // 2)
        mh = max(1, mh // 2)

    blob = b"".join(chunks)
    d.m_Width = w
    d.m_Height = h
    d.m_TextureFormat = out_fmt
    if getattr(d, "m_MipMap", None) is not None:
        d.m_MipMap = True
    if getattr(d, "m_MipCount", None) is not None:
        d.m_MipCount = len(chunks)
    d.image_data = blob
    d.m_CompleteImageSize = len(blob)
    if getattr(d, "m_StreamData", None) is not None:
        d.m_StreamData.path = ""
        d.m_StreamData.offset = 0
        d.m_StreamData.size = 0
    return True


def convert_texture(obj, ui_tex_ids, max_dim, bundle_name=""):
    d = obj.read()
    fmt_val = int(d.m_TextureFormat)
    if fmt_val == 1 or fmt_val not in CONVERTIBLE_FORMATS:
        return False, False, False

    is_pc_dxt = fmt_val in PC_ONLY_DXT_FORMATS
    name = getattr(d, "m_Name", "") or ""
    low_name = name.lower()
    low_b = (bundle_name or "").lower()
    is_readable = bool(getattr(d, "m_IsReadable", False))
    w0 = getattr(d, "m_Width", 0) or 0
    h0 = getattr(d, "m_Height", 0) or 0

    if not is_pc_dxt:
        if "sdf" in low_name or "tmprospriteatlas" in low_name:
            return False, False, False
        if is_readable or max(w0, h0) <= 32:
            return False, False, False

    was_uncomp = fmt_val in (UNCOMP_RGB_ONLY_FORMATS | UNCOMP_ALPHA_FORMATS)
    is_ui_or_atlas = (
        (obj.path_id in ui_tex_ids)
        or low_name.startswith("sactx-")
        or low_b.startswith("gui")
        or any(tok in low_name for tok in UI_SKIP_TOKENS)
    )

    try:
        img = d.image
        if img is None or img.size[0] == 0 or img.size[1] == 0:
            return False, False, False

        w, h = img.size
        opaque = is_opaque_image(img, fmt_val)
        etc_fmt = TextureFormat.ETC2_RGB if opaque else TextureFormat.ETC2_RGBA8

        if is_ui_or_atlas:
            # NEVER resize UI / Sprite / SpriteAtlas textures (pixel UVs would break!)
            if (w % 4 == 0) and (h % 4 == 0):
                target_fmt = etc_fmt
            elif is_pc_dxt:
                target_fmt = TextureFormat.RGBA32
            else:
                return False, False, False
            want_mips = False
        else:
            if max(w, h) > max_dim:
                scale = float(max_dim) / float(max(w, h))
                nw = round_up_4(int(w * scale))
                nh = round_up_4(int(h * scale))
                img = img.resize((nw, nh), Image.LANCZOS)
            else:
                nw = round_up_4(w)
                nh = round_up_4(h)
                if (nw, nh) != (w, h):
                    img = img.resize((nw, nh), Image.LANCZOS)

            target_fmt = etc_fmt
            want_mips = (
                (not is_readable)
                and min(nw, nh) >= 256
                and ((nw & (nw - 1)) == 0)
                and ((nh & (nh - 1)) == 0)
            )

        used_mips = False
        try:
            used_mips = write_etc2_with_full_mipmaps(d, img, target_fmt, want_mips)
        except Exception:
            try:
                used_mips = write_etc2_with_full_mipmaps(d, img, target_fmt, False)
            except Exception:
                used_mips = write_etc2_with_full_mipmaps(d, img, TextureFormat.RGBA32, False)
        d.save()
        return True, used_mips, was_uncomp
    except Exception as e:
        print(f"  [WARN] Texture failed ({name}): {e}", flush=True)
        return False, False, False


def strip_orphan_ress(env):
    if not hasattr(env.file, "files") or not env.file.files:
        return 0
    referenced = set()
    for obj in env.objects:
        try:
            if obj.type.name not in ("Texture2D", "Mesh", "AudioClip"):
                continue
            d = obj.read()
            sd = getattr(d, "m_StreamData", None)
            if sd and getattr(sd, "size", 0) > 0:
                sp = getattr(sd, "path", "") or ""
                if sp:
                    referenced.add(os.path.basename(sp))
            res = getattr(d, "m_Resource", None)
            if res and getattr(res, "m_Size", 0) > 0:
                rp = getattr(res, "m_Source", "") or ""
                if rp:
                    referenced.add(os.path.basename(rp))
        except Exception:
            pass

    removed_bytes = 0
    for k in list(env.file.files.keys()):
        if k.endswith(".resS") and os.path.basename(k) not in referenced:
            fobj = env.file.files[k]
            removed_bytes += len(fobj.bytes) if hasattr(fobj, "bytes") else 0
            del env.file.files[k]
    return removed_bytes


def optimize_audio_clip(obj, bundle_name):
    d = obj.read()
    lt = getattr(d, "m_LoadType", 0)
    if lt != 0:
        return False
    length = getattr(d, "m_Length", 0.0) or 0.0
    low_b = bundle_name.lower()
    if length >= 0.75 or low_b.startswith("vo_") or low_b.startswith("music_"):
        d.m_LoadType = 1  # CompressedInMemory
        if hasattr(d, "m_PreloadAudioData"):
            d.m_PreloadAudioData = True
        if hasattr(d, "m_LoadInBackground"):
            d.m_LoadInBackground = False
        d.save()
        return True
    return False


def convert_single_bundle(args_tuple):
    fn, src_path, dst_path, max_dim = args_tuple
    try:
        env = UnityPy.load(src_path)
        for f in env.files.values():
            patch_serialized_target(f)
        if hasattr(env.file, "files"):
            for f in env.file.files.values():
                patch_serialized_target(f)

        ui_tex_ids = collect_ui_texture_ids(env)
        tex_conv = 0
        tex_mips = 0
        tex_uncomp = 0
        aud_opt = 0

        for obj in env.objects:
            t = obj.type.name
            if t == "Texture2D":
                ok, had_mips, was_uncomp = convert_texture(obj, ui_tex_ids, max_dim, fn)
                if ok:
                    tex_conv += 1
                    if had_mips:
                        tex_mips += 1
                    if was_uncomp:
                        tex_uncomp += 1
            elif t == "AudioClip":
                if optimize_audio_clip(obj, fn):
                    aud_opt += 1

        strip_orphan_ress(env)
        data = env.file.save(packer="lz4")
        with open(dst_path, "wb") as out_f:
            out_f.write(data)
        return fn, True, tex_conv, tex_mips, tex_uncomp, aud_opt, ""
    except Exception as e:
        shutil.copy2(src_path, dst_path)
        return fn, False, 0, 0, 0, 0, str(e)


def resolve_default_src():
    if os.path.isdir(STEAM_DEFAULT_DIR):
        return STEAM_DEFAULT_DIR
    return BACKUP_DEFAULT_DIR


def build_zip(dst_dir, bundles, zip_path):
    zip_dir = os.path.dirname(os.path.abspath(zip_path))
    if zip_dir:
        os.makedirs(zip_dir, exist_ok=True)
    tmp_zip = zip_path + ".tmp"
    with zipfile.ZipFile(tmp_zip, "w", compression=zipfile.ZIP_STORED) as zf:
        for fn in bundles:
            p = os.path.join(dst_dir, fn)
            if os.path.isfile(p):
                zf.write(p, arcname=fn)
    os.replace(tmp_zip, zip_path)


def main():
    parser = argparse.ArgumentParser(
        description="Convert Steven Universe: Unleash the Light PC AssetBundles to optimized Android ETC2 bundles."
    )
    parser.add_argument("--src", default=resolve_default_src(), help="Source PC AssetBundles directory")
    parser.add_argument("--dst", default=DST_DEFAULT_DIR, help="Output Android AssetBundles directory")
    parser.add_argument("--zip", default="", help="Optional output ZIP path (stored uncompressed for fast Android extract)")
    parser.add_argument("--max-dim", type=int, default=2048, help="Maximum texture dimension (default: 2048)")
    parser.add_argument("--workers", type=int, default=min(8, max(2, (os.cpu_count() or 4))), help="Parallel worker count")
    args = parser.parse_args()

    if not os.path.isdir(args.src):
        print(f"ERROR: Source directory not found: {args.src}")
        sys.exit(1)

    os.makedirs(args.dst, exist_ok=True)
    files = sorted(os.listdir(args.src))
    bundles = [
        fn for fn in files
        if os.path.isfile(os.path.join(args.src, fn))
        and not fn.endswith((".manifest", ".meta", ".txt", ".json"))
    ]

    print(f"Source: {args.src}")
    print(f"Output: {args.dst}")
    print(f"Found {len(bundles)} bundles | max_dim={args.max_dim} | workers={args.workers}", flush=True)

    t0 = time.time()
    tasks = [
        (fn, os.path.join(args.src, fn), os.path.join(args.dst, fn), args.max_dim)
        for fn in bundles
    ]

    total_tex = 0
    total_mips = 0
    total_uncomp = 0
    total_aud = 0
    errors = 0

    with concurrent.futures.ProcessPoolExecutor(max_workers=args.workers) as pool:
        for idx, res in enumerate(pool.map(convert_single_bundle, tasks), 1):
            fn, ok, tc, tm, tu, ao, err = res
            total_tex += tc
            total_mips += tm
            total_uncomp += tu
            total_aud += ao
            if not ok:
                errors += 1
                print(f"[{idx}/{len(bundles)}] ERROR {fn}: {err}", flush=True)
            elif idx % 15 == 0 or idx == len(bundles) or tc > 0 or ao > 0:
                print(f"[{idx}/{len(bundles)}] {fn}: tex={tc} (mips={tm}, wasUncomp={tu}), audCompMem={ao}", flush=True)

    if args.zip:
        print(f"Packaging {len(bundles)} bundles into {args.zip} ...", flush=True)
        build_zip(args.dst, bundles, args.zip)

    dt = time.time() - t0
    print(
        f"\nDone in {dt:.1f}s! {len(bundles) - errors}/{len(bundles)} bundles converted. "
        f"Textures={total_tex} (withMipmaps={total_mips}, fromUncompressed={total_uncomp}), "
        f"AudioClipsToCompressedInMemory={total_aud}."
    )
    if errors > 0:
        sys.exit(2)


if __name__ == "__main__":
    main()
