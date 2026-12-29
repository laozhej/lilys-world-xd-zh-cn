# Lily CN 0.4.0 · macOS

适配 Steam 版 2.0，Build 27263652，Unity 2022.3.62f2 Mono，macOS 12 及以上。安装包为 `LilyCN-0.4.0-macOS-unsigned.dmg`。Windows 版的 EXE 不能用于 Mac。

[下载 DMG](https://github.com/laozhej/lilys-world-xd-zh-cn/releases/download/v0.4.0/LilyCN-0.4.0-macOS-unsigned.dmg) · [校验值](https://github.com/laozhej/lilys-world-xd-zh-cn/releases/download/v0.4.0/LilyCN-0.4.0-macOS-unsigned.dmg.sha256)

## 安装与更新

1. 从 Steam 安装原版游戏并退出游戏。打开 DMG，双击“安装 Lily CN 中文补丁”。
2. 安装器没有经过 Apple 公证。首次打开被拦截时，在“系统设置 › 隐私与安全性”中点“仍要打开”。请先核对 SHA-256，不要关闭系统安全保护。
3. 点“安装”。安装前会检查 8 个游戏文件和原版签名，版本不符时不会安装。已装 0.3.0 时按钮显示“更新到 0.4.0”，原有文件会先备份，可以回滚。
4. 点“复制”，把带引号和完整路径的一行粘贴到 Steam › 属性 › 通用 › 启动选项，再从 Steam 启动。更新时这一行不用改。
5. 游戏内按 fn+F7 切换中英文，按住 fn+F8 临时看另一种语言，按 fn+F6 开关辅助模式。

卸载时再次打开安装器点“卸载…”，并删除启动选项中包含 `run_bepinex.sh` 的那一行。详见[安装说明](packaging/resources/README-安装.txt)。0.2.1 用户请先移走旧的 `Lily CN.app`。

## 0.4.0 实测记录

2026-12-29 在 macOS 27.4、Apple Silicon 上构建和测试，安装器构建号 133。插件和译文在 Windows 上交叉编译，与 Windows 0.4.0 使用同一份源码和工作簿。所有写入都在本机 Steam 版的 APFS 克隆中进行，正式游戏目录只读。

| 项目 | 结果 |
|---|---|
| 安装器 | [38 项](evidence/0.4.0-dmg/test-results.json)全部通过，含安装、更新、回滚、卸载、中断恢复和版本不符拒装 |
| 从 0.3.0 更新 | 先用已发布的 0.3.0 DMG 安装，再用 0.4.0 DMG 更新、回滚到 0.3.0、再次更新，29 个文件校验通过，原版签名完好 |
| 启动 | 用安装后的 `run_bepinex.sh` 启动，不加测试插件，[日志](evidence/0.4.0-dmg/LogOutput.log)确认 `Loading [Lily CN 0.4.0]`、`verified 8/8`、`I2 text=352/352`，1,988 个预热字形无缺失 |
| 游戏内 | 34 组、863 项断言[全部通过](evidence/0.4.0-dmg/game-results.json)，与 Windows 使用同一套检查：中文线索、辅助模式、在登录框里提交中文答案、语言键、对话、字幕、字体和排版 |
| 真实按键 | 向游戏进程发送系统按键事件，F6、F7、F8 均生效 |

![Mac 版即时通讯，左为默认，右为辅助模式](evidence/0.4.0-dmg/chat.jpg)

没有重测的部分：0.4.0 没有经 Steam 启动选项启动（加载方式与 0.3.0 相同，0.3.0 已实测）；没有在 Mac 上用中文输入法打字；没有测试 Intel Mac；没有完整通关。

## 0.2.1 启动器

以下为旧形态 `LilyCN-0.2.1-macOS.zip` 的说明，供仍在使用的玩家参考。

1. 在 Steam 安装原版游戏。退出游戏，保持 Steam 已打开并登录。
2. 解压 ZIP，打开 **Lily CN.app**。启动器会自动检查原版应用签名和 8 个游戏文件。自动查找失败时，点“选择游戏…”指定原版 `lily's world XD.app` 或它的上级目录。
3. 需要备份时勾选“启动前备份存档”。点击“启动游戏”。已保存英语时，在主菜单左下角切换到简体中文。
4. 游戏退出后，启动器清理临时运行目录，保留最近的 `LilyCN.log` 和自选备份。点“打开数据文件夹”即可查看。备份可能包含个人照片，请勿上传。

通过启动器进入汉化版，直接通过 Steam 进入原版。原版游戏目录、Steam 启动选项和应用签名保持原样。想恢复英文时，先在汉化版主菜单切到英语再退出。移走启动器即可卸载，日志和备份保存在 `~/Library/Application Support/LilyCN/`。详见[使用说明](README-安装.txt)。

启动器采用本地临时签名，未使用 Developer ID，也未做 Apple 公证。下载后的安全提示可能因系统和文件来源而异。请核对分发来源和压缩包摘要，不要关闭系统安全保护。启动器包含 arm64 和 x86_64，Intel 实机未经验证。

## 0.3.0 DMG 安装器

`LilyCN-0.3.0-macOS-unsigned.dmg` 内含中文安装器“安装 Lily CN 中文补丁”。它把 BepInEx 6.0.0-be.793 和 Lily CN 0.3.0 Mac 插件装进 Steam 游戏目录，与 `lily's world XD.app` 同级，再由 Steam 启动选项加载。启动选项必须写成带引号的完整路径 `"<游戏目录>/run_bepinex.sh" %command%`，因为 Mac 版 Steam 不按游戏目录解析 `./run_bepinex.sh`。安装器会生成并复制这一行，也可以在 Steam 退出时自动写入。安装器提供状态、卸载和回滚，不改动 `.app` 及其签名。它与上面的启动器是两种形态，请勿混用。源码、构建和测试见 [packaging/](packaging/README.md)，报告见 [T9_dmg_packaging.md](packaging/T9_dmg_packaging.md)。

2026-12-20 在 macOS 27.3、Apple Silicon 上构建，安装器构建号 131。实测结果：

- 自动化测试 38 项全部通过，测试对象是本机 Steam 版的 APFS 克隆。
- 真实游戏目录的安装、冒烟启动、卸载循环，10 项全部通过。
- 经真实 Steam 启动选项启动，13 项全部通过。Steam 通过 `run_bepinex.sh` 启动游戏，日志确认 `Loading [Lily CN 0.3.0]`、`verified 8/8`、`I2 text=352/352`，1,982 个预热字形无缺失，开始页为简体中文。卸载后 Steam 直接启动原版。
- 游戏目录、签名和偏好设置均恢复原状。
- 本游戏的 Steam Cloud 只同步 Windows。
- 安装器为 ad-hoc 签名，未公证，Gatekeeper 会拦截下载副本。

记录见 [evidence/0.3.0-dmg](evidence/0.3.0-dmg/)。

## 0.2.1 构建与核验

[下载 macOS 安装包](https://github.com/laozhej/lilys-world-xd-zh-cn/releases/download/v0.2.1/LilyCN-0.2.1-macOS.zip) · [校验值](https://github.com/laozhej/lilys-world-xd-zh-cn/releases/download/v0.2.1/LilyCN-0.2.1-macOS.sha256) · [构建记录](evidence/package-0.2.1.json)

本版使用 Mac 专用的 BepInEx Unity.Mono 793 和 `LILY_MAC` 编译选项，在 Windows 上引用同版游戏的托管接口交叉编译插件。核对了旧版 Mac 插件依赖与新增游戏接口。启动器在 [GitHub Actions 的 macOS 环境](https://github.com/laozhej/lilys-world-xd-zh-cn/actions/runs/50236192224) 中编译和临时签名，解压后检查了两个架构、签名、版本、运行文件及错误目录提示。构建环境没有安装游戏。游戏内验证见下一节。

## 0.2.1 实测记录

![0.2.1 游戏桌面实机截图](evidence/0.2.1/desktop.jpg)

2026-12-18 在 macOS 27.3、Apple Silicon arm64 上实测。测试对象是已发布的 `LilyCN-0.2.1-macOS.zip`，其安装包、插件和译文摘要均与[构建记录](evidence/package-0.2.1.json)一致。实际测试用签名完好的独立副本和测试存档。共 14 轮、317 项检查通过，失败为 0，共有 116 张截图。另用发布包中的 Lily CN.app 分别以两种字体模式启动到主菜单。记录见[机器可读结果](evidence/0.2.1/results.json)。

| 项目 | 已核对的范围 |
|---|---|
| 语言 | 开始页与重置页的按钮，保存英语后重启，两个主场景的中文和英文 |
| 对话 | 两个主场景分别逐行查表 739 行和 199 行，无错行。抽测选项、自动回复和 SecLink 气泡 |
| 字幕与媒体 | 13 个视频播放器、6 类语音播放器、电话留言，以及计算器和控制台动画 |
| 本版修订 | 默认和普通字体各 58 项：直播设置、警告、复习指南、便笺、联系人、收件箱日期列、录音、日记、聊天日期、常见问题和会员页。另含画展邀请函、控制台 .net 及“重启”“重新开始” |
| 字体与排版 | 1,972 个预热字符，7 个画面的字形完整性和三套装饰字体。两处桌面 24 个单行标签、4,202 个文字样本无截断，人物资料卡均为三行 |
| 原生消息 | 5 条 TextEdit 文案的中英结果。测试探针阻止 Apple Events，不请求自动化权限 |
| 测试后核对 | 游戏签名、8 个关键文件和 6 个运行文件摘要，系统偏好已恢复，正式存档未变 |

![即时通讯中的中文对话](evidence/0.2.1/chat.jpg)

截图复核一轮只在测试副本中隐藏了挡住桌面的回收站窗口，测试插件为 `qa/Probe.cs` 中的 `visualMac0212` 模式，汉化插件与正式包相同。另有[联系人](evidence/0.2.1/contacts.jpg)和[人物资料卡](evidence/0.2.1/evelyn.jpg)截图。截图含剧情和谜题剧透。

不代表完整通关。未在 Intel Mac 上实测，未自动操作启动器的图形界面和文件选择器。探针禁止触发摄像头、TextEdit 控制和成就写入，正式补丁保留原版行为。运行 `python -X utf8 macos/report_021.py` 可由本目录的记录重建 `release/macos/LilyCN-0.2.1-实测报告.html`，原报告按此方法逐字节复现。

## 0.2.0（原标 1.2.0）实测记录

以下截图和检查结果仅对应 0.2.0。历史文件中保留了 1.2.0 的原标。

![旧版 Mac 启动器预览](evidence/launcher.jpg)

2026-12-17 通过 Mira 远程连接 macOS 27.3。实际测试用签名完好的独立副本和测试存档。在隔离进程中读取 Mach-O 头证实为 arm64。最终验收选取 18 轮、279 项通过的检查，另用不含测试插件的交付 ZIP 分别启动两种字体模式。记录见[机器可读结果](evidence/results.json)。

| 项目 | 已核对的范围 |
|---|---|
| 语言 | 开始页与重置页的按钮、英语保存与重启、两个主场景的中文及英文 |
| 界面 | 352 个 I2 文本键和 14 个字体映射。插件另处理一个缺少分类的别名 |
| 对话 | 4 个 Yarn 项目共 739 行，含 130 个选项。全部行执行查表和标记解析，另抽测实际点击与气泡 |
| 字体与排版 | 1,976 个预热字符的 Noto 覆盖率、三种装饰字体及回退、两处桌面 92 和 125 个单行标签 |
| 字幕 | 232 条视频、18 条电话、152 条语音记录及播放抽测 |
| 原生消息 | 5 条 TextEdit 文案的中英结果。测试探针阻止 Apple Events，不请求自动化权限 |
| 回归 | 错误目录、错误版本、存档备份、运行目录清理、游戏签名、8 个关键文件摘要以及 Windows 1.2.0 插件构建摘要 |

![游戏桌面实机截图](evidence/desktop.jpg)

不代表完整通关。图片内文字、旧存档历史和部分专名可能保留英文。文件选择器没有做自动点击测试。探针测试禁止触发摄像头、TextEdit 控制和成就写入，正式补丁保留原版行为。早期的两处测试问题涉及 Windows 专用的对白样本 ID 和 JSON 属性读取，修正后已重新验收。

## 工程结构

- `src/` 与 Windows 共用。编译符号 `LILY_MAC` 选择 BepInEx 6 Mono 入口，关闭 Windows 进程名限制，加入 Mac 版本校验和原生消息翻译。Mac 专用逻辑在 [Mac.cs](src/Mac.cs)。Unity 在这台 Mac 上返回的 `Application.dataPath` 以 `.app/Contents` 结尾。
- [对白 ID 对照](data/yarn-map.csv)按两端的项目、剧情节点、行类型、原文及同一节点内的出现次序核对。两端没有共用的行 ID，不能直接复制 Windows 对话表。转换器对照英文摘要检查漂移，避免把相同短句的不同译文混在一起。
- [目录转换器](catalog.py)使用 Windows 工程核验后的运行表，保留原有排版、字幕时序和匹配方式。Mac 原生消息按原始 UTF-8 的 SHA-256 查询，保留原游戏自己的参数处理和 TextEdit 调用方式。
- [原生启动器](launcher/)由 Swift 和 AppKit 构建。每次启动从资源中解出独立运行目录。临时目录在玩家个人数据目录下，原版游戏目录不写入加载器。

## 复现

0.4.0 和 0.3.0 的 DMG 按 [packaging/README.md](packaging/README.md) 构建。以下步骤只用于 0.2.1 启动器，需要先检出标签 `v0.2.1`，因为打包脚本会核对插件版本。

从仓库根目录运行。开发需要登录 Steam 的 Mac、Xcode 命令行工具、.NET 8 SDK 和 Python 3.10 或更高版本。运行补丁无需开发环境。按[Windows 工程文档](../docs/DEVELOPMENT.md)准备 `out/zh-CN.json`，其摘要须与 `out/coverage.json` 一致。使用[已锁定的 Mac 加载器](Sources.txt)，本版归档 SHA-256 为 `fc30e035972c71e0db569098c6a34a6fe61da146a887f94fbfaf4eb6c106150f`。

```bash
export GAME="$HOME/Library/Application Support/Steam/steamapps/common/lily's world XD"
export BEPINEX_ROOT="$PWD/.private/mac-loader"
mkdir -p "$BEPINEX_ROOT"
loader="$PWD/.private/BepInEx-793.zip"
echo "fc30e035972c71e0db569098c6a34a6fe61da146a887f94fbfaf4eb6c106150f  $loader" | shasum -a 256 -c -
unzip -q "$loader" -d "$BEPINEX_ROOT"
python3 macos/catalog.py
bash macos/build.sh
python3 macos/assemble.py --loader "$loader"
bash macos/package.sh
python3 macos/release.py
"$(cat out/mac/app-path.txt)/Contents/MacOS/LilyCN" --check
```

包及 SHA-256 校验文件输出到 `release/macos/`。`release.py` 核对启动器和插件的版本、压缩包内容、运行文件摘要、权限和译文条数。公开版本号为 0.2.1，内部构建号从 120 递增至 121。编译器、压缩库或签名变化会改变摘要。新构建需要重新验收。`macos/report.py` 仅用于复现归档的 1.2.0 实测报告，`macos/report_021.py` 用于 0.2.1。

### 在 Windows 上交叉编译托管插件

本版也可在运行 `macos/catalog.py` 后，使用下列命令代替 Mac 本机的 `bash macos/build.sh` 与组装步骤。引用目录应指向已核验的 Windows Mono 2.0 版 Managed 文件夹。脚本检查游戏程序集及 macOS 加载器摘要。

```powershell
./macos/build-cross.ps1 -Managed $env:LILY_MANAGED -LoaderZip .private/BepInEx-793.zip
python -X utf8 macos/assemble.py --loader .private/BepInEx-793.zip
```

将生成的 `out/mac/bundle` 与同版启动器源码、许可文件和打包脚本送到 Mac，运行 `bash macos/package.sh` 和 `python3 macos/release.py`。游戏程序集仅在本机编译时引用。

## 测试与隔离

有原始 Mac 交接包时，可用其 UnityPy 环境对 macOS 的游戏目录作只读抽取。源资料、反编译代码、原始日志和存档均不进入分发包。

```bash
python3 macos/tests/extract_surfaces.py "$HANDOFF" "$GAME/lily's world XD.app/Contents/Resources/Data" .private/surfaces.json
python3 macos/tests/check_data.py "$HANDOFF" .private/surfaces.json
```

实机探针位于 [tests](tests/)。仅在独立测试环境运行。测试目录 `$WRK/t0` 应包含完整的游戏副本及已解出的加载器，`$WRK` 是测试工程根目录。先准备独立 `testhome` 和本地审计表 `out/audit.json`。最小加载试验由 `gate.sh` 负责，完整探针用 `bash macos/build.sh --test` 编译。`run.sh` 接受类似 `qaMacB2` 的模式名。首次运行前记录游戏和偏好基线。

**测试隔离要点**　修改测试进程的 HOME 和 CFFIXED_USER_HOME 可以分离本次测试的 Unity 存档，系统偏好仍可能按原版 bundle ID 写入真实用户域。使用单独的 macOS 测试用户，或事先保存原偏好基线并在结束后定向核对、恢复。本次测试开始时该用户域没有旧偏好，结束后已备份并清理本次创建的记录。不要把测试副本、测试探针、原始偏好或 Steam 测试配置放入玩家目录。
