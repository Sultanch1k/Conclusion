"""python one.py <text in sounds.py>  Runs only the part of sounds.py that starts at the line with this text, up to the next comment line at the margin."""
import sys
src=open('D:/CONCLUSION/Tools/Sounds/sounds.py',encoding='utf8').read().split('\n')
head=src[:next(i for i,l in enumerate(src) if l.startswith('for i in range(4): # soft boot'))]
at=next(i for i,l in enumerate(src) if sys.argv[1] in l); end=next((i for i in range(at+1,len(src)) if src[i].startswith('# ')),len(src))
exec('\n'.join(head+src[at:end]))
