# 维护与复现

## 文件定位

- `src/Plugin.cs` 负责 I2、语言按钮、启动偏好、TMP 字体、控制台语言判断。首场景前原始插件挂载对象可能被 Unity 销毁，生命周期由静态事件和 Harmony 回调维持。
- `src/YarnBridge.cs` 按项目与行 ID 增加运行时简中表。仅在查表时将实际项目名中空格去掉，以匹配交接表 `PhoneChatProgram`。英文用原 provider 的 en-US 与 baseLocalization。缺行回退英文。未修改编译程序、元数据、变量、选项 ID 或原始 .yarn 文件。
- `src/Subtitles.cs` 处理场景、语音信箱及六类代码字幕。场景记录以类别、场景、path ID 分组。Unity 运行时没有直接给出序列化 path ID，插件按同场景、条数、逐行时间和英文 SHA-256 找唯一匹配对象。代码字幕以类名、时间和英文摘要绑定，VoiceNotePlayer 读取三套数组，另五类读取 AudioClip 字典。VoicePlayIris 单音轨的空第二轨登记增加边界检查。
- `src/Display.cs` 以 TMP 文本预处理器替换显示内容，输入字段的可编辑部分跳过。按场景、层级和原文摘要定位静态文本。克隆预制体兼容层级后缀。动态 UI 表按整句匹配，少量模板保留日期、管理员名和数字。提示、日记、物件说明在游戏创建新文本时翻译。原文被其他脚本改写后可能无法匹配。
- `src/Bindings.cs` 对原版的空音频引用、歌曲按钮、重复注册的三个 Yarn 命令提供兼容处理。默认 `repairMissingBindings` 为 true。该开关只控制此文件的补丁。调试时可在译文 JSON 中关闭，重新安装前先留存自己的修改。
- `data/` 是 UTF-8 BOM 工作簿。用支持引号、内嵌 CR/LF 的 CSV 工具编辑，Python 读取时要用 `newline=''`。只修改目标译文字段，不要改原文、资源名、项目名、行号、路径、时间或标签。
- `out/coverage.csv` 给出全部 6,543 个非空 TMP 及来源分类，包含额外扫描到的片尾。用于定位和对照，非空匹配不代表已试遍所有显示状态。`evidence/tmp-audit.json` 记录 4,652 处专项核查，以场景和 path ID 为键。
- `tools/LilyCN.ps1` 是安装器。运行包中同名脚本采用 UTF-8 BOM 以适配 Windows PowerShell 5.1。`qa/` 只供开发验收，严禁将 LilyProbe.dll、验收目录、隔离用的 app.info、globalgamemanagers 或 steam_appid.txt 复制到玩家目录。

## 构建

用 PowerShell 7 在维护包根目录运行。实测 .NET SDK 10.0.401、Python 3.14、UnityPy 1.25.4、TypeTreeGeneratorAPI 0.0.10。准备原交接目录和同版本游戏。在运行包 `payload` 取官方 BepInEx ZIP，放进维护包的 `.private\deps`。如已安装同版本加载器，也可直接用 `-Loader` 指向包含 BepInEx 子目录的游戏根目录。

```powershell
$env:LILY_REA = 'D:\Documents\Some game REAs\lily-world-XD-rea'
$env:LILY_GAME = "F:\Steam\steamapps\common\lily's world XD"
$zip = '.private\deps\BepInEx_win_x64_5.4.23.6.zip'
Get-FileHash -LiteralPath $zip
Expand-Archive -LiteralPath $zip -DestinationPath .private\deps\5.4.23.6
python -X utf8 tools\scan.py
python -X utf8 tools\catalog.py
.\tools\build.ps1 -Game $env:LILY_GAME
python -X utf8 tools\package.py --stage
```

先核对依赖说明中的下载包 SHA-256。扫描器只解析文件，不会写回。必须从原交接目录导入 `scripts/unity_tt.py` 的 `nodes_from_json` 和 `parse_object` 处理 MonoBehaviour。扫描用的引擎版本固定为 2022.3.62f2。构建脚本使用 SDK 自带 Roslyn 编译器，引用游戏目录内的托管 DLL、BepInEx.dll 和 0Harmony.dll。最终运行文件在 `out`。打包前要针对新构建重新验收并更新记录，旧测试数据不能用于证明新版效果。

## 翻译检查

`tools/catalog.py` 比较 handoff 五张表的全部原始列与顺序，检查类型 9、5 的新增译文列为空，核对文本标签、方括号、花括号、换行和制表符。它还核对手工分类的 1,195 条去重文本与 4,652 个原始对象的绑定。TMP 路径以运行时对象层级为准，数据保留序列化路径 ID。相同原文在不同上下文需要差异化翻译时，请新增对象级规则再验收，不要改游戏 key。

| 数据 | 主键或定位方式 |
|---|---|
| i2.csv | term，idx 仅用于对照，zh_current 保留原始值 |
| yarn.csv | project + line_id，保留所有角色前缀 |
| code.csv | class + idx，全局顺序与原交接表一致 |
| video.csv、phone.csv | scene + object_path_id + index |
| tmp_source.csv、tmp_0/450/820.csv | 首次出现的稳定编号 id，结合 coverage.csv 查对象 |
| extra_source.csv、extra.csv | 额外 TMP 去重编号及首次出现位置 |
| ui.csv、hints.csv、dynamic.csv | 独立 id，scope 标识出处，提示在原命令参数送入游戏解析前替换 |

维护包只含补丁及测试代码、翻译内容、必要的基线摘要、截图和精选日志。原始 Unity 游戏、反编译目录、完整玩家日志、账号资料、存档和注册表备份不随包分发。

## 实机测试入口

准备独立的 `.private\test\game`，使用已核验过的完整副本。先备份游戏、偏好、存档。测试脚本限定 `LilyCN_Test_02` 这个测试公司标识，只能对副本运行 `python qa/isolate.py` 一次。它等长替换副本里的公司标识以隔离 Unity 存档和偏好，写入本游戏的 Steam 开发启动 ID。测试需要正常的本机 Steam 客户端和游戏授权，不需要提交账号。

在测试副本解开同版 BepInEx。先运行前述构建过程，再执行下列指令。

```powershell
.\tools\build.ps1 -Game $env:LILY_GAME -TestProbe
.\qa\run.ps1 -Mode qaShip2
.\qa\run.ps1 -Mode qaShip4
.\qa\run.ps1 -Mode qaShip3
.\qa\run.ps1 -Mode qaShip5
.\qa\run.ps1 -Mode qaShip-en2
.\qa\run.ps1 -Mode qaShip-en4
.\qa\run.ps1 -Mode storeEnglish
.\qa\run.ps1 -Mode pocShipRestart
.\qa\run.ps1 -Mode pocShip
.\qa\run.ps1 -Mode focusShip2
```

验收会调用 Unity UI 事件、按索引进入场景、切换游戏内部网页状态并播放媒体，自动退出。每次先归档上次的测试存档，以免重置菜单重定向影响其他用例。语言偏好跨进程保留。测试结果写到副本的 `checks` 子目录。请检查 `*-assert.log`、`*-bep.log`、`*-player.log` 和 PNG，特别注意 `FAIL`、`Exception`、`PROBE END` 以及是否真实渲染。独立安装和回滚另用一份隔离副本，安装后通过 `qa/smoke.ps1` 只加载正式插件。原版对照用例使用 `stockEn`，不加载正式插件。`qa/poc.py` 是最初 5 条试验用的历史数据生成脚本，不能用于正式构建。
