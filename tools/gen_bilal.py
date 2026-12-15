import re, os, glob, sys

SRC='Fighters/Kaede/Instances/Fighter_Kaede.tscn'
DST='Fighters/Bilal/Instances/Fighter_Bilal.tscn'
os.makedirs(os.path.dirname(DST), exist_ok=True)
txt=open(SRC).read()

id2name=dict((m.group(2), m.group(1)) for m in re.finditer(r'&"([^"]+)": SubResource\("([^"]+)"\)', txt))
print("library entries:", len(id2name))

def listing(move):
    return [f.replace('\\','/') for f in sorted(glob.glob('Fighters/Bilal/Sprites/%s/*.png'%move))]
GUARD=['Fighters/Bilal/Sprites/guard.png']
SLOT={'Idle':(listing('idle'),True),
      'Walk_Forward':(listing('walk_forward'),True),
      'Walk_Backwards':(listing('walk_back'),True),
      'Crouch_Enter':(listing('crouch_enter'),False),
      'Crouching':(listing('crouching'),True),
      'Crouch_Exit':(listing('crouch_exit'),False),
      'Jump_Neutral':(listing('jump_neutral'),False),
      'Jump_Forward':(listing('jump_neutral'),False),
      'Jump_Backwards':(listing('jump_neutral'),False),
      'Falling':(listing('falling'),True),
      'Landing':(listing('landing'),False),
      'Blocking_Neutral':(listing('blocking'),True),
      'Blockstun_Neutral':(listing('blockstun'),True),
      'Hit_Weak':(listing('hit_weak'),False),
      'Hit_Strong':(listing('hit_strong'),False),
      'Hit_Down':(listing('hit_down'),False),
      'Hit_GetUp':(listing('hit_getup'),False),
      '5A':(listing('punch'),False), '5B':(listing('punch'),False), 'j_5A':(listing('punch'),False),
      '2A':(listing('punch'),False), '2B':(listing('punch'),False), 'j_5B':(listing('punch'),False),
      '5C':(listing('kick'),False), '66B':(listing('kick'),False), '623B':(listing('kick'),False),
      '623B_2':(listing('kick'),False), '2C':(listing('kick'),False), 'j_5C':(listing('kick'),False),
      '236C_1':(listing('kick'),False), '236C_2':(listing('kick'),False), '236C_3':(listing('kick'),False),
      '236236A':(listing('kick'),False)}
for k,v in SLOT.items(): print("  slot", k, len(v[0]), "frames")

def frames_for(name):
    f,loop=SLOT.get(name,([],False))
    return (f if f else GUARD), loop

ext_lines=re.findall(r'^\[ext_resource [^\n]*\]$', txt, re.M)
keep=[l for l in ext_lines if '/Sprites/' not in l]
allframes=sorted(set(sum([v[0] for v in SLOT.values()],[])+GUARD))
fid={p:'bf%03d'%i for i,p in enumerate(allframes)}
new_ext=['[ext_resource type="Texture2D" path="res://%s" id="%s"]'%(p,fid[p]) for p in allframes]

out_anims=[]
for bid, body in re.findall(r'\[sub_resource type="Animation" id="([^"]+)"\](.*?)(?=\n\[)', txt, re.S):
    m=re.search(r'resource_name = "([^"]+)"', body)
    name=id2name.get(bid) or (m.group(1) if m else bid)
    step_m=re.search(r'step = ([\d.eE+-]+)', body)
    step=step_m.group(1) if step_m else '0.0166667'
    keys=re.search(r'tracks/0/keys = \{(.*?)\n\}', body, re.S)
    if keys:
        times=re.search(r'"times": PackedFloat32Array\((.*?)\)', keys.group(1), re.S).group(1)
        trans=re.search(r'"transitions": PackedFloat32Array\((.*?)\)', keys.group(1), re.S).group(1)
    else:
        times, trans = '0', '1'
    n=max(1,len([x for x in times.split(',') if x.strip()]))
    len_m=re.search(r'length = ([\d.eE+-]+)', body)
    length=len_m.group(1) if len_m else ('%g'%(float(step)*n))
    fr,loop=frames_for(name)
    vals=['ExtResource("%s")'%fid[(fr[i % len(fr)] if loop else fr[min(i,len(fr)-1)])] for i in range(n)]
    out_anims.append('''[sub_resource type="Animation" id="%s"]
resource_name = "%s"
length = %s
step = %s
tracks/0/type = "value"
tracks/0/imported = false
tracks/0/enabled = true
tracks/0/path = NodePath("Sprite3D:texture")
tracks/0/interp = 0
tracks/0/loop_wrap = false
tracks/0/keys = {
"times": PackedFloat32Array(%s),
"transitions": PackedFloat32Array(%s),
"update": 0,
"values": [%s]
}
tracks/1/type = "value"
tracks/1/imported = false
tracks/1/enabled = true
tracks/1/path = NodePath("Sprite3D:offset")
tracks/1/interp = 0
tracks/1/loop_wrap = false
tracks/1/keys = {
"times": PackedFloat32Array(%s),
"transitions": PackedFloat32Array(%s),
"update": 0,
"values": [%s]
}
'''%(bid,name,length,step,times,trans,', '.join(vals),times,trans,', '.join(['Vector2(0, 0)']*n)))

head=txt.split('[ext_resource')[0]
nonanim=[m.group(0) for m in re.finditer(r'\[sub_resource type="(?!Animation")[^"]+"[^\]]*\](?:.*?)(?=\n\[)', txt, re.S)]
nodes=txt[txt.index('\n[node '):]
nodes=re.sub(r'\[node name="Sprite3D" type="Sprite3D"[^\]]*\]\n(?:[^\[\n][^\n]*\n)*','@@SPRITE@@\n',nodes,count=1)
sprite='''[node name="Sprite3D" type="Sprite3D" parent="Graphics/Mesh/KaedeGraphics" unique_id=1998144436]
layers = 2
centered = true
pixel_size = 0.006
texture_filter = 0
position = Vector3(0, 0.726, 0)
texture = ExtResource("%s")
'''%fid['Fighters/Bilal/Sprites/guard.png']
nodes=nodes.replace('@@SPRITE@@\n',sprite,1)
out=head+'\n'.join(keep+new_ext)+'\n\n'+'\n\n'.join(out_anims)+'\n\n'+'\n\n'.join(nonanim)+'\n'+nodes
# MISSING EXT FIXUP: put back any ext_resource still referenced by nodes
_defined=set(re.findall(r'\[ext_resource [^\]]*id="([^"]+)"\]', '\n'.join(new_ext)+'\n'+'\n'.join(keep)))
_ref=set(re.findall(r'ExtResource\("([^"]+)"\)', out))
_missing=_ref-_defined
if _missing:
    _extra=[]
    for line in ext_lines:
        m=re.search(r'id="([^"]+)"\]', line)
        if m and m.group(1) in _missing: _extra.append(line)
    out=out.replace('\n'.join(new_ext), '\n'.join(_extra+new_ext), 1)
    print("restored", len(_extra), "referenced ext_resources:", sorted(_missing))
# POST-PROCESS: own uid, and point the data container at Bilal's profile
out=out.replace('[gd_scene format=3 uid="uid://b1ggpw8ltpaid"]','[gd_scene format=3]',1)
out=out.replace('[ext_resource type="Resource" uid="uid://ce1bjf3tpyngv" path="res://Fighters/Kaede/Kaede_Data.tres" id="2_m6j4n"]',
                '[ext_resource type="Resource" path="res://Fighters/Bilal/Bilal_Data.tres" id="2_m6j4n"]')
open(DST,'w').write(out)
print("wrote", DST, len(out.split('\n')), "lines;", len(out_anims), "animations;", len(new_ext), "frame textures")
