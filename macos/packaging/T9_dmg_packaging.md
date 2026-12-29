# T9 · macOS DMG 安装器封装报告

> 本文记录 0.3.0 在 2026-12-20 封装时的状态，该 DMG 已于当天发布。文中“以 x64（Rosetta）进程运行”来自 BepInEx 的位数日志；0.2.1 和 0.4.0 的测试探针读取进程头，确认为 arm64。0.4.0 沿用同一套安装器，结果见 [macos/README.md](../README.md#040-实测记录)。

2026-12-20　｜　执行：Claude Code（Windows 端，经 Mira 远程终端操作 Mac）　｜　Mac：macOS 27.3，Apple Silicon arm64，Xcode / Swift 6.4.4

**状态：可发布候选（未签名），尚未发布。** DMG、安装器、38 项自动化测试、真实游戏目录的安装与卸载、**经 Steam 启动选项启动**（T0 最后一跳）均已实测通过。在 Steam 启动的游戏里，Lily CN 0.3.0 已加载，开始页为简体中文。实测发现任务卡写的 `./run_bepinex.sh %command%` 在 macOS 上无效，Steam 报 OS Error 260。安装器改为显示并写入带完整路径、加引号的启动选项，见 4.4 节。安装器只做了 ad-hoc 签名，没有 Developer ID，也没有公证。

## 1. 与任务卡的差异（执行方的判断，需确认）

| 任务卡要求 | 实际做法 | 原因 |
|---|---|---|
| payload 用交接包 `plugin/`（LilysWorldZh）和 `translations/*.zh-CN.json` | 使用已验证的 **Lily CN 0.3.0 Mac 版**：插件 `BepInEx/plugins/LilyCN/`（LilyCN.dll、zh-CN.json、三套字体子集） | 交接包插件是测试骨架；`tools/validate_translations.py --strict` 今天仍返回 1（缺 5 个译文 JSON）。Lily CN Mac 版 0.2.1 已在本机完成 317 项实测，0.3.0 与 Windows 0.3.0 同源 |
| 插件用 `dotnet build -c Release` 构建 | 插件在 Windows 上按仓库 `macos/build-cross.ps1` 交叉编译（`LILY_MAC`），连同 Mac 目录表和字体作为 `packaging/inputs/`（附 `inputs.sha256`）送到 Mac | 本机没有 .NET SDK；任务卡不允许未经同意安装大型依赖 |
| `plugin/manifest.json` | 安装器内的 `Contents/Resources/payload/manifest.json`，由 `scripts/make_payload.py` 计算生成（含 patchVersion、dataSchema、game、guardHashes、dataFiles、generatedAt、sourceInventory） | 未改交接包的 `plugin/`、`translations/`、`data/` |
| DMG 名 `LilysWorldZh-vX.Y.Z-macos.dmg` | `LilyCN-0.3.0-macOS-unsigned.dmg` | 沿用补丁的发布名；文件名标明未签名 |
| bundle id 建议 `com.lilysworldxd.zhinstaller` | `local.lilysworld.cn.installer` | 与插件 ID `local.lilysworld.cn` 和旧启动器一致 |
| 启动选项 `./run_bepinex.sh %command%` | `"<游戏目录>/run_bepinex.sh" %command%`，由安装器按检测到的游戏目录生成 | 实测：Mac 版 Steam 不按游戏目录解析相对路径，相对写法无法启动（4.4 节）。交接包 `docs/09`、`tasks/T0`、`tasks/T9` 和 `tools/fetch_bepinex.sh` 的提示需要相应更正（本任务未改动这些文件） |

已有的 Lily CN 0.2.1 Mac 版是另一种形态：启动器 `Lily CN.app` 在玩家数据目录解出临时运行目录，不写游戏目录、不改 Steam 启动选项。本 DMG 按任务卡改为把 BepInEx 装进游戏目录，并通过 Steam 启动选项加载。两种形态不要同时使用。

## 2. 交付物

| 文件 | 大小 | SHA-256 |
|---|---:|---|
| `dist/LilyCN-0.3.0-macOS-unsigned.dmg`（安装器 0.3.0，构建 131） | 2,508,575 | `a247ebf02856ea2f5c23128afafe21c6f3450fa014b6b19edcaca353c20a5133` |
| `dist/SHA256SUMS.txt` | — | 与上表一致 |

DMG 挂载后（`reports/t9_real_game/dmg-contents.txt`）：`安装 Lily CN 中文补丁.app`、`README-安装.txt`、`许可与来源/`（BepInEx、UnityDoorstop、HarmonyX、MonoMod、Mono.Cecil、AssetRipper.Primitives、SemanticVersioning 的许可，BepInEx changelog，字体许可，Sources.txt）。不含游戏文件、反编译内容或全量对白。

### payload 来源

| 项目 | 值 |
|---|---|
| BepInEx | 6.0.0-be.793+dbc82f0 Unity.Mono macOS，由交接包 `tools/fetch_bepinex.sh` 下载，SHA-256 `fc30e035972c71e0db569098c6a34a6fe61da146a887f94fbfaf4eb6c106150f`，构建脚本再次校验 |
| 插件 | Lily CN 0.3.0 `LilyCN.dll`，SHA-256 `161dffb3dc84ea87e2dfbaa0e455276fefeb1fbaf95243e3a3c55d2b25a1c62b`，构建脚本核对 BepInPlugin 版本 0.3.0、BepInEx.Unity.Mono 引用、无测试探针 |
| 目录表 | Mac `zh-CN.json`，SHA-256 `d5fa0a26082d1549048c0b182b3d6d1857eecfe81ba923f2b4f8e686c10afec7`：I2 352、Yarn 739（含 130 个选项）、字幕 402、TextEdit 5、TMP 4,426、预热字形 1,982 |
| 游戏版本守卫 | 8 个文件的 SHA-256 取自插件源码 `Mac.cs`，构建时又对本机 Steam 版逐个重算，全部一致 |
| Runtime.zip | 29 个文件，Mac 构建 SHA-256 `c1e6bbb85c5ac9c0594d1efad83f0a129f38cedd11c193758ddbbf937e298b22`。Windows 端 `macos/assemble.py` 生成的 29 个条目摘要与之逐一相同，压缩容器因 zlib 不同而摘要不同 |

## 3. 安装器

`安装 Lily CN 中文补丁.app`，Swift/AppKit 原生程序，arm64 + x86_64 通用二进制，最低 macOS 12，不启用 App Sandbox，不请求管理员密码、全盘访问或自动化权限。同一可执行文件带 `--cli`，供测试和高级用户使用。

| 模块 | 说明 |
|---|---|
| 定位（Core.swift） | 默认 Steam 库，解析 `libraryfolders.vdf` 的其他库和 `appmanifest_3195580.acf` 的 installdir；找不到时用 NSOpenPanel 选文件夹或 .app。校验 bundle id `com.SonderingEmily.lily-s-world-XD` 和可执行文件 |
| 版本守卫 | 8 个关键文件 SHA-256 不符即禁止安装，界面无跳过选项。`--allow-hash-mismatch-for-test` 只在 `LILYCN_INSTALLER_TEST=1` 时有效。另显示 buildid，并要求原版 `codesign --verify --deep --strict` 通过 |
| 安装 | 解压到游戏目录内的临时目录，逐个核对摘要后移动到位。已有同名文件先备份到 `~/Library/Application Support/LilyCN/Installer/backups/<时间>/`。写入前先写日志 `.lilycn-install-journal.json`，任何失败都按日志回滚；进程中断后，下次检查会提示恢复 |
| 安装记录 | 游戏目录下 `.lilycn-install-record.json`：版本、拥有的文件及摘要、新建目录、BepInEx 是否由安装器新建、被替换的外来文件及备份、最近一次安装前的快照（供回滚）、自动写入的启动选项 |
| 卸载 / 回滚 | 只删记录里的文件；安装后被改动的文件先留副本。只有 BepInEx 目录由安装器新建时，才清理 BepInEx 运行时生成的日志、缓存和 BepInEx.cfg。恢复被替换的外来文件，保留其他插件和配置。“回滚”恢复到最近一次安装之前 |
| 启动选项（VDF.swift） | 完成页显示按游戏目录生成的 `"<游戏目录>/run_bepinex.sh" %command%`，有复制、打开 Steam 游戏库的按钮和中文步骤。状态页区分“已设置”、旧的相对写法（提示需改）、其他启动项和未设置。“自动写入（实验性）”默认不执行，需确认；Steam 运行时拒绝；先备份 `localconfig.vdf`；只改本游戏的 `LaunchOptions`；已有他人的非空启动项时要求明确替换，本安装器旧的相对写法直接更新；卸载时若值未被改动则恢复原值 |
| 日志 | `~/Library/Logs/LilyCN/installer.log`，界面“打开日志” |

### 界面截图（`reports/t9_screenshots/`）

由安装器在测试模式下对两个游戏克隆逐页渲染窗口内容（不含系统标题栏），本机为深色外观。

| 文件 | 内容 |
|---|---|
| 01-detect.png | 欢迎/检测：位置、版本、8 个文件、签名、安装状态、启动选项 |
| 02-confirm-install.png | 安装确认 |
| 03-done-launch-options.png | 完成页：Steam 启动选项步骤、复制、打开 Steam、自动写入（实验性） |
| 04-status.png | 状态页 |
| 05-confirm-uninstall.png | 卸载二次确认（危险操作样式） |
| 06-uninstalled.png | 卸载完成 |
| 07-version-mismatch.png | 游戏文件不符：禁止安装 |
| 08-not-found.png | 所选位置不是游戏 |

## 4. 测试结果

### 4.1 自动化测试（`packaging/tests/test_installer.py`，38/38 通过）

假游戏是本机 Steam 版的 APFS 克隆（`cp -c`），签名和守卫摘要都是真实的，不复制 2.9 GB 数据。假 Steam 库含两个库和两个账户（其一已有 `-windowed` 启动项）。结果：`packaging/build/test-results.json`。

| 编号 | 检查 |
|---|---|
| T01 | payload 清单与 Runtime.zip 校验 |
| T02–T03 | 从第二个 Steam 库自动定位；读取两个账户的启动选项 |
| T04–T07 | level5 不符时禁止安装且不写文件；测试开关在非测试模式被拒；空目录、同名其他应用被拒，提示清楚 |
| T08–T15 | 预演不改动；写入 29 个文件且摘要一致；脚本可执行；原版签名和 8 个文件不变；无残留日志和临时目录；除 payload 和记录外未新增文件；重复安装为无改动；状态正确 |
| T16–T18 | 卸载后目录与安装前逐字节一致（含 BepInEx 生成的日志、缓存、配置）；签名仍有效；重复卸载安全 |
| T19–T20 | 已有 BepInEx 配置和其他插件保留；同名外来文件先备份，卸载后恢复 |
| T21–T24 | 第 11 个文件写入失败自动回滚；第 8 个文件时进程被杀，留下日志、状态提示、禁止安装，`recover` 恢复原状；日志记录了失败、崩溃和恢复 |
| T25–T27 | 从 0.2.9-test 升级并修复损坏文件；回滚到 0.2.9-test；再回滚到安装前 |
| T28–T33 | Steam 运行时拒绝写启动项；已有非空值需明确替换；预演不改动；两个账户写入带完整路径的启动项且其他游戏设置未动；原文件已备份；卸载后两个 `localconfig.vdf` 逐字节恢复 |
| T38 | 旧的相对写法 `./run_bepinex.sh %command%` 视为本安装器所写，不经确认更新为完整路径；卸载时恢复为原值 |
| T34–T35 | 手动复制的 LilyCN 文件夹既不覆盖也不删除；游戏运行时拒绝安装 |
| T36 | 测试前后真实 Steam 安装未变 |
| T37 | 8 个界面页面渲染成功，界面流程走完后无残留 |

### 4.2 真实游戏（`packaging/tests/real_game_check.py`，10/10 通过）

使用挂载的 DMG 中的安装器，对 `~/Library/Application Support/Steam/steamapps/common/lily's world XD` 做一次完整循环。结果与日志：`reports/t9_real_game/`。

| 编号 | 结果 |
|---|---|
| R01 | 记录基线：游戏目录 273 项（.app 之外）、原版签名、偏好设置、存档目录（不存在） |
| R02–R03 | DMG 只读挂载；安装器识别真实游戏，允许安装 |
| R04–R05 | 安装 29 个文件，状态完好，签名和 8 个文件不变 |
| R06 | 关闭 Steam、隔离 HOME，直接运行安装后的 `./run_bepinex.sh "lily's world XD.app"`。`LogOutput.log`：`BepInEx 6.0.0-be.793`、`Loading [Lily CN 0.3.0]`、`Mac build 27263652 verified 8/8`、`Catalog I2=352 Yarn=739 subtitles=402`、`TMP NotoSansSC-Regular … warm=1982 missing=0`、`I2 text=352/352`、两个场景 `language=Chinese (Simplified)`。游戏以 x64（Rosetta）进程运行，与 0.2.1 相同 |
| R07–R09 | 卸载后游戏目录与基线完全一致，签名有效，8 个文件不变 |
| R10 | Unity 即使在隔离 HOME 下也把屏幕分辨率等键写进了真实偏好域；脚本已清空并恢复为基线（空），导出结果逐字节一致。存档目录仍不存在 |

另：`reports/t9_real_game/launch.txt` 记录了从 DMG 用 `open` 启动图形界面，6 秒后仍在运行，检测结果正确，随后正常退出。

### 4.3 签名与 Gatekeeper（`reports/t9_signing/`）

- `codesign -dv`：`Signature=adhoc`，`flags=0x10002(adhoc,runtime)`，`TeamIdentifier=not set`；`codesign --verify --deep --strict` 通过；`lipo`：x86_64 arm64。
- `security find-identity -v -p codesigning`：0 个有效身份。`scripts/sign_notarize.sh` 输出 SKIPPED，未签名、未公证。
- `hdiutil verify`：VALID（UDZO，CRC32）。
- 模拟下载（给 DMG 加 `com.apple.quarantine`）：`spctl --assess --type open` 对 DMG 返回 `rejected / no usable signature`；对其中的 app `spctl --assess --type execute` 返回 `rejected`；`syspolicy_check distribution` 报告 ad-hoc 签名（警告）和缺少公证票据（致命）。没有改动系统信任设置。普通用户首次打开需按 README 用 Control-点按 › 打开，或在 系统设置 › 隐私与安全性 中点“仍要打开”。

### 4.4 经 Steam 启动选项启动（`packaging/tests/steam_launch_check.py`，13/13 通过）

2026-12-20 经用户同意，在真实安装和真实 Steam 账户上执行。结果见 `reports/t9_steam_launch/`，脱敏副本在仓库 `macos/evidence/0.3.0-dmg/steam-launch/`。最终一轮使用构建 131 的 DMG，启动选项由安装器自己写入。

| 编号 | 结果 |
|---|---|
| S01–S03 | 关闭 Steam 记录基线；从 DMG 安装；安装器把 `"<游戏目录>/run_bepinex.sh" %command%` 写入真实 `localconfig.vdf`，Steam 关闭，原文件已备份 |
| S04 | Steam 启动并登录 |
| S05 | Steam 用启动选项创建进程，console_log：`…/lily's world XD/run_bepinex.sh\0…/lily's world XD.app\0`、`Game process added : AppID 3195580 "…run_bepinex.sh" '…lily's world XD.app'`。4 秒后游戏进程运行，环境变量含 `DOORSTOP_ENABLED=1` 和 `libdoorstop.dylib`，稳定运行 20 秒以上 |
| S06 | 游戏目录 `BepInEx/LogOutput.log`：`BepInEx 6.0.0-be.793`、`Loading [Lily CN 0.3.0]`、`Mac build 27263652 verified 8/8`、`warm=1982 missing=0`、`I2 text=352/352`、`scene=0` 与 `scene=1` 均为 `language=Chinese (Simplified)` |
| S07–S09 | Steam 退出；卸载删除补丁，启动选项恢复为原值（未设置）；游戏目录与基线一致，签名有效，8 个文件不变 |
| S10 | 卸载后经 Steam 启动原版：直接启动 `lily's world XD.app`，环境中没有 doorstop，游戏目录没有 BepInEx |
| S11–S13 | Steam 再次退出；Unity 写入的屏幕键已清除，偏好恢复为基线；存档目录仍不存在；`remotecache.vdf` 未变 |

过程记录：

1. 第一轮：Steam 停在 `LaunchApp waiting for user response to KickingOtherSession "<另一台设备>"`。同一账户当时在另一台设备上运行游戏，测试没有替用户确认。用户在那台设备上退出游戏后重跑。
2. 第二轮：用任务卡的写法 `./run_bepinex.sh %command%`，原版可以启动，带启动选项时 Steam 报 `./run_bepinex.sh\0…` `Failed to spawn process`、`AppError_46 "OS Error 260"`（文件不存在）。Mac 版 Steam 不在游戏目录里解析相对路径。记录：`steam-launch/attempt2-relative-path-failure.txt`。
3. 实验轮：把启动选项换成带引号的完整路径，15/15 通过。
4. 安装器改为生成完整路径（构建 131），新增 T38，重新执行全部测试和最终一轮（上表）。

Steam Cloud：cloud_log 显示本游戏的 AutoCloud 规则只适用于 Windows（`Skipping rule 0 because it does not run on our platform`、`Watching 0 files`）。在 Mac 上经 Steam 启动不会下载或上传存档。
### 4.5 交接包自检

`python3 tests/static_package_check.py`：PASS。`tools/validate_translations.py --strict`：返回 1，5 个错误，与 12-17 交接核对时相同（交接包译文目录缺文件）。本 DMG 不使用该目录。

## 5. 未验证项与限制

1. 交接包里的 `./run_bepinex.sh %command%` 写法（`docs/09`、`tasks/T0`、`tasks/T9`、`tools/fetch_bepinex.sh` 的提示）在 macOS 上无效，需要改成完整路径。本任务只在报告中指出，没有修改这些文件。
2. 自动写入 `localconfig.vdf` 已在真实配置上执行并恢复（4.4 节 S03、S08）。多 Steam 账户的情况只在假配置上测试过。
3. 没有 Developer ID Application 证书和 notarytool 配置，未签名、未公证。需要：Apple Developer Program 账户、钥匙串中的 Developer ID Application 证书、`xcrun notarytool store-credentials` 建好的配置名；然后运行 `DEVELOPER_ID="…" NOTARY_PROFILE=… ./scripts/sign_notarize.sh`。
4. 未在 Intel Mac 上运行；x86_64 切片只经过编译和 lipo 检查。
5. 文件选择器、“打开日志”“复制”“打开 Steam 游戏库”按钮没有自动点击测试；对应逻辑分别由路径校验、日志和剪贴板 API 实现。复制的内容与 4.4 节实测通过的启动选项由同一函数生成。
6. 0.3.0 Mac 版只做了加载、目录和开始页语言的冒烟测试，没有重跑 0.2.1 的 317 项游戏内探针，也没有在游戏内按键测试 F7/F8。Mac 键盘上这两个键需要同时按 fn。

## 6. 复现

在交接包根目录：

```bash
cd packaging
./scripts/build_payload.sh      # 校验 BepInEx 与 inputs，生成 build/payload
./scripts/build_app.sh          # 编译 arm64+x86_64、组装并签名（无 DEVELOPER_ID 时为 ad-hoc）
./scripts/build_dmg.sh          # 生成 ../dist/LilyCN-0.3.0-macOS-unsigned.dmg 与 SHA256SUMS.txt
python3 -I tests/test_installer.py --snapshots ../reports/t9_screenshots
python3 -I tests/real_game_check.py --dmg ../dist/LilyCN-0.3.0-macOS-unsigned.dmg --out ../reports/t9_real_game   # 需关闭 Steam
tests/signing_check.sh
tests/launch_check.sh
python3 -I tests/steam_launch_check.py --dmg ../dist/LilyCN-0.3.0-macOS-unsigned.dmg --out ../reports/t9_steam_launch   # 需关闭 Steam；会经 Steam 启动真实游戏两次
```

`packaging/inputs/` 来自 Lily CN 仓库：`python macos/catalog.py` 与 `macos/build-cross.ps1`（Windows），字体与许可取自 `faces/`，守卫摘要取自 `macos/src/Mac.cs`。

## 7. 下一步

1. 决定是否发布，以及发布页如何说明未签名和 Gatekeeper 放行步骤。
2. 决定 Mac 版对外采用哪种形态：本 DMG（Steam 启动选项）或 0.2.1 式启动器（不写游戏目录）。也可以两者都提供，并写清二选一。
3. 有证书后签名、公证并重新运行 4.3 节检查。
