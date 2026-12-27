"""python one.py <text in sounds.py>  Runs only the part of sounds.py that starts at the line with this text, up to the next comment line at the margin."""
import sys
src=open('D:/CONCLUSION/Tools/Sounds/sounds.py',encoding='utf8').read().split('\n')
head=src[:next(i for i,l in enumerate(src) if l.startswith('for i in range(4): # soft boot'))]
at=next(i for i,l in enumerate(src) if sys.argv[1] in l); end=next((i for i in range(at+1,len(src)) if src[i].startswith('# ')),len(src))
v=next(i for i,l in enumerate(src) if l.startswith('def voice')); throat=src[v:next(i for i in range(v,len(src)) if src[i].startswith('bell='))+1] # the cries of animals share it
exec('\n'.join(head+throat+src[at:end]))
