Lily CN 0.4.0 · lily's world XD 简体中文补丁（macOS 安装器）

适用于 Steam 版 lily's world XD 2.0，Build 27263652。

【安装】
1. 在 Steam 安装原版游戏，然后退出游戏。
2. 双击打开本磁盘映像里的“安装 Lily CN 中文补丁”。
   第一次打开时 macOS 可能提示无法验证开发者，见下方“安全提示”。
3. 安装器会自动找到游戏，检查 8 个游戏文件和原版应用签名，然后点“安装”。
   找不到时点“选择游戏…”，选 Steam 的 lily's world XD 文件夹或其中的 lily's world XD.app。
4. 安装完成后设置一次 Steam 启动选项：
   在安装器完成页点“复制”，然后打开 Steam › 库 › 右键 lily's world XD › 属性… › 通用 › 启动选项，
   粘贴并关闭窗口。复制的是一整行，带引号和脚本的完整路径，默认安装位置时是：
       "/Users/你的用户名/Library/Application Support/Steam/steamapps/common/lily's world XD/run_bepinex.sh" %command%
   Mac 版 Steam 不会在游戏文件夹里查找 ./run_bepinex.sh，所以只写 ./run_bepinex.sh %command% 会导致游戏无法启动。
5. 从 Steam 启动游戏。已保存英语时，在开始页或主菜单左下角切换到简体中文。
   游戏内按 fn+F7 切换中英文并保存；按住 fn+F8 临时查看另一种语言，松开恢复。
   解谜线索默认只显示中文，可直接用中文作答，英文答案同样有效。
   按 fn+F6 开关辅助模式，开启后线索旁会显示英文原词，选择会保存。
   （Mac 键盘的 F6、F7、F8 默认是功能键或媒体键，所以要同时按 fn。）

【安装器写入了什么】
只在游戏文件夹（与 lily's world XD.app 同级）写入：
  run_bepinex.sh、libdoorstop.dylib、.doorstop_version、changelog.txt、
  BepInEx/core（BepInEx 6.0.0-be.793）、BepInEx/plugins/LilyCN（插件、译文和字体）
以及安装记录 .lilycn-install-record.json。不会改动 lily's world XD.app 及其签名、存档或其他插件。
同名旧文件会先备份到 ~/Library/Application Support/LilyCN/Installer/backups/。
日志：~/Library/Logs/LilyCN/installer.log（安装器里点“打开日志”）。

【更新、卸载、回滚】
再次打开安装器即可查看状态、更新或修复。
点“卸载…”删除本安装器写入的文件，并恢复安装前被替换的文件。
然后在 Steam 启动选项里删掉包含 run_bepinex.sh 的那一行，游戏恢复原版英文。
（用“自动写入”设置过的启动选项，卸载时会在 Steam 退出的情况下自动恢复。）
“回滚…”会回到最近一次安装之前的状态。
卸载请用安装器，不要只靠 Steam 的“验证游戏文件完整性”：它通常不会删除游戏以外新增的文件。

【自动写入启动选项（实验性，默认不用）】
安装器可以在 Steam 完全退出时改写 Steam 用户配置 localconfig.vdf 中本游戏的启动选项，
写入前备份原文件，卸载时恢复原值。Steam 运行时不会改动。手动粘贴同样可靠。

【安全提示】
本安装器只做了本地临时签名（ad-hoc），没有 Apple Developer ID 签名，也没有经过 Apple 公证。
首次打开时如果提示“无法验证开发者”或“已阻止打开”：
  在 Finder 中按住 Control 点按安装器 › 打开；或到 系统设置 › 隐私与安全性，点“仍要打开”。
请只从可信的发布页下载，并核对 SHA256SUMS.txt 中的摘要。不要关闭系统的安全保护。
安装器包含 Apple Silicon（arm64）和 Intel（x86_64）代码；本版只在 Apple Silicon 上实测。

【许可】
BepInEx、UnityDoorstop、HarmonyX、MonoMod、Mono.Cecil 等第三方组件的许可见“许可与来源”文件夹。
补丁字体子集的许可见 Font-Licenses.txt。lily's world XD 的版权归原作者所有，本补丁不包含游戏文件。
