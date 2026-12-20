# Lily CN macOS DMG 安装器（T9）

把已验证的 BepInEx 6.0.0-be.793 和 Lily CN Mac 插件、译文、字体封装成：挂载 DMG → 双击“安装 Lily CN 中文补丁” → 安装 / 状态 / 卸载 / 回滚。补丁文件放在 Steam 游戏目录（与 `lily's world XD.app` 同级），由 Steam 启动选项 `"<游戏目录>/run_bepinex.sh" %command%` 加载（Mac 版 Steam 必须写完整路径，安装器会生成并复制这一行）；不改动 `.app` 及其签名。结果与限制见 [T9_dmg_packaging.md](T9_dmg_packaging.md)。

## 目录

```
InstallerApp/Info.plist        bundle id local.lilysworld.cn.installer，版本 0.3.0 (131)
InstallerApp/Sources/
  Core.swift                   定位游戏、版本守卫、安装/日志回滚、卸载、回滚、状态
  VDF.swift                    Steam KeyValues 读写（libraryfolders、appmanifest、localconfig 启动选项）
  UI.swift                     AppKit 中文界面；测试模式下逐页渲染 PNG
  CLI.swift                    --cli status|install|uninstall|rollback|recover|set-launch-options|clear-launch-options|verify-payload|postcheck
  main.swift
inputs/                        Windows 交叉编译的 LilyCN.dll、Mac zh-CN.json、三套字体、Font-Licenses.txt、Mac.cs、inputs.sha256
resources/                     README-安装.txt、Sources.txt、Icon.swift、licenses/
scripts/build_payload.sh       校验 BepInEx（tools/fetch_bepinex.sh）与 inputs，生成 build/payload/{Runtime.zip,manifest.json}
scripts/make_payload.py        确定性打包；guardHashes 从 Mac.cs 读取，并对本机游戏重算
scripts/build_app.sh           arm64+x86_64 编译、lipo、ad-hoc 或 Developer ID 签名
scripts/build_dmg.sh           hdiutil UDZO，写 ../dist/SHA256SUMS.txt
scripts/sign_notarize.sh       有 DEVELOPER_ID 与 NOTARY_PROFILE 时签名、公证、装订；否则 SKIPPED
tests/test_installer.py        38 项自动化测试（APFS 克隆的假游戏、假 Steam 库与账户）
tests/real_game_check.py       真实游戏一次安装、冒烟启动（关闭 Steam、隔离 HOME）、卸载与基线核对
tests/signing_check.sh         codesign / hdiutil / spctl / syspolicy_check 记录
tests/launch_check.sh          从 DMG 打开图形界面并退出
tests/steam_launch_check.py    真实 Steam：安装、写启动选项、经 Steam 启动并确认加载、卸载、再启动原版
```

## 构建

需要 Xcode 命令行工具（swiftc、lipo、codesign、iconutil、hdiutil）、python3、curl。不需要 .NET；插件由 Lily CN 仓库在 Windows 上编译：

```powershell
python -X utf8 macos/catalog.py
./macos/build-cross.ps1 -Managed <Windows Mono 2.0 Managed 目录> -LoaderZip <BepInEx-793.zip>
```

把 `out/mac/LilyCN.dll`、`out/mac/zh-CN.json`、`faces/LilyCN-{Pixel,Ink,Pop}.ttf`、`faces/Font-Licenses.txt`、`macos/src/Mac.cs` 放入 `inputs/` 并重写 `inputs.sha256`，然后在 Mac 上：

```bash
./scripts/build_payload.sh && ./scripts/build_app.sh && ./scripts/build_dmg.sh
python3 -I tests/test_installer.py --snapshots ../reports/t9_screenshots
```

## 测试专用开关

仅当环境变量 `LILYCN_INSTALLER_TEST=1` 时生效，界面中不可用：`--allow-hash-mismatch-for-test`、`--ignore-running-for-test`、`--support DIR`、`--snapshot DIR`，以及 `LILYCN_TEST_FAIL_AFTER`、`LILYCN_TEST_CRASH_AFTER`、`LILYCN_TEST_PAYLOAD`、`LILYCN_TEST_STEAM_RUNNING`、`LILYCN_TEST_LOGDIR`。
