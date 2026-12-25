// Draw on a low-resolution grid so all edges stay aligned at any display size.
export function drawCamp(canvas, colors) {
  const ctx = canvas.getContext('2d')
  const box = (color, x, y, w = 1, h = 1) => {
    ctx.fillStyle = color
    ctx.fillRect(Math.floor(x), Math.floor(y), Math.ceil(w), Math.ceil(h))
  }
  let seed = 72
  function rand() {
    seed = (seed * 16807) % 2147483647
    return seed / 2147483647
  }
  function oval(color, x, y, w, h) {
    for (let i = -h; i <= h; i++) {
      const radius = Math.round(w * Math.sqrt(1 - (i / h) ** 2))
      box(color, x - radius, y + i, 2 * radius + 1)
    }
  }
  const sky = ctx.createLinearGradient(0, 0, 0, 193)
  sky.addColorStop(0, colors.sky)
  sky.addColorStop(.58, colors.twilight)
  sky.addColorStop(.88, '#d879a4')
  sky.addColorStop(1, colors.horizon)
  box(sky, 0, 0, 240, 300)
  for (let i = 0; i < 330; i++) {
    const x = rand()*240, y = rand()*150
    box(i%3 ? '#ffffff80' : '#ffeec5', x, y)
    if (i%29 === 0) {
      box('#fff6ce', x-1, y, 3)
      box('#fff6ce', x, y-2, 1, 5)
    }
  }
  for (const [x,y] of [[130,49],[74,92],[209,32]]) {
    for (let i=0;i<30;i++) box('rgba(255,240,220,'+(1-i/30)+')', x+i, y-i/2)
  }
  const glow = ctx.createRadialGradient(159,94,12,159,94,57)
  glow.addColorStop(0,'#ffe2bd70')
  glow.addColorStop(1,'#ffc2d000')
  box(glow,100,35,120,120)
  oval('#fff1c5',159,94,21,21)
  for (const [x,y] of [[20,107],[218,116],[125,140],[47,151],[188,101]]) {
    for (let i=0;i<18;i++) box(i%3 ? '#f4a1bf' : '#ffcfb1', x+rand()*54-27, y+rand()*5, rand()*27, 1)
  }
  function pine(color,x,y,h) {
    box(color,x-1,y-h,2,h)
    for(let j=0;j<7;j++){
      const top=y-h+j*h*.115
      for(let k=0;k<h*.24;k++){
        const r=Math.floor(k*(.25+j*.1)*(.7+rand()*.35))
        box(color,x-r,top+k,2*r+1)
      }
    }
  }
  const night = '#10132f'
  for (const [layer,color] of ['#87558f','#563e81','#302d63','#1b214b'].entries()) {
    let noise=0
    for(let x=0;x<240;x++){
      noise=noise*.91+rand()*3-1.5
      const y=147+layer*16-Math.abs(x-125)*.22+Math.sin(x/14+layer*6.9)*10+noise
      box(color,x,y,1,220-y)
      if(layer>1 && rand()<.42) pine(color,x,y+3,4+rand()*layer*4)
    }
  }
  box('#524884',0,201,240,48)
  for(let i=0;i<460;i++){
    const x=rand()*240
    box(Math.abs(x-153)<rand()*29?'#ffb2a2':'#8472b7',x,201+rand()*44,1+rand()*8)
  }
  for(const side of [0,240]){
    for(let i=0;i<30;i++){
      const d=rand()*72
      pine('#1c2049',Math.abs(side-d),220,12+(72-d)*rand())
    }
    for(const [d,h] of [[32,95],[15,132],[3,165],[51,62]])
      pine(night,Math.abs(side-d),234,h)
  }
  for(let x=0;x<240;x++){
    const y=231+Math.sin(x/24)*4+rand()*3
    box(night,x,y,1,300-y)
  }
  oval('#372344',117,254,94,19)
  oval('#6e3747',107,254,62,12)
  for(let i=0;i<170;i++) box('#191833',rand()*240,240+rand()*49,2+rand()*5)
  // Lit canvas tent
  for(let i=0;i<46;i++){
    box('#f07043',53-i*.69,202+i,54+i*1.4)
    box('#ffb64b',53-i*.69,202+i,1+i*1.38)
    box('#ffde74',53-i*.49,202+i,1+i*.94)
    box('#713044',53,202+i,1+i*.38)
    box('#a43b3d',107+i*.7,202+i,2)
  }
  box('#ffce65',52,202,56,2)
  box('#ff9752',87,245,51,3)
  // Frog camper with a scarf
  const frog = [
    '   ####    ####   ',
    '  #gggg####gggg#  ',
    ' #gwwwwggggwwwwg# ',
    ' #gwwkkggggkkwwg# ',
    ' #gwwkkggggkkwwg# ',
    '#gggggggggggggggg#',
    '#gppggkkkkkkggppg#',
    ' #ggyyyyyyyyyygg# ',
    '  #rrrrrrrrrrrr#  ',
    '  #orrrrrrrrrro#  ',
    ' #gg#yyyyyyyy#gg# ',
    ' #gg#yyyyyyyy#gg# ',
    '#gggg#yyyyyy#gggg#',
    ' ######    ###### ',
  ]
  const palette={'#':night,g:'#86ca69',w:'#fff6d0',k:night,p:'#fa9880',y:'#dcec91',r:'#ed5345',o:'#ffbc4e'}
  frog.forEach((row,y)=>[...row].forEach((c,x)=>{
    if(palette[c]) box(palette[c],144+x*2,226+y*2,2,2)
  }))
  const fire=ctx.createRadialGradient(118,251,2,118,251,29)
  fire.addColorStop(0,'#ff8c25ba')
  fire.addColorStop(1,'#ff6d1300')
  box(fire,86,220,65,65)
  box('#9f503a',105,257,25,3)
  for(let i=0;i<3;i++){
    const h=[15,23,11][i]
    for(let k=0;k<h;k++) {
      const r=Math.floor((h-k)*.33)
      box(k<h*.55?'#ffec76':'#ff802a',111+i*7-r+Math.sin(k*.4)*2,256-k,1+2*r)
    }
  }
  for(let i=0;i<16;i++) box('#ffcf68',106+rand()*25,213+rand()*22)
  for(let i=0;i<64;i++) box('#ffdc78',rand()*240,256+rand()*44)
}
