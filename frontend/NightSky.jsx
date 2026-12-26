import React, {useEffect, useRef} from 'react'
import {theme} from './theme'

// Keep the pixel grid square at every aspect ratio. No animation loop.
function paint(canvas, colors) {
  const scale = canvas.clientWidth < 680 ? 2 : 3
  const w = canvas.width = Math.ceil(canvas.clientWidth / scale)
  const h = canvas.height = Math.ceil(canvas.clientHeight / scale)
  if (!w || !h) return
  const ctx = canvas.getContext('2d')
  let seed = 149
  const random = () => (seed = seed * 16807 % 2147483647) / 2147483647
  function pixel(x,y,width=1,height=1) {
    ctx.fillRect(Math.floor(x),Math.floor(y),width,height)
  }
  const sky = ctx.createLinearGradient(0,0,0,h)
  sky.addColorStop(0, colors.sky)
  sky.addColorStop(.34, colors.page)
  sky.addColorStop(.77, colors.twilight)
  sky.addColorStop(.91, colors.horizon)
  ctx.fillStyle = sky
  pixel(0,0,w,h)

  for (let n=0;n<w*h/270;n++) {
    const x = random()*w, y = random()*h*.8
    ctx.globalAlpha = .25+random()*.65
    ctx.fillStyle = n%5 ? colors.accent : colors.ink
    if (n%31===0) {
      pixel(x-1,y,3)
      pixel(x,y-2,1,5)
    } else pixel(x,y)
  }
  for (const [x,y] of [[.025*w,.34*h],[.89*w,.27*h],[.72*w,.69*h]]) {
    ctx.fillStyle = colors.ink
    for (let k=0;k<22;k++) {
      ctx.globalAlpha = .85-k*.038
      pixel(x+k,y-k/2)
    }
  }

  function pine(x,y,size) {
    pixel(x,y-size,1,size)
    for (let i=1;i<size*.9;i++) {
      const radius = Math.floor(i*.27*(.55+(i%5)/9))
      pixel(x-radius,y-size+i,2*radius+1)
    }
  }
  // The valley leaves more open sky underneath the centre of the page.
  for (let layer=0;layer<3;layer++) {
    ctx.fillStyle = [colors.twilight,colors.sky,colors.page][layer]
    ctx.globalAlpha = layer===0 ? .78 : 1
    for (let x=0;x<w;x++) {
      const edge = Math.abs(2*x/w-1)
      const ridge = .035*Math.sin(x*.067+layer*4)+.012*Math.cos(x*.17)+.005*random()
      const y = Math.floor(h*(.83+layer*.077-edge*edge*.16+ridge))
      pixel(x,y,1,h-y+1)
      if (layer && x%3===0) pine(x,y+2,Math.floor(5+random()*(4+layer*6)*edge))
    }
  }
  ctx.fillStyle = colors.horizon
  for (let i=0;i<w/7;i++) {
    ctx.globalAlpha = .25+random()*.75
    pixel(random()*w,h*(.91+.09*random()))
  }
}

export default function NightSky() {
  const ref = useRef(null)
  useEffect(()=>{
    const canvas = ref.current
    const observer = new ResizeObserver(()=>paint(canvas,theme.colors))
    observer.observe(canvas)
    return ()=>observer.disconnect()
  },[])
  return <canvas ref={ref} className="night-sky" aria-hidden="true"/>
}
