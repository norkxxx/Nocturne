"""Generate original NOC textile and hard-surface data from parametric fields.
All coordinates are in the kit's UV 4x4 grid. Linear tangent normals, RGBA metal/cavity/
fibre mask/smoothness, sRGB base colour. Only inputs are garment displacement arrays.
Run from the root with Python, NumPy and SciPy. No Blender or game build required."""
from pathlib import Path
import numpy as np
from scipy import ndimage as nd
import struct
from math import pi
root=Path(__file__).resolve().parent
assets=root.parent.parent/'Assets'
N=1024
y,x=np.indices((N,N),dtype='f')+.5
u=(x/N-.11)/.78;v=(y/N-.11)/.78
def sat(a):return np.clip(a,0.,1.)
def gauss(r):return np.exp(-np.square(np.clip(r,-10,10)))
def repeat(r):return (r+.5)%1-.5
def byte(a):return np.clip(a+.5,0,255).astype('u1')
def noise(s,t=0):
 if s==1 and not t:return rng.standard_normal((N,N),dtype='f')
 t=t or s
 g=rng.standard_normal((max(2,N//t),max(2,N//s)),dtype='f')
 return nd.zoom(g,(N/len(g),N/g.shape[1]),order=1,mode='wrap')
def field(path):
 raw=path.read_bytes()
 w,h=struct.unpack('<ii',raw[:8])
 b=np.frombuffer(raw,'<f4',offset=8).reshape(h,w)
 return nd.map_coordinates(np.pad(b,((0,0),(0,1)),mode='wrap'),[(1-sat(v))*(h-1),u%1*w],order=1,mode='nearest')
def scars(k):
 # Short, tapered cuts grouped around points of wear. No directional lighting.
 a=np.zeros_like(x)
 for _ in range(150 if k!=12 else 245):
  X,Y=rng.uniform(32,N-32,size=2)
  angle=rng.uniform(-pi,pi)
  for _ in range(int(rng.integers(1,5))):
   theta=angle+rng.normal()*.12
   length=6+min(92,rng.exponential(17))
   t=np.arange(0,length,.61,dtype='f')
   i=np.int32(X+rng.normal()*6+t*np.cos(theta))
   j=np.int32(Y+rng.normal()*6+t*np.sin(theta)+.19*rng.standard_normal(len(i)))
   a[j%N,i%N]=rng.uniform(.24,.91)*np.sin(pi*t/length)**.7
 return nd.gaussian_filter(a,.52)
def knitted(a,b):
 # Plain-weave over/under crossings and thread crowns.
 z=np.sin(2*pi*a);w=np.sin(2*pi*b)
 swap=np.sin(pi*a)*np.cos(pi*b)
 return .68*(z+w)*.5+.34*swap+.13*np.cos(pi*2*(a+b))
# Surface families, in sRGB. Keep electronics black even under a strip light,
# distinguish the cold ceramic strike layer from the warmer webbing and hide.
palette=[(31,35,39,45,95),(53,57,61,61,105),(24,25,25,2,47),(77,78,78,178,132),
 (44,43,41,0,43),(43,40,36,0,55),(154,152,145,202,143),(192,144,74,119,123),
 (78,47,24,116,194),(20,40,50,146,209),(37,36,34,0,49),(33,33,32,0,39),
 (53,58,63,38,92),(40,39,37,0,40),(10,11,12,0,19),(45,39,33,1,74)]
def build(k):
 global rng
 rng=np.random.default_rng(726219+211*k)
 r,g,b,metal,gloss=palette[k]
 grain=noise(1)
 cloud=.56*noise(101)+.34*noise(36)+.18*noise(10)+.14*noise(5)
 strand=noise(18,2)
 blend=np.zeros_like(x)
 glow=0
 lift=1+.061*cloud+.038*grain
 height=.026*grain
 ao=1.;spec=gloss+6*grain+9*cloud
 tint=np.zeros_like(x)
 fibre=0
 if k in [0,1,3,6,7,12]:
  # Cold-rolled edges, bead-blasted faces and sparse oxide pinholes.
  steel=k in [3,6,7]
  machining=.69*noise(48,1)+.31*strand
  cuts=scars(k)
  flank=np.maximum(abs(u-.5),abs(v-.5))
  rim=gauss((flank-.502)/.009)
  if k==12:
   turn=(u-.5)*12
   rim=np.maximum(gauss((turn-1.2+.15*(1-v))/.226),gauss((v-.013)/.011))
  rubbed=sat(rim*(.86+.26*noise(26,3))+.29*gauss((flank-.48)/.02))
  spots=sat((grain-2.42)*1.5)*sat(.49+cloud)
  oxide=sat(.83*noise(18)+.35*cloud-.92)*.55
  height=(.056 if steel else .036)*machining+.031*grain-.142*cuts-.067*spots+.022*noise(3)+.043*rubbed
  lift+=.91*cuts+.21*spots+(.48 if steel else .76)*rubbed+.078*machining-.124*oxide
  spec+=machining*(14 if steel else 6)+47*cuts+65*rubbed-22*oxide
  metal=metal+np.minimum(220-metal,115)*sat(.84*cuts+rubbed)+7*cloud
  tint=.063*oxide+.029*cloud
  ao=1-.31*spots-.12*oxide-.105*cuts
  # Polished contact patches, scattered in the powder coat. Let scuffing
  # change the lobe more than the colour and keep bare hardware directional.
  if not steel:
   worn=sat(.49*noise(38,13)+.39*cloud+.51*rubbed-.435)
   tooth=noise(2)*.58+noise(4)*.42
   lift+=.047*tooth+.08*worn-.058*machining-.20*cuts
   height+=.038*tooth*(1-worn)-.025*machining
   spec+=21*worn-5*tooth-4*machining
   tint+=.023*worn
  # Muted primer where a hard corner breaks through the powder coat.
  # Use an irregular chip front, with a second, thinner layer of exposed substrate.
  sand=noise(3)*.51+noise(7)*.34+grain*.21
  drag=noise(34,3)*.55+noise(11,2)*.34
  edge=np.minimum(np.minimum(u,1-u),np.minimum(v,1-v))
  if k==12:
   # The outward face of the three overlapping shoulder leaves is unrolled.
   # The leading lip and lateral return take wear, the top is sheltered.
   edge=np.minimum(v,np.minimum(u,1-u)*1.59)
   rubbed*=1-sat((v-.82)*9)
  wornzone=gauss((edge-.007+.0018*sand)/.018)
  broken=sat(1.47*wornzone+.6*sand+.39*drag+.19*cloud-1.11)
  substrate=sat((broken-.48)*2.77)
  pitwall=gauss((broken-.26)/.132)
  hair=scars(k)
  wear=sat(.61*noise(55,16)+.28*cloud+.19*drag-.29)
  highlight=sat((hair+cuts)*1.13)*(.24+.78*wear)
  roughcoat=.5*noise(2)+.32*noise(5)+.18*noise(11)
  oil=sat(.49*noise(41)+.31*noise(79)+.29*wear-.53)
  height+=.047*roughcoat-.33*broken-.22*highlight+.067*pitwall
  spec+=36*wear+37*oil-13*roughcoat+34*substrate+26*highlight-23*pitwall
  lift+=.19*roughcoat+.12*drag*wear+.08*cloud-.18*oil+.49*broken+.51*substrate-.23*pitwall+1.23*highlight
  metal+=np.maximum(0,(204-metal))*sat(.72*substrate+.71*highlight)
  ao-=.157*pitwall+.11*highlight
  tint+=.098*broken+.054*wear
  if k in (0,1,12):
   # Fine glass scrim below the satin resin. Keep the two thread axes diagonal.
   a=(x+.72*y+1.7*cloud)/10.7
   b0=(y-.74*x+1.27*cloud)/11.1
   warp=np.cos(2*pi*a);weft=np.cos(2*pi*b0)
   twill=np.where((np.floor(a)+np.floor(b0))%4<2,warp,weft)
   material=.42 if k!=12 else .74
   spec+=material*(15*twill-10*roughcoat)
   height+=.057*material*twill
   lift+=material*(.073*twill-.03*cloud)
  if k==12:
   # Recessed die detail registered to the two rolled edges. Leave the
   # mirrored half without a painted rank mark as the authored mesh does.
   # Abrasion exposes the hard return without raising the metal content of the intact coating.
   metal+=41*rubbed
   U=abs(12*u-6)
   s=.095+.021*U+.15*sat((U-3.68)*.67)**2
   lane=v-s
   active=sat((U-1.32)*15)*sat((5.19-U)*14)
   groove=gauss(lane/.005)*active
   ticks=gauss((lane-.025)/.006)*sat((.31-abs(repeat((U+.67*lane)*7.4)))*16)*active
   line=gauss((lane+.011)/.004)*active
   scuff=gauss((v-.024)/.015)*sat(.55+.35*drag+.55*sand)
   lift*=1-.62*groove-.33*ticks+.34*line+.54*scuff
   height+=-.94*groove-.24*ticks+.37*line-.28*scuff
   spec+=-.26*spec*groove+15*line+27*scuff
   ao-=.38*groove+.17*ticks
  if k==7:
   # Chipped amber paint over black primer.
   base=sat(.61*noise(4)+.43*grain+.23*cloud-1.12)
   lift*=1-.77*base
   height-=.22*base
   spec-=33*base
  spec=np.maximum(spec,5)
 elif k in [2,14]:
  # Pebbled gasket and recessed, carbon-loaded polymer.
  pits=sat(noise(3)*.95-.52)
  height=.055*grain+.053*noise(4)-.123*pits
  lift+=.081*noise(3)-.14*pits
  ao=1-.17*pits
  spec+=6*noise(5)-12*pits
  if k==2:
   dry=sat(.52*noise(22,38)+.27*grain+.25*cloud-.32)
   matte=sat(.64*noise(5)+.31*grain-.47)
   pores=gauss(repeat((x+.38*cloud)/7.6)*6)*gauss(repeat((y+.62*cloud)/7.6)*6)
   lift+=.31*dry+.12*matte-.35*pores
   ao-=.14*pores
   height+=.06*matte-.19*pores
   spec-=21*dry+11*pores
   tint=.074*dry
  else:
   from Press import press
   ink,amber,lining,tape=press(x,y)
   key=tape>0;woven=tape>.5
   yarn=knitted((x+cloud)/3.56,(y+.62*cloud)/3.85)
   fleck=sat(.51*noise(3)+.21*grain+.24*cloud-.4)
   presswear=1-.32*fleck-.09*grain
   glossmask=np.where(woven,57,82)
   nylon=np.where(woven,26+7*yarn+4*grain,17+1.8*grain)
   white=(np.where(woven,156,135)*ink+61*lining)*presswear
   r=np.where(key,nylon+white+169*amber,r)
   g=np.where(key,nylon+white*.952+105*amber,g)
   b=np.where(key,nylon+white*.842+26*amber,b)
   lift=np.where(key,1+.04*cloud,lift)
   fibre=np.where(woven,.93,0.)
   metal=np.where(key,0,metal)
   spec=np.where(key,glossmask+8*grain+19*ink+13*amber,spec)
   ao=np.where(key,.988-.04*fleck,ao)
   height=np.where(key,.091*grain+.15*yarn*woven+.31*ink+.4*amber+.28*lining,height)
 elif k==4:
  # Raised nylon mesh. 35 cells across a typical 100 mm cassette. The open
  # hole, inner return, double interlinked yarns and knitted base carry
  # independent relief, albedo, roughness and cavity.
  r,g,b=51,54,55
  A=x+1.6*cloud+.29*noise(6)
  B=y+.84*noise(49)+.39*noise(8)
  dx=A/22.4;dy=B/19.6
  ax=repeat(dx+.5*(np.floor(dy+.5)%2));ay=repeat(dy)
  radius=np.hypot(ax*1.03,ay*.99)
  phase=np.arctan2(ay,ax)*12+radius*8
  loop=np.cos(phase)
  pit=sat((.342-radius)*18)
  inner=gauss((radius-.291)/.045)
  yarn=gauss((radius-.370-.026*loop)/.055)
  outer=gauss((radius-.443+.03*loop)/.049)
  tuck=gauss((radius-.505)/.034)*gauss(ax/.11)
  knit=knitted((A+.8*np.sin(B/4))/3.39,(B+.85*ax)/3.83)
  edge=np.minimum(np.minimum(u,1-u),np.minimum(v,1-v))
  side=np.minimum(u,1-u)<np.minimum(v,1-v)
  pitch=np.where(side,y,x)
  band=sat((.084-edge)*230)
  binding=knitted(A/3.15,B/3.36)+.41*np.sin((A+B)*1.25)
  seam=gauss((edge-.077)/.0038)
  seam2=gauss((edge-.056)/.003)
  stitches=repeat(pitch/18.5)
  stitch=gauss((edge-.067)/.00205)*sat((.377-abs(stitches))*14)
  stitch+=gauss((edge-.027)/.00241)*sat((.38-abs(repeat(stitches+.27)))*10)
  ridges=yarn+.79*outer
  lift=(1-band)*(.79-.665*pit+.175*inner+.48*ridges+.14*loop+.16*knit+.15*tuck)+band*(.68+.17*binding+.08*strand)+1.08*stitch-.19*seam-.20*seam2+.06*grain+.083*cloud
  height=(.65*ridges-.965*pit+.096*loop+.179*knit+.13*tuck)*(1-band)+.052*grain+.127*binding+.26*band+.83*stitch-.32*seam-.31*seam2
  spec=39+17*knit+27*ridges-31*pit+27*stitch
  ao=1-.79*pit*(1-band)-.27*seam-.23*seam2
  fibre=.96-.078*pit*(1-band)
  # Irregular picks and the lower layer of dark fabric inside the pores.
  base=knitted((A+.29*B)/3.2,(B-.39*A)/4.3)
  fuzzy=sat(.64*noise(10,1)+.31*grain-.80)
  fleck=sat(.62*noise(3,19)+.39*cloud-.68)*(1-pit)
  lift+=(1-band)*(.123*base*pit+.19*fuzzy*(1-.64*pit)+.146*fleck)
  height+=(1-band)*(.072*base*pit+.13*fuzzy+.073*fleck)
  spec+=4*base-12*fuzzy-9*fleck
  ao-=.09*inner*(1-band)
  tint=.021*cloud+.048*fleck
  # Reserving a gutter within the tile for a woven maker's label keeps
  # the carrier on a single material. The other pads end below y=.900.
  from Mark import mark
  band=(y>N*.91)
  logo,silk=mark(x,y)
  lift=np.where(band,.385+.105*knit+.041*grain+2.92*silk+3.04*logo,lift)
  tint=np.where(band,.34*logo,tint)
  height=np.where(band,.12*knit+.049*grain+.48*silk+.62*logo,height)
  spec=np.where(band,48+11*knit+48*silk+59*logo,spec)
  ao=np.where(band,.98-.04*knit,ao)
 elif k in [5,10,11,13]:
  # Warp and weft follow the bent garment coordinates. Ripstop and strap
  # battens use different pitches. Broad crease direction comes from the actual sleeve/trouser.
  q=field(root/('sleeve.relief' if k==10 else 'thigh.relief')) if k in (10,11) else 0
  a=x+.8*cloud+2.35*q+.65*np.sin(y*.0084)
  c=y+.7*noise(44)+1.62*q
  warp=knitted(a/4.15,c/4.35)
  twill=np.cos((a+c*.58)*1.55)
  if k==5:
   rib=np.cos(c*.781+.13*cloud)
   cord=np.cos(a*1.34+.63*rib)
   tuft=gauss(repeat(a/29)*23)
   # Herringbone tape with interlocking diagonal yarns and ripstop picks.
   chevron=np.sin(a*.922+24*np.abs(repeat(c/56.))+.18*cloud)
   cordon=gauss(repeat(c/28)*14)
   fray=sat(.49*noise(13,1)+.26*noise(5)-.55)
   lift+=.178*cord+.139*rib+.159*warp+.081*tuft+.053*strand
   lift+=.139*chevron+.097*cordon+.26*fray
   height=.113*cord+.179*rib+.113*warp+.038*grain+.08*tuft+.142*chevron+.088*cordon+.162*fray
   spec+=11*rib+14*warp+8*cord+9*chevron-17*fray
   ao=.963+.037*rib
  else:
   check=np.maximum(gauss(repeat(a/49)*32),gauss(repeat(c/52)*36))
   crown=sat(q);valley=sat(-q)
   wrinkled=np.sin(.21*a+.113*c+1.4*q)
   lift+=.186*warp+.063*twill+.135*check+.042*wrinkled+.053*noise(2,12)
   lift*=1-.49*valley+.52*crown
   height=.183*warp+.052*twill+.097*check+.045*grain+.31*q+.045*wrinkled
   spec+=13*warp+17*crown-12*valley+7*check
   ao=.965+.035*warp-.21*valley
  fibre=.65 if k==5 else .88
  # Slight variation in the warp, picked fibres and rubbing on raised twill.
  slub=sat(.72*noise(2,29)+.31*noise(3,7)-.75)
  rubbed=sat(.61*noise(83,31)+.16*cloud+.24*warp-.53)
  height+=.105*slub+.023*strand
  lift+=.161*slub+.114*rubbed+.038*strand
  tint=.024*cloud+.035*rubbed
  spec+=13*rubbed-7*slub
  # Fuzz on peaks, compacted valleys and a second bundled yarn at ripstop junctions.
  warpA=gauss(repeat((a+.052*c)/37.)*16)
  warpB=gauss(repeat((c-.022*a)/42.)*19)
  bundle=np.maximum(warpA,warpB)
  loose=sat(.72*noise(2,17)+.18*grain+.25*cloud-.80)
  shade=sat(.42*noise(73)+.21*cloud-.27)
  if k in (10,11,13):
   # Fine diagonal twill, larger scuffed patches and a warmer dusting
   # towards the trouser hem. The wrap around the sleeve remains continuous.
   soot=sat(1-.72*cloud-.61*noise(126)-.58)
   dry=sat(.47*noise(8)+.22*grain+.37*shade+.61*cloud-.52)
   if k==11:dry*=1+.87*sat((.46-v)*3.1)
   lift+=.21*bundle+.27*dry+.145*loose-.158*soot+.128*shade
   height+=.136*bundle+.123*loose+.044*noise(2)
   spec+=.17*spec*shade+9*bundle-19*dry
   tint+=.096*dry+.053*shade
  if k==5:
   # Corded selvedge and broken-in pull areas between the heavy warp yarns.
   ribbed=gauss(repeat(c/13.5)*7.2)
   lift+=.183*ribbed+.22*loose+.106*shade
   height+=.145*ribbed+.121*loose
   spec+=18*ribbed-15*loose
   tint+=.06*shade
   # Reserve the bottom of the webbing tile for the actual sewn thread.
   # The 3 lanes are separated by UV bleed margins, also in the 512 atlas.
   lane=y<N*.093
   twist=np.sin(.97*x+.68*y+.34*cloud)
   def dye(a,b,c,rest):
    return np.where(lane,np.where(x<N/3,a,np.where(x<N*2/3,b,c)),rest)
   r,g,b=dye(49,113,179,r),dye(49,109,128,g),dye(47,98,57,b)
   height=np.where(lane,.14*twist+.042*grain,height)
   lift=np.where(lane,1+.11*twist+.044*grain,lift)
   metal=np.where(lane,0,metal)
   spec=np.where(lane,43+10*twist+4*grain,spec)
   ao=np.where(lane,.98+.018*twist,ao)
   fibre=np.where(lane,.94,fibre)
 elif k==15:
  # Crushed-grain leather with directional stretches and dark creases.
  cells=np.ones_like(x)
  cells[rng.random(x.shape)<.0065]=0
  dist=nd.distance_transform_edt(cells,sampling=(1.19,.88)).astype('f')
  fold=sat((dist-5)*.24)
  grainline=sat((dist-nd.gaussian_filter(dist,1.1))*2.7)
  lift+=.077*noise(6)-.24*grainline-.084*fold
  height=.056*grain+.037*noise(4)-.201*grainline-.072*fold
  ao=1-.17*grainline
  spec+=14*cloud-17*grainline
  # Warm, burnished leather at folds. The polish loses its gloss to dust.
  turn=sat(.63*noise(31)+.17*noise(13)+.36*cloud-.11)
  dust=sat(.29*grain+.51*noise(8)+.31*cloud-.4)
  crack=scars(15)
  spec+=27*turn-37*dust-26*crack
  lift+=.12*turn+.47*dust+.82*crack
  height-=.31*crack
  tint=.032*cloud+.074*turn+.046*dust
 elif k in (8,9):
  X,Y=(x/N-.5)*(111 if k==8 else 42),(y/N-.5)*(88 if k==8 else 42)
  if k==8:X=(X-3.6)*1.13;Y-=1.8
  R=np.hypot(X,Y);angle=np.arctan2(Y,X)
  bands=np.zeros_like(x)
  for loc in ([4.6,5.45,8.,9.73,10.38,11.19] if k==8 else [6.25,8.61,11.86,14.01,15.72]):
   bands+=gauss((R-loc)/.145)
  ring=gauss((R-(7.25 if k==8 else 11.6))/2.4)
  blade=.5+.5*np.cos((19 if k==8 else 12)*angle+R*.53)
  reflection=gauss((X+.24*Y+5.25)/1.22)*gauss((Y-5.12)/3.1)
  lift=.24+ring*(.93+1.06*blade)+bands*.86+reflection*1.64
  tint=.12*np.sin(R*.66)
  glow=reflection*73
  height=.003*grain
  spec=gloss-18*ring+1.5*grain
  # Off-axis blue/green anti-reflection film on the optic alone.
  if k==9:
   film=np.cos(.40*R+.18*X+.12*Y)
   tint-=.155*film+.13
   lift+=.13*film+.19
   spec+=5*film-12*bands
  else:
   gate=sat((np.cos(10*angle)+.82)*18)
   lift+=gauss((R-9.38)/.43)*gate*1.25
 dx,dy=-np.gradient(height,axis=1),-np.gradient(height,axis=0)
 # Bound the slope of multi-thread crossings and normalise before packing.
 factor=1/np.maximum(1,np.hypot(dx,dy)/.777)
 dx*=factor;dy*=factor
 f=127.5/np.sqrt(1+dx*dx+dy*dy)
 def rgba(B,G,R,A):
  tile=np.empty((N,N,4),'u1')
  for channel,src in enumerate((B,G,R,A)):tile[:,:,channel]=byte(src)
  return tile
 return [rgba(b*lift*(1-tint)+glow,g*lift+glow,r*lift*(1+tint)+glow,255),rgba(127.5+f,127.5+dy*f,127.5+dx*f,255),rgba(fibre*255,sat(ao)*255,metal,spec)]
def main():
 header=struct.pack('<BBB9xHHBB',0,0,2,4*N,4*N,32,8)
 names=['noc-'+s+'.tga' for s in ('albedo','normal','finish')]
 pages=[]
 for name in names:
  dest=assets/(name+'.writing')
  with dest.open('wb') as f:f.write(header);f.truncate(18+4*(4*N)**2)
  pages.append(np.memmap(dest,dtype='u1',mode='r+',shape=(4*N,4*N,4),offset=18))
 for k in range(16):
  y0=(k//4)*N;x0=(k%4)*N
  for page,tile in zip(pages,build(k)):page[y0:y0+N,x0:x0+N]=tile
  print(k,flush=True)
 for page,name in zip(pages,names):
  page.flush();page._mmap.close()
  (assets/(name+'.writing')).replace(assets/name)
if __name__=='__main__':main()
