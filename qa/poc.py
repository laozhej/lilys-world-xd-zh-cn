import json,csv,pathlib
src=pathlib.Path('D:/Documents/Some game REAs/lily-world-XD-rea')
rows=list(csv.DictReader((src/'handoff_i2_terms.csv').open(encoding='utf-8-sig',newline='')))
mp={0:'- 游戏中会突然出现电脑特效，不适合光敏性癫痫患者游玩。\n- 如要直播或录制游戏，请先检查设置。\n- 内容预警和直播注意事项详见 lilysworldxd.com。',150:'设置',276:'简体中文',278:'英语',361:'使用电脑管理员名称'}
out={'schema':1,'i2':{rows[k]['term']:v for k,v in mp.items()}}
pathlib.Path('out').mkdir(exist_ok=True)
pathlib.Path('out/zh-CN.json').write_text(json.dumps(out,ensure_ascii=False,indent=2),encoding='utf-8')
