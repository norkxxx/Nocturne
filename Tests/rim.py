"""Outer reflection profile at the three shell levels. See Art/Reference/Method-RU.txt."""
from reflectance import read,root,np,sys
def trace(img):
 samples=[]
 for level,lo,hi,x0,x1 in [(1,174,215,584,614),(2,232,254,613,625),(3,267,287,620,629)]:
  for y in range(lo,hi):
   center=round(x0+(x1-x0)*(y-lo)/(hi-lo-1))
   left=center-14
   pix=img[y,left:center+8]
   pos=int(np.argmax(pix))
   samples.append((level,y,left+pos,pix[pos]))
 return np.array(samples)
if __name__=='__main__':
 assert len(sys.argv)==3
 ref,old,new=[trace(read(i)) for i in [root/'Art/Reference/NOCTURNE.png',*sys.argv[1:]]]
 print('profile,rows,Bias_px_MAE,Drape_px_MAE,Bias_peak_MAE,Drape_peak_MAE')
 for n in [1,2,3,0]:
  mask=ref[:,0]==n if n else ref[:,0]>0
  errs=[abs(ref[mask,axis]-z[mask,axis]).mean() for axis in (2,3) for z in (old,new)]
  print(['all','crown','middle','lower'][n],sum(mask),*(f'{v:.2f}' for v in errs),sep=',')
 print('plate,y,ref_x,Bias_x,Drape_x,ref_luma,Bias_luma,Drape_luma')
 for r in np.c_[ref[:,:3],old[:,2],new[:,2],ref[:,3],old[:,3],new[:,3]]:
  print(*map(int,r),sep=',')
