"""Procedural wax strokes for the drawing and its six tear masks."""
from PIL import Image,ImageDraw
import numpy as np
from pathlib import Path
import math,random
random.seed(71)
rs=np.random.default_rng(24)
out=Path(__file__).resolve().parents[1]/'Assets/Resources'
w,h=1200,800
img=Image.new('RGB',(w,h),(251,237,209))
d=ImageDraw.Draw(img,'RGBA')
ochre='#ed9423'; cyan='#318da9'; rust='#bf4530'; brown='#5d3c33'; moss='#79983f'
def stroke(ps,c=brown,r=6,alpha=180):
    for i in range(4):
        p=[]
        for (x,y),(xx,yy) in zip(ps,ps[1:]):
            m=max(2,int(math.hypot(x-xx,y-yy)/9))
            for j in range(m+1):
                p.append((x+(xx-x)*j/m+random.gauss(0,r*.29),y+(yy-y)*j/m+random.gauss(0,r*.29)))
        d.line(p,c+hex(alpha)[2:],max(1,int(r*.66)))
def wax(p,c,r=6):
    d.polygon(p,c+'50')
    im=Image.new('L',img.size);ImageDraw.Draw(im).polygon(p,255)
    for v in range(0,w+h,6):
        pts=[(x,v-x) for x in range(max(0,v-h+1),min(w,v),3) if im.getpixel((x,v-x))]
        if len(pts)>1: stroke([pts[0],pts[-1]],c,r,60)
    stroke(p+[p[0]],c,r)
def oval(x,y,a,b,c,filled=True):
    ps=[(x+math.sin(i*.157)*a,y+math.cos(i*.157)*b) for i in range(41)]
    if filled:wax(ps,c)
    else:stroke(ps,c)
for i in range(10):stroke([(22,696+i*6),(330,665+i*8),(523,704+i*6),(942,661+i*7),(1171,658+i*8)],moss,7,110)
for i in range(15):
    t=i*.419
    stroke([(996+95*math.sin(t),170+95*math.cos(t)),(996+149*math.sin(t),170+143*math.cos(t))],ochre,7)
oval(996,170,78,77,'#ffb62a')
for x,y in [(996,170),(394,224),(738,407)]:
    for s in [-1,1]:oval(x+s*29,y-10,5,8,brown)
    stroke([(x-17,y+15),(x-6,y+24),(x+10,y+25),(x+23,y+13)],rust,5)
def figure(x,y,a,b,shirt,tall):
    oval(x,y,a,b,'#efa972',False)
    wax([(x-a,y-1),(x-a-7,y-b*.7),(x-a*.5,y-b-5),(x+10,y-b-21),(x+a,y-b*.7),(x+a,y-2),(x+25,y-b*.68),(x-19,y-b*.41),(x-a+16,y-b*.44)],brown)
    if tall:oval(x-a,y-b*.79,39,39,brown)
    for s in [-1,1]:
        stroke([(x+37*s,587),(x+s*43,683),(x+s*83,683)],brown,9)
        stroke([(x+s*14,y+b*.94),(x+s*14,y+b+29)],brown,6)
        oval(x+s*54,y+6,14,6,'#f38b61')
    wax([(x-50,y+b+19),(x+51,y+b+19),(x+(125 if tall else 76),600),(x-(123 if tall else 74),600)],shirt)
    if tall:
        stroke([(x-38,y+b+26),(x,393),(x+42,y+b+22)],'#feeddc',11)
        stroke([(x-65,440),(x+70,440)],'#fcdfad',8)
        stroke([(x-56,375),(256,465),(178,355)],brown,8)
        stroke([(x+55,369),(509,454),(609,509)],brown,8)
    else:
        stroke([(x-49,512),(608,508)],brown,8)
        stroke([(x+54,506),(902,459)],brown,8)
        wax([(675,595),(803,595),(810,635),(671,635)],'#304e68')
figure(394,224,96,99,cyan,True)
figure(738,407,76,72,rust,False)
for x,y,s in [(178,204,105),(899,370,63)]:
    stroke([(x,y),(x+5,y+1.65*s)],brown,7)
    for i in range(4):
        a=i*math.pi/2
        def pt(u,v):return (x+s*(u*math.cos(a)-v*math.sin(a)),y+s*(u*math.sin(a)+v*math.cos(a)))
        wax([pt(0,0),pt(.5,-.5),pt(1,.01)],rust if i%2 else ochre)
for x,y in [(571,101),(73,561),(1058,534),(633,261),(1130,392)]:
    stroke([(x+31*math.sin(i*2.513),y-31*math.cos(i*2.513)) for i in range(6)],ochre)
p=np.array(img,dtype=float)
p+=rs.normal(0,5,(h,w,1))
p[rs.random((h,w))<.064]=[250,234,211]
img=Image.fromarray(np.uint8(p.clip(0,255)))
img.save(out/'Drawing.png')
y,x=np.indices((h,w))
def rip(n):return np.interp(np.arange(n),np.arange(0,n,8),rs.uniform(-15,15,len(np.arange(0,n,8))))+np.sin(np.arange(n)*.027)*11
idx=(x>=400+rip(h)[:,None])*1+(x>=800+rip(h)[:,None])*1+(y>=400+rip(w))*3
for i in range(6):
    b=img.copy()
    b.putalpha(Image.fromarray(np.uint8(idx==i)*255))
    xx,yy=(i%3)*400,(i//3)*400
    b.crop((xx-32,yy-32,xx+432,yy+432)).save(out/f'Torn{i}.png')

