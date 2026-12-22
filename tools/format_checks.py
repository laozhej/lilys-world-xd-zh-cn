"""Stable source keys for the runtime catalog and the bilingual review files."""
import re
BREAK = re.compile(r'\r\n|\n|\r')
TOKEN = re.compile(r'</?[A-Za-z][a-zA-Z0-9-]*(?:[ =][^<>\r\n]*)?>|\[(?:[^\[\]\r\n]+)\]|\{[^{}\r\n]*\}|\r\n|\n|\r|\t')
def key(name,r):
    if name.startswith('tmp_'):name='tmp'
    if name=='yarn':return name+':'+r['project']+':'+r['line_id']
    if name in ('video','phone'):return ':'.join((name,r['scene'],r['object_path_id'],r['index']))
    return name+':'+r.get('idx',r.get('id',''))

def protected_source(key, en):
    # The quoted newspaper interview uses [club] as an editorial clarification.
    # The Chinese noun 广播社 includes it. Keep all other bracketed tokens protected.
    if key == 'tmp:542':
        assert en.count('quit radio [club] out of nowhere') == 1
        return en.replace('quit radio [club] out of nowhere', 'quit radio club out of nowhere')
    # After merging the two-line masthead into one Chinese line, drop the unequal
    # size tags so the newspaper title renders at a uniform size.
    if key == 'tmp:203':
        assert en == '<size=78%>THE CALABASAS\n<size=100%>CHRONICLE'
        return 'THE CALABASAS\nCHRONICLE'
    # Original Yarn line mistyped the opening <b> tag as </b>.
    if key == 'yarn:PhoneChatProgram:line:ea272cb5':
        assert '</b>Mei Han is Lily’s mom</b>' in en
        return en.replace('</b>Mei Han is Lily’s mom</b>', '<b>Mei Han is Lily’s mom</b>')
    return en

def expected_tokens(en,deleted):
    """Only remove explicitly reviewed line breaks. Indices start at 1, CRLF counts once."""
    lines=BREAK.split(en)
    assert sorted(set(deleted))==deleted and all(1<=i<len(lines) for i in deleted)
    result=[]
    idx=0
    for token in TOKEN.findall(en):
        if BREAK.fullmatch(token):
            idx+=1
            if idx in deleted:continue
        result.append(token)
    return result
