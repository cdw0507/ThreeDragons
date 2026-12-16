const sharp=require('sharp'),shp=require('shapefile'),fs=require('fs')
const wide=process.argv.includes('--horizon'),W=wide?2880:3120,H=wide?2160:1740
async function vector(name){
 const src=await shp.open('ne_10m_'+name+'.shp')
 const stream=['<svg xmlns="http://www.w3.org/2000/svg" width="'+W+'" height="'+H+'">']
 for(;;){
  const {done,value}=await src.read();if(done)break
  if(!value.geometry)continue
  const line=name.startsWith('river'),r=Number(value.properties.scalerank||0)
  if(line&&r>8)continue
  function path(g){
   if(typeof g[0][0]!=='number')return g.map(path).join('')
   if(!g.some(([x,y])=>x>49&&x<171&&y>-21&&y<71))return ''
   return 'M'+g.map(([x,y])=>(wide?(x-50)*24:(x-85)*60).toFixed(1)+' '+(wide?(70-y)*24:(44-y)*60).toFixed(1)).join('L')+(line?'':'Z')
  }
  const d=path(value.geometry.coordinates)
  if(d)stream.push('<path d="'+d+'" '+(line?'fill="none" stroke="white" stroke-linecap="round" stroke-width="'+Math.max(.55,3.5-.39*r)+'"':'fill="white" fill-rule="evenodd"')+'/>')
 }
 return sharp(Buffer.from(stream.join('')+'</svg>')).extractChannel('alpha').raw().toBuffer()
}
async function main(){
 const relief=await sharp('SR_HR.tif',{limitInputPixels:false}).extract(wide?{left:13800,top:1200,width:7200,height:5400}:{left:15900,top:2760,width:W,height:H}).resize(W,H).greyscale().raw().toBuffer()
 const land=await vector('land'), water=await vector('lakes'), river=await vector('rivers_lake_centerlines')
 const raw={width:W,height:H,channels:1}
 const mask=Buffer.alloc(W*H)
 for(let i=0;i<mask.length;i++)mask[i]=land[i]*(1-water[i]/255)
 const small=await sharp(mask,{raw}).resize(768,504,{fit:'fill'}).greyscale().raw().toBuffer()
 if(!wide)fs.writeFileSync('ChinaCoast.bytes',small)
 const blur=await sharp(mask,{raw}).blur(15).greyscale().raw().toBuffer()
 const out=Buffer.alloc(W*H*3)
 let seed=730
 for(let i=0;i<mask.length;i++){
  seed=(Math.imul(seed,1664525)+1013904223)>>>0
  const grain=(seed/4294967296-.5)*11
  const dry=mask[i]/255,coast=blur[i]/255
  const v=(relief[i]-200)*.83, shore=38*(1-Math.abs(coast*2-1))
  const ink=river[i]/255*.82*dry
  for(let k=0;k<3;k++){
   const color=([239,229,200][k]+v)*dry+([174,201,202][k]+coast*45)*(1-dry)-shore
   out[i*3+k]=Math.max(0,Math.min(255,(1-ink)*color+ink*[76,129,148][k]+grain))
  }
 }
 await sharp(out,{raw:{...raw,channels:3}}).jpeg({quality:92}).toFile(wide?'HorizonRelief.jpg':'ChinaRelief.jpg')
 console.log(small.length,relief[810*W+1620])
}
main()
