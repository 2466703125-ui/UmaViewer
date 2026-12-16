"""Package a Windows build without local profiles, game files or private build paths."""
import argparse
import re
from pathlib import Path
from zipfile import ZipFile, ZIP_DEFLATED

root = Path(__file__).resolve().parents[1]
parts = ("UmaViewer.exe", "UnityPlayer.dll", "UnityCrashHandler64.exe",
         "MonoBleedingEdge", "UmaViewer_Data")


def distribution_bytes(path):
    data = path.read_bytes()
    if path.suffix == ".dll" and path.parent.name == "Managed":
        # Preserve the CodeView GUID, age and record length. Only ship the PDB basename.
        def portable(match):
            field = match[2]
            name = re.split(rb"[\\/]", field)[-1]
            return match[1] + name.ljust(len(field), b"\0")
        data = re.sub(rb"(RSDS.{20})([A-Za-z]:[\\/][^\x00]+?\.pdb)(?=\x00)", portable, data, flags=re.S)
    for mark in ("C:" + chr(92) + "Users" + chr(92), "C:/Users/"):
        if any(mark.encode(enc) in data for enc in ("utf8", "utf-16le")):
            raise ValueError(f"Check for private paths in {path.name}")
    return data


def package(player, output):
    with ZipFile(output, "x", compression=ZIP_DEFLATED, compresslevel=5) as archive:
        for part in parts:
            src = player / part
            for path in sorted(src.rglob("*")) if src.is_dir() else [src]:
                if path.is_dir() or path.name == "teio-export-assembly-provenance.json":
                    continue
                if path.name in ("Config.json", "ResourceProfiles.json", "master.mdb", "meta") or "dat" in path.parts:
                    raise ValueError(f"Unexpected user data: {path.name}")
                archive.writestr(path.relative_to(player).as_posix(), distribution_bytes(path))
        for path in (root / "Assets").rglob("*"):
            if path.is_file() and (path.name == "LICENSE" or path.name.endswith(("OFL.txt", "LICENSE.txt"))):
                archive.write(path, "Notices/" + path.relative_to(root / "Assets").as_posix())
        intro = (root / "README.zh-CN.md").read_text(encoding="utf8").split("## 界面与验证")[0]
        intro = intro[intro.index("2. 首次打开"):].strip()
        intro = intro.replace("[ResourceProfiles.json](ResourceProfiles.example.json)", "ResourceProfiles.json")
        archive.writestr("使用说明.txt", ("UmaViewer JP / TW  Windows x64\n\n"
            "1. 把整个压缩包解压到有写入权限的文件夹，再运行 UmaViewer.exe。\n" + intro +
            "\n\n字体授权文件位于 Notices 目录。").encode("utf-8-sig"))
    with ZipFile(output) as archive:
        if archive.testzip() is not None:
            raise ValueError("Archive integrity check failed")
        print(output.name, len(archive.namelist()), "files", output.stat().st_size, "bytes")


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("player", type=Path)
    parser.add_argument("output", type=Path)
    args = parser.parse_args()
    package(args.player, args.output)
