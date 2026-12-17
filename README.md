# lily's world XD 简体中文补丁 1.1.0

适用版本为 Steam Windows x64 版 2.0，Unity 2022.3.62f2 Mono。运行包可离线安装，不需要 Python 或 .NET SDK。请保留原版游戏，通过 Steam 正常启动。

## 1.1.0 的字体变化

- **桌面和小游戏**沿用老电脑界面的点阵感。覆盖图标、部分窗口标题栏、控制台、语言按钮和鼠标迷宫。
- **Lily 的博客**使用手写体，标题和星座页用更圆润的装饰字。中英混排尽量保留原版英文字形、歌曲名称、颜色和表情。
- **聊天正文、警告和字幕**保留便于阅读的字体。英文贴图标题、Logo 和视频画面均未替换。游戏自己的 Noto Sans SC 继续兜底。
- 字体随插件加载，不用安装到 Windows。若喜欢 1.0.0 的普通字体，请在退出游戏后在 `BepInEx\plugins\LilyCN` 新建空文件 `plain-fonts.txt`，再开游戏。移走或重命名该文件后重启即可恢复新版。这个文件由玩家管理，卸载时会保留。

**从 1.0.0 升级**时，先退出游戏，用原版补丁目录里的 `Uninstall.cmd` 卸载旧补丁，再运行新版的 `Install.cmd`。如果从未安装过，直接执行下面的安装步骤。不要把两个版本的 DLL 同时放进游戏。新版与 1.0.0 的译文数据相同。

## 安装

1. 退出游戏。把 `LilyCN-1.1.0.zip` 完整解压到游戏目录以外的普通文件夹，保持 `payload` 与三个命令文件的相对位置。默认备份盘至少预留 4 GB，装有其他模组时需要更多空间。
2. 双击 `Install.cmd`，在提示处粘贴包含游戏 EXE 的文件夹路径并回车。也可以把这个文件夹拖到 `Install.cmd` 上。本机路径为 `F:\Steam\steamapps\common\lily's world XD`。
3. 等待备份和校验结束。看到“已完成文件安装”后，从 Steam 正常启动。左下角有两个语言按钮。未保存过语言时默认使用简体中文。已经选过英语的用户点一次左边的 `Chinese` 即可，切回英语点右边的“英语”。
4. 需要复核文件时，退出游戏，运行 `Verify.cmd` 并提供同一个游戏目录。文件校验和游戏画面验收分别进行。

安装器会校验 EXE 和主程序集。全新安装写入 BepInEx 5.4.23.6 x64 Mono。已有可用的 BepInEx 5.4.x 和 Harmony 时沿用原加载器。检测到同名插件、无法识别的加载器或路径链接时会停止，避免覆盖现有文件。已有补丁请先卸载旧版。建议以普通用户身份运行。

如命令窗口关闭过快，可在解压目录中打开 PowerShell，逐行运行所需操作。企业设备若限制脚本，按本机策略处理，不必更改系统执行策略。

```powershell
$game = "F:\Steam\steamapps\common\lily's world XD"
.\LilyCN.ps1 Install -GameDir $game
.\LilyCN.ps1 Verify -GameDir $game
```

需要把备份放在别的盘时，给所有命令追加同一个 `-BackupRoot "D:\LilyCN-Backups"`。备份目录必须位于游戏目录之外。

## 怎么确认

- 打开 `BepInEx\LogOutput.log`，检查 `Loading [Lily CN 1.1.0]`、`I2 text=352/352` 和 `missing=0`。主场景加载后可看到各 Yarn 项目、字幕和场景编号。
- 开始界面应显示“直播模式设置”。点开设置和直播模式说明，检查文字与按钮有无重叠。来回切换后退出，重开检查是否记住选择。
- 聊天中的名字、用户名、链接、歌曲、谜题字母和数字可能保留英文。需要键入答案时沿用游戏的英文关键词和原密码格式。输入 `help` 的提示已翻译。
- 已显示的存档历史、玩家输入和图像内烘焙文字可能仍保留原文。已有档建议先另存，不要为切换语言重置进度。实测范围、发现的问题和未覆盖部分见 `TESTS.md`。

## 卸载和恢复

退出游戏，双击 `Uninstall.cmd`，输入安装时的同一目录。PowerShell 等价命令如下。

```powershell
.\LilyCN.ps1 Uninstall -GameDir "F:\Steam\steamapps\common\lily's world XD"
```

- 安装时先复制游戏文件、游戏存档及偏好到 `%LOCALAPPDATA%\LilyCN\Backups\日期-编号`，用 SHA-256 核验。记录保存在备份中的 `baseline.csv`、`install.json` 和插件目录中的 `install.json`。请保留这两份安装记录。
- 卸载时将本次安装的文件移到备份中的 `removed`，并尝试恢复安装前的 I2 语言键。玩家在此期间取得的新进度和其他偏好会保留。空目录可能保留。已有加载器会保留。安装后另加过其他插件时，也会保留它们依赖的加载器。
- 手动改过译文时，先另存自己的修改。安装器会拒绝处理哈希变化的文件。把这些文件移到游戏目录外再卸载，或先从同版安装包还原它们。
- 若安装记录丢失，可先把 `BepInEx\plugins\LilyCN` 整个移到游戏目录外。若要恢复原版且确认 BepInEx 是此次新增、没有其他插件依赖它，再把此次新增的 `winhttp.dll`、`doorstop_config.ini`、`.doorstop_version` 和 BepInEx 目录移到备份区。不要移动原有加载器或其他模组。若原版仍启动为残缺中文，请在移走补丁前先切回英语。
- 仅当确实需要回退存档时才使用备份中的 `save` 和 `preferences.reg`。恢复旧存档会丢失之后的新进度，请先单独保存现状。不要把旧注册表整体导入当作常规卸载操作。若原版文件哈希异常，可从原始备份恢复对应文件或使用 Steam 的“验证游戏文件完整性”。

## 包内内容

`payload\LilyCN.dll` 和 `payload\zh-CN.json` 是运行插件与译文。另有三个 LilyCN 字体子集及 `Font-Licenses.txt` 授权文本。安装后它们位于 `BepInEx\plugins\LilyCN`。加载器以原始 ZIP 随包提供，依赖说明见 `DEPENDENCIES.md`。运行时使用三个附带的中文显示字体和游戏内原有字体，原始游戏程序集、场景、素材、Yarn 源文件均不写回。

`LilyCN-1.1.0-source.zip` 是单独的维护包，含源代码、可编辑工作簿、校验工具、测试记录和截图。解压维护包后打开 `evidence\preview.html`，可离线切换五个页面的三种语言和字体模式，所用 PNG 须与 HTML 放在同一目录。包含剧情及谜题剧透，仅供本地交接，不要公开上传。
