# 산소보충기 안개 시트: 원본 캔버스 좌표에서 안개만 계산하고 셀 단위로 저장한다.
import numpy as np, sys
from PIL import Image
from scipy.ndimage import gaussian_filter, map_coordinates
SRC,SHEET,GIF,CONTACT=sys.argv[1:5]
W,H=1536,1024; MX,MY=W*.03,H*.03
X0,Y0,S=1208,40,280          # 셀이 덮는 원본 영역(px): x 1208~1488, y 40~320
N,COLS,CELL,PAD,FPS=64,8,160,2,20
NOZ=np.array([1246.,152.]); DIR=np.array([1.,.20]); DIR/=np.linalg.norm(DIR)
PERP=np.array([-DIR[1],DIR[0]]); REACH=222.
g=(np.arange(CELL)+.5)*S/CELL
X,Y=np.meshgrid(g+X0,g+Y0)
rng=np.random.default_rng(530)
def tile(sig):
    n=gaussian_filter(rng.standard_normal((512,512)),sig,mode='wrap'); return n/n.std()
n1,n2,n3=tile(20),tile(9),tile(26)
smp=lambda n,x,y: map_coordinates(n,[y%512,x%512],order=1,mode='wrap')
sm=lambda x: np.clip(x,0,1)**2*(3-2*np.clip(x,0,1))
P=150; birth=np.sort(rng.uniform(.05,1.75,P)); life=rng.uniform(.85,1.3,P)
lat=rng.normal(0,1,P); spd=rng.uniform(.72,1.,P); ph=rng.uniform(0,6.28,P)
# 공간 창: 노즐에서 멀수록, 여백 선에 가까울수록 부드럽게 0
rel=np.stack([X-NOZ[0],Y-NOZ[1]],-1); along=rel@DIR; across=rel@PERP; dist=np.hypot(rel[...,0],rel[...,1])
win=(1-sm((dist-60)/(REACH-60)))*sm((W-MX-4-X)/70)*sm((Y-MY-12)/40)*sm((X-X0)/16)*sm((Y0+S-Y)/40)*sm((Y-Y0)/16)
win*=sm((along+16)/22)       # 구멍 뒤쪽으로는 새지 않는다
frames=[]
for f in range(N):
    t=f/FPS; D=np.zeros_like(X)
    for i in range(P):
        a=(t-birth[i])/life[i]
        if a<=0 or a>=1: continue
        adv=(1-(1-a)**1.9)*175*spd[i]
        spread=5+38*a
        c=NOZ+DIR*adv+PERP*(lat[i]*.5*spread+7*a*np.sin(ph[i]+3*a))+np.array([0,-20*a*a])  # 끝에서 살짝 떠오른다
        r=9+34*a**.8
        env=min(a/.1,1)*(1-a)**1.5*min(1,(1.75-birth[i])/.35+.25)
        D+=env*(13/r)**1.15*np.exp(-((X-c[0])**2+(Y-c[1])**2)/(r*r))
    u,v=along-95*t,across
    wx,wy=11*smp(n3,X+40*t,Y),11*smp(n3,Y+200,X-30*t)
    tex=.95+.30*smp(n1,u*1.1+wx,v*1.5+wy)+.16*smp(n2,u*1.2+wx+90,v*1.6+wy)
    A=(1-np.exp(-1.15*D*np.clip(tex,.15,2)))*.92*win
    A*=1-sm((t-2.55)/.45)
    A[A<1/255]=0
    k=np.clip(A*1.3,0,1)[...,None]
    rgb=np.array([176,236,250])*(1-k)+np.array([246,254,255])*k
    frames.append(np.dstack([rgb,A*255]).round().astype(np.uint8))
C=CELL+PAD*2; R=N//COLS
sheet=np.zeros((R*C,COLS*C,4),np.uint8); sheet[...,:3]=(200,242,252)
for f,fr in enumerate(frames):
    r,c=divmod(f,COLS); sheet[r*C+PAD:r*C+PAD+CELL,c*C+PAD:c*C+PAD+CELL]=fr
Image.fromarray(sheet).save(SHEET)
# 검증: 모든 프레임을 원본 캔버스에 올려 3% 여백 알파를 본다
src=Image.open(SRC).convert('RGBA'); gif=[]; bad=0; mx=[]; bb=[9999,9999,0,0]
for fr in frames:
    lay=Image.new('RGBA',(W,H)); lay.paste(Image.fromarray(fr).resize((S,S),Image.BICUBIC),(X0,Y0))
    a=np.array(lay)[...,3]; m=np.ones((H,W),bool); m[int(np.ceil(MY)):int(H-MY),int(np.ceil(MX)):int(W-MX)]=False
    bad+=int((a[m]>0).sum()); mx.append(int(a.max()))
    y,x=np.where(a>0)
    if len(x): bb=[min(bb[0],x.min()),min(bb[1],y.min()),max(bb[2],x.max()),max(bb[3],y.max())]
    e=max(fr[0,:,3].max(),fr[-1,:,3].max(),fr[:,0,3].max(),fr[:,-1,3].max()); assert e==0,'셀 가장자리 잘림'
    b=Image.new('RGBA',(W,H),(38,42,52,255)); b.alpha_composite(src); b.alpha_composite(lay); gif.append(b.convert('RGB'))
print('margin violations',bad,'bbox',[int(v) for v in bb],'limits x<=%d y>=%d'%(W-MX,MY),'maxalpha',mx)
gif[0].resize((768,512)).save(GIF,save_all=True,append_images=[g.resize((768,512)) for g in gif[1:]],duration=50,loop=0)
idx=[2,8,16,24,34,40,46,52]; cs=Image.new('RGB',(4*400,2*340))
for j,i in enumerate(idx): cs.paste(gif[i].crop((1000,20,1536,476)).resize((400,340)),((j%4)*400,(j//4)*340))
cs.save(CONTACT)
