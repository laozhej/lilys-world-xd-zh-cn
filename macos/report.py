"""Rebuild the archived 1.2.0 report only. Its screenshots and findings are version-specific."""
from base64 import b64encode
from hashlib import sha256
from html import escape
import json
from pathlib import Path

HERE = Path(__file__).resolve().parent
E = HERE / "evidence"
DEST = HERE.parent / "release/macos"
NAME = "LilyCN-1.2.0-macOS"
checks = json.loads((E / "results.json").read_bytes())
release = DEST / (NAME + ".zip")
if sha256(release.read_bytes()).hexdigest() != checks["release_sha256"]:
    raise ValueError("This report is tied to a different ZIP")


def picture(name):
    return "data:image/jpeg;base64," + b64encode((E / (name + ".jpg")).read_bytes()).decode()


groups = [
    ("主菜单与设置", ["pocMacA"], "直播模式说明、按钮点击与语言切换"),
    ("中文剧情", ["qaMacB2", "qaMacB4"], "两个主场景、对话、选项、视频、电话和语音字幕"),
    ("片尾与重置", ["qaMacB3", "qaMacB5"], "片尾介绍及重置菜单中英切换"),
    ("英文回归", ["qaMacB-en2", "qaMacB-en4"], "英文显示与原始对话查表"),
    ("语言记忆", ["storeEnglish", "pocMacBRestart"], "选择英语、关闭重开，再切回中文"),
    ("字体", ["facesMacB", "facesenglishMacB"], "点阵、手写、装饰字体、回退与原版英文字形"),
    ("页面排版", ["layoutpagesMacB2", "layoutpagesMacB4", "layoutShipMac2", "layoutShipMac4"],
        "两处桌面、图标居中、单行标签及游戏内网页取样"),
    ("电话与语音", ["focusMac2", "focusMac4"], "播放留言和录音，核对实际显示的字幕"),
    ("独立加载", ["qaPortable2"], "组件放在游戏目录外，进入主场景并初始化 Steam API"),
]
rows = []
covered = []
for title, runs, description in groups:
    entries = [checks["results"][k] for k in runs]
    if any(r["failed"] or r["errors"] for r in entries):
        raise ValueError("Failed test " + title)
    covered.extend(runs)
    n = sum(r["passed"] for r in entries)
    rows.append(f"<tr><th scope='row'>{title}</th><td>{description}</td><td>{len(entries)}</td><td>{n}</td></tr>")
if sorted(covered) != sorted(checks["results"]):
    raise ValueError("incomplete report")

gallery = []
for i, (name, label, caption) in enumerate([
        ("desktop", "桌面", "游戏主场景。左侧图标和回收站使用了中文，图标名称保持单行。"),
        ("menu", "主菜单", "游戏主菜单。左下角切换语言，右下角打开直播模式设置。"),
        ("chat", "聊天", "点击选项后生成的聊天气泡。账号标识保留原文。"),
        ("blog", "博客", "博客正文与日期沿用网页排版。游戏内的回收站窗口仍在前景。"),
        ("launcher", "启动器", "用启动器的 AppKit 界面代码渲染的预览。路径为示例，真实位置会自动检测。")
]):
    selected = " checked" if i == 0 else ""
    gallery.append(f"""<input type="radio" id="shot{i}" name="shots"{selected}>
    <label for="shot{i}">{label}</label><figure><img alt="{caption}" src="{picture(name)}">
    <figcaption>{caption}</figcaption></figure>""")

page = """<!doctype html><html lang="zh-CN"><meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<meta http-equiv="Content-Security-Policy" content="default-src 'none'; img-src data:; style-src 'unsafe-inline'">
<title>Lily CN 1.2.0 · macOS 实测记录</title>
<style>
*{box-sizing:border-box}html{color-scheme:light}body{margin:0;background:#faf9fc;color:#252234;font:16px/1.7 -apple-system,BlinkMacSystemFont,"PingFang SC","Microsoft YaHei",sans-serif}
main{max-width:970px;margin:auto;padding:44px 36px 60px}header{display:flex;align-items:center;justify-content:space-between;color:#655478;border-top:4px solid #7145ac;padding-top:14px;font-size:14px}
h1,h2{line-height:1.3;letter-spacing:-.025em}h1{font-size:clamp(30px,5vw,44px);margin:36px 0 12px}h2{margin:36px 0 15px;font-size:23px}
p{margin:9px 0 14px}.lead{font-size:18px;max-width:780px}.env{font-size:14px;color:#5f5669}strong{color:#5d3794}
.gallery{display:flex;flex-wrap:wrap;position:relative;column-gap:6px;row-gap:12px}
input{position:absolute;opacity:0;width:1px;height:1px}label{padding:6px 14px;font-weight:600;color:#544267;cursor:pointer;border-radius:6px;font-size:14px}
input:checked+label{color:white;background:#69469d}input:focus-visible+label{outline:3px solid #be98f4;outline-offset:2px}
figure{width:100%;order:9;margin:0;display:none}input:checked+label+figure{display:block}
img{display:block;max-width:100%;height:auto;margin:auto;border:1px solid #dcd6e5;border-radius:5px}figcaption{color:#5f5669;font-size:14px;margin-top:10px}
table{border-collapse:collapse;width:100%;font-size:15px}th,td{text-align:left;border-bottom:1px solid #ded9e6;padding:11px 6px}
thead th{border-top:1px solid #dad2e1;background:#f1ecf8;font-size:13px;color:#604e74}
th:first-child{width:20%}td:nth-last-child(-n+2),th:nth-last-child(-n+2){text-align:right;white-space:nowrap;font-variant-numeric:tabular-nums}
td:last-child{font-weight:700;color:#5d3794}ul{padding-left:1.25em}li{margin:7px 0}code{overflow-wrap:anywhere;font:14px/1.6 ui-monospace,monospace}footer{margin-top:32px;padding-top:14px;border-top:1px solid #dad2e1;font-size:14px}
@media(max-width:620px){main{padding:23px 15px}label{padding:6px 8px}.gallery{column-gap:1px}td,th{font-size:13px;padding:9px 4px}th:first-child{width:23%}}
@media print{main{padding:0}figure{break-inside:avoid}tr{break-inside:avoid}.gallery label,.gallery input{display:none}}
</style><main>
<header><b>LILY CN　/　1.2.0</b><span>2026 年 12 月 17 日</span></header>
<h1>Mac 版汉化实测记录</h1>
<p class="lead">经 Mira 连接 Apple M1 Pro，最终纳入验收的 <strong>18 轮测试、279 项检查均通过</strong>。从交付 ZIP 解压启动后，默认字体和基础字体两种模式都进入了中文主菜单。</p>
<p class="env">macOS 27.3　·　原生 arm64　·　Steam 版 2.0，构建 27263652　·　Unity 2022.3.62f2</p>
<h2>界面与实机画面</h2>
<div class="gallery">""" + "".join(gallery) + """</div>
<h2>覆盖范围</h2>
<table><thead><tr><th>项目</th><th>实际检查</th><th>轮次</th><th>通过项</th></tr></thead>
<tbody>""" + "".join(rows) + """</tbody></table>
<p class="env">一项检查可以遍历整张表，也可以只测试一次操作。计数包含不同模式中的重复检查。首轮调试发现的旧版对白编号和 JSON 读取错误已在测试代码中修正，失败的调试轮次未计入验收。</p>
<h2>文字与字体</h2>
<ul>
<li>352 个 I2 文本词条与 14 个字体映射通过检查。额外补齐了一个缺少分类前缀的别名。</li>
<li>四个 Yarn 项目的 739 个 Mac 行号全部重新映射，含 130 个选项。主场景对全部行执行了实际查表与标记解析，另有选项点击和聊天气泡抽测。没有逐条游玩全部剧情分支。</li>
<li>就 Windows 版已有路径的 4,652 个文本对象进行核对，2,786 个直接匹配，131 个通过预制体检查，1,735 个按规则保留或由运行时填充。对象数包含重复场景和非活动控件。</li>
<li>两处桌面分别通过 92 和 125 个单行标签检查。1,976 个预热字符在内置中文字体中无缺字。装饰字体有一个字符需要回退，回退后并无缺字。</li>
<li>字幕表含 232 条视频、18 条电话和 152 条语音记录，抽测了实际播放。五条文本编辑消息核对到游戏生成文案的步骤，没有向系统发送 Apple Events。</li>
</ul>
<h2>交付检查与边界</h2>
<p>真实 Steam 安装用于只读版本识别与签名复核。游戏运行使用单独的签名副本与测试存档。测试后，原始应用的签名仍有效，8 个关键文件与测试前的 SHA-256 相同。没有更改 Steam 启动选项。测试副本已清理，原存档目录未写入。</p>
<p>交付版使用原生启动器的命令行入口验证了解压、启动、备份、日志和退出清理。错误目录和错误版本均被拒绝。图形界面另做渲染检查，未自动点击文件选择器。备份测试使用隔离存档，没有用真实存档做覆盖还原。</p>
<p>Intel Mac、其他系统版本、联网下载后的首次打开提示与完整剧情通关尚未实测。图片或视频帧中的文字和存档中的历史消息可能保留英文。启动器采用临时签名，未经 Developer ID 签名或公证。</p>
<footer><b>交付文件</b>　""" + NAME + """.zip<br><code>SHA-256　""" + escape(checks["release_sha256"]) + """</code></footer>
</main></html>"""
if not (checks["passed"] == 279 and checks["runs"] == 18):
    raise ValueError("Review test counts before updating the report")
(DEST / (NAME + "-实测报告.html")).write_text(page, encoding="utf-8", newline="\n")
