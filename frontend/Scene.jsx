import React, { useEffect, useRef } from 'react'
import { theme } from './theme'

export default function Scene() {
  const ref = useRef(null)
  useEffect(() => theme.draw(ref.current, theme.colors), [])
  return <canvas ref={ref} width="240" height="300" aria-hidden="true"/>
}
