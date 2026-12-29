"""Publish only allow-listed camera captures from the three isolated control runs."""
import hashlib
import json
from pathlib import Path
import shutil
import struct


PAGES = [
    ('settings', '01', '收起设置', '窗口底部不再露出下一层的文字。'),
    ('expanded', '02', '展开设置', '查看直播模式设置，说明文字完整显示为两行。'),
    ('warning', '03', '开场警告', '左侧齐行，症状、处理方法和家长须知各自成段。'),
    ('faq', '04', '常见问题', '标题和第一组问答之间留出空白，三组问答保留各自的段间距。'),
    ('voice-0', '05', 'Iris 的录音', '选中第一条，列表与左下方都显示“Iris，这段我要删了！”。'),
    ('voice-1', '06', '新年愿望', '切到第二条，列表与左下方都显示“新年愿望！！”。'),
    ('StudyGuideButton', '07', '复习指南', '桌面、密码窗口和任务栏名称一致。'),
    ('login', '08', '会员登录', '登录用“邮箱”，桌面程序用“邮件”。'),
    ('NotesButton', '09', '便笺', '图标和单独打开时的任务栏显示“便笺”，标题保留 .txt 扩展名。'),
    ('contacts', '10', '联系人', '三个账号都用原版 Source Code Pro，字号与文字左边缘一致。'),
    ('date', '11', '新消息日期', '日期取自游戏，中文按年、月、日排列。测试时间与剧情中的历史日期不同。'),
    ('inbox', '12', '收件箱', '发件人与日期恢复等宽字体。日期在同一列，保留月/日/年。'),
    ('music', '＋', '歌单线索', '歌名按中文显示，连起来读就是暗号的提示。按 F6 可对照英文原名。'),
    ('diary', '＋', '秘密日记', '日记录音也让播放栏和列表共用译名。'),
]


def build(checks, dest, report):
    versions = {'proofShip2':'0.4.0','proofPrevious2':'1.2.0','proofplain2':'0.4.0'}
    meta = {}
    dest.mkdir(parents=True,exist_ok=True)
    for mode, version in versions.items():
        log = (checks/f'{mode}-bep.log').read_text(encoding='utf-8-sig',errors='replace')
        assert f'Loading [Lily CN {version}]' in log and 'PROBE END' in log, mode
        assert 'isolated=LilyCN_Test_02' in log and 'PASS private-settings' in log, mode
        payload = json.loads((checks/f'{mode}-payload.json').read_text(encoding='utf-8-sig'))
        assert payload == json.loads((dest.parent/f'LilyCN-{version}/payload/hashes.json').read_bytes()), mode
        records = {}
        screens = [page[0] for page in PAGES]
        if mode == 'proofShip2':
            screens.extend(('inbox-en', 'contacts-en'))
        for k in screens:
            name = f'{mode}-{k}.png'
            src = checks/name
            raw = src.read_bytes()
            assert raw[:8] == b'\x89PNG\r\n\x1a\n' and struct.unpack('>II',raw[16:24]) == (2560,1440)
            assert src.stat().st_mtime >= (checks/f'{mode}-payload.json').stat().st_mtime, name
            records[name] = hashlib.sha256(raw).hexdigest()
            shutil.copyfile(src,dest/name)
        meta[mode] = dict(version=version,payload=payload,screens=records)
    report.mkdir(parents=True,exist_ok=True)
    (report/'screens.json').write_text(json.dumps(meta,indent=2)+'\n',encoding='utf-8')
    render(dest)


def render(dest):
    template = Path(__file__).with_name('proof_gallery.html').read_text(encoding='utf8')
    assert template.count('__LILY_PAGES__') == 1
    (dest/'index.html').write_text(template.replace('__LILY_PAGES__',json.dumps(PAGES,ensure_ascii=False)),encoding='utf8')
