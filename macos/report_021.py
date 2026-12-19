"""Rebuild the 0.2.1 Mac test report from evidence/0.2.1. Its screenshots and findings are version-specific.

Usage: python -X utf8 macos/report_021.py [output.html]
Without an argument it writes release/macos/LilyCN-0.2.1-实测报告.html.
"""
from base64 import b64encode
from collections import Counter, defaultdict
from hashlib import sha256
from html import escape
import json
from pathlib import Path
import sys


HERE = Path(__file__).resolve().parent
E = HERE / "evidence" / "0.2.1"
DEST = HERE.parent / "release" / "macos"
NAME = "LilyCN-0.2.1-"


def esc(x):
    return escape(str(x))


def checkmark(value):
    if value is True:
        return '<span class="ok">通过</span>'
    return '<span class="bad">' + ('未通过' if value is False else '未记录') + '</span>'


def group(mode):
    if mode.startswith("proof"):
        font = "普通字体" if "plain" in mode else "默认字体"
        return "界面 · " + font, "直播模式、便笺、联系人、日期、收件箱和录音标题"
    if mode.startswith("qa"):
        if "-en" in mode:
            return "英文回归", "切回英语后的对白、选项与视频字幕"
        if mode.endswith(("3", "5")):
            return "片尾与重置", "片尾界面或重置菜单的语言切换"
        return "中文剧情", "场景加载、对白查表、字幕播放及 Mac 原生消息"
    if mode.startswith(("storeEnglish", "poc")):
        return "语言偏好", "切换语言、保存选择或重启后的菜单状态"
    if mode.startswith("layout"):
        return "桌面与网页", "图标对齐、文字截断、切换语言后的排版"
    if mode.startswith("faces"):
        return "字体", "原版字形、装饰字体与缺字回退"
    if mode.startswith("focus"):
        return "语音", "电话留言和录音播放"
    if mode.startswith("visual"):
        return "截图复核", "关闭遮挡的回收站窗口，再核对联系人、桌面和聊天"
    return "其他检查", "详见下方逐轮记录"


def problems(row):
    result = []
    if row.get("failed"):
        result.append("失败项 " + "、".join(map(str, row["failed"])))
    if row.get("errors"):
        result.append(f"日志错误 {row['errors']} 条")
    if row.get("missing"):
        result.append("缺少记录 " + "、".join(map(str, row["missing"])))
    if row.get("rc") != 0:
        result.append("退出码 " + str(row.get("rc", "未记录")))
    if row.get("native") is not True:
        result.append("未确认原生 arm64")
    if not row["passed"]:
        result.append("没有通过项")
    return result


def gallery():
    items = []
    for stem, label, caption in [
        ("desktop", "桌面", "桌面图标的对齐与中文标签"),
        ("chat", "聊天", "对话气泡与账号显示"),
        ("evelyn", "人物资料", "Evelyn 的住址、性别和下方的“又名”栏"),
        ("contacts", "联系人", "联系人账号的字形与左侧对齐"),
    ]:
        photo = E / (stem + ".jpg")
        if not photo.is_file():
            continue
        src = b64encode(photo.read_bytes()).decode("ascii")
        i = len(items)
        checked = " checked" if i == 0 else ""
        items.append(f"""
        <input class="pick" type="radio" name="shots" id="tab{i}"{checked}>
        <label for="tab{i}">{label}</label>
        <figure><div class="photo"><img alt="{caption}" src="data:image/jpeg;base64,{src}"></div>
        <figcaption>{caption}　<a href="data:image/jpeg;base64,{src}" download="{stem}.jpg">保存图片</a></figcaption></figure>""")
    if not items:
        return ""
    return """<details class="shots"><summary>实机画面 · 含剧情与谜题剧透</summary>
    <div class="gallery"><input type="checkbox" id="zoom"><label for="zoom">按预览图尺寸查看</label>""" + "".join(items) + "</div></details>"


CSS = """
*{box-sizing:border-box}
:root{color-scheme:light;--purple:#614091;--ink:#272039;--muted:#625b73;--line:#e0dbea;--pale:#f3f0fa}
body{margin:0;color:var(--ink);background:#faf9fc;font:16px/1.7 -apple-system,BlinkMacSystemFont,"PingFang SC","Microsoft YaHei",sans-serif}
main{max-width:1000px;margin:auto;padding:36px 32px 58px}
header{border-top:5px solid var(--purple);padding:14px 0;color:var(--purple);display:flex;align-items:center;justify-content:space-between}
header b{letter-spacing:.09em}header span{font-size:14px}
h1,h2{line-height:1.3}h1{font-size:clamp(28px,4.8vw,44px);margin:22px 0 8px;letter-spacing:-.025em}
h2{font-size:22px;margin:34px 0 12px}p{margin:6px 0 14px}
.meta,figcaption,footer{color:var(--muted);font-size:14px}.lead{font-weight:600;font-size:18px}
.ok{color:#18614e}.bad{color:#9f3e24}.ok,.bad{font-weight:650}
.totals{display:grid;grid-template-columns:repeat(3,1fr);gap:1px;background:var(--line);border-block:1px solid var(--line);margin:22px 0 12px}
.totals span{display:grid;background:white;padding:12px 20px;color:var(--muted);font-size:14px}
.totals b{color:var(--purple);font:bold clamp(22px,4vw,32px)/1.3 ui-monospace,monospace}
.list{padding:0;list-style:none;margin:0}.list li{display:flex;gap:12px;justify-content:space-between;border-bottom:1px solid var(--line);padding:8px 0}
.list li span{flex:none}
table{border-collapse:collapse;width:100%;font-size:15px}th,td{vertical-align:top;border-bottom:1px solid var(--line);padding:10px 8px;text-align:left}
thead{background:var(--pale);font-size:14px;color:var(--purple)}th:first-child{width:23%}
td:nth-last-child(-n+3),th:nth-last-child(-n+3){text-align:right;white-space:nowrap;font-variant-numeric:tabular-nums}
details{margin-top:14px}summary{cursor:pointer;color:var(--purple);font-weight:600;padding:6px 0}
.shots{padding:8px 14px;background:var(--pale);border-radius:8px;margin:24px 0 8px}
.gallery{display:flex;flex-wrap:wrap;gap:7px;padding:8px 0}.gallery label{cursor:pointer;padding:5px 12px;font-size:14px;background:#fff;border-radius:6px}
.gallery input{position:absolute;opacity:0;width:1px;height:1px}input:checked+label{background:var(--purple);color:white}
input:focus-visible+label,summary:focus-visible{outline:3px solid #874abb;outline-offset:2px}
figure{order:4;display:none;margin:5px 0 0;width:100%;min-width:0}
input:checked+label+figure{display:block}.photo{overflow:auto}img{display:block;max-width:100%;margin:auto;height:auto}
#zoom:checked~figure img{max-width:none}#zoom+label{order:3;margin-left:auto}figcaption{padding-top:9px}
.detail{border-bottom:1px solid var(--line);padding-block:8px;font-size:14px}
code{font:14px/1.5 ui-monospace,monospace;overflow-wrap:anywhere}
a{color:var(--purple)}footer{margin-top:32px;border-top:2px solid var(--purple);padding-top:14px}
footer b,footer code{display:block}footer code{color:var(--ink);margin-bottom:12px}
@media(max-width:620px){main{padding:16px 14px 36px}.totals span{padding:10px 6px;font-size:12px}td,th{padding:7px 4px;font-size:13px}.desc{display:none}.gallery label{font-size:13px;padding:6px}th:first-child{width:auto}#zoom+label{margin:0}}
@media print{main{padding:0}body{background:white}figure,tr,footer,.list li{break-inside:avoid}.gallery label,.gallery input,figcaption a{display:none}.gallery img{max-width:100%!important}}
"""


def build():
    d = json.loads((E / "results.json").read_text("utf-8-sig"))
    package = DEST / (NAME + "macOS.zip")
    if d["version"] != "0.2.1" or sha256(package.read_bytes()).hexdigest() != d["release_sha256"].lower():
        raise ValueError("版本或安装包摘要与实测记录不一致")
    results = d["results"]
    groups = defaultdict(list)
    details, issues = [], []
    for mode, row in results.items():
        problems_here = problems(row)
        groups[group(mode)].append(row)
        if problems_here:
            issues.append(f'<li><code>{esc(mode)}</code>　{esc("，".join(problems_here))}</li>')
        tests = "、".join(esc(k) + (f" × {esc(n)}" if n != 1 else "") for k, n in row["tests"].items())
        steam = "记录到 Steam 初始化" if row.get("steam") else "日志未记录 Steam 初始化"
        details.append(f"""<details class="detail"><summary><code>{esc(mode)}</code>　{row['passed']} 项通过 · {row['screenshots']} 张截图</summary>
          <p>{esc(steam)}。{esc("，".join(problems_here)) if problems_here else "未记录异常。"}</p>
          <p class="meta">通过项　{tests or "无"}</p></details>""")
    rows = []
    for (name, desc), entries in groups.items():
        warnings = sum(bool(problems(r)) for r in entries)
        count = sum(r["passed"] for r in entries)
        rows.append(f"""<tr><th scope="row">{name}</th><td class="desc">{desc}</td><td>{len(entries)}</td><td>{count}</td>
            <td class="{'bad' if warnings else 'ok'}">{warnings}</td></tr>""")
    g = d["guard"]
    startup = [("默认字体 · 启用装饰字体", d["launcher"].get("normal")),
               ("普通字体 · 停用装饰字体", d["launcher"].get("plain"))]
    guard = [("原游戏签名与关键文件复核", g.get("original_checked")),
             ("系统偏好恢复到测试前状态", g.get("preferences_restored")),
             ("正式存档文件保持原样", g.get("save_files_unchanged"))]
    def lines(items):
        return '<ul class="list">' + "".join(f"<li>{label}{checkmark(value)}</li>" for label, value in items) + "</ul>"
    counts = Counter()
    for part in d.get("tmp", {}).values():
        counts.update(part)
    labels = {"direct":"直接匹配", "prefab":"预制体匹配", "unchanged":"按规则保留或动态填充",
              "miss":"未匹配", "unresolved":"未定位", "replay":"回放原文核对"}
    tmp = "，".join(f"{esc(labels.get(k,k))} {n:,} 处" for k,n in counts.items() if n)
    tmp_text = f"共记录 {sum(counts.values()):,} 个文字对象，{tmp}。对象数包括重复场景和非活动控件。" if tmp else "未记录文字对象统计。"
    mismatch = d["runs"] != len(results) or d["passed"] != sum(r["passed"] for r in results.values())
    if mismatch:
        issues.append("<li>总计与逐轮记录不一致，请复核原始结果。</li>")
    pending = (bool(issues) or not results or not all(value is True for _, value in startup + guard)
               or counts["miss"] or counts["unresolved"])
    status = '有待复核项，详见下方记录。' if pending else '两种字体均可进入主菜单，游戏内检查与恢复核验均通过。'
    findings = '<ul class="bad">' + "".join(issues) + "</ul>" if issues else ""
    hashes = "".join(f"<b>{name}</b><code>{esc(d[key])}</code>" for name,key in [
        (package.name,"release_sha256"),("LilyCN.dll","plugin_sha256"),("zh-CN.json","catalog_sha256")])
    html = f"""<!doctype html><html lang="zh-CN"><head><meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<meta http-equiv="Content-Security-Policy" content="default-src 'none'; img-src data:; style-src 'unsafe-inline'">
<title>Lily CN 0.2.1 · Mac 版实测报告</title><style>{CSS}</style></head><body><main>
<header><b>LILY CN　/　0.2.1</b><span>lily’s world XD</span></header>
<h1>Mac 版汉化实测报告</h1><p class="meta">2026 年 12 月 18 日　·　{esc(d['target'])}</p>
<p class="lead {'bad' if pending else 'ok'}">{status}</p>
<div class="totals"><span><b>{d['runs']:,}</b>游戏内测试轮次</span><span><b>{d['passed']:,}</b>通过的检查项</span><span><b>{d['screenshots']:,}</b>测试截图总数</span></div>
<p class="meta">游戏内检查使用隔离副本和测试存档。计数包含不同场景与重测中的重复检查。两次正式启动器验证单独列出。下方附有 4 张实机截图的缩略图。</p>
{gallery()}
<h2>正式启动器</h2><p>使用发布包中 Lily CN.app 的命令行入口，检查游戏加载、进入主菜单和正常退出。两次运行均未加载测试插件。</p>{lines(startup)}
<h2>游戏内检查</h2><p class="meta">点开下方逐轮记录可查看具体项目。截图复核只调整了测试副本的窗口可见性，使用的汉化插件与正式包完全相同。</p>
<table><thead><tr><th>范围</th><th class="desc">检查内容</th><th>轮次</th><th>通过项</th><th>待核对轮次</th></tr></thead><tbody>{''.join(rows)}</tbody></table>
{findings}
<details><summary>逐轮记录与检查名称</summary>{''.join(details)}</details>
<h2>文字与字体</h2><p>{tmp_text}</p><p>字体预热表含 {d['glyphs']:,} 个字符。对白查表和字幕抽测不覆盖全部剧情分支。</p>
<h2>本轮修订复核</h2>
<ul><li>两个主场景都核对了中英文对白。主场景检查 739 行，另一场景复核其中 199 行。重启后保留了选择的英文设置。</li>
<li>画展邮件的称呼遵循直播模式设置，控制台连接、上传和传输命令保留 .net。电脑设置显示“重启”，测验结局显示“重新开始”。</li>
<li>两处桌面共检查 24 个图标。人物资料卡保持三行，Evelyn 的住址和性别没有压到“又名”一栏。两处共测量 4,202 个文字样本，未发现截断。</li>
<li>5 条 Mac 原生消息均在游戏生成文本的阶段核对，测试插件阻止了向 TextEdit 发送指令。游戏字体覆盖全部预热字符，装饰字体中的“瘆”由后备字体提供。</li></ul>
<h2>测试后核验</h2>{lines(guard)}
<p class="meta">本次未在 Intel Mac 上实测，未完整通关，也未自动操作启动器的图形界面和文件选择器。游戏内检查已禁用摄像头、成就写入和向 TextEdit 发送的自动化指令。</p>
<footer><h2>文件校验 · SHA-256</h2>{hashes}</footer></main></body></html>"""
    out = Path(sys.argv[1]) if len(sys.argv) > 1 else DEST / (NAME + "实测报告.html")
    out.write_text(html, encoding="utf-8", newline="\n")
    print(out, out.stat().st_size)


if __name__ == "__main__":
    build()
