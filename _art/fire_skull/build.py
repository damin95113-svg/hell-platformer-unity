# Fire-wing skull: source strips (6 x 832px frames, alpha already keyed) -> game strips at 1/F scale.
# usage: python build.py  (pillow, numpy, scipy). Writes skull_atk, skull_move, shot_fireball to Assets/Resources/Art and contact.png here.
import sys, numpy as np
from PIL import Image
from scipy import ndimage
F=9; FR=832; import os; HERE=os.path.dirname(os.path.abspath(__file__)); os.chdir(HERE); out="../../Assets/Resources/Art"
def load(n):
    a=np.array(Image.open(n).convert("RGBA")).astype(np.float32)/255
    # whiten fringe: drop near-white faint pixels left from the white backdrop
    return a
def down(a):
    h,w=a.shape[:2]; H,W=h//F, w//F
    a=a[:H*F,:W*F]
    al=a[...,3:4]; pm=a[...,:3]*al
    pm=pm.reshape(H,F,W,F,3).mean((1,3)); al=al.reshape(H,F,W,F,1).mean((1,3))
    rgb=np.where(al>0,pm/np.maximum(al,1e-6),0)
    return np.concatenate([rgb,(al>.45).astype(np.float32)],2)
frames={}
for kind,n in [("atk","src/atk.png"),("move","src/move.png")]:
    a=load(n)
    frames[kind]=[down(a[:,i*FR:(i+1)*FR]) for i in range(6)]
fs=FR//F
# one shared palette for both sheets so the body never shifts colour between poses
allpx=np.concatenate([f[f[...,3]>0][:,:3] for k in frames for f in frames[k]])
pal_img=Image.fromarray((allpx[None]*255).astype(np.uint8)).quantize(40,method=Image.Quantize.MEDIANCUT)
def q(f):
    im=Image.fromarray((f[...,:3]*255).astype(np.uint8)).quantize(palette=pal_img,dither=Image.Dither.NONE).convert("RGB")
    rgb=np.array(im); al=(f[...,3]>0).astype(np.uint8)*255
    # drop specks: opaque islands under 3 px
    # drop loose specks (and the generator's corner sparkle): islands, grouped 2 px wide, of under 25 px
    lab,k=ndimage.label(ndimage.binary_dilation(al>0,iterations=2)); sizes=ndimage.sum(al>0,lab,range(1,k+1))
    for i,s in enumerate(sizes):
        if s<25: al[lab==i+1]=0
    lab,k=ndimage.label(al>0); sizes=ndimage.sum(al>0,lab,range(1,k+1))
    for i,s in enumerate(sizes):
        if s<30: al[lab==i+1]=0
    return np.dstack([rgb,al])
Q={k:[q(f) for f in frames[k]] for k in frames}
# the released fireball in attack frame 4: the orange islands right of the hands become the shot sprite
f4=Q["atk"][4]; r,g,b,al=[f4[...,i].astype(int) for i in range(4)]
hot=(al>0)&(r>180)&(g<200)&(r-b>90)
lab,k=ndimage.label(ndimage.binary_dilation(hot,iterations=2))
objs=ndimage.find_objects(lab)
cand=sorted([(o[1].stop,i) for i,o in enumerate(objs)])[-1]; i=cand[1]
ys,xs=np.nonzero((lab==i+1)&(al>0))
print("fireball bbox x",xs.min(),xs.max(),"y",ys.min(),ys.max())
ball=np.zeros_like(f4); m=(lab==i+1)&(al>0); ball[m]=f4[m]
f4[m]=0
# what the ball leaves behind loose (embers, sparkle) goes too: the game throws its own sparks at the release
lab2,k2=ndimage.label(f4[...,3]>0)
for j,sz in enumerate(ndimage.sum(f4[...,3]>0,lab2,range(1,k2+1))):
    if sz<30: f4[lab2==j+1]=0
# also the loose embers trailing it (left of the ball, right of x 60)
bx0,bx1,by0,by1=xs.min(),xs.max(),ys.min(),ys.max()
ball=ball[by0:by1+1,bx0:bx1+1]
# the shot is drawn rotating to its velocity: centre pivot, pointing right
bh,bw=ball.shape[:2]; side=max(bh,bw)+2
shot=np.zeros((side,side,4),np.uint8); oy=(side-bh)//2; ox=(side-bw)//2; shot[oy:oy+bh,ox:ox+bw]=ball
Image.fromarray(shot).save(f"{out}/shot_fireball.png")
print("shot", side, "release point (frame px, from top-left)", (bx0+bx1)/2, (by0+by1)/2)
# common crop over every frame of both sheets (keep the bottom: pivot = bottom-centre of the cell, symmetric about the centre)
stack=np.stack([f[...,3] for k in Q for f in Q[k]])
ys,xs=np.nonzero(stack.max(0))
y0,y1=ys.min(),ys.max(); half=max(fs//2-xs.min(), xs.max()+1-fs//2); x0=fs//2-half; x1=fs//2+half
print("crop x",x0,x1,"y",y0,y1, "cell", x1-x0, y1+1-y0)
for k in Q:
    strip=np.concatenate([f[y0:y1+1,x0:x1] for f in Q[k]],1)
    Image.fromarray(strip).save(f"{out}/skull_{k}.png")
# body box hints: skeleton rows (cream bone) of move frame 0
f=Q["move"][0][y0:y1+1,x0:x1]; bone=(f[...,3]>0)&(f[...,0]>150)&(f[...,1]>140)&(f[...,2]>110)
ys,xs=np.nonzero(bone); H=y1+1-y0
print("bone x",xs.min(),xs.max(),"y from bottom",H-1-ys.max(),H-1-ys.min())
print("release from pivot: x", (bx0+bx1)/2-fs//2, "y up", y1-(by0+by1)/2)
# 4x contact sheet on wine
C=[]
for k in Q:
    s=np.concatenate([f[y0:y1+1,x0:x1] for f in Q[k]],1)
    bg=np.zeros_like(s); bg[...]=(40,14,26,255); a=s[...,3:4]/255; c=(s*a+bg*(1-a)).astype(np.uint8); c[...,3]=255; C.append(c)
c=np.concatenate(C,0); Image.fromarray(c).resize((c.shape[1]*3,c.shape[0]*3),Image.NEAREST).save(f"contact.png")
