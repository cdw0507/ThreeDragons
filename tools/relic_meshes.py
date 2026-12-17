"""Build the solid, UV-mapped weapon meshes from the alpha silhouettes in Weapons.png.
Run with Python 3 and Pillow from the project root. Object origin is the grip.
"""
from math import sin, cos, pi
from pathlib import Path
from PIL import Image

root = Path('Assets/Resources/Relics')
art = Image.open(root / 'Weapons.png').getchannel('A')
assert art.size == (1536, 1024)
items = ['qinglong','zhangba','fangtian','shuanggu','yitian','qinggang',
         'longdan','tietai','hudou','guding','sanjian','plain']
handles = [143,131,129,94,129,123,143,112,130,118,129,124]
grips = [315,315,315,98,85,85,315,245,315,415,315,414]

def weapon(index, name):
    ox, oy = index % 6 * 256, index // 6 * 512
    pole = index in (0,1,2,6,8,10)
    flip = index in (3,4,5)
    height = 2.16 if pole else 1.48 if index == 7 else 1.08
    sx = .0027 if pole else .0039 if index == 7 else .0021
    vs, faces = [], []
    def ring(y, left, right, prior):
        mid = (left + right)/2
        radius = max(.7,(right-left)/2)
        depth = min(.022, radius*sx*.84)
        section = []
        for i in range(8):
            a = i*pi/4
            x = mid+cos(a)*radius
            u = mid+cos(a)*max(0,radius-1.2)
            vs.append(((x-handles[index])*sx,(y-grips[index])*height/490*(1 if flip else -1),
                       sin(a)*depth,(ox+u+.5)/1536,1-(oy+y+.5)/1024))
            section.append(len(vs))
        if prior:
            for i in range(8):
                face=(prior[i-1],prior[i],section[i],section[i-1])
                faces.append(face[::-1] if flip else face)
        return section

    def trace(lo, hi, start=0, end=511, string=False):
        prior=None
        for y in range(start,end+1,4):
            xs=[x for x in range(lo,hi) if art.getpixel((ox+x,oy+y))>140]
            if string: xs=[158,160]
            if not xs:continue
            if prior is None:
                first=ring(y,xs[0],xs[-1],None)
                prior=first
            else:
                prior=ring(y,xs[0],xs[-1],prior)
        if prior:
            faces.extend([first[::-1],prior] if flip else [first,prior[::-1]])

    if index in (2,10):
        # Keep the air gaps between the side blades and the centre spike.
        trace(0,107,0,181)
        trace(107,152)
        trace(152,256,0,181)
    elif index==7:
        trace(0,156)
        trace(156,162,33,457,True)
    else:
        trace(0,135 if index==3 else 256)
    with (root/(name+'.obj')).open('w') as f:
        print('o',name,file=f)
        for x,y,z,u,v in vs: print('v %.6f %.6f %.6f'%(x,y,z),file=f)
        for x,y,z,u,v in vs: print('vt %.7f %.7f'%(u,v),file=f)
        print('s 1',file=f)
        for face in faces:print('f',' '.join('%d/%d'%(i,i) for i in face),file=f)

for index,name in enumerate(items):
    weapon(index,name)
