import React, { useState, useEffect } from 'react'
import { createRoot } from 'react-dom/client'

function App() {
  const [status, setStatus] = useState('Checking...')
  useEffect(() => {
    async function check() {
      try {
        const response = await fetch('/api/health', { signal: AbortSignal.timeout(4000) })
        const data = await response.json()
        if (!response.ok || data.database !== 'Skyfrog') throw Error()
        setStatus('Connected')
      } catch {
        setStatus('Retrying...')
      }
    }
    check()
    const timer = setInterval(check, 5000)
    return () => clearInterval(timer)
  }, [])
  return <main>
    <small>{import.meta.env.DEV ? 'LOCAL DEVELOPMENT' : 'SYSTEM STATUS'}</small>
    <h1>Skyfrog</h1>
    <section>
      <p>React <b>Ready</b></p>
      <p>.NET API + SQL Server <b className={status === 'Connected' ? '' : 'error'}>{status}</b></p>
    </section>
  </main>
}

createRoot(document.getElementById('root')).render(<App />)

