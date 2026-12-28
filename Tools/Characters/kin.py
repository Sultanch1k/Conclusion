"""Looks for the families of the players (block 20). The same parts as in parts.py, other colours.
python kin.py writes out/kin.json for Tools/MainWorld/KinArt.cs; icons.py draws the portraits when ONLY names them."""
import json,os
BASE=dict(Sole='2E211B',Brass='D0A047',Leaf='5F8440',ClothC='2F5D50',Fur='4A3528',Bead='A8392C')
def w(extra,scale,**c): return dict(parts='Head_F Hair_Plait '+extra+' Hands_F Shirt_F Skirt Sash_F Boots_F',colors={**BASE,**dict(Skin='F3BE9A',Linen='F2EAD6',ClothB='35505E',Leather='7A3B2A',Lips='D0685F'),**c},scale=scale)
EYES=['4E7FA8','6B4226','4F7F5C','6E8FA0','7A5A30']
def w2(hair,extra,scale,iris,**c):
    """A grown woman in the finer parts of charm.py."""
    o=w(extra,scale,**{**dict(Lips='C9646A',Iris=iris),**c}); o['parts']=o['parts'].replace('Head_F Hair_Plait','Head_W '+hair).replace('Shirt_F','Shirt_W'); return o
def m(extra,scale,**c): return dict(parts='Head_M '+extra+' Hands_M Shirt_M Sharovary Boots',colors={**BASE,**dict(Skin='DB9A70',Linen='E6DCC2',Trim='C49A55',Leather='5C3A25',Lips='B9705A'),**c},scale=scale)
KIN={
 'Kin_F1':w2('Hair_Braids','Ribbon Kersetka Beads',.94,'4E7FA8',Hair='B98448',ClothA='34495A',ClothC='7E3340',Trim='D8C7A0',Accent='34495A',Bead='A8392C'),
 'Kin_F2':w2('Hair_Crown','Beads Earrings',.92,'6B4226',Hair='4A3528',Skin='E8AC86',ClothA='6F4560',Trim='D9B25F',Accent='C08A3C',Bead='C2402F'),
 'Kin_F3':w2('Hair_Loose','Wreath Kersetka',.93,'4F7F5C',Hair='C99A4E',ClothA='4F7350',ClothC='34495A',Trim='C98B4B',Accent='B4553A'),
 'Kin_F4':w2('Hair_Maiden','Ribbon Earrings',.95,'7A5A30',Hair='7A4526',Skin='EDB48E',ClothA='B0643F',Trim='6A3B22',Accent='2F6470'),
 'Kin_F5':w2('Hair_Veiled','Namitka Kersetka Beads',.93,'6E8FA0',Lips='BC7462',Hair='A9A39A',Skin='E8AC86',ClothA='4B3A34',ClothC='4B4C54',Trim='B9A06A',Accent='6F4560',Bead='A8392C'),
 'Kin_F6':w2('Hair_Maiden','Wreath Beads',.91,'4F7F5C',Hair='6A3B22',ClothA='2F6470',Trim='D2A24E',Accent='A8392C',Bead='C2402F'),
 'Kin_F7':w2('Hair_Crown','Kersetka Earrings',.95,'6B4226',Hair='4A3528',ClothA='7C3B2B',ClothC='C08A3C',Trim='6A3B22',Accent='3F6B5C'),
 'Kin_F8':w2('Hair_Braids','Kersetka Earrings',.94,'4E7FA8',Hair='B98448',Skin='EDB48E',ClothA='5E6B3C',ClothC='6A4A36',Trim='D9B25F',Accent='B23A34'),
 'Kin_M1':m('Hair_Short Beard_Full Sash_M Pouch',.98,Hair='7A4526',ClothA='34495A',ClothB='4B3A34',Accent='B23A34'),
 'Kin_M2':m('Hair_Bowl Moustache Coat_Sleeveless Belt_Leather',1.0,Hair='4A3528',Skin='E0A783',ClothA='6A4A36',ClothB='34495A',Accent='4C7A4A'),
 'Kin_M3':m('Hair_Swept Moustache_Long Sash_Wide Bracers',.97,Hair='B98448',ClothA='4F7350',ClothB='7C3B2B',Accent='C08A3C'),
 'Kin_M4':m('Hair_Bowl Beard_Full Coat_Sleeveless Sash_M Pouch',.99,Hair='A9A39A',Skin='E0A783',ClothA='565962',ClothB='4B3A34',Accent='6F4560'),
 'Kin_M5':m('Hair_Short Moustache Belt_Leather Strap Pouch',.96,Hair='6A3B22',Skin='E3A57C',ClothA='C08A3C',ClothB='3F6B5C',Accent='A8392C'),
 'Kin_M6':m('Hair_Swept Beard_Full Hat_Fur Sash_Wide',1.0,Hair='4A3528',ClothA='7E3340',ClothB='3C3A44',Accent='B9A06A',Fur='4B382B'),
 'Kin_M7':m('Hair_Bowl Moustache_Long Coat_Sleeveless Strap Sash_Wide',.98,Hair='7A4526',ClothA='5E6B3C',ClothB='6A4A36',Accent='B4553A'),
 'Kin_M8':m('Hair_Short Moustache_Long Belt_Leather Bracers Pouch',.95,Hair='B98448',Skin='E3A57C',ClothA='2F6470',ClothB='5A4636',Accent='D2A24E')}
# The people of the settlement (block 28): the smith in a leather jerkin, the innkeeper, the furrier, the miller white with flour, the old herbalist and their kin.
FOLK={
 'Folk_Smith':m('Hair_Short Beard_Full Coat_Sleeveless Belt_Leather Bracers',1.04,Hair='3A2A22',Skin='D08E66',Linen='CFC3A6',ClothA='6B4630',ClothB='43403E',Accent='8E5A34',Leather='4A3024'),
 'Folk_SmithWife':w2('Hair_Veiled','Namitka Beads Earrings',.95,'6B4226',Hair='4A3528',Skin='EDB48E',ClothA='8A3B2E',Trim='D9B25F',Accent='3C3A44',Bead='D2A24E'),
 'Folk_Keeper':w2('Hair_Crown','Kersetka Beads Earrings',.96,'4F7F5C',Hair='8A3F22',Skin='F3BE9A',ClothA='A8392C',ClothC='D2A24E',Trim='F0E2BC',Accent='2F5D50',Bead='C2402F'),
 'Folk_KeeperMan':m('Hair_Bowl Moustache Zhupan Sash_Wide',1.01,Hair='7A4526',Skin='E3A57C',ClothA='3F6B5C',ClothB='4B3A34',Trim='D9B25F',Accent='A8392C'),
 'Folk_Furrier':m('Hair_Bowl Moustache_Long Hat_Fur Coat_Sleeveless Strap Belt_Leather Pouch',.99,Hair='6E5F55',ClothA='7A5236',ClothB='5E5442',Accent='4C7A4A',Fur='7A4A2C'),
 'Folk_FurrierSon':m('Hair_Swept Belt_Leather Bracers Pouch',.93,Hair='B98448',Skin='E8B08A',ClothA='B98A52',ClothB='6A4A36',Accent='7C3B2B'),
 'Folk_Miller':m('Hair_Short Moustache Sash_M',1.02,Hair='C9C2B2',Skin='E3B392',Linen='F4EEDF',ClothA='D8CDB2',ClothB='BFB39A',Trim='E8DEC4',Accent='7E93A0'),
 'Folk_MillerWife':w2('Hair_Veiled','Namitka Kersetka',.95,'4E7FA8',Hair='B98448',Skin='F0BE98',ClothA='5C7A94',ClothC='B9A06A',Trim='F0E2BC',Accent='B4553A'),
 'Folk_Healer':w2('Hair_Veiled','Namitka Kersetka Beads',.90,'6E8FA0',Hair='D5D0C6',Skin='E2A884',Linen='EFE8D8',ClothA='4B4C54',ClothC='3F5A46',Trim='A9A07A',Accent='6F4560',Bead='6A8F5A',Lips='BC7462'),
 'Folk_HealerGirl':w('Wreath',.86,Hair='C99A4E',Skin='F6C6A4',ClothA='5F8F6A',Trim='E6D49A',Accent='D2A24E'),
 # The camp of the army (block 30). The faces and the clothes are ours, no portrait is copied.
 'Folk_Hetman':m('Hair_Bowl Moustache_Long Hat_Fur Zhupan Sash_Wide',1.05,Hair='6B5B50',Skin='D9A078',Linen='F0E6CF',ClothA='8E2A2C',ClothB='3A2A30',Trim='D9B25F',Accent='D2A24E',Fur='4A3528',Leather='6E2F26'),
 'Folk_Scribe':m('Hair_Swept Beard_Full Zhupan Belt_Leather Pouch',1.0,Hair='4A3528',Skin='E8B08A',Linen='F4EEDF',ClothA='2F4358',ClothB='3C3A44',Trim='B9A06A',Accent='7E3340',Leather='4A3024'),
 'Folk_Quarter':m('Hair_Short Moustache_Long Hat_Fur Zhupan Strap Sash_M Pouch',1.03,Hair='A9A39A',Skin='D08E66',ClothA='4F5E3A',ClothB='5A4636',Trim='8E6A3E',Accent='8A3B2E',Fur='6E5F55'),
 'Folk_Guard1':m('Hair_Bowl Moustache_Long Zhupan Sash_Wide Strap',1.02,Hair='3A2A22',Skin='D9966C',ClothA='34507A',ClothB='7C3B2B',Trim='C9A35C',Accent='A8392C'),
 'Folk_Guard2':m('Hair_Swept Moustache Hat_Fur Zhupan Sash_M Bracers',.99,Hair='B98448',Skin='E8B08A',ClothA='7E4A2C',ClothB='34495A',Trim='D8C7A0',Accent='4C7A4A',Fur='5A4636'),
 'Folk_Guard3':m('Hair_Bowl Beard_Full Coat_Sleeveless Sash_Wide Bracers Strap',1.04,Hair='7A4526',Skin='DB9A70',ClothA='5C2F33',ClothB='4B4C54',Accent='C08A3C'),
 'Folk_Guard4':m('Hair_Short Moustache_Long Hat_Fur Coat_Sleeveless Belt_Leather Pouch',.97,Hair='4A3528',Skin='E3A57C',ClothA='3F6B5C',ClothB='6A4A36',Accent='D2A24E',Fur='7A4A2C'),
 # The town over the river (block 32): the steward of the owner, the reeve, the keeper of stores, traders, gunsmiths and four haiduks in blue of one cut.
 'Folk_Steward':m('Hair_Short Moustache_Long Hat_Fur Zhupan Sash_Wide',1.03,Hair='8A8178',Skin='E3B392',Linen='F4EEDF',ClothA='4A2F52',ClothB='3A2A30',Trim='D9B25F',Accent='B9A06A',Fur='2E2A2A',Leather='3E2A20'),
 'Folk_Reeve':m('Hair_Bowl Beard_Full Zhupan Belt_Leather Pouch',1.01,Hair='6E5F55',Skin='E0A783',Linen='F0E6CF',ClothA='6A3A24',ClothB='3C3A44',Trim='D8C7A0',Accent='2F5D50',Leather='4A3024'),
 'Folk_Stores':m('Hair_Short Moustache Coat_Sleeveless Belt_Leather Pouch Strap',.99,Hair='B98448',Skin='EDB48E',Linen='EFE8D8',ClothA='5E6B6E',ClothB='4B3A34',Accent='A8392C',Leather='5C3A25'),
 'Folk_Trader':m('Hair_Bowl Moustache Hat_Fur Zhupan Sash_M Pouch',1.0,Hair='4A3528',Skin='E8B08A',Linen='F4EEDF',ClothA='2F6470',ClothB='6A4A36',Trim='E8DEC4',Accent='C08A3C',Fur='8E6A44'),
 'Folk_TraderWife':w2('Hair_Crown','Kersetka Beads Earrings',.95,'6E8FA0',Hair='C99A4E',Skin='F6C6A4',Linen='F4EEDF',ClothA='34507A',ClothC='8E2A2C',Trim='E6D49A',Accent='D2A24E',Bead='D9B25F'),
 'Folk_Gunner':m('Hair_Short Beard_Full Coat_Sleeveless Belt_Leather Bracers',1.03,Hair='A9A39A',Skin='D9966C',Linen='CFC3A6',ClothA='4B4C54',ClothB='43403E',Accent='8E5A34',Leather='3E2A20'),
 'Folk_GunnerBoy':m('Hair_Swept Belt_Leather Bracers',.92,Hair='7A4526',Skin='F0BE98',Linen='E6DCC2',ClothA='7C5A3A',ClothB='4F5E3A',Accent='C08A3C'),
 'Folk_Haiduk1':m('Hair_Bowl Moustache_Long Hat_Fur Zhupan Sash_Wide Strap',1.04,Hair='4A3528',Skin='D9A078',ClothA='2F4A78',ClothB='3C3A44',Trim='E8DEC4',Accent='A8392C',Fur='3A2E28'),
 'Folk_Haiduk2':m('Hair_Short Moustache Hat_Fur Zhupan Sash_M Strap',1.0,Hair='B98448',Skin='E8B08A',ClothA='2F4A78',ClothB='4B3A34',Trim='E8DEC4',Accent='A8392C',Fur='5A4636'),
 'Folk_Haiduk3':m('Hair_Swept Moustache_Long Hat_Fur Zhupan Sash_M Pouch',1.01,Hair='7A4526',Skin='E3A57C',ClothA='34507A',ClothB='43403E',Trim='E8DEC4',Accent='8E2A2C',Fur='4A3528'),
 'Folk_Haiduk4':m('Hair_Bowl Beard_Full Hat_Fur Zhupan Belt_Leather Strap',.98,Hair='3A2A22',Skin='DB9A70',ClothA='34507A',ClothB='5A4636',Trim='E8DEC4',Accent='B23A34',Fur='6E5F55'),
 # They come only on market days: a potter, a beekeeper, a weaver and a carter with salt.
 'Folk_Potter':m('Hair_Short Beard_Full Belt_Leather Bracers',1.0,Hair='8A8178',Skin='D9966C',Linen='DCCDB0',ClothA='8A5A3C',ClothB='5A4636',Accent='C46F42'),
 'Folk_Beekeeper':m('Hair_Bowl Beard_Full Coat_Sleeveless Sash_M',.97,Hair='A9A39A',Skin='E0A783',Linen='F0E6CF',ClothA='7E7040',ClothB='4B4A3C',Accent='DDB43E'),
 'Folk_Weaver':w2('Hair_Braids','Kersetka Beads',.98,'7A5A30',Hair='6E4A34',Skin='EDB48E',Linen='F4EEDF',ClothA='4F6B3E',ClothC='6A2F44',Trim='E6D49A',Accent='C6402F',Bead='A8392C'),
 'Folk_Carter':m('Hair_Bowl Moustache_Long Hat_Fur Belt_Leather Strap Pouch',1.02,Hair='4A3528',Skin='C98A5E',Linen='CFC3A6',ClothA='6E6A5E',ClothB='4A4238',Accent='8E5A34',Fur='4A3A2C')}
# Men too look at the world with eyes of their own colour.
for i,(n,o) in enumerate(sorted({**KIN,**FOLK}.items())):
    if 'Head_M' in o['parts']: o['colors'].setdefault('Iris',EYES[i%5])
WOMEN={'Oksana':dict(parts='Head_W Hair_Maiden Wreath Hands_F Shirt_W Kersetka Skirt Sash_F Beads Earrings Boots_F',colors=dict(Lips='C9646A',Iris='4F7F5C'),scale=.93)}
if __name__=='__main__':
    p=os.path.join(os.path.dirname(os.path.abspath(__file__)),'out','kin.json'); json.dump({**KIN,**FOLK,**WOMEN},open(p,'w'),indent=1); print(p,len(KIN),len(FOLK))
