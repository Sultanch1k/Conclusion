# Adds a plain text section (# and ## headings, - items) to the end of the Word file Docs/Logic.md.
import sys,zipfile,shutil,os
from xml.sax.saxutils import escape
src,text=sys.argv[1:3]
def par(line):
    head=line.startswith('#'); big=line.startswith('# ')
    t=line.lstrip('# ') if head else ('• '+line[2:] if line.startswith('- ') else line)
    r='<w:rPr><w:rFonts w:eastAsia="Times New Roman" w:cs="Times New Roman"/>'+('<w:b/>' if head else '')+f'<w:sz w:val="{32 if big else 28 if head else 24}"/><w:lang w:val="uk-UA"/></w:rPr>'
    pp=('<w:pageBreakBefore/>' if big else '')+f'<w:spacing w:before="{240 if head else 0}" w:after="80" w:line="240" w:lineRule="auto"/><w:ind w:firstLine="0"/><w:jc w:val="left"/>'
    if head: pp=('<w:keepNext/>')+pp
    return f'<w:p><w:pPr>{pp}</w:pPr><w:r>{r}<w:t xml:space="preserve">{escape(t)}</w:t></w:r></w:p>'
lines=[l.rstrip() for l in open(text,encoding='utf-8') if l.strip()]
z=zipfile.ZipFile(src); d=z.read('word/document.xml').decode('utf-8')
assert lines[0].lstrip('# ') not in d, 'already added'
i=d.rindex('<w:sectPr'); d=d[:i]+''.join(map(par,lines))+d[i:]
tmp=src+'.new'
with zipfile.ZipFile(tmp,'w',zipfile.ZIP_DEFLATED) as o:
    for n in z.infolist(): o.writestr(n, d.encode('utf-8') if n.filename=='word/document.xml' else z.read(n.filename))
z.close(); os.replace(tmp,src)
import xml.dom.minidom; xml.dom.minidom.parseString(zipfile.ZipFile(src).read('word/document.xml')); print('ok',len(lines))
