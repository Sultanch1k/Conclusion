"""Looks for the families of the players (block 20). The same parts as in parts.py, other colours.
python kin.py writes out/kin.json for Tools/MainWorld/KinArt.cs; icons.py draws the portraits when ONLY names them."""
import json,os
BASE=dict(Sole='2E211B',Brass='D0A047',Leaf='5F8440',ClothC='2F5D50',Fur='4A3528',Bead='A8392C')
def w(extra,scale,**c): return dict(parts='Head_F Hair_Plait '+extra+' Hands_F Shirt_F Skirt Sash_F Boots_F',colors={**BASE,**dict(Skin='F3BE9A',Linen='F2EAD6',ClothB='35505E',Leather='7A3B2A',Lips='D0685F'),**c},scale=scale)
def m(extra,scale,**c): return dict(parts='Head_M '+extra+' Hands_M Shirt_M Sharovary Boots',colors={**BASE,**dict(Skin='DB9A70',Linen='E6DCC2',Trim='C49A55',Leather='5C3A25',Lips='B9705A'),**c},scale=scale)
KIN={
 'Kin_F1':w('Ribbon Kersetka Beads',.94,Hair='B98448',ClothA='34495A',ClothC='7E3340',Trim='D8C7A0',Accent='34495A',Bead='A8392C'),
 'Kin_F2':w('Beads',.92,Hair='4A3528',Skin='E8AC86',ClothA='6F4560',Trim='D9B25F',Accent='C08A3C',Bead='C2402F'),
 'Kin_F3':w('Wreath Kersetka',.93,Hair='C99A4E',ClothA='4F7350',ClothC='34495A',Trim='C98B4B',Accent='B4553A'),
 'Kin_F4':w('Ribbon',.95,Hair='7A4526',Skin='EDB48E',ClothA='B0643F',Trim='6A3B22',Accent='2F6470'),
 'Kin_F5':w('Kersetka Beads',.93,Hair='A9A39A',Skin='E8AC86',ClothA='4B3A34',ClothC='4B4C54',Trim='B9A06A',Accent='6F4560',Bead='A8392C'),
 'Kin_F6':w('Wreath Beads',.91,Hair='6A3B22',ClothA='2F6470',Trim='D2A24E',Accent='A8392C',Bead='C2402F'),
 'Kin_F7':w('Ribbon Kersetka',.95,Hair='4A3528',ClothA='7C3B2B',ClothC='C08A3C',Trim='6A3B22',Accent='3F6B5C'),
 'Kin_F8':w('Kersetka',.94,Hair='B98448',Skin='EDB48E',ClothA='5E6B3C',ClothC='6A4A36',Trim='D9B25F',Accent='B23A34'),
 'Kin_M1':m('Hair_Short Beard_Full Sash_M Pouch',.98,Hair='7A4526',ClothA='34495A',ClothB='4B3A34',Accent='B23A34'),
 'Kin_M2':m('Hair_Bowl Moustache Coat_Sleeveless Belt_Leather',1.0,Hair='4A3528',Skin='E0A783',ClothA='6A4A36',ClothB='34495A',Accent='4C7A4A'),
 'Kin_M3':m('Hair_Swept Moustache_Long Sash_Wide Bracers',.97,Hair='B98448',ClothA='4F7350',ClothB='7C3B2B',Accent='C08A3C'),
 'Kin_M4':m('Hair_Bowl Beard_Full Coat_Sleeveless Sash_M Pouch',.99,Hair='A9A39A',Skin='E0A783',ClothA='565962',ClothB='4B3A34',Accent='6F4560'),
 'Kin_M5':m('Hair_Short Moustache Belt_Leather Strap Pouch',.96,Hair='6A3B22',Skin='E3A57C',ClothA='C08A3C',ClothB='3F6B5C',Accent='A8392C'),
 'Kin_M6':m('Hair_Swept Beard_Full Hat_Fur Sash_Wide',1.0,Hair='4A3528',ClothA='7E3340',ClothB='3C3A44',Accent='B9A06A',Fur='4B382B'),
 'Kin_M7':m('Hair_Bowl Moustache_Long Coat_Sleeveless Strap Sash_Wide',.98,Hair='7A4526',ClothA='5E6B3C',ClothB='6A4A36',Accent='B4553A'),
 'Kin_M8':m('Hair_Short Moustache_Long Belt_Leather Bracers Pouch',.95,Hair='B98448',Skin='E3A57C',ClothA='2F6470',ClothB='5A4636',Accent='D2A24E')}
if __name__=='__main__':
    p=os.path.join(os.path.dirname(os.path.abspath(__file__)),'out','kin.json'); json.dump(KIN,open(p,'w'),indent=1); print(p,len(KIN))
