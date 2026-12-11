#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
村口大战外星人 微信启动封面与导出后补丁（严格对齐工作室 loading-screen-standard v2.0）：
1. 直接委托工作室统一合成器 compose_loading_cover.py（按项目根目录 loading-cover.json 复用官方 T/CADPA 徽章、
   墨金雕塑槽框、无缝底部暗场、菱纹饰线、48 字健康忠告与著作权人声明，同步输出 Unity 纯净底图与带版本号微信封面，
   并像素级修补 wechat-minigame/minigame/game.js loadingPageConfig）；
2. 剔除 data-package 分包声明（首包走 CDN）；
3. 修补 WeChatWASM 导出后的 unity-sdk/utils.js 与 sdk.js 桥接缺陷（AuthSetting / getGameClubData / errno）。
"""

import json
import os
import shutil
import subprocess
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
CONFIG = ROOT / "loading-cover.json"


def find_composer() -> Path:
    candidates = []
    for env_key in ("DEV_SKILL_ROOT", "GAME_SKILLS_ROOT"):
        v = os.environ.get(env_key)
        if v:
            candidates.append(Path(v) / "skills/10-dev/02-engine/minigame-ui-ux/scripts/compose_loading_cover.py")
    candidates.extend([
        Path.home() / ".gemini/config/plugins/game-skills/skills/minigame-ui-ux/scripts/compose_loading_cover.py",
        Path.home() / ".cursor/skills/minigame-ui-ux/scripts/compose_loading_cover.py",
        ROOT.parent / "game-skills/skills/10-dev/02-engine/minigame-ui-ux/scripts/compose_loading_cover.py",
        Path.home() / "dk_proj/game-skills/skills/10-dev/02-engine/minigame-ui-ux/scripts/compose_loading_cover.py",
    ])
    for c in candidates:
        if c.exists():
            return c.resolve()
    raise SystemExit("未找到工作室统一合成脚本 compose_loading_cover.py，请检查 game-skills 挂载路径")


def run_studio_composer(skip_game_js: bool = False) -> None:
    if not CONFIG.exists():
        raise SystemExit(f"缺少工作室标准配置文件: {CONFIG}")
    composer = find_composer()
    py = "/usr/bin/python3" if Path("/usr/bin/python3").exists() else sys.executable
    cmd = [py, str(composer), "--config", str(CONFIG), "--base-dir", str(ROOT)]
    if skip_game_js:
        cmd.append("--skip-game-js")
    r = subprocess.run(cmd, cwd=str(ROOT), check=False)
    if r.returncode != 0:
        raise SystemExit(f"compose_loading_cover.py 执行失败 (exit {r.returncode})")


def drop_data_subpackage() -> None:
    """首包改走 CDN 后，代码包里不能再留 data-package，否则空目录声明也会让微信去数那 26MB。"""
    game_json = ROOT / "wechat-minigame/minigame/game.json"
    if not game_json.exists():
        return
    data = json.loads(game_json.read_text(encoding="utf-8"))
    data["subpackages"] = [x for x in data.get("subpackages") or [] if x.get("name") != "data-package"]
    preload = data.get("parallelPreloadSubpackages")
    if isinstance(preload, list):
        data["parallelPreloadSubpackages"] = [x for x in preload if x.get("name") != "data-package"]
    game_json.write_text(json.dumps(data, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    pack = ROOT / "wechat-minigame/minigame/data-package"
    if pack.exists():
        shutil.rmtree(pack)
    print("已从代码包去掉 data-package，首包只留在 webgl 目录等上传 CDN")


def patch_unity_sdk() -> None:
    """
    修补 WeChatWASM 导出后的三个高频桥接缺陷：
    1) unity-sdk/utils.js：ResType.AuthSetting 透传原对象保留 scope.gameClubData / scope.userInfo；
    2) unity-sdk/sdk.js：getGameClubData 剥离空的 subKey；
    3) unity-sdk/sdk.js：WX_OneWayFunction fail 回调把 errno / errCode 拼入 errMsg。
    """
    sdk_dir = ROOT / "wechat-minigame/minigame/unity-sdk"
    utils_js = sdk_dir / "utils.js"
    sdk_js = sdk_dir / "sdk.js"

    if utils_js.exists():
        src = utils_js.read_text(encoding="utf-8")
        marker = "if (type === 'AuthSetting') {"
        if marker not in src:
            anchor = "    const conf = ResType[type];"
            if anchor in src:
                patch = (
                    "    if (type === 'AuthSetting') {\n"
                    "        return data;\n"
                    "    }\n"
                    + anchor
                )
                utils_js.write_text(src.replace(anchor, patch, 1), encoding="utf-8")
                print("已修补 unity-sdk/utils.js：保留 WX.GetSetting/OpenSetting 的 AuthSetting 权限键")

    if sdk_js.exists():
        src = sdk_js.read_text(encoding="utf-8")
        changed = False

        club_marker = "lowerFunctionName === 'getGameClubData'"
        if club_marker not in src:
            anchor = "        // specialJS"
            if anchor in src:
                club_patch = (
                    anchor
                    + "\n        if (lowerFunctionName === 'getGameClubData' && Array.isArray(config.dataTypeList)) {\n"
                    "            config.dataTypeList = config.dataTypeList.map((item) => {\n"
                    "                if (item && (item.subKey === null || item.subKey === '')) {\n"
                    "                    return { type: item.type };\n"
                    "                }\n"
                    "                return item;\n"
                    "            });\n"
                    "        }"
                )
                src = src.replace(anchor, club_patch, 1)
                changed = True

        err_marker = "res.errno !== undefined ? res.errno : res.errCode"
        if err_marker not in src:
            fail_anchor = "            fail(res) {\n                formatResponse(failType, res);"
            if fail_anchor in src:
                fail_patch = (
                    "            fail(res) {\n"
                    "                if (res && typeof res === 'object') {\n"
                    "                    const errCode = res.errno !== undefined ? res.errno : res.errCode;\n"
                    "                    if (errCode !== undefined && typeof res.errMsg === 'string' && !res.errMsg.includes('errno')) {\n"
                    "                        res.errMsg = `${res.errMsg} (errno:${errCode})`;\n"
                    "                    }\n"
                    "                }\n"
                    "                formatResponse(failType, res);"
                )
                src = src.replace(fail_anchor, fail_patch, 1)
                changed = True

        if changed:
            sdk_js.write_text(src, encoding="utf-8")
            print("已修补 unity-sdk/sdk.js：兼容微信游戏圈 getGameClubData 协议与 errno 透传")


def sync_share_card() -> None:
    """将 5:4 随包高转化分享图同步进 wechat-minigame/minigame/images/share.jpg（满足微信社交素材门禁 V6_WX_SOCIAL_ART）。"""
    src = ROOT / "Assets/StreamingAssets/share/share_brag.jpg"
    dst = ROOT / "wechat-minigame/minigame/images/share.jpg"
    if not src.exists():
        print("警告：未找到 5:4 分享原图 Assets/StreamingAssets/share/share_brag.jpg")
        return
    dst.parent.mkdir(parents=True, exist_ok=True)
    shutil.copy2(src, dst)
    print(f"已注入 5:4 随包分享图 -> {dst} ({dst.stat().st_size / 1024:.0f}KB)")


def main() -> None:
    prepare_only = "--prepare-only" in sys.argv
    run_studio_composer(skip_game_js=prepare_only)
    if not prepare_only:
        sync_share_card()
        drop_data_subpackage()
        patch_unity_sdk()


if __name__ == "__main__":
    main()
