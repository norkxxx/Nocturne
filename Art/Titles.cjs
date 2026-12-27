// Transparent type plate. Film.cpp supplies all of the imagery.
const {createCanvas,GlobalFonts}=require('@napi-rs/canvas'),fs=require("fs")
const root=process.env.NOC_FONTS||"/usr/share/fonts/truetype/artifacts";
for(const [file,alias] of [["barlow-condensed/BarlowCondensed_700Bold","Display"],["dm-mono/DMMono_400Regular","Code"],["inter/Inter_700Bold","Body"]]){
 if(!GlobalFonts.registerFromPath(root+"/"+file+".ttf",alias))throw Error(file)
}
const cv=createCanvas(1920,1080),c=cv.getContext("2d");
const gold="#e9b367",white="#f8f6f0",muted="#b3bec3";
function line(s,font,y,x,width,color,track){
 c.save();c.font=font;c.fillStyle=color;c.translate(x,y)
 let w=Array.from(s).reduce((a,ch)=>a+c.measureText(ch).width+track,0)-track
 c.scale(width/w,1);
 for(const ch of s){c.fillText(ch,0,0);c.translate(c.measureText(ch).width+track,0)}
 c.restore()
}
c.fillStyle=gold
for(const x of [154,182]){
 c.beginPath();c.moveTo(x,357);c.lineTo(x+18,357);c.lineTo(x+44,307);c.lineTo(x+26,307);c.fill();
}
line("N.O.C.    /    BLACK CLEARANCE","23px Code",346,251,395,gold,2)
line("NOCTURNE","180px Display",516,140,800,white,1)
line("FOUR OPERATORS. ONE EXIT.","31px Body",601,155,614,white,1.9)
c.fillStyle="#a5a9a788";c.fillRect(155,682,655,2)
line("SPT  4.1.x","26px Code",742,155,164,gold,1);
line("v1.0.0","26px Code",742,375,116,muted,2)
line("BY NORK","26px Code",742,675,135,muted,2)
fs.writeFileSync(process.argv[2],cv.toBuffer('image/png'))
