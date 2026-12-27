load('Inserts.py')
# Local damage patches are instanced only on damaged armour in the client.
name("scuff")
for i in range(4):
 x,y=(i-2)*3,(i%3)*3
 slab([(x-7,y+7),(x-3,y+1),(x+8,y-6),(x,y+1)],.32+i*.17,.3,6 if i%2 else 3,0)
name("impact")
for i in range(9):
 t=2*pi*i/9
 r=6+3*sin(3*t)
 pts=[(x*cos(t)-y*sin(t),y*cos(t)+x*sin(t)) for x,y in [(2,-1),(r,-1),(r+6+i%4,0),(r,.5),(6,2)]]
 slab(pts,.22+i*.035,.35,3 if i%3 else 6,0)
disk(0,0,.7,7,.6,6,10,0);disk(0,0,1,5.8,.7,14,9,0)
