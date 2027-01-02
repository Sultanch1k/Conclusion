"""Icons of the rich things. blender -b --factory-startup -P luxury_icons.py"""
import os
__LUXICONS=1
_D=open(os.path.join(os.path.dirname(os.path.abspath(__file__)),'dyes_icons.py'),encoding='utf8').read()
exec(open(os.path.join(os.path.dirname(os.path.abspath(__file__)),'luxury.py'),encoding='utf8').read())
_D=_D[_D.index('sc=bpy'):_D.index("\nshot('Table'")].replace('Resources/Dyes/Icons','Resources/Luxury/Icons').replace("get('SignGold')","get('Gilt62')")
exec(_D)
_D2=_D.replace('r*.45)','r*2.3)'); CARPET=_D2[_D2.index('def shot'):]
for n in list(PR if 'PR' in globals() and PR else []): shot(n,[n],None,.9 if n not in('Lux_Carpet',) else .2)
exec(CARPET); shot('Lux_Carpet',['Lux_Carpet'],None,.2)
