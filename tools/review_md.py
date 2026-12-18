"""Generate the reader's Markdown from the exact same rows as the runtime proof."""
from collections import Counter, defaultdict
from html import escape
import hashlib
from pathlib import Path
import re


def txt(value):
    # Remove typography only. Keep addresses, variables, speaker names, emoticons
    # (including </3), and all text between paired rich-text tags.
    value = re.sub(r'</?(?:b|i|u|s|color|align|size|link)(?:=[^<>\r\n]*)?>', '', value, flags=re.I)
    value = re.sub(r'\[/?color(?:=[^\]]*)?\]', '', value, flags=re.I)
    value = re.sub(r'<sprite name="([^"]+)">', r'〔表情 \1〕', value)
    value = value.replace('\u200b', '〔零宽空格〕').replace('\u2028', '\n').replace('\u2029', '\n')
    value = re.sub(r'\t[ \t]*', '　', value)
    return re.sub(r'\r\n?', '\n', value)


def cell(value):
    # GFM and CommonMark disagree about backslash-escaped pipes in tables.
    value = escape(value, quote=False)
    value = value.replace('|', '&#124;').replace('\\', '&#92;').replace('~', '&#126;')
    value = value.replace('*', '&#42;').replace('\x60', '&#96;').replace('](', ']&#40;')
    value = re.sub(r'(?<!\w)_|_(?!\w)', '&#95;', value)
    return value.replace('\n', '<br>')


def anchor(key):
    return 'r-' + key.replace(':', '-')


def link(key, label):
    return f'[{label}](#{anchor(key)})'


def split_row(r):
    """Split only parallel dialogue or credit lines, never match reordered paragraphs by index."""
    en, zh = txt(r['en']), txt(r['zh'])
    if r['id'] in {'tmp:100', 'tmp:108', 'tmp:181', 'tmp:642', 'tmp:785', 'extra:3',
                   'i2:31', 'i2:48', 'i2:49', 'extra:105'}:
        left, right = en.split('\n'), zh.split('\n')
        assert len(left) == len(right), r['id']
        return [(a, b) for a, b in zip(left, right) if a.strip() or b.strip()]
    if r['id'] == 'i2:84':
        return list(zip(en.split('\n\n'), zh.split('\n\n'), strict=True))
    return [(en, zh)]


def section(r):
    k, g, loc = r['id'], r['group'], r['location']
    if g in ('桌面图标', '分场景用语', '谜题提示', '显示规则与内置文本', '动态片段'):
        return g
    if g == '剧情对话':
        return '对话 · ' + loc
    if g in ('视频字幕', '语音信箱'):
        return g + ' · ' + loc.split(' / ')[0]
    if g == '录音字幕':
        i = int(k.split(':')[-1])
        for last, name in [(27,'秘密日记 1'), (57,'秘密日记 2'), (64,'冥想'),
                           (72,'语音留言'), (97,'Iris，这段我要删了！'), (116,'新年愿望！！'),
                           (143,'第三组录音'), (151,'Iris 的录音')]:
            if i <= last:
                return '录音 · ' + name
    if k in ('i2:273','i2:275','i2:247','i2:248') or 'PlayerCanvas' in loc:
        return '音乐和录音列表'
    if loc.startswith('网页 / '):
        site = loc[5:].strip()
        return '网页 · ' + {
            'CultWebsite': '光明之路', 'CultWebsite Variant': '光明之路（另一场景）',
            'SecretChat': '秘密聊天室', 'IrisY2kBlog': 'Iris 的博客', 'IrisPortfolio': 'Iris 的作品集',
            'IrisNewsletter (1)': 'Iris 的通讯', 'SeraphineBlog': 'Seraphine 的博客',
            'AlexBlog': 'Alex 的博客', 'LifeAfterCults': 'Life After Cults',
            'FindRealPeople': 'Find Real People', 'CalabasasChronicle': 'Calabasas Chronicle',
            '5StarReddit': '5Star 论坛'}.get(site, site)
    if 'Messenger' in loc or k in ('i2:31','i2:48','i2:49') or loc == 'PopUpAIM':
        return '即时通讯与历史消息'
    if 'Email' in loc or k in ('i2:123','i2:281','i2:282','i2:283'):
        return '邮件'
    if any(part in loc for part in ('设置','streamermode','SeziureWarning','OpeningCanvas','AspectRatio')):
        return '设置与开场提示'
    if any(part in loc for part in ('TaskBar','NotesCanvas','InputPassword','StudyGuide','回收站','Calculator','SaveCanvas')):
        return '窗口、任务栏和桌面工具'
    if any(part in loc for part in ('Browser','TabManager','Website.','AddressSystem')):
        return '浏览器和标签页'
    if any(part in loc for part in ('Quiz','Maze','Minigame','EscapeRoom')):
        return '问答和小游戏'
    if any(part in loc for part in ('Journal','Diary')):
        return '日记'
    if 'Credits' in loc or loc == '片尾':
        return '片尾和制作人员'
    if g == '动态界面':
        return '其他动态界面'
    return '其他场景和界面'


def where(r):
    k, loc = r['id'], r['location']
    labels = {
        'i2:31':'Iris · 语言表', 'i2:48':'Alex · 语言表', 'i2:49':'Stephanie · 语言表',
        'i2:157':'复习指南密码窗口', 'i2:121':'便笺窗口', 'i2:84':'关于我们 · 常见问题',
        'i2:36':'关于我们 · Whitmore', 'extra:83':'关于我们 · Seraphine',
        'extra:8':'详细警告', 'extra:9':'开场警告', 'extra:0':'直播模式说明',
        'i2:273':'音频列表', 'i2:275':'音频列表', 'i2:247':'秘密日记', 'i2:248':'秘密日记',
    }
    if k in labels:
        return labels[k]
    if loc.startswith('网页 / ') or loc == '桌面图标' or r['group'] == '剧情对话':
        return ''
    if r['group'] == '录音字幕':
        return loc.split('  ')[-1]
    return {
        'TaskBar.entries.appName':'任务栏', 'TaskBar.groups.displayName':'任务栏分组',
        'MessengerBuddyListCanvas':'联系人', 'IrisMessengerCanvas':'Iris', 'AlexMessengerCanvas':'Alex',
        'StephanieMessengerCnavas':'Stephanie', 'NotesCanvas':'便笺', 'OpeningCanvas':'开场',
        'InputPasswordCanvas':'密码窗口', 'SeziureWarningCanvas':'详细警告', 'CalculatorCanvas':'计算器',
        'EmailCanvas':'邮件', 'EmailCanvasExpose':'邮件', 'MusicPlayerCanvas':'音乐播放器',
        'Website.pages.pageTitle':'网页标题', 'TabManager.listofTabs.pageName':'标签页',
        'Canvas / streamermode':'直播模式', 'SecretDiaryCanvas':'秘密日记',
    }.get(loc, loc)


def write_markdown(rows):
    groups = defaultdict(list)
    index = {r['id']:r for r in rows}
    for r in rows:
        groups[section(r)].append(r)
    first = ['分场景用语', '设置与开场提示', '桌面图标', '窗口、任务栏和桌面工具',
             '邮件', '即时通讯与历史消息', '音乐和录音列表', '录音 · Iris，这段我要删了！',
             '录音 · 新年愿望！！', '网页 · 光明之路', '网页 · 光明之路（另一场景）',
             '网页 · 秘密聊天室', '日记', '浏览器和标签页', '问答和小游戏',
             '其他场景和界面', '其他动态界面']
    last = ['谜题提示', '动态片段', '显示规则与内置文本', '片尾和制作人员']
    chapters = [s for s in first if s in groups]
    chapters += [s for s in groups if s not in first + last]
    chapters += [s for s in last if s in groups]
    assert len(chapters) == len(set(chapters)) == len(groups)
    assert len({anchor(k) for k in index}) == len(rows)
    changes = [r for r in rows if r['old']]
    counts = Counter(r['mode'] for r in rows)
    lines = [
        "# lily’s world XD　英中翻译对照",
        '',
        f"简体中文补丁 0.2.1　·　{len(rows):,} 条记录　·　**含完整剧情、谜题线索和结局剧透**",
        '',
        '先看[截图对应条目](#focus)，或从[目录](#contents)跳到具体界面。按 Ctrl+F 可以查原文、译文或编号。',
        '',
        '可在最后一栏填写建议，或直接发来编号和改法。例如 \x60i2:157 → 复习指南\x60。长对话按消息拆行，编号后的“第 3 行”可用于定位。修改本文档不会改动游戏。',
        '',
        '<a id="focus"></a>', '', '## 截图对应条目', '',
        '| 截图 | 英文或界面 | 本版处理 | 对照位置 |', '|---|---|---|---|',
    ]
    focus = [
        ('1、2','Streamer Mode Settings','收起时不露字，展开后完整显示说明。',[('extra:0','直播模式说明'),('i2:361','管理员账户名')]),
        ('3','Photosensitive Seizure Warning','清除段首空白，先列症状，再说明如何处理。',[('extra:8','详细警告'),('extra:9','开场警告')]),
        ('4','The Radiant Path','“常见问题”标题下留出间距，分开三组问答。',[('i2:36','人物介绍'),('i2:84','常见问题')]),
        ('5、6','Audio Player','列表和底栏共用标题，切换语言后保留所选录音。',[('context:voice_iris','Iris，这段我要删了！'),('context:voice_newyear','新年愿望！！')]),
        ('7','Study Guide','桌面、密码窗口和任务栏统一用“复习指南”。',[('tmp:72','图标'),('i2:157','窗口'),('ui:app_study_guide','任务栏')]),
        ('8','Email','登录和注册表单用“邮箱”，桌面应用用“邮件”。',[('context:member_email','会员登录'),('context:signup_email','注册'),('tmp:676','桌面')]),
        ('9','Notes / Notes.txt','单独打开时，图标和任务栏均为“便笺”，窗口为“便笺.txt”。多种文档合并时显示“记事本”。',[('tmp:70','图标'),('i2:121','标题'),('ui:app_notes','任务栏'),('ui:group_notepad','多文档分组')]),
        ('10、13','Messenger','保留英文账号和游戏字体，三个账号字号一致、左侧对齐。',[('i2:221','Iris'),('i2:249','Stephanie'),('i2:192','Alex')]),
        ('11','MMMM d, yyyy','沿用游戏传入的日期。新消息与历史消息都按“年、月、日”显示。',[('display:date','日期格式'),('extra:3','Iris'),('tmp:108','Alex')]),
        ('12','Inbox','发件人和数字日期使用原版等宽字体，月/日/年格式不变，预览日期在同一列。',[('i2:92','Iris'),('i2:24','Charlotte'),('i2:13','Alex')]),
    ]
    for no, item, change, links in focus:
        assert all(k in index for k, label in links)
        lines.append(f'| {no} | {item} | {change} | '+ ' · '.join(link(k, label) for k, label in links) + ' |')
    lines.extend([
        '', '### 本轮改译举例', '',
        f'本轮修订了 {len(changes)} 条原有文案。搜“改译”可逐条核对。另为电脑设置中的两个 Restart 控件新增了单独的译法。',
        '', '| 编号 | 英文 | 内测版 1.2.1 | 0.2.1 |', '|---|---|---|---|',
    ])
    for k in ('tmp:259','extra:46','tmp:423','tmp:123','tmp:382','tmp:421','tmp:623',
              'i2:198','ui:tab_outdated','display:host'):
        r = index[k]
        assert r['old']
        lines.append('| ' + link(k, k) + ' | ' + ' | '.join(cell(txt(r[f])) for f in ('en','old','zh')) + ' |')
    lines.extend([
        '', '### 建议重点看', '',
        '- '+link('tmp:123','测验结束后')+'可以“重新开始”。电脑设置的'+link('context:restart_title','标题')+'和'+link('context:restart_button','按钮')+'仍显示“重启”。',
        '- '+link('tmp:1194','画展邀请函')+'中的 [admin name] 会按直播模式设置显示称呼。关闭管理员账户名后使用游戏默认名 Stephen。',
        '- '+link('display:host','连接和上传命令')+'与'+link('display:console1','传输命令')+'均保留原版 .net 域名。',
        '',
        '<a id="contents"></a>', '', '## 目录', '',
        '| 章节 | 条数 | 章节 | 条数 |', '|---|---:|---|---:|',
    ])
    def jump(i):
        if i >= len(chapters):
            return ' | '
        name = chapters[i]
        return f'[{name}](#s{i+1:02}) | {len(groups[name])}'
    for i in range(0,len(chapters),2):
        lines.append(f'| {jump(i)} | {jump(i+1)} |')
    lines += ['', '### 阅读说明', '',
              f'- 全表按编号统计，含 {counts["保留原文"]} 条保留原文、{counts["英文栏为空"]} 条原版英文栏为空的词条和 {counts["动态占位"]} 条动态占位。不同界面引用同一句话时可能有多个编号。',
              '- “英文栏为空”时，英文列列出游戏中的词条键，实际画面可能使用场景原文。动态占位会在游玩时替换。显示规则中的变量由游戏提供。',
              '- 表中省略颜色、字号、粗体等排版标签，表情图片用名称标注。英中对照保留人名、时间、变量和原文拼写。邮件中的制表符简化成间隔，字幕时间单位为秒。',
              '- 网页和对话里出现的网址、账号与指令均为游戏文本。', '']
    emitted = set()
    for i, chapter in enumerate(chapters, 1):
        lines += [f'<a id="s{i:02}"></a>', '', f'## {i:02}　{chapter}', '',
                  f'{len(groups[chapter])} 条　·　[回到目录](#contents)', '',
                  '| 编号与位置 | 英文 | 简体中文 | 校对意见 |', '|---|---|---|---|']
        for r in groups[chapter]:
            k = r['id']
            assert k not in emitted
            emitted.add(k)
            label = [where(r)]
            if r['old']:
                label.append('改译')
            elif r['added']:
                label.append('新增')
            if r['mode'] != '译文':
                label.append(r['mode'])
            if k == 'extra:8':
                label.append('段落顺序有调整')
            if k == 'tmp:82':
                label.append('原文刻意重复')
            parts = split_row(r)
            label = ' · '.join(filter(None, label))
            for n, (en, zh) in enumerate(parts, 1):
                key = (f'<a id="{anchor(k)}"></a>' if n == 1 else '') + '\x60' + k + '\x60'
                if n == 1 and label:
                    key += '<br>' + cell(label)
                if len(parts) > 1:
                    key += f'<br>第 {n} 行'
                lines.append(f'| {key} | {cell(en)} | {cell(zh)} |  |')
        lines.append('')
    assert emitted == index.keys()
    lines.extend(['[回到截图对应条目](#focus)　·　[回到目录](#contents)', ''])
    body = '\n'.join(lines)
    ids = re.findall(r'<a id="([^"]+)"></a>', body)
    assert len(ids) == len(set(ids))
    assert set(re.findall(r'\]\(#([^)]+)\)',body)).issubset(set(ids))
    assert all(line.count('|') == 5 for line in lines if line.startswith('|'))
    return body


def export(rows):
    body = write_markdown(rows)
    # Regenerating a catalog must not destroy comments made in the reader's copy.
    source = Path('docs/英中对照.md')
    target = Path('release/LilyCN-0.2.1-英中对照.md')
    target.parent.mkdir(exist_ok=True)
    def signed(text):
        digest = hashlib.sha256(text.encode('utf-8')).hexdigest()
        return text + f'\n<!-- generated sha256={digest} -->\n'
    for p in (source, target):
        if p.exists():
            previous = p.read_text(encoding='utf-8-sig')
            if previous == signed(body):
                continue
            if previous != signed(previous.rsplit('\n<!-- generated sha256=', 1)[0]):
                raise RuntimeError(f'{p} 已有校对意见，请先将批注另存。')
        p.write_text(signed(body), encoding='utf-8', newline='\n')
    print(target, target.stat().st_size)
