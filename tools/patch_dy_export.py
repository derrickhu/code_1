#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
村口大战外星人 Unity 抖音小游戏导出后自动补丁脚本（精准定位 douyin-minigame/tt-minigame/）：
  1. 规范写入 project.config.json（固定 AppID tt5b402dfdc53db6ff07、项目名 村口大战外星人、忽略 webgl.symbols.json）；
  2. 规范写入 game.json（竖屏 portrait、隐藏状态栏、开启官方 usePrivacyCheck: true 隐私合规门，并强制保留 0KB 空 data-package 分包占位）；
  3. 清理 unity-namespace.js 中团结残留的局域网调试 bootConfig（防 player-connection-ip 泄漏）；
  4. 修补 game.js：
       - 严格遵循字节 UnityPlugin 4.46.0 契约：保留 loadDataPackageFromSubpackage: true 与 0KB 空 data-package/game.js
         （真机必先 loadSubpackage('data-package')，检出无本地 .bin.br 后自动回退 DATA_CDN）；
       - 统一 DATA_CDN 指向全渠道共享 CDN 根路径且带尾斜杠（cunkou/）；
       - 替换启动背景为 1080×1920 统一封面 images/background.jpg（隐藏默认 unity_logo、启用 scaleMode.noBorder）；
       - 注入 tt.showModal 性能耗时诊断白框屏蔽守卫（兼容 iOS JSC 只读属性 defineProperty 兜底）；
       - 挂载 GameGlobal.hideLoadingPage 桥接方法供 Unity 首帧落屏揭幕；
  5. 同步 612×489 抖音 5:4 分享封面 share_dy_612x489.jpg。

用法：
  /usr/bin/python3 tools/patch_dy_export.py [<project_root>]
"""
from __future__ import annotations

import json
import os
import re
import shutil
import subprocess
import sys
from pathlib import Path

DOUYIN_APP_ID = "tt5b402dfdc53db6ff07"
PROJECT_NAME = "村口大战外星人"
LIB_VERSION = "3.19.0"
SHARED_CDN_URL = "https://726f-rosa-env-d7grf78r5dbd37323-1414200063.tcb.qcloud.la/cunkou/"


def resolve_studio_compositor(project_root: Path) -> Path | None:
    candidates = [
        Path.home() / ".gemini/config/plugins/game-skills/skills/minigame-ui-ux/scripts/compose_loading_cover.py",
        Path.home() / ".cursor/skills/minigame-ui-ux/scripts/compose_loading_cover.py",
        project_root.parent / "game-skills/skills/10-dev/02-engine/minigame-ui-ux/scripts/compose_loading_cover.py",
        Path.home() / "dk_proj/game-skills/skills/10-dev/02-engine/minigame-ui-ux/scripts/compose_loading_cover.py",
    ]
    for env_key in ("DEV_SKILL_ROOT", "GAME_SKILLS_ROOT"):
        env_root = os.environ.get(env_key)
        if env_root:
            candidates.insert(0, Path(env_root) / "skills/10-dev/02-engine/minigame-ui-ux/scripts/compose_loading_cover.py")
    for p in candidates:
        if p.exists():
            return p.resolve()
    return None


def resolve_dy_minigame_dir(project_root: Path) -> Path:
    base = project_root / "douyin-minigame"
    for sub in ("tt-minigame", "minigame"):
        if (base / sub / "game.js").exists():
            return base / sub
    return base


def patch_project_config(out_dir: Path) -> None:
    cfg_path = out_dir / "project.config.json"
    cfg: dict = {}
    if cfg_path.exists():
        try:
            cfg = json.loads(cfg_path.read_text(encoding="utf-8"))
        except Exception:
            cfg = {}
    setting = cfg.get("setting") if isinstance(cfg.get("setting"), dict) else {}
    setting.setdefault("urlCheck", False)
    setting.setdefault("es6", False)
    setting.setdefault("postcss", False)
    setting.setdefault("minified", False)
    setting.setdefault("newFeature", True)
    cfg["setting"] = setting
    cfg["appid"] = DOUYIN_APP_ID
    cfg["projectname"] = PROJECT_NAME
    cfg["libVersion"] = cfg.get("libVersion") or LIB_VERSION

    pack_opts = cfg.get("packOptions") if isinstance(cfg.get("packOptions"), dict) else {}
    ignores = pack_opts.get("ignore") if isinstance(pack_opts.get("ignore"), list) else []
    needed_ignores = [
        {"type": "folder", "value": "native"},
        {"type": "folder", "value": "__MACOSX"},
        {"type": "file", "value": "webgl.symbols.json"},
    ]
    for item in needed_ignores:
        if not any(isinstance(x, dict) and x.get("value") == item["value"] for x in ignores):
            ignores.append(item)
    pack_opts["ignore"] = ignores
    cfg["packOptions"] = pack_opts

    cfg_path.write_text(json.dumps(cfg, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    print(f"已规范写入 {out_dir.name}/{cfg_path.name} (appid={DOUYIN_APP_ID}, 已忽略 webgl.symbols.json)")


def patch_game_json(out_dir: Path) -> None:
    gj_path = out_dir / "game.json"
    data: dict = {}
    if gj_path.exists():
        try:
            data = json.loads(gj_path.read_text(encoding="utf-8"))
        except Exception:
            data = {}
    data["deviceOrientation"] = "portrait"
    data["showStatusBar"] = False
    data["usePrivacyCheck"] = True
    net = data.get("networkTimeout") if isinstance(data.get("networkTimeout"), dict) else {}
    net.setdefault("request", 10000)
    net.setdefault("connectSocket", 10000)
    net.setdefault("uploadFile", 10000)
    net.setdefault("downloadFile", 10000)
    data["networkTimeout"] = net

    # 字节 UnityPlugin 4.46.0 硬契约：game.json 必须声明 data-package -> data-package/ 且目录内保留 0 字节 game.js
    subpackages = data.get("subpackages") if isinstance(data.get("subpackages"), list) else []
    if not any(isinstance(x, dict) and x.get("name") == "wasmcode" for x in subpackages):
        subpackages.append({"name": "wasmcode", "root": "wasmcode/"})
    if not any(isinstance(x, dict) and x.get("name") == "data-package" for x in subpackages):
        subpackages.append({"name": "data-package", "root": "data-package/"})
    data["subpackages"] = subpackages
    gj_path.write_text(json.dumps(data, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")

    pack = out_dir / "data-package"
    pack.mkdir(parents=True, exist_ok=True)
    for f in pack.iterdir():
        if f.is_file() and f.name != "game.js":
            f.unlink()
    stub_js = pack / "game.js"
    if not stub_js.exists():
        stub_js.write_text("", encoding="utf-8")
    print(f"已规范写入 {out_dir.name}/{gj_path.name} (portrait + usePrivacyCheck=true + 0KB data-package CDN 回退)")


def sync_loading_cover_and_share(project_root: Path, out_dir: Path) -> None:
    config_path = project_root / "loading-cover.json"
    compositor = resolve_studio_compositor(project_root)
    if config_path.exists() and compositor is not None:
        py = "/usr/bin/python3" if Path("/usr/bin/python3").exists() else sys.executable
        proc = subprocess.run(
            [py, str(compositor), "--config", str(config_path), "--base-dir", str(project_root), "--skip-game-js"],
            check=False,
            capture_output=True,
            text=True,
        )
        if proc.stdout:
            print(proc.stdout.strip())
        if proc.returncode != 0:
            raise RuntimeError(f"统一 Loading 封面合成失败 (exit {proc.returncode}): {proc.stderr}")

    # 优先使用带版本号印刻的封面（若尚未生成则使用 Unity 纯净封面）
    cover_candidates = [
        project_root / "wechat-minigame/minigame/images/background.jpg",
        project_root / "Assets/Resources/Art/loading.jpg",
    ]
    cover_src = next((p for p in cover_candidates if p.exists()), None)
    if cover_src is not None:
        dst = out_dir / "images" / "background.jpg"
        dst.parent.mkdir(parents=True, exist_ok=True)
        shutil.copy2(cover_src, dst)
        for obsolete in ("background.png", "unity_logo.png"):
            p = out_dir / "images" / obsolete
            if p.exists():
                p.unlink()
        print(f"已同步抖音统一启动封面 ({cover_src.name}) -> {dst.relative_to(project_root)}")

    share_candidates = [
        project_root / "Assets/StreamingAssets/share/share_dy_612x489.jpg",
        project_root / "store/share_dy_612x489.jpg",
        project_root / "Assets/StreamingAssets/share/share_brag.jpg",
    ]
    share_src = next((p for p in share_candidates if p.exists()), None)
    if share_src is not None:
        dst_share = out_dir / "images" / "share" / "share_dy_612x489.jpg"
        dst_share.parent.mkdir(parents=True, exist_ok=True)
        shutil.copy2(share_src, dst_share)
        print(f"已同步抖音分享封面 -> {dst_share.relative_to(project_root)}")


def patch_unity_namespace(out_dir: Path) -> None:
    ns_path = out_dir / "unity-namespace.js"
    if not ns_path.exists():
        return
    src = ns_path.read_text(encoding="utf-8")
    patched = re.sub(r"bootConfig:\s*'[^']*'", "bootConfig: ''", src)
    patched = re.sub(r'bootConfig:\s*"[^"]*"', 'bootConfig: ""', patched)
    if patched != src:
        ns_path.write_text(patched, encoding="utf-8")
        print(f"已清理 {out_dir.name}/unity-namespace.js 调试 bootConfig")


def patch_game_js(out_dir: Path) -> None:
    game_js = out_dir / "game.js"
    if not game_js.exists():
        raise FileNotFoundError(f"缺少 {game_js}")
    src = game_js.read_text(encoding="utf-8")

    src = re.sub(r"loadDataPackageFromSubpackage:\s*false", "loadDataPackageFromSubpackage: true", src)
    src = re.sub(r'DATA_CDN:\s*"[^"]*"', f'DATA_CDN: "{SHARED_CDN_URL}"', src)

    src = re.sub(r"scaleMode:\s*scaleMode\.default", "scaleMode: scaleMode.noBorder", src)
    src = re.sub(r"designWidth:\s*\d+", "designWidth: 720", src)
    src = re.sub(r"designHeight:\s*\d+", "designHeight: 1280", src)
    src = re.sub(r"visible:\s*true,\s*\n(\s*style:\s*\{\s*\n\s*width:\s*106)", r"visible: false,\n\1", src)
    src = src.replace("backgroundImage: 'images/background.png'", "backgroundImage: 'images/background.jpg'")
    src = src.replace("backgroundColor: '#ffffff'", "backgroundColor: '#E6B54A'")
    src = src.replace("color: '#ffffff'", "color: '#EBDDBE'")
    src = re.sub(
        r"(textConfig:\s*\{[\s\S]*?style:\s*\{[\s\S]*?bottom:\s*)\d+(,\s*\n\s*height:\s*)\d+(,\s*\n\s*width:\s*)\d+(,[\s\S]*?fontSize:\s*)\d+",
        r"\g<1>271\g<2>22\g<3>400\g<4>15",
        src,
        count=1,
    )
    src = re.sub(
        r"(barConfig:\s*\{[\s\S]*?style:\s*\{[\s\S]*?width:\s*)\d+(,\s*\n\s*height:\s*)\d+(,[\s\S]*?bottom:\s*)\d+",
        r"\g<1>400\g<2>12\g<3>246",
        src,
        count=1,
    )

    perf_guard = (
        "(function(){try{"
        "var _wrapTarget=function(sdk){if(!sdk||typeof sdk.showModal!=='function'||sdk.__cunkouPerfModalGuard)return;"
        "var _orig=sdk.showModal.bind(sdk);"
        "var _guarded=function(opts){"
        "var txt=String((opts&&opts.title)||'')+'\\n'+String((opts&&opts.content)||'');"
        "if(txt.indexOf('wasm编译耗时')>=0&&(txt.indexOf('callMain耗时')>=0||txt.indexOf('总加载耗时')>=0)){"
        "try{console.info('[UnityPlugin:perf]',txt.replace(/\\s+/g,' '));}catch(_){}"
        "if(opts&&typeof opts.success==='function'){try{opts.success({confirm:true,cancel:false});}catch(_){}}"
        "if(opts&&typeof opts.complete==='function'){try{opts.complete({confirm:true,cancel:false});}catch(_){}}"
        "return;}"
        "return _orig(opts);};"
        "try{sdk.showModal=_guarded;}catch(_){}"
        "if(sdk.showModal!==_guarded){try{Object.defineProperty(sdk,'showModal',{value:_guarded,configurable:true,writable:true});}catch(_){}}"
        "try{sdk.__cunkouPerfModalGuard=true;}catch(_){}};"
        "if(typeof tt!=='undefined')_wrapTarget(tt);"
        "if(typeof GameGlobal!=='undefined'&&GameGlobal&&GameGlobal.tt)_wrapTarget(GameGlobal.tt);"
        "}catch(_){}})();\n"
    )
    if "__cunkouPerfModalGuard" not in src and "function main()" in src:
        src = src.replace("function main()", perf_guard + "function main()", 1)

    if "GameGlobal.hideLoadingPage" not in src and "globalThis.gameManager = gameManager;" in src:
        src = src.replace(
            "globalThis.gameManager = gameManager;",
            "globalThis.gameManager = gameManager;\n  GameGlobal.hideLoadingPage = function () { try { if (gameManager && gameManager.hideLoadingPage) gameManager.hideLoadingPage(); } catch (_) {} };",
            1,
        )

    game_js.write_text(src, encoding="utf-8")
    print(f"已修补 {out_dir.name}/game.js (loadDataPackageFromSubpackage=true + 0KB data-package 回退 + 屏蔽插件耗时白框, DATA_CDN={SHARED_CDN_URL})")


def main() -> int:
    project_root = Path(sys.argv[1]).resolve() if len(sys.argv) > 1 else Path(__file__).resolve().parents[1]
    out_dir = resolve_dy_minigame_dir(project_root)
    out_dir.mkdir(parents=True, exist_ok=True)
    patch_project_config(out_dir)
    patch_game_json(out_dir)
    patch_unity_namespace(out_dir)
    sync_loading_cover_and_share(project_root, out_dir)
    patch_game_js(out_dir)
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
