# 维护与复现

## 版本编号

原标 1.0.0、1.1.0、1.2.0 分别对应公开版 0.1.0、0.1.1、0.2.0。为保证旧安装记录与校验值仍有效，历史文件的文件名、DLL 及日志保留原标。1.2.1 和 1.2.2 为 0.2.1 校对时使用的内测编号。本版为 0.4.0，Windows 安装器可从 0.3.1 直接升级。安装器按已知插件摘要和实际发布顺序判断升级与回退，不能用版本号数值比较替代。

## 图形安装器

`installer/` 包含 WPF 界面、Steam 和存档路径识别、备份、文件事务和许可说明。目标是 .NET Framework 4.7.2 和 Windows x64，按当前用户权限运行。安装器直接读取经过校验的内嵌资源，不需要外部 payload。游戏版本仍为 2.0，本次补丁版本为 0.4.0。

先按下文构建插件及译文，并在本机准备 .NET Framework 4.7.2 参考程序集。运行 `python -X utf8 tools/setup.py`，生成 `out/setup/LilyCN-0.4.0-Setup.exe`。脚本核验运行文件与 `evidence/0.4.0/results.json` 中的六个 SHA-256，加入原版加载器 ZIP、说明和许可文件，生成像素图标并由 Roslyn 编译。构建安装器不需要联网。

安装器可接受 `--game`、`--saves`、`--backup` 或 `--action` 设置初始窗口。可选 CMD 快捷方式传入操作名，实际写操作始终需要在窗口中确认。自动识别读取 Steam 注册表、libraryfolders.vdf、appmanifest_3195580.acf、常用游戏库和 LocalAppDataLow。不会搜索整个磁盘。版本校验使用 EXE 和主程序集摘要。游戏目录、默认存档目录、手选 .es3 与备份均使用本地绝对路径。

回归入口为 `qa/installer/test.ps1`。需要 246 文件原始基线、原标 1.1.0、1.2.0、内测版 1.2.1、1.2.2、0.2.1、0.2.2、0.3.0 和 0.3.1 的命令行安装包、可用的图形桌面以及默认 Saves 路径。`LILY_GAME` 可选，指向本机已装 0.3.1 的游戏，只做识别和只读校验；不设置时脚本给出警告并跳过这一项，`setup-tests.json` 记为 `installedGame: false`，0.4.0 就是这样测的。安装、撤销和卸载仅针对工作区模拟目录和完整副本。小型模拟目录复用相同的游戏 EXE、app.info 和主程序集，不启动游戏。测试执行后的 SHA-256 及检查名保存在 `evidence/0.4.0/setup-tests.json`。重新运行 `python -X utf8 tools/package.py` 时必须与已验收的安装器摘要匹配。只需构建维护用的旧版脚本和散装文件时使用 `--stage`。

## 0.4.0 中文线索与辅助模式

- **两套文字**：各工作簿的译文列保存辅助模式的“中文（英文）”写法。`data/clues.csv` 按记录编号列出不同的片段：`assist` 是工作簿里的片段，`plain` 是默认显示的片段，留空表示不显示。同一编号可有多行。`tools/catalog.py` 据此生成默认文本写入各表，再把“默认整句 → 辅助整句”写入 `zh-CN.json` 的 `clues`；分场景用语各自带 `assist`，因为歌名“红色”“秘密”会与其他标签重名。
- 生成器要求每个片段在原句中恰好出现一次、标签不变（只允许三个谜题表情增减）、默认文本不与其他记录重复。查重不通过时请改写其中一句，不要放宽检查。
- **运行时**：`src/Assist.cs` 保存开关（PlayerPrefs 键 `LilyCN Assist`），`src/Display.cs` 在文字预处理的最后一步按整句替换。标签文字、聊天记录、存档和游戏拿来比较的字符串都不变，所以两种模式的存档通用。聊天气泡显示时不带说话人前缀，生成器另写入去掉前缀的一份。
- F6 与 F7、F8 由同一个隐藏对象读取。显示英文或按住 F8 时不生效；输入法正在选词时忽略，因为日文输入法用 F6 转换假名。切换提示画在独立的覆盖画布上，不接收点击。
- **表情谜题**：外星人代替“最”，派对代替“爱”，西瓜代替“书”，提示页读作“我最爱的书”。玩家解这道题时博客只有首页、关于我和一篇博文（`i2:258`、`i2:75`、`i2:337`），改动这三条时要保证每个表情仍有两处以上语境。旧博客 `extra:103` 的绿色数字按 0、1、4、0 排列。
- `src/PictureText.cs`：挚友测试第 2 题的歌名只出现在 Web Watch 截图 `s1` 里（`extra:19` 所在的日记窗口在游戏里打不开）。插件在图片的正文区域上盖一层文字，内容取自 `ui:shot_journal`，与 `extra:19` 相同。只在中文下、且当前显示的确是这张图时出现。
- `src/LabelLayout.cs` 让找回密码页的密码保持在一行，避免在“美即是／痛”处断开；歌单第二首的标题框比其他行窄，单独放宽。
- `src/Answers.cs`：`Strip` 只写回一个英文词，因为剧本用等号逐个比较，“数字密码”写回两个词时没有分支可走。日期另认八位数字、空格分隔和不带年份的中文写法。
- `qa/AssistChecks.cs` 提供 assist2、assist4（开关、标签、聊天、判定）、assistpagesA2、B2、A4（逐页检查表情、裁切和相对英文版新增的重叠）、assistlogin2、4（在游戏自己的输入框里提交中文答案）。`qa/keys.ps1` 增加真实 F6。`qa/ime.ps1` 用系统按键驱动微软拼音，需要占用桌面键盘约一分钟：它等桌面空闲后才开始，并且只在游戏窗口位于前台时发送按键。每次启动后的第一次选词会丢首字母（`mao` 变成“m奥”），0.3.1 同样如此，与切换输入法的方式无关（`-Mode ime1 -KeepMode` 可复现），插件不处理输入法，因此只作记录。
- 安装器按插件摘要 `5b173e9d…` 识别 0.3.1，可直接升级。

## 0.3.1 全量校对与排版修订

- 完成全量 3,043 条译文与 91 张实机截图复核，修订 212 条文案并记录在 `data/revisions-0.3.1.json`，另在 `data/context.csv` 新增两条分场景用语（`callnow_pro` 区分 CallNow `$50` 档“专业版”，`quiz_next` 区分测验“下一题”与找回密码“下一步”）。
- `tools/format_checks.py` 新增两处显式豁免：`tmp:203` 去掉合并单行后不等的 `<size=78%>/<size=100%>` 标签以统一报纸报头字号，`yarn:PhoneChatProgram:line:ea272cb5` 修正原版误写的 `</b>` 起始标签。`data/layout.json` 新增 `extra:52` 移除句号前的孤立 `\r`。
- `src/LabelLayout.cs` 新增水平居中辅助 `CenterX`（保持垂直位置与英语往返可逆），修复 SecLink 横幅与绿气泡、四处偏左主标题、电子报推荐卡片间距、Lucille Ball 名言框边距、5Star 分类胶囊、Iris 作品集主标语、音频列表字号与结局开发者信件排版。同步重跑 `tools/make_faces.py` 重建三套字体子集（Pixel、Ink 达成 0 缺字）。
- 安装器按插件摘要 `49bdc4ca…` 识别 0.3.0，可直接升级。`qa/upgrade.ps1` 依次从 1.1.0、1.2.0、1.2.1、1.2.2、0.2.1、0.2.2、0.3.0 升级并撤销，`qa/installer/test.ps1` 新增 `upgrade030`。macOS 0.3.1 插件、词库与确定性 `Runtime.zip` 已在 Windows 交叉编译校验完毕，最终 DMG 需在 macOS 上运行 `macos/packaging/scripts/build_app.sh` 与 `build_dmg.sh` 封装。

## 0.3.0 游戏内语言键

- `src/LanguageKeys.cs` 在补丁就绪后挂一个隐藏的常驻对象（HideAndDontSave，每次场景加载时检查并重建），每帧读取旧版输入系统。F7 切换并保存语言，按住 F8 临时显示另一种语言，松开、失去焦点或对象销毁时恢复。按住 F8 时 F7 不生效；若此时点了开始界面的语言按钮，按钮的选择成为新的保存值，松开后不再撤回。游戏自己读取 F1（DebugConsole）、F9 和 F10（主场景里的 CodeAuditorOverlay），F2–F8 未被占用。F 键不产生 `Input.inputString` 字符，所以不会进入输入框或谜题答案。DebugConsole 的解锁动画用 `Input.anyKeyDown` 跳过，按 F7/F8 同样会跳过。
- 切换走 `Runtime.Apply`，与游戏语言按钮一样调用 `LocalizationManager.SetLanguageAndCode`。临时显示传 `RememberLanguage=false`，不写 PlayerPrefs，退出游戏时不需要恢复。`Refresh` 只由 I2 的 `OnLocalizeEvent` 触发：I2 下一帧改写完自己的文字后才选点阵、手写等装饰字体。之前语言按钮在 I2 改写前就刷新，浏览器标题“浏览器”往返一次后会丢失点阵字；这个时序问题在开始界面看不出来，游戏内切换才暴露。
- `YarnBridge.Bubbles` 在语言变化时重画已送达的聊天气泡和待选回复。气泡上的 `ChatMessageData` 保存行 ID，游戏自己从存档恢复聊天记录时也用它。插件按运行时送达（去掉角色名）和存档恢复（只去掉 Me:/Them:）两种格式、两种语言生成候选文字，只替换与其中之一完全相同的气泡。玩家答案、提示和被改写过的文字保持不变。`ChatMessage.text` 不改，所以存档里的聊天记录保持送达时的文字。聊天行都没有变量替换。Steam 好友聊天用 `ChatDialogueView`，不保存行 ID，不在此列。
- 0.3.0 未改译文，`zh-CN.json` 和三套字体与 0.2.2 逐字节相同，只有 `LilyCN.dll` 变化。`tools/review.py` 仍以 `data/revisions-0.2.2.json` 为改译来源，对照表标为 0.3.0，开头注明未改译文，改译和反馈条目注明来自 0.2.2。没有另建空的 `revisions-0.3.0.json`。
- 安装器按插件摘要 `8e5f63eb…` 识别 0.2.2，可直接升级。`qa/upgrade.ps1` 依次从 1.1.0、1.2.0、1.2.1、1.2.2、0.2.1、0.2.2 升级并撤销，`qa/installer/test.ps1` 新增 `upgrade022`。

## 0.2.2 玩家反馈修订

- `src/Answers.cs` 处理需要键入的谜题。原有英文答案全部照旧有效，判定只放宽、不收紧。聊天判定沿用游戏的整词规则，但把汉字当作词边界，并把全角字母数字和中文句号、顿号折成半角后比较，所以“答案是ohio吧”和“Ｏｈｉｏ”都能命中。纯英文输入的结果与原版逐字相同。
- `data/answers.csv` 列出额外接受的中文说法，`tools/catalog.py` 写入 `zh-CN.json` 的 answers。scope 为 chat 的词在 `SetCorrectAnswers` 时并入关键词。strip 的词命中后按表中英文拼写写回 `$stripCorrectAnswer`，因为剧本按英文原词分支。login 用于网页密码、Lily 的挚友测试、开始界面密码和“你是怎么找到这台电脑的”。help 让“帮助”“提示”等等同于 help。catalog 会核对 chat 与 strip 的英文词确实出现在游戏剧本的答案表里。
- 网页登录在原比较失败后再比一次：忽略空格和标点、折半角，并把“1968年4月8日”式日期转成月/日/年。“E.Tan”“e tan”“ＥＴＡＮ”因此等同于原表的 etan。
- 房间物品说明由 FlavorTextBox 读取场景模板的原文，0.2.1 漏了门、窗和拍立得三条。`data/ui.csv` 新增这三条，匹配时也试去掉首尾空白的原文。
- `src/LabelLayout.cs` 为玩家截图中的网页和弹窗增加规则。中文行高取自后备字体，比原版英文行高，固定大小的文本框会向下溢出。规则只在中文下启用自动缩放，必要时加底边距，让正文停在下一张图片、分隔线、计数栏或标题上方。`Above()` 按图形实际位置量出这段距离，推文与职责列表不写死坐标。
- `qa/Feedback.cs` 提供 feedback2、feedback4 两种验收模式（名称含 plain 时由 regression.ps1 改用普通字体）：直接调用游戏的判定函数核对答案、点开三处物品说明、逐屏截取反馈网页，并报告文字与文字、图片或所在面板的重叠。名称含 scan 的模式（如 feedbackpagesscan2）遍历场景内全部网页，先中文后英文各测一遍，只看中文独有的重叠。`qa/run.ps1` 新增 `-Timeout`，遍历时用 600 秒。
- 本轮修订见 `data/revisions-0.2.2.json`，`tools/review.py` 把 0.2.1 的修订改作历史说明。

## 0.2.1 排版与校对

- 译文由原始工作表和 `data/context.csv` 一起生成。场景用语仅在对象路径后缀和原文同时匹配时生效。录音播放栏引用曲目词条，歌曲 Secret 单独保留原文。`data/revisions-0.2.1.json` 记录本轮 65 条旧译与修订理由，`data/revisions.json` 保留内测版 1.2.1 的记录。测验结束时显示“重新开始”，电脑设置的标题和按钮各有一条“重启”规则。
- 中文界面优先保留英文控件原来的字形和排版。收件箱使用原版英文字体和中文后备字形，预览的制表符仅在渲染时换为日期列位置。聊天日期从游戏传入的日期值获取。任务栏在便笺单独打开时使用应用名，多文件时恢复组名。
- 运行 `python -X utf8 tools/review.py` 后，`docs/英中对照.md` 和 release 下的副本均可按编号检索。生成器核对源文本、编号、目录链接、表格列数与生成摘要。遇到含手写批注的 Markdown 会停止写入，请先将批注版移到其他文件名。
- `src/LabelLayout.cs` 依据对象层级选择短标签。桌面按按钮中心换算 TMP 边距，只调整文字可用区域和对齐。密集网页使用单独的字号上限，正文、聊天和输入框不套用桌面规则。切换英语时恢复原参数。
- `data/layout.json` 以稳定编号记录旧版译文、变更说明和可删除的换行序号。序号从 1 开始，CRLF 算一次。`tools/format_checks.py` 与 `tools/catalog.py` 比对删去获准换行后的全部受保护标记。仅调整中文列，删行清单与原始英文对应。新闻引语 `tmp:542` 中的 radio [club] 译为“广播社”。仅对该编号及这段原文豁免 [club]，其余标记照常检查。
- `data/display.csv` 收录游戏两段控制台内置文字和插件显示规则示例，用于校对。两段控制台命令来自游戏程序集，`src/Plugin.cs` 在播放前修正中文命令中的两个域名。只修改 CSV 不会改变控制台显示。运行 `python -X utf8 tools/review.py` 可核对目录、邮箱、全角成对符号、变量及标签，生成 `out/review.json` 和自带六张实机图的英中对照 HTML。附带的 evidence 已含全部六张图。
- `tools/review_book.mjs` 读同一份 JSON，需 Node.js 与 @oai/artifact-tool。工作目录为项目根目录。Excel 表仅用于筛选和填写意见，长文分段共用编号，原始富文本以 HTML 详情为准。不得直接把校对表写回游戏。

### 验收顺序

1. 先按下文构建译文和插件，检查新字是否需要重建字体子集，再用 `./tools/build.ps1 -TestProbe` 编译验收插件。运行 `python -X utf8 tools/package.py --stage` 暂存脚本和安装文件。正式游戏已安装上一版时，用 `./qa/installed.ps1 -Phase Before -Game $env:LILY_GAME` 记录游戏、补丁、存档和语言偏好的摘要。测试期间保持正式游戏关闭。
2. 备好隔离副本后运行 `./qa/regression.ps1`。默认清单已含 feedback2、feedback4，以及在普通字体下运行的 feedbackplain2、feedbackplain4。每次启动记录实际加载的六个文件摘要。proofShip2 和 proofplain2 覆盖设置、警告、任务栏、联系人、日期、收件箱、录音和会员页。活动组件测量实际网格，非活动组件使用独立复制的文字样式。
3. 另用 `./qa/run.ps1 -Mode proofPrevious2` 加载校验过的 1.2.0 文件，取得相同位置的基准截图。旧版不满足新检查的地方不计入新版通过数。保留 layoutBefore 对应的 1.1.0 历史桌面。
4. 在 `.private/installQA/game` 另备 246 个文件的隔离副本，运行 `./qa/upgrade.ps1` 测试脚本升级、撤销、独立启动和卸载。用 `./qa/installed.ps1 -Phase After -Game $env:LILY_GAME` 复核正式游戏，运行 `python -X utf8 tools/evidence.py` 汇总。
5. 运行 `./qa/installer/test.ps1`。通过后再次执行 After 核对，重新汇总证据，再依次运行 `python -X utf8 tools/review.py` 和 `python -X utf8 tools/package.py`。前者会优先嵌入本版截图，后者会比对通过 GUI 验收的 EXE 摘要。

## 文件定位

- `src/Plugin.cs` 负责 I2、语言按钮、启动偏好、TMP 字体、控制台语言判断。首场景前原始插件挂载对象可能被 Unity 销毁，生命周期由静态事件和 Harmony 回调维持。游戏内语言键另用 `src/LanguageKeys.cs` 自己创建的隐藏对象。
- `src/PeriodFonts.cs` 按实际字体家族、对象路径和语言选择点阵、手写或装饰字体。只在指定标签上为原版西文字体配对中文回退，不向全局回退列表插入装饰字体。已有配对的网页克隆共用同一个字体资源。原版使用 Noto 的语言按钮直接采用点阵字。
- `src/YarnBridge.cs` 按项目与行 ID 增加运行时简中表。仅在查表时将实际项目名中空格去掉，以匹配交接表 `PhoneChatProgram`。英文用原 provider 的 en-US 与 baseLocalization。缺行回退英文。未修改编译程序、元数据、变量、选项 ID 或原始 .yarn 文件。
- `src/Subtitles.cs` 处理场景、语音信箱及六类代码字幕。场景记录以类别、场景、path ID 分组。Unity 运行时没有直接给出序列化 path ID，插件按同场景、条数、逐行时间和英文 SHA-256 找唯一匹配对象。代码字幕以类名、时间和英文摘要绑定，VoiceNotePlayer 读取三套数组，另五类读取 AudioClip 字典。VoicePlayIris 单音轨的空第二轨登记增加边界检查。
- `src/Display.cs` 以 TMP 文本预处理器替换显示内容，输入字段的可编辑部分跳过。按场景、层级和原文摘要定位静态文本。克隆预制体兼容层级后缀。动态 UI 表按整句匹配，少量模板保留日期、管理员名和数字。画展邀请函的 [admin name] 在渲染时按直播模式设置替换，已填入的姓名保持原样。提示、日记、物件说明在游戏创建新文本时翻译。原文被其他脚本改写后可能无法匹配。
- `src/Bindings.cs` 对原版的空音频引用、歌曲按钮、空测验组件、重复注册的三个 Yarn 命令提供兼容处理。默认 `repairMissingBindings` 为 true。该开关只控制此文件的补丁。调试时可在译文 JSON 中关闭，重新安装前先留存自己的修改。
- `data/` 是 UTF-8 BOM 工作簿。用支持引号、内嵌 CR/LF 的 CSV 工具编辑，Python 读取时要用 `newline=''`。只修改目标译文字段，不要改原文、资源名、项目名、行号、路径、时间或标签。
- `out/coverage.csv` 给出全部 6,543 个非空 TMP 及来源分类，包含额外扫描到的片尾。用于定位和对照，非空匹配不代表已试遍所有显示状态。`evidence/0.2.1/tmp-audit.json` 记录 4,652 处专项核查，以场景和 path ID 为键。
- `tools/preview.html` 是本地对照页模板，本版实机截图由 `tools/evidence.py` 单独汇集到 release 目录，版本切换页面由 `tools/proof_gallery.py` 生成。`tools/LilyCN.ps1` 保留作为原有命令行安装和历史兼容测试工具。正式 EXE 自包含，无需调用 PowerShell。`qa/` 只供开发验收，严禁将 LilyProbe.dll、验收目录、隔离用的 app.info、globalgamemanagers 或 steam_appid.txt 复制到玩家目录。

## 构建

用 PowerShell 7 在维护包根目录运行。实测 .NET SDK 10.0.401、Python 3.14、UnityPy 1.25.4、TypeTreeGeneratorAPI 0.0.10。准备原交接目录和同版本游戏。在维护包 `deps` 取官方 BepInEx ZIP，放进维护包的 `.private\deps`。如已安装同版本加载器，也可直接用 `-Loader` 指向包含 BepInEx 子目录的游戏根目录。

```powershell
$env:LILY_REA = 'D:\Documents\Some game REAs\lily-world-XD-rea'
$env:LILY_GAME = "F:\Steam\steamapps\common\lily's world XD"
$zip = '.private\deps\BepInEx_win_x64_5.4.23.6.zip'
New-Item -ItemType Directory -Force -Path .private\deps
Copy-Item -LiteralPath .\deps\BepInEx_win_x64_5.4.23.6.zip -Destination $zip
Get-FileHash -LiteralPath $zip
Expand-Archive -LiteralPath $zip -DestinationPath .private\deps\5.4.23.6
python -X utf8 tools\scan.py
python -X utf8 tools\catalog.py
.\tools\build.ps1 -Game $env:LILY_GAME
python -X utf8 tools\package.py --stage
```

先核对依赖说明中的下载包 SHA-256。扫描器只解析文件，不会写回。必须从原交接目录导入 `scripts/unity_tt.py` 的 `nodes_from_json` 和 `parse_object` 处理 MonoBehaviour。扫描用的引擎版本固定为 2022.3.62f2。构建脚本使用 SDK 自带 Roslyn 编译器，引用游戏目录内的托管 DLL、BepInEx.dll 和 0Harmony.dll。最终运行文件在 `out`。打包前要针对新构建重新验收并更新记录，旧测试数据不能用于证明新版效果。

## 字体维护

`faces` 已含本版三个子集及授权文本，安装包重建时不用联网。使用 `python -X utf8 tools/font_map.py` 可在 `.private/font-map.csv` 重建 6,944 个 TMP 元素的原字体、I2 副词条、层级及字号索引。与其它解析工具一样，MonoBehaviour 使用交接的自定义 reader。

子集需要调整时，使用 Python fontTools 4.69.1。将依赖说明中的原版字体和许可证放入 `.private/type`。缝合像素字体的 ZIP 命名为 `pixel.zip`，文楷和快乐体文件为 `LXGWWenKai-Medium.ttf`、`ZCOOLKuaiLe-Regular.ttf`，相应 OFL 文本为 `LXGWWenKai-OFL.txt`、`ZCOOLKuaiLe-OFL.txt`。先生成新译文 JSON，再运行 `python -X utf8 tools/make_faces.py`。原版文件摘要和改名字体的子集摘要在 `faces/subsets.json`。字体本体与授权文本同时交付，不要只取 TTF。

字体实测用 `facesenglish`、`facesplain`、`facesY2K` 三种模式。`facesplain` 之前仅在隔离副本的插件目录创建 `plain-fonts.txt`，该轮结束后移走再测 `facesY2K`。使用 TMP 字符信息核对每个样本的实际渲染字体。截图和可核对的文字见 `docs/FONT-PREVIEW.md`。维护包的 `qa/FontChecks.cs` 含这些用例。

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
| context.csv | id 区分场景，suffix 和 en 一起定位，ref 可引用 i2 词条以共用译名 |
| clues.csv | 用上述各表的编号定位，assist 与 plain 为同一位置的两种写法 |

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
.\qa\run.ps1 -Mode keys2
.\qa\run.ps1 -Mode keys4
.\qa\keys.ps1
```

`keys2`、`keys4` 暂停按键监听，用 `LanguageKeys.Step` 逐帧模拟按键，比较按住 F8 前后每个可见文字的内容、字体、实际字号和文本框。`keys2` 另测手机聊天气泡和待选回复。`assist2`、`assist4`、`assistpagesA2`、`assistpagesB2`、`assistpagesA4`、`assistlogin2`、`assistlogin4` 检查中文线索和辅助模式。批处理模式没有窗口，收不到键盘，所以 `qa/keys.ps1` 用 `run.ps1 -Windowed` 以窗口方式启动副本，向游戏窗口投递 F6、F7、F8 的按键消息。投递消息不占用桌面键盘，但游戏窗口会在屏幕上出现约一分钟。整站扫描 `feedbackpagesscan2/4` 需要 `-Timeout 600`，`regression.ps1` 不传这个参数，要单独运行。

验收会调用 Unity UI 事件、按索引进入场景、切换游戏内部网页状态并播放媒体，自动退出。每次先归档上次的测试存档，以免重置菜单重定向影响其他用例。语言偏好跨进程保留。测试结果写到副本的 `checks` 子目录。请检查 `*-assert.log`、`*-bep.log`、`*-player.log` 和 PNG，特别注意 `FAIL`、`Exception`、`PROBE END` 以及是否真实渲染。独立安装和回滚另用一份隔离副本，安装后通过 `qa/smoke.ps1` 只加载正式插件。原版对照用例使用 `stockEn`，不加载正式插件。`qa/poc.py` 是最初 5 条试验用的历史数据生成脚本，不能用于正式构建。
