import { useEffect, useRef, useState } from 'react'
import { HubConnectionBuilder, LogLevel } from '@microsoft/signalr'
import { api } from './client'

export const sessionsPath = 'camp/sessions'

// Camp is keyed by account and session. Each mount owns its requests and connection.
export function useCamp(id, staff) {
  const base = id ? sessionsPath + '/' + id : sessionsPath
  const [data,setData] = useState({})
  const [live,setLive] = useState(false)
  const [error,setError] = useState('')
  const [busy,setBusy] = useState(false)
  const writing = useRef(false)
  const refresh = useRef(null)

  useEffect(() => {
    const controller = new AbortController()
    const signal = controller.signal
    const paths = { sessions:sessionsPath }
    if (id) {
      paths.layout = base+'/layout'
      paths.rounds = base+'/rounds'
      paths.help = base+(staff?'/help':'/help/mine')
      if (staff) paths.follow = base+'/follow-ups'
    }
    const pending = new Set()
    let timer, retry, loading = false
    function schedule(...keys) {
      if (signal.aborted) return
      for (const key of keys) if (paths[key]) pending.add(key)
      if (!timer && !loading && pending.size) timer = setTimeout(load,100)
    }
    function all() { schedule(...Object.keys(paths)) }
    async function load() {
      timer = null
      loading = true
      const keys = [...pending]
      pending.clear()
      try {
        const entries = await Promise.all(keys.map(async key =>
          [key, await api(paths[key],'GET',undefined,signal)]))
        if (!signal.aborted) setData(prev => ({
          ...prev, ...Object.fromEntries(entries),
          ...(keys.length === Object.keys(paths).length && {fault:''})
        }))
      } catch (err) {
        if (!signal.aborted) setData(prev=>({...prev,fault:err.status===404?'ไม่พบคาบเรียนนี้':err.message}))
      } finally {
        loading = false
        schedule()
      }
    }
    refresh.current = all
    all()
    const hub = new HubConnectionBuilder().withUrl('/api/camp/hub')
      .configureLogging(LogLevel.None).withAutomaticReconnect().build()
    hub.on('LayoutChanged', all)
    hub.on('SessionChanged', all)
    hub.on('RoundsChanged', key => { if (key===id) schedule('rounds') })
    hub.on(staff?'HelpQueueChanged':'MyHelpChanged', key => { if (staff || key===id) schedule('help') })
    if (staff) hub.on('FollowUpsChanged', () => schedule('follow'))
    function connected() {
      if (!signal.aborted) { setLive(true); all() }
    }
    function offline() {
      if (signal.aborted) return
      setLive(false)
      clearTimeout(retry)
      retry = setTimeout(connect,10000)
    }
    function connect() { hub.start().then(connected,offline) }
    hub.onreconnecting(()=>setLive(false))
    hub.onreconnected(connected)
    hub.onclose(offline)
    connect()
    const poll = setInterval(()=>{ if (hub.state!=='Connected') all() },10000)
    window.addEventListener('focus',all)
    return () => {
      controller.abort()
      clearInterval(poll)
      clearTimeout(timer)
      clearTimeout(retry)
      window.removeEventListener('focus',all)
      hub.stop()
    }
  },[base,id,staff])

  async function save(path,method='PUT',body) {
    if (writing.current) return false
    writing.current = true
    setBusy(true)
    setError('')
    try {
      const result = await api(base+path,method,body)
      if (!path && !id && result?.id) location.hash = 'camp/'+result.id
      return true
    } catch (err) {
      setError(err.status===403?'คุณไม่มีสิทธิ์ทำรายการนี้':err.message)
      return false
    } finally {
      refresh.current()
      writing.current = false
      setBusy(false)
    }
  }
  return { ...data, live, busy, error, save, clear:()=>setError(''), reload:()=>refresh.current() }
}
