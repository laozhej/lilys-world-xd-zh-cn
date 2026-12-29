# Steam 社区指南发布底稿（简体中文补丁 + 全流程防剧透攻略）

> **作者发布说明（本段无需复制到 Steam）**
> - **建议语言**：简体中文（Simplified Chinese）
> - **建议分类勾选**：`流程攻略 (Walkthroughs)`、`成就 (Achievements)`、`秘密 (Secrets)`、`模组或配置 (Modding or Configuration)`
> - **推荐上传的配图**（均不含剧透，可在 Steam 指南编辑页上传并插入第 1 节）：
>   - `evidence/0.4.0/desktop.png`（汉化后桌面预览）
>   - `evidence/0.4.0/boot.png`（开始界面与直播模式设置）
>   - `evidence/0.4.0/blog.png`（Lily 博客手写体中文效果）
> - **版本说明**：下文按 `v0.4.0` 编写，谜题线索以该版默认显示的中文为准。下载链接全部指向 GitHub 仓库主页与 `/releases/latest`（自动跳转最新公开版）。以后发布新版时，同步更新第 1 节中的版本号。
> - **复制方式**：下文已按 Steam 指南编辑器格式划分为 **指南标题 / 指南简介 / 15 个章节**，每个章节正文均为纯 Steam BBCode，可直接逐节复制粘贴。文中所有解谜线索、密码、剧情转折与结局细节均已使用 `[spoiler]...[/spoiler]` 隐藏。

---

## 指南标题（Guide Title）

```text
《lily's world XD》简体中文汉化补丁 + 全流程防剧透图文攻略（含双结局/全成就）
```

## 指南简介（Guide Description）

```text
本指南由《lily's world XD》非官方简体中文补丁（Lily CN）作者整理编写，旨在帮助中文玩家顺畅体验这款千禧年复古桌面心理恐怖/解谜游戏。

指南前半部分提供简体中文补丁（支持 Windows 与 macOS）的介绍、安装/卸载教程及中文解谜输入技巧；后半部分为从开局到通关的完整全流程攻略与 7/7 全成就、双结局指南。所有剧情转折、解谜线索与密码答案均已打上防剧透黑条，请按需悬停查看。
```

---

## 章节 1

### 章节标题
```text
一、简体中文补丁简介与下载（Windows / macOS）
```

### 章节正文（Steam BBCode）
```bbcode
[h1]《lily's world XD》非官方简体中文补丁（Lily CN）[/h1]

[b]Lily CN[/b] 是为 Steam 版 [url=https://store.steampowered.com/app/3195580/]lily's world XD[/url] 制作的非官方简体中文汉化补丁（当前最新版：v0.4.0，适配游戏 2.0 版本，支持 [b]Windows 64 位[/b] 与 [b]macOS[/b]）。补丁开源免费，不含任何游戏本体文件，请先在 Steam 购买并安装原版游戏。

[i]（发布前可在此处插入 1~2 张无剧透的汉化桌面实机截图）[/i]

[h2]补丁主要特性[/h2]
[list]
[*][b]全场景文本汉化[/b]：完整翻译开始菜单、复古桌面、即时通讯与 SecLink 剧情对话、日记、邮件、游戏内全部网页，以及影音视频、语音录音和电话语音信箱字幕。
[*][b]三套千禧年风格中文字体[/b]：桌面与小游戏采用点阵像素风，Lily 博客采用手写体与圆润装饰字，聊天正文与字幕保持清晰易读，并尽量保留原版英文账号、歌名与排版质感。支持一键切换回普通字体。
[*][b]游戏内随时中英切换[/b]：无需退回主菜单，游玩中按 [b]F7[/b] 随时切换并记住中英文；[b]按住 F8[/b] 临时显示另一种语言对照原文，松开即恢复。
[*][b]可以全程用中文解谜[/b]：谜题线索默认只显示中文，看到什么就输入什么；英文原答案同样有效。中文日期格式（如「XXXX年X月X日」）、全角字母/标点都能识别，在聊天中输入「帮助」「提示」可获取已汉化的解谜提示。
[*][b]辅助模式[/b]：按 [b]F6[/b] 可在线索旁显示英文原词，方便对照英文攻略，再按一次关闭。
[*][b]独立图形安装器，安全可回退[/b]：不写回原版游戏程序集或资源文件，支持自动识别游戏与存档目录、自动备份、SHA-256 校验、平滑升级与一键卸载。
[/list]

[h2]官方开源地址与下载[/h2]
[list]
[*][b]GitHub 项目主页与详细说明[/b]：[url=https://github.com/laozhej/lilys-world-xd-zh-cn]https://github.com/laozhej/lilys-world-xd-zh-cn[/url]
[*][b]最新版补丁下载（Windows 安装器 / macOS DMG）[/b]：[url=https://github.com/laozhej/lilys-world-xd-zh-cn/releases/latest]前往 GitHub Releases 最新版页面[/url]
[/list]

[quote][b]提示[/b]：GitHub 仓库中的源码、校对表及实机测试截图包含大量剧情与谜题剧透，未通关前请直接前往 Releases 页面下载安装包即可。[/quote]
```

---

## 章节 2

### 章节标题
```text
二、补丁安装、升级与卸载教程
```

### 章节正文（Steam BBCode）
```bbcode
[h1]Windows 安装与使用（推荐）[/h1]
适用系统：Windows 10 / 11（64 位），Steam Windows 版 2.0。安装器为离线独立程序，无需命令行、联网、Python 或 .NET SDK。

[olist]
[*][b]下载并运行[/b]：请先完全退出游戏，从 Releases 页面下载 [b]LilyCN-x.x.x-Setup.exe[/b]（建议放在游戏目录之外），双击运行。（若下载的是 ZIP 压缩包，请先完整解压再运行其中的同名 EXE。）
[*][b]确认路径[/b]：安装器会自动检测 Steam 游戏目录（含 [b]lily's world XD.exe[/b]）和存档目录。如未自动识别，可点击「浏览…」，或直接将游戏 EXE / 存档文件夹 / .es3 存档文件拖入对应输入框。首次游玩尚未生成存档时，勾选「首次游玩，尚无存档」。
[*][b]备份与安装[/b]：确认备份目录（建议预留至少 4 GB 空间，勿与游戏/存档目录互相包含），点击「安装补丁」或「更新补丁」，等待备份与文件校验完成。写入期间请勿强制关闭窗口。
[*][b]启动游戏[/b]：通过 Steam 正常启动游戏即可。若此前保存了英文偏好，可在开始菜单左下角点击 [b]Chinese[/b]，或在游戏内按 [b]F7[/b] 切换为简体中文。
[/olist]

[b]Windows 升级与卸载[/b]：
[list]
[*][b]旧版升级[/b]：0.1.1（原标 1.1.0）及以上版本均可直接运行新版安装器点击「更新补丁」，保留存档与语言设置，也可随时「撤销升级」；若是首版 0.1.0（原标 1.0.0），请先卸载旧补丁再安装新版。
[*][b]一键卸载[/b]：退出游戏后打开同一安装器，确认路径后点击「卸载补丁」，即可干净移除补丁文件并保留你的新进度与其他模组。
[/list]

[hr][/hr]

[h1]macOS 安装与使用（DMG 安装器）[/h1]
适用系统：macOS 12 及以上（已在 Apple Silicon Mac 实测，Intel Mac 未实测），Steam 版 2.0。请勿与 Windows 版 EXE 或旧版 0.2.1 独立启动器混用。

[olist]
[*][b]打开安装器[/b]：退出游戏，下载并打开 [b]LilyCN-x.x.x-macOS-unsigned.dmg[/b]，双击运行「安装 Lily CN 中文补丁」。
[*][b]首次安全提示[/b]：由于非官方安装器未经 Apple 公证，首次打开如提示「无法验证开发者」，请在 Finder 中按住 Control 点击安装器选择「打开」，或前往「系统设置 › 隐私与安全性」点击「仍要打开」。
[*][b]执行安装[/b]：安装器会自动定位游戏并校验 8 个关键文件，点击「安装」（若未找到请点「选择游戏…」指定 Steam 游戏目录或 .app）。
[*][b]配置 Steam 启动选项（仅需设置一次）[/b]：安装完成后点击界面上的「复制」，随后在 Steam 中右键 [b]lily's world XD › 属性… › 通用 › 启动选项[/b]，粘贴复制的整行内容（带引号的完整路径，切勿简写为相对路径）：
[/olist]

[code]"/Users/你的用户名/Library/Application Support/Steam/steamapps/common/lily's world XD/run_bepinex.sh" %command%[/code]

[olist]
[*][b]升级[/b]：已用 DMG 安装过 0.3.0 的玩家，退出游戏后打开新版 DMG，点击更新即可，启动选项无需重新设置。
[*][b]启动与卸载[/b]：从 Steam 正常启动游戏即可。卸载时再次打开 DMG 安装器点击「卸载…」，然后删除 Steam 启动选项中的上述命令即可恢复原版英文。
[/olist]

[hr][/hr]

[h2]安全提示与普通字体切换[/h2]
[list]
[*][b]安全提示[/b]：本补丁为个人非官方开源项目，未使用商业代码签名证书，Windows SmartScreen 或杀毒软件可能会拦截提示。请务必只从上述官方 GitHub Releases 页面下载，必要时核对附带的 [b]SHA256SUMS.txt[/b]。
[*][b]切换普通无装饰字体[/b]：若更习惯普通黑体字，可在退出游戏后，于游戏目录的 [b]BepInEx\plugins\LilyCN[/b] 文件夹内新建一个名为 [b]plain-fonts.txt[/b] 的空文本文件再启动游戏；删除该文件即可恢复千禧年装饰字体。
[*][b]如何确认安装成功[/b]：进入开始界面时应显示「直播模式设置」。也可查看游戏目录下的 [b]BepInEx\LogOutput.log[/b]，确认包含 [b][noparse]Loading [Lily CN ...][/noparse][/b] 与 [b]missing=0[/b]。
[/list]
```

---

## 章节 3

### 章节标题
```text
三、游玩须知、快捷键与防剧透说明（无剧透）
```

### 章节正文（Steam BBCode）
```bbcode
[h1]游玩前必读（无剧透）[/h1]

[h2]1. 补丁快捷键[/h2]
[list]
[*][b]F6[/b]：开关辅助模式。开启后，谜题线索旁会显示英文原词。默认关闭，选择会保存；显示英文时此键不起作用。
[*][b]F7[/b]：在简体中文与英语之间切换并保存设置。
[*][b]按住 F8[/b]：临时显示另一种语言（中文模式下按住即可随时核对英文原文），松开立刻恢复。
[*][b]笔记本与 Mac 用户[/b]：若功能键默认控制音量/亮度，请同时按下 [b]Fn[/b]，例如 [b]Fn + F6 / Fn + F7 / Fn + F8[/b]。游戏自带的 [b]F1（控制台）[/b]、[b]F9[/b]、[b]F10[/b] 不受影响。
[/list]

[h2]2. 解谜输入小贴士[/h2]
[list]
[*][b]直接用中文作答[/b]：线索默认只显示中文，把看到的中文答案输进去就行。英文关键词、密码与美式日期也全部有效，两种写法在辅助模式开或关时都能用。中文日期格式（如「XXXX年X月X日」）以及全角字母、标点会自动识别。
[*][b]照原样输入的内容[/b]：人名、用户名、邮箱、网址和编号没有翻译，请按画面上的拼写输入。
[*][b]拼音输入法小毛病[/b]：Windows 微软拼音在每次启动游戏后第一次打字时，首字母可能直接上屏，没有进入候选框，删掉重打即可。登录密码显示为星号，看不出打错，提示密码错误时请再输一次。
[*][b]随时向同伴求助[/b]：聊天解谜卡关时，可以直接发送「[b]帮助[/b]」或「[b]提示[/b]」（英文 [b]help[/b] 也行），对方会给出已汉化的解谜线索。
[*][b]关于未替换的画面文字[/b]：直接画在图片、Logo 或视频里的文字大多仍是英文。需要从这些图片里找答案时，下文对应章节会注明；与 Iris 即时通讯期间也可以发送「帮助」查看中文说明。
[*][b]关于「真实邮箱」与「美国电话」环节[/b]：游戏中期会出现需要发真实邮件或拨打美国电话的破墙桥段。[b]国内玩家完全无需准备海外邮箱或拨打国际长途！[/b]对话中都有内置替代选项，全部可以在游戏内完成，详见第八章。
[/list]

[h2]3. 直播/隐私设置与光敏提醒[/h2]
[list]
[*][b]破第四面墙与隐私开关[/b]：本作包含心理恐怖及打破第四面墙的演出，可能会读取电脑账户名、Steam 好友名或调用摄像头等。如需直播、录屏或介意隐私访问，请务必在开始界面的「[b]直播模式设置[/b]」中按需关闭相关项。
[*][b]内容与光敏警告[/b]：游戏包含闪烁画面、突发惊吓（Jumpscare）以及涉及容貌焦虑、进食障碍、精神控制/邪教等沉重题材，请不适者谨慎游玩。
[/list]

[h2]4. 本攻略防剧透阅读方式[/h2]
下文所有章节标题均尽量避免剧透。每一关的[b]推理线索[/b]与[b]最终答案[/b]都分别用黑条遮挡：
[list]
[*]只想看一点思路提示，请仅悬停查看正文中的线索黑条；
[*]已经卡死想直接抄答案，可直接悬停查看每步末尾的[b]密码 / 答案[/b]黑条。
[/list]
```

---

## 章节 4

### 章节标题
```text
四、序章：登录电脑与开启调查
```

### 章节正文（Steam BBCode）
```bbcode
[h1]1. 首次进入游戏（开机密码）[/h1]
打开游戏后，登录界面会要求输入密码，点击提示可以看到：「我最喜欢的动物是什么？」（Hint: What is my favorite animal?）。
[list]
[*]线索位置：[spoiler]在登录页本身或 Lily 的个人资料/博客里都能看出她非常喜欢猫。[/spoiler]
[*]登录密码：[spoiler][b]cat[/b]（汉化补丁同时识别：[b]猫[/b]）[/spoiler]
[/list]

[h1]2. 初步浏览桌面与触发剧情[/h1]
进入 Lily 的旧笔记本桌面后，可以先自由浏览「日记（Journal）」「邮件（Email）」「照片（Photos）」「音频（Audio）」「回收站（Recycle Bin）」以及「浏览器（Browser）」中的网页，熟悉故事背景。

[list]
[*][b]可选成就小插曲（换装游戏）[/b]：打开桌面上的 [spoiler]日记（Journal）[/spoiler]，翻到日期为 [spoiler]1/5[/spoiler] 的日记，里面有一个链接 [spoiler]girlygames.com/dressup[/spoiler]。现在或之后都可以点开通关这个换装小游戏来拿成就（详见第十四章）。
[*][b]推进主线的方法[/b]：多翻看 Lily 的桌面文件、邮件和博客，并尝试破解下两章的「复习指南」文件夹与「Palster」社交账号。
[*][b]首次遭远程入侵提问[/b]：在探索过程中，电脑会出现异常并向你发问：「[spoiler]你是怎么找到这台笔记本电脑的？（How did you find this laptop?）[/spoiler]」
[*]推理线索：[spoiler]翻看「邮件」里的开头信件，或者注意开局背景设定——这台旧电脑是你从垃圾箱（dumpster / trash）里捡到的。[/spoiler]
[*]回答关键词：[spoiler][b]dumpster[/b] 或 [b]trash[/b]（汉化补丁同时识别：[b]垃圾[/b]、[b]废品[/b]）[/spoiler]
[/list]
```

---

## 章节 5

### 章节标题
```text
五、破解「复习指南（Study Guide）」文件夹
```

### 章节正文（Steam BBCode）
```bbcode
桌面上有一个名为「[b]复习指南（Study Guide）[/b]」的加密文件夹。解开它不仅能读到关键日记，还能解锁对应 Steam 成就。

[h2]解谜步骤[/h2]
[olist]
[*]打开浏览器，进入 Lily 的博客（[spoiler]lilysworldxd.com[/spoiler]）。
[*]按博文里的提示操作：[spoiler]点击右上角/侧边的「自己换背景色！！！」功能，更换博客的背景颜色，隐藏在同色背景里的链接就会显现出来[/spoiler]。
[*]点击显现的链接（[spoiler]lilysworldxd.com/studyguidepassword[/spoiler]），页面会显示一条带表情符号的密码提示：[spoiler]我（外星人）（派对）的（西瓜）[/spoiler]。
[*]回到 Lily 的博客首页、博文与「关于我（About Me）」页面仔细观察：[spoiler]文章里有些汉字被这几个表情符号替换了，一个表情代替一个字——外星人 = 最（如「我最讨厌上学」「我最大的梦想」），派对 = 爱（如「我爱唱歌」「亲爱的读者们」），西瓜 = 书（如「看书」「出书」）[/spoiler]。
[*]把字填回去，完整提示是：[spoiler]我最爱的书[/spoiler]。（按 F6 开启辅助模式，或切换到英文时，会显示原版的字母谜题：[spoiler]外星人 = b，派对 = o，西瓜 = k，拼出 book[/spoiler]。）
[*]前往「即时通讯」翻看与 [spoiler]Iris（irislovesdogs）[/spoiler] 最早的聊天记录（一直往上翻到 [spoiler]2003年12月15日[/spoiler]），或查看 Lily 的 [spoiler]Palster 个人简介[/spoiler]，就能找到她最喜欢的书名。
[/olist]

[b]文件夹密码[/b]：[spoiler][b]追风筝的人[/b]（英文 [b]kiterunner[/b] 或 [b]the kite runner[/b] 同样有效）[/spoiler]
```

---

## 章节 6

### 章节标题
```text
六、登录 Lily 的 Palster 账号
```

### 章节正文（Steam BBCode）
```bbcode
在浏览器中打开 [b]Palster[/b]（[spoiler]palster.com[/spoiler]），需要登录 Lily 的账号才能看到她的好友动态和隐藏留言。

[h2]解谜步骤[/h2]
[olist]
[*]打开桌面上的「邮件（Email）」，找到 [spoiler]草稿（Draft）里标题为「Palster 密码（palster password）」的邮件[/spoiler]。
[*]登录邮箱就是发件人栏里的 Lily 邮箱：[spoiler]lilypad088@hotmail.com[/spoiler]。
[*]草稿正文给出了密码公式：[spoiler]我暗恋的人的名字 + 我家猫的年龄（my crush's name + my cat's age）[/spoiler]。
[*][b]查找暗恋对象的名字[/b]：翻看 [spoiler]Lily 与 Iris 的聊天记录、加密日记，或打开「音频」听一段名为「Iris，这段我要删了！（IRIS I'M DELETING THIS）」的录音[/spoiler]，即可得知她暗恋的是 [spoiler]Alex[/spoiler]。
[*][b]计算猫咪 Dumpling 的年龄[/b]：打开 Lily 博客里的「[spoiler]关于我（About Me）[/spoiler]」，可以看到妈妈是在 [spoiler]1993 年[/spoiler]把小猫 Dumpling 抱回家的；再对照 Lily 最新博文的年份（[spoiler]2004 年[/spoiler]），相减得出猫咪年龄为 [spoiler]11 岁（2004 - 1993 = 11）[/spoiler]。
[/olist]

[b]登录邮箱[/b]：[spoiler][b]lilypad088@hotmail.com[/b][/spoiler]
[b]登录密码[/b]：[spoiler][b]alex11[/b][/spoiler]
```

---

## 章节 7

### 章节标题
```text
七、解锁 SecLink 聊天室与旧博客暗码
```

### 章节正文（Steam BBCode）
```bbcode
[h1]1. 解锁 SecLink 私密聊天室[/h1]
登录 Lily 的 Palster 主页后，往下翻可以看到 [spoiler]Iris[/spoiler] 留下的一条评论，附带私密聊天网站 [spoiler]seclink.com[/spoiler] 的链接，提示为：[spoiler]「去看看咱俩聊天记录里的歌单 ;) 提示：你的照片里，我最喜欢的那张是哪天拍的？」[/spoiler]

[olist]
[*]回到桌面「即时通讯」，翻看与 [spoiler]Iris[/spoiler] 的历史消息，点击里面的歌单链接（[spoiler]imusic.com/playlist/38duwi4[/spoiler]）。
[*]不要打乱顺序，按顺序看歌单里的曲名，它们连起来就是关键提示：[spoiler]「拍摄日期」（Date Of）→「连衣裙」（Dress）→「红色」（Red）→「照片曝光」（Exposure (Photograph)），也就是红色连衣裙那张照片的拍摄日期[/spoiler]。
[*]打开桌面「照片（Photos）」，找到 [spoiler]Lily 穿着红裙子的照片[/spoiler]，查看照片记录的拍摄日期（[spoiler]2003年3月25日[/spoiler]）。
[*]打开浏览器访问 [spoiler]seclink.com[/spoiler]，输入该日期作为秘密暗号即可进入。
[/olist]

[b]SecLink 秘密暗号[/b]：[spoiler][b]20030325[/b]（也支持 [b]03252003[/b] / [b]2003-3-25[/b]；汉化补丁同时识别：[b]2003年3月25日[/b]）[/spoiler]

[hr][/hr]

[h1]2. 与 Iris 建立信任 & 寻找旧博客暗码[/h1]
接下来你将通过桌面即时通讯与 [spoiler]Iris（irislovesdogs）[/spoiler] 展开实时对话，共同调查 Lily 失踪的真相。

[h2]取得 Iris 信任（Lily 为什么搬家？）[/h2]
[list]
[*]Iris 起初不相信你，会考你一个问题：[spoiler]Lily 当初为什么搬家？[/spoiler]
[*]线索位置：[spoiler]在「邮件」收件箱里找到标题为「回复：我要搬家了……（Re: im moving...）」的邮件，Lily 说妈妈带她搬去了一个给光明之路成员住的社区/公社。[/spoiler]
[*]回答关键词：[spoiler][b]radiant[/b] / [b]cult[/b] / [b]mom[/b] / [b]commune[/b] / [b]therapist[/b] 等均可（汉化补丁同时识别：[b]光明之路[/b]、[b]邪教[/b]、[b]妈妈[/b]、[b]公社[/b]、[b]心理治疗师[/b]）[/spoiler]
[/list]

[h2]Throwback Archive 中的隐藏数字[/h2]
[olist]
[*]随后 Iris 会问你：「你在 Lily 的电脑上找到什么跟她有关的线索了吗？」
[*]在选项中汇报 [spoiler]「Lily 的博客」[/spoiler]（另一个选项「GirlsOnly 论坛」也可以顺带一提，会解锁该网站访问）。
[*]Iris 发现博客只剩一篇博文，于是发来网页时光机链接 [spoiler]throwbackarchive.com[/spoiler]，让你检查最新那篇被删掉的旧博文哪里不对劲。
[*]仔细看该篇博文的文本，会发现 [spoiler]正文里有几个醒目的绿色字符，合起来拼出数字 0140[/spoiler]。
[*]在聊天框中回复 Iris 你的发现：[spoiler]直接输入 [b]0140[/b] 或 [b]number[/b] / [b]code[/b]（汉化补丁同时识别：[b]数字[/b]、[b]密码[/b]、[b]暗号[/b]）[/spoiler]。
[/olist]

[i]提示：记下 [spoiler]0140[/spoiler]，它要等到第九章才会派上大用场！[/i]
```

---

## 章节 8

### 章节标题
```text
八、5Star 论坛、联系线人与心理诊所
```

### 章节正文（Steam BBCode）
```bbcode
聊完日记、时间胶囊和家长监控软件 Web Watch 后，Iris 会发来两个 5Star 论坛版块（[spoiler]5star.com/b/vent[/spoiler] 与 [spoiler]5star.com/b/radiantpath[/spoiler]），让你寻找可能帮得上忙的线人。

[h1]1. 找出反抗光明之路的论坛用户[/h1]
[olist]
[*]在浏览器中打开 [spoiler]5star.com/b/radiantpath[/spoiler]。
[*]点开标题为 [spoiler]「这算邪教吗？（Is this a cult?）」[/spoiler] 的帖子。
[*]翻看下方评论区，找到一位[spoiler]明确反对光明之路、刚从静修营脱身的用户[/spoiler]。
[/olist]
[b]正确用户名[/b]：[spoiler][b]melanielove19[/b][/spoiler]

[h1]2. 找到她的联系方式（Flutter）[/h1]
[olist]
[*]把用户名发给 Iris 后，她会查到对方的 Flutter 主页链接（[spoiler]flutter.com/melanielove19[/spoiler]），并发现对方关了私信。
[*]在她的帖文列表里往下翻，找到[spoiler]夹在两条语音备忘之间的那条帖文，她在里面留下了工作邮箱并向知情人求助[/spoiler]。
[/olist]
[b]回答邮箱或关键词[/b]：[spoiler][b]melaniegreenwork@gmail.com[/b]（或直接回复 [b]email[/b]，汉化补丁同时识别：[b]邮箱[/b]、[b]邮件[/b]）[/spoiler]

[h1]3. 邮件与美国电话环节（国内玩家免真实操作指南）[/h1]
[list]
[*][b]发邮件环节[/b]：Iris 会问你能不能用[b]自己的真实邮箱[/b]给对方发邮件。你[b]完全不必[/b]真的打开邮箱发信！直接在对话选项中选择「[spoiler]我没有邮箱（I don't have an email.）[/spoiler]」，[spoiler]Iris 就会亲自发邮件，并很快把回信截图 MelanieEmail.png 发给你[/spoiler]。
[*][b]打电话环节[/b]：回信底部留了一个美国电话号码 [spoiler](424) 239-9559[/spoiler]，Iris 会问你有没有手机可以拨打。请[b]千万别[/b]花钱打国际长途！直接选择「[spoiler]没有（No）[/spoiler]」（如果误选了「有」，后续选「[spoiler]等等，这个号码我打不了[/spoiler]」），[spoiler]Iris 就会发来游戏内的免费网络电话网站 callnow.com[/spoiler]。
[*]打开 [spoiler]callnow.com[/spoiler]，输入号码 [spoiler]4242399559（或 (424) 239-9559）[/spoiler] 点击「拨打（CALL）」，听完语音信箱留言（补丁已配中文字幕），里面会报出一家心理诊所的网址：[spoiler]hopetherapycenter.com[/spoiler]。
[/list]

[h1]4. 调查心理诊所网站的异常[/h1]
[olist]
[*]在聊天中汇报收到语音信箱并进入 [spoiler]hopetherapycenter.com[/spoiler]。
[*]点击诊所网站顶部的「[spoiler]我们的团队（OUR TEAM）[/spoiler]」栏目。
[*]浏览心理治疗师名单，你会发现一个意想不到的名字——[spoiler]Lily 的亲生妈妈 Mei Han 竟然成了这里的心理治疗师！[/spoiler]
[/olist]
[b]发给 Iris 的答案[/b]：[spoiler][b]Mei Han[/b]（或回复 [b]mom[/b] / [b]parent[/b]，汉化补丁同时识别：[b]妈妈[/b]、[b]韩女士[/b]、[b]家长[/b]）[/spoiler]
```

---

## 章节 9

### 章节标题
```text
九、时间胶囊、整形诊所与幕后人物调查
```

### 章节正文（Steam BBCode）
```bbcode
经历骚扰插曲以及在 SecLink 与 [spoiler]Alex[/spoiler] 聊完后，Iris 终于挖出了当年埋下的时间胶囊，并发来三样关键线索：[spoiler]plasticsurgery.png（诊所卡片）、oberonplasticsurgery.com（整形诊所网站）、prescription.png（开给 E. Tan 的处方照片）[/spoiler]。

[h1]1. 破解处方底部的隐藏网站与计算器暗码[/h1]
[olist]
[*]放大查看 [spoiler]prescription.png[/spoiler]，注意最底部有一行 Lily 手写的网址：[spoiler]findthisiris.com[/spoiler]。
[*]点击/输入该网址，网站会让你下载一张[spoiler]挖了很多孔洞的奇怪照片[/spoiler]。
[*]打开桌面「照片（Photos）」，把[spoiler]这张带洞的照片拖拽叠放在 Iris 之前发给你的「Lily 的信第一页（LetterPageOne.png）」上面[/spoiler]，对准后洞口露出的字母会拼出一个英文单词：[spoiler]calculator（计算器；信是手写图片，未汉化，所以拼出来是英文）[/spoiler]。
[*]打开电脑自带的「[spoiler]计算器（Calculator）[/spoiler]」，输入我们在第七章记下的旧博客绿色数字 [spoiler]0140[/spoiler] 并按回车，计算器屏幕会显示出一个地名：[spoiler]俄亥俄州（数字 0140 形似英文 OHIO）[/spoiler]。
[/olist]
[b]发给 Iris 的答案[/b]：[spoiler][b]俄亥俄[/b] 或 [b]ohio[/b]（如果先发 [b]calculator[/b] / [b]计算器[/b]，Iris 会进一步引导你往计算器里输数字）[/spoiler]

[h1]2. 登录 Oberon 整形外科患者平台[/h1]
电脑遭遇一次中断的数据传输入侵后，Iris 会问你能否登录 [spoiler]oberonplasticsurgery.com[/spoiler] 的「患者登录（Patient Login）」页面：
[olist]
[*][b]激活码（Activation Code）[/b]：查看 [spoiler]plasticsurgery.png[/spoiler] 卡片的[spoiler]右上角[/spoiler]。
[*][b]出生日期（Date of birth）[/b]：查看 [spoiler]prescription.png[/spoiler] 处方单上的[spoiler]患者出生日期（DOB）[/spoiler]。
[/olist]
[b]激活码[/b]：[spoiler][b]ETAN8[/b][/spoiler]
[b]出生日期[/b]：[spoiler][b]04/08/1968[/b] 或 [b]04081968[/b]（汉化补丁同时识别：[b]1968年4月8日[/b]、[b]1968-04-08[/b]）[/spoiler]

登录成功后会弹出下载一份术后文件：[spoiler]《吸脂（Liposuction）术后注意事项》[/spoiler]。回到聊天回复 Iris 你看到了什么：
[b]回答关键词[/b]：[spoiler][b]liposuction[/b] 或 [b]post-op[/b] / [b]aftercare[/b]（汉化补丁同时识别：[b]吸脂[/b]、[b]抽脂[/b]、[b]术后[/b]、[b]护理须知[/b]）[/spoiler]

[h1]3. 查出 E. Tan 的真实身份[/h1]
[olist]
[*]Iris 会发来人物搜索引擎 [spoiler]findrealpeople.com[/spoiler]，在搜索框输入 [spoiler]E. Tan[/spoiler]（汉化补丁已兼容 E.Tan、E Tan、全角字符等写法）。
[*]根据已知条件筛选结果：[spoiler]女性（处方标注 F）、居住在加利福尼亚州（California）、年龄符合 1968 年出生（约 58 岁，或资料显示加州女性 Evelyn Santos Tan）[/spoiler]。
[/olist]
[b]E. Tan 的全名[/b]：[spoiler][b]Evelyn Santos Tan[/b] 或 [b]Evelyn Tan[/b]（汉化补丁同时识别：[b]伊芙琳[/b]）[/spoiler]

发给 Iris 后，她会发来 [spoiler]palster.com/profiles/evelynt[/spoiler]，点开主页上的离婚博客链接 [spoiler]livelaughloveagain.com[/spoiler] 浏览，就能确认惊人的真相：[spoiler]Evelyn Tan 就是 Seraphine 本人！[/spoiler]

[h1]4. 查出静修营所在城市与马甲公司[/h1]
[olist]
[*]再次遭遇电脑入侵后，浏览器会弹出静修营活动页 [spoiler]hosty.com/radiantpath/radiant-retreat[/spoiler]。
[*]把该活动页的[spoiler]最左侧图片[/spoiler]与 Iris 之前发来的[spoiler]传单图片（flyer.png）上的照片[/spoiler]比对，可发现它们是同一地点。[spoiler]城市名刻在照片里的石碑上，是英文，两张照片各拍到一半，拼起来就是静修营所在的城市。[/spoiler]
[*][b]静修营所在城市[/b]：[spoiler][b]卡拉巴萨斯[/b] 或 [b]Calabasas[/b][/spoiler]
[*]发给 Iris 后，她会发来一则招聘启事（[spoiler]upgig.com/jobs/holisticliving/retreat-coordinator[/spoiler]）和企业登记查询网（[spoiler]bizsearchonline.com[/spoiler]）。
[*]在企业查询网中搜索 [spoiler]Holistic Living[/spoiler]，在结果中点击曾用经营名 [spoiler]Soul Warriors[/spoiler]（或光明之路静修营相关链接），一路点开并[spoiler]完整观看 Loopster 视频《一起成为 Soul Warriors 吧！（Let's become Soul Warriors!）》[/spoiler]，看完后回到聊天即可推进剧情。
[/olist]
```

---

## 章节 10

### 章节标题
```text
十、破解「秘密（Secret）」文件夹与迷宫隐藏词
```

### 章节正文（Steam BBCode）
```bbcode
看完视频后，Iris 会提起桌面上那个一直锁着的「[b]秘密（Secret）[/b]」文件夹（密码提示：「如果我有超能力，会是什么？」）。

[h1]1. 解锁「秘密」文件夹[/h1]
[olist]
[*]打开浏览器访问 [spoiler]flutter.com/irislovesdogs（推理路径：在 Iris 此前发来的传单 flyer.png 底部找到光明之路的 Flutter 链接，在第二条帖文里点高亮的 Iris 账号进入；聊天中选没打开时 Iris 也会直接发该链接）[/spoiler]。
[*]在 Iris 的 Flutter 主页往下翻到[spoiler]第 4 条帖文[/spoiler]，她回忆小时候和 Lily 一起做白日梦，写明了两人想要的超能力。
[/olist]
[b]秘密文件夹密码[/b]：[spoiler][b]瞬间移动[/b] 或 [b]瞬移[/b]（英文 [b]teleportation[/b]、[b]teleport[/b] 同样有效）[/spoiler]

[i]解锁此文件夹会获得对应 Steam 成就！[/i]

[h1]2. 找到「给 Iris 的绝密计划」隐藏词[/h1]
[olist]
[*]打开秘密文件夹里的文本文件「[spoiler]饮食记录（Diet Log）[/spoiler]」。
[*]在日期 [spoiler]5/25[/spoiler] 的记录下方，藏着一行字：[spoiler]「给 Iris 的绝密计划：打开迷宫游戏，先往左走，再往上走。点击三次。」[/spoiler]
[*]打开桌面上的「[spoiler]迷宫游戏（Maze Game）[/spoiler]」，按字面操作：[spoiler]将鼠标一直移到最左边，再一直移到最上面（左上角角落），然后连续点击鼠标左键 3 次[/spoiler]。
[*]画面会弹出隐藏的关键词！
[/olist]
[b]发给 Iris 的关键词[/b]：[spoiler][b]紫外线灯[/b]（[b]黑光灯[/b]、[b]紫外线[/b] 也可以；英文 [b]black light[/b]、[b]blacklight[/b] 同样有效）[/spoiler]

[h2]可选背景彩蛋（不影响通关）[/h2]
秘密文件夹中还有一段名为「[spoiler]simon[/spoiler]」的音频文件。听完后在浏览器输入 [spoiler]palster.com/profiles/simonb[/spoiler]，可以查看前成员 [spoiler]Simon Boyd[/spoiler] 的个人主页与更多隐藏背景故事。
```

---

## 章节 11

### 章节标题
```text
十一、诡异的虚拟房间流程
```

### 章节正文（Steam BBCode）
```bbcode
看完 Iris 发来的视频 [spoiler]ToSeraphine.mp4[/spoiler] 后，电脑上会突然弹出一个诡异的 3D/点选式虚拟房间界面。你需要按左上角/屏幕提示依次完成房间里的所有任务。

[i]操作提示：将鼠标移动到画面[b]最左侧或最右侧边缘[/b]，才会显示切换视角的左右箭头！[/i]

[h2]全任务按顺序指路[/h2]
[olist]
[*][b]整理床铺（Make the bed）[/b]：[spoiler]直接点击画面中的床[/spoiler]。
[*][b]拿上颜料（Grab paints）[/b]：[spoiler]把鼠标移到屏幕最左侧边缘点左箭头切换视角，找到并点击颜料[/spoiler]。
[*][b]完成这幅画（Finish painting）[/b]：[spoiler]点击房间里的画布/画架完成作画[/spoiler]。
[*][b]收拾书桌（Clean the desk）[/b]：[spoiler]连续向左切换两次（或向右切换两次），找到放着电脑的书桌并点击整理[/spoiler]。
[*][b]把垃圾扔掉（Throw the trash away）[/b]：[spoiler]向左切换一次回到床铺所在的视角，点击书架旁边那个小小的方盒垃圾桶（小盒人造型）[/spoiler]。
[*][b]查看电脑（Check the computer）[/b]：[spoiler]向右切换一次回到书桌视角，点击桌上的电脑[/spoiler]。
[*][b]使用打印机（Use the printer）[/b]：[spoiler]依然在书桌视角，低头看书桌下方，点击藏在桌子底下的打印机[/spoiler]。
[*][b]找到枪（Find the gun）[/b]：[spoiler]向左切换一次回到床/书架视角，点击书架旁那个正在闪烁故障效果的白色包[/spoiler]。
[/olist]

完成后退出房间模拟，回到即时通讯向 Iris 描述你看到的房间细节（[spoiler]那是 Iris 自己的房间！[/spoiler]）。后续无论建议她「待在原地，别走」还是「回家去」，都不会锁死主线流程。
```

---

## 章节 12

### 章节标题
```text
十二、追查执业编号与系统危机
```

### 章节正文（Steam BBCode）
```bbcode
虚拟房间事件后，Iris 突然想起时间胶囊里那张处方上印着 [spoiler]Whitmore 医生[/spoiler] 的医疗执业编号，并发来医师执照查询网站 [spoiler]medboard.com[/spoiler]。

[h1]1. 查询 Whitmore 医生的邮箱[/h1]
[olist]
[*]打开时间胶囊照片 [spoiler]prescription.png[/spoiler]，查看[spoiler]左上角[/spoiler]印着的执业编号（License Number）。
[*]在 [spoiler]medboard.com[/spoiler] 中输入该编号进行查询。
[/olist]
[b]执业编号[/b]：[spoiler][b]35.739-284[/b][/spoiler]
[b]查到的邮箱[/b]：[spoiler][b]drfelixwhitmore@gmail.com[/b][/spoiler]

[h1]2. 找回密码并侵入会员专区[/h1]
向 Iris 汇报[spoiler]查到的邮箱和俄亥俄州 Crawford 诊所地址[/spoiler]后，想办法利用这个邮箱登录光明之路内部后台：
[olist]
[*]打开浏览器访问 [spoiler]theradiantpath.com[/spoiler]，进入「[spoiler]会员专区（Members Area）[/spoiler]」。
[*]点击登录框下方的「[spoiler]忘记密码？（Forgot Password?）[/spoiler]」。
[*]输入 Whitmore 医生的邮箱：[spoiler]drfelixwhitmore@gmail.com[/spoiler]。
[*]页面会弹出密保问题：「[spoiler]我们伟大的领袖真名叫什么？[/spoiler]」
[*]输入第九章查出的 Seraphine 真名：[spoiler][b]Evelyn Tan[/b][/spoiler]。
[*]系统直接给出密码：[spoiler][b]美即是痛[/b]（英文 [b]beautyispain[/b] 同样有效）[/spoiler]。
[*]返回会员专区登录页，输入邮箱 [spoiler]drfelixwhitmore@gmail.com[/spoiler] 与密码 [spoiler]美即是痛[/spoiler] 登录！
[/olist]

[b]注意[/b]：[spoiler]成功登录后，光明之路会迅速发现入侵并远程强制重置 Lily 的笔记本电脑！在倒计时结束前按聊天指引与 Iris 约定好去 seclink.com 碰头，随后电脑将重启并解锁「What now?」成就。[/spoiler]
```

---

## 章节 13

### 章节标题
```text
十三、终章：重置之后、挚友考验与公社谜题
```

### 章节正文（Steam BBCode）
```bbcode
[h1]1. 重新联系 Iris 与【核心结局分支选择】[/h1]
[olist]
[*]电脑重置后桌面变得空荡荡。按 Iris 重启前的嘱托，先打开桌面上的「[spoiler]便笺（Notes）[/spoiler]」记下信息。
[*]打开浏览器，访问 [spoiler]seclink.com[/spoiler] 并输入暗号（[spoiler]20030325[/spoiler]；此处即使不填直接点回车也能自动加入）。
[*][b]【重要：决定结局与成就的关键分支！】[/b]进入聊天室后，[spoiler]Iris 会倾诉这些年的愤怒，表示不想再走所谓的“正当途径”，要彻底毁掉光明之路[/spoiler]。此时会出现两个核心选项，[b]直接决定最终结局[/b]：
[/olist]
[list]
[*]选择「[spoiler][b]那就动手吧。（Let’s do it.）[/b][/spoiler]」 → 走向[spoiler][b]复仇结局[/b][/spoiler]，通关获得成就 [spoiler][b]Take revenge on the Radiant Path[/b][/spoiler]（[spoiler]最终会把内部文件群发给光明之路全体会员，引发公社内部暴动[/spoiler]）。
[*]选择「[spoiler][b]我还是想揭发他们。（I'd rather expose them.）[/b][/spoiler]」 → 走向[spoiler][b]揭发结局[/b][/spoiler]，通关获得成就 [spoiler][b]Expose the Radiant Path[/b][/spoiler]（[spoiler]最终会把内部文件移交给警方[/spoiler]）。
[/list]

随后[spoiler]聊天室会出现冒牌的 Lily2（不管你怎么反驳都不影响主线），Iris 最终会把用紫外线灯照出来的隐形墨水信 SpyPenLetter.png 发进聊天室，上面写着 Lily 的光明之路会员账号[/spoiler]：
[list]
[*]账号邮箱：[spoiler][b]radiantlilyhan@hotmail.com[/b][/spoiler]
[*]旧密码：[spoiler][b]Secret Letter[/b]（写在英文图片上，照原样输入）[/spoiler]
[/list]

[hr][/hr]

[h1]2. 通过「Lily 的挚友大考验」找回新密码[/h1]
[olist]
[*]前往 [spoiler]theradiantpath.com[/spoiler] 的会员专区，尝试用上述账号和旧密码登录，系统提示「[spoiler]上次更改密码是在 21 年前[/spoiler]」。
[*]点击「[spoiler]忘记密码？[/spoiler]」并再次输入 [spoiler]radiantlilyhan@hotmail.com[/spoiler]，页面会给出密保链接：[spoiler]lilybfftest.com[/spoiler]（《Lily 的挚友大考验！》）。
[*]依次回答三道测试题（中文和英文答案都有效）：
[/olist]
[list]
[*][b]第 1 题[/b]：我们私下里用来称呼彼此的暗号是什么？ → [spoiler][b]勺子搭档[/b]（英文 [b]spoon buddies[/b]、[b]spoon buddy[/b]）[/spoiler]
[*][b]第 2 题[/b]：我唱卡拉 OK 时的必点曲目是什么？（线索在桌面「已恢复的文件」→ [spoiler]Web Watch[/spoiler] → 查看标记的浏览记录里，日记截图上盖有中文译文） → [spoiler][b]舞会皇后[/b]（英文 [b]Dancing Queen[/b]）[/spoiler]
[*][b]第 3 题[/b]：我最喜欢什么动物？ → [spoiler][b]猫[/b]（英文 [b]cat[/b]）[/spoiler]
[/list]
[b]获得新密码[/b]：[spoiler][b]来找我123[/b]（英文 [b]comefindme123[/b] 同样有效）[/spoiler]

返回会员专区，使用 [spoiler]radiantlilyhan@hotmail.com[/spoiler] 与 [spoiler]来找我123[/spoiler] 登录即可进入 Lily 的内部档案库！

[hr][/hr]

[h1]3. 解锁「近期退出的会员」页面[/h1]
[olist]
[*]进入档案库后，依次点击：[spoiler]光明静修营（The Radiant Retreat） › 守则（Rules） › 近期退出的会员（Recent ex-members）[/spoiler]。
[*]该页面需要输入「[spoiler]个案主管（Case Manager）[/spoiler]」的姓名。
[*]返回档案库主页点开「[spoiler]神圣领袖（Divine Leaders）[/spoiler]」，滑到底部的「[spoiler]其他职务（Other Roles）[/spoiler]」即可查到。
[/olist]
[b]个案主管姓名[/b]：[spoiler][b]Faustine Leigh[/b][/spoiler]

[i]打开「近期退出的会员」页面后，记下里面显示的完整会员 ID 格式：[spoiler]姓名首字母缩写 + 短横线 + 4 位数字（例如 Larry Howe 为 LH-9478）[/spoiler]，最后一步要用！[/i]

[hr][/hr]

[h1]4. 通过「公社知识测验」（时间排序）[/h1]
回到档案库主页，点击「[spoiler]公社（Commune）[/spoiler]」，系统要求将 5 件光明之路历史事件按[b]发生时间从早到晚[/b]排成 5 位数字：
[list]
[*]事件 1（神圣领袖团队正式确立）：见「[spoiler]神圣领袖[/spoiler]」页 → [spoiler]2012年8月[/spoiler]
[*]事件 2（Seraphine 创编镜子练习）：见「[spoiler]资料库 › 镜子练习[/spoiler]」页 → [spoiler]2003年3月[/spoiler]
[*]事件 3（Seraphine 创立光明之路）：见「[spoiler]神圣领袖 › Seraphine[/spoiler]」页 → [spoiler]2002年6月[/spoiler]
[*]事件 4（Seraphine 举办首届静修营）：见「[spoiler]光明静修营[/spoiler]」页 → [spoiler]2002年1月[/spoiler]
[*]事件 5（博客关注人数达到 10,000 人）：见「[spoiler]资料库 › 社交媒体[/spoiler]」页 → [spoiler]2003年1月[/spoiler]
[/list]
按从最早（[spoiler]2002年1月[/spoiler]）到最晚（[spoiler]2012年8月[/spoiler]）排序：
[b]5 位顺序代码[/b]：[spoiler][b]43521[/b]（补丁亦识别：[b]四三五二一[/b]）[/spoiler]

[hr][/hr]

[h1]5. 查阅最终事件报告并通关[/h1]
进入公社页面后，点击「[spoiler]俄亥俄基地（Ohio Site）[/spoiler]」→「[spoiler]事件报告（Incident Report）[/spoiler]」。这里需要输入两个[b]完整 ID[/b]：
[olist]
[*][b]公社主管的完整 ID（Full commune manager ID）[/b]：在「[spoiler]神圣领袖 › 其他职务[/spoiler]」中得知公社主管叫 [spoiler]Curtis Atherton（首字母缩写 CA）[/spoiler]；再去「[spoiler]光明静修营 › 静修营日程（Retreat schedule）[/spoiler]」的周日 17:00 结尾处，能看到 [spoiler]公社主管编号 1947[/spoiler]。合起来即：[spoiler][b]CA-1947[/b][/spoiler]。
[*][b]档案对象的完整 ID（Subject ID / [spoiler]Lily 的 ID[/spoiler]）[/b]：打开桌面「[spoiler]已恢复的文件（Recovered Files） › Web Watch[/spoiler]」，查看来自 [spoiler]lifeaftercults.com[/spoiler] 的记录截图，[spoiler]Lily 在里面写了自己的数字编号 2834（截图是英文图片）[/spoiler]。套用前面看到的格式，[spoiler]加上 Lily Han 的首字母缩写 LH，即：[b]LH-2834[/b][/spoiler]。
[/olist]

[b]公社主管 ID[/b]：[spoiler][b]CA-1947[/b][/spoiler]
[b]档案对象 ID[/b]：[spoiler][b]LH-2834[/b][/spoiler]

阅读完报告，点击页面上的「[spoiler]分享（Share / 分享文件）[/spoiler]」按钮即可触发你所选路线的结局邮件与新闻报道，顺利通关！恭喜！
```

---

## 章节 14

### 章节标题
```text
十四、全成就指南（7/7）与双结局 3 分钟速刷技巧
```

### 章节正文（Steam BBCode）
```bbcode
本作共有 [b]7 个 Steam 成就[/b]。正常走完一遍主线流程可自动获得其中 4~5 个，以下为全部 7 个成就的完整解锁条件：

[olist]
[*][b]Unlock study guide[/b]
解锁方式：[spoiler]在第五章破解桌面上的「复习指南（Study Guide）」文件夹密码（追风筝的人 / kiterunner），找到 Lily 的秘密日记。[/spoiler]

[*][b]Dress up game[/b]（容易漏掉！）
解锁方式：[spoiler]打开桌面「日记（Journal）」→ 翻到 1/5 那篇日记 → 点击里面的链接 girlygames.com/dressup → 完整玩完换装小游戏。注意：想要真正通关并跳成就，最后必须点击画面里出现的诡异人脸！[/spoiler]

[*][b]Secret folder[/b]
解锁方式：[spoiler]在第十章破解桌面上的「秘密（Secret）」文件夹密码（瞬间移动 / teleportation）。[/spoiler]

[*][b]Complete maze game[/b]
解锁方式：[spoiler]完成剧情中真正的鼠标迷宫挑战（不是桌面里找「紫外线灯」的彩蛋，而是在光明之路黑入电脑弹出大量定位/麦克风弹窗干扰的「真正迷宫」事件中顺利走完全程）。[/spoiler]

[*][b]What now?[/b]
解锁方式：[spoiler]在第十二章登录 Whitmore 医生的账号，触发笔记本电脑强制重置。[/spoiler]

[*][b]Take revenge on the Radiant Path[/b]（复仇结局）
解锁方式：[spoiler]在第十三章电脑重置后重新联系 Iris 时，选择「那就动手吧。（Let’s do it.）」，随后走完终章并在事件报告页分享文件。[/spoiler]

[*][b]Expose the Radiant Path[/b]（揭发结局）
解锁方式：[spoiler]在第十三章电脑重置后重新联系 Iris 时，选择「我还是想揭发他们。（I'd rather expose them.）」，随后走完终章并在事件报告页分享文件。[/spoiler]
[/olist]

[hr][/hr]

[h1]双结局速刷技巧（无需重玩前半段！）[/h1]
两个结局过场本身一致，主要区别在于通关后收到的[spoiler]警局邮件与《卡拉巴萨斯纪事报》新闻报道[/spoiler]（以及各自对应的 Steam 成就）。如果你一周目只拿了其中一个结局成就，[b]完全不需要重头打完整个游戏[/b]：

[olist]
[*]在主菜单开一个新档，跳过前面所有调查；
[*]进入桌面后直接打开浏览器，前往 [spoiler]theradiantpath.com[/spoiler] 的[spoiler]会员专区（Members Area）[/spoiler]；
[*]直接输入 [spoiler]Whitmore 医生[/spoiler]的账号登录：
邮箱：[spoiler][b]drfelixwhitmore@gmail.com[/b][/spoiler]
密码：[spoiler][b]美即是痛[/b] 或 [b]beautyispain[/b][/spoiler]
[*]系统会[spoiler]直接触发电脑重置，瞬间跳到游戏终章！[/spoiler]
[*]重置后去 SecLink 选上一次没选的那个分支，接着直接用已知答案快速过掉挚友测试（[spoiler]勺子搭档 / 舞会皇后 / 猫[/spoiler]）、公社测验（[spoiler]43521[/spoiler]）和事件报告（[spoiler]CA-1947 / LH-2834[/spoiler]），几分钟即可拿满全成就！
[/olist]
```

---

## 章节 15

### 章节标题
```text
十五、常见问题、反馈与致谢
```

### 章节正文（Steam BBCode）
```bbcode
[h1]补丁与游戏常见问题[/h1]
[list]
[*][b]Q：打字提交答案总是提示错误？[/b]
A：先检查有没有错别字，或拼音首字母直接上了屏（见第三章）。线索里的中文原样输入即可；换了别的译法不通过时，按 [b]F6[/b] 查看英文原词，或使用本攻略对应章节给出的答案。在即时通讯中发送「[b]帮助[/b]」也可获得已汉化的提示。
[*][b]Q：我在看英文攻略，中文线索对不上怎么办？[/b]
A：按 [b]F6[/b] 开启辅助模式，线索旁会显示英文原词；英文攻略里的答案可以直接输入。
[*][b]Q：游戏中某些按钮、贴图或旧存档里的聊天还是英文？[/b]
A：补丁没有重绘图片和视频里的文字（部分手写图片、照片和网页截图里的文字仍是英文）；切换语言前已弹出的少量提示、旧存档中已保存的聊天记录、Steam 好友聊天等会保留出现时的语言。如在菜单、网页或对话中发现未翻译、错别字或文字重叠，欢迎反馈！
[*][b]Q：如何反馈补丁问题或建议？[/b]
A：欢迎直接在 [url=https://github.com/laozhej/lilys-world-xd-zh-cn/issues]GitHub Issues[/url] 提交反馈，或在本指南下方留言（涉及剧透请善用 [b][noparse][spoiler]...[/spoiler][/noparse][/b] 标签）。提交补丁问题时若能附上截图与游戏目录下的 [b]BepInEx\LogOutput.log[/b]，能帮我们更快定位修复。
[/list]

[hr][/hr]

[h1]参考与致谢[/h1]
[list]
[*]感谢 [b]SonderingEmily[/b] 带来如此真诚动人的作品《[url=https://store.steampowered.com/app/3195580/]lily's world XD[/url]》。
[*]本攻略流程结构与部分解谜步骤参考了 Steam 社区玩家 [b]pancake122106[/b] 编写的英文攻略 [url=https://steamcommunity.com/sharedfiles/filedetails/?id=3803312346]A Complete Walkthrough for Lily's World XD[/url]，并结合游戏本体数据与中文补丁实际译名进行了全流程核对、勘误与补充（如补全开局密码、公社知识测验年份勘误、全 7 成就列表及中文输入兼容说明）。
[*]祝各位玩家游玩愉快！如果你喜欢这个汉化补丁或觉得本攻略有帮助，欢迎点个赞或收藏，让更多中文玩家看到。
[/list]
```
