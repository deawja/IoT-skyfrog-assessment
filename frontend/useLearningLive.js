import { useEffect, useState } from 'react'
import { HubConnectionBuilder, LogLevel } from '@microsoft/signalr'

// One connection per view, including pages with several exercise queues.
export function useLearningLive(kind) {
  const [version,setVersion] = useState(0)
  useEffect(()=>{
    if (!kind) return
    const hub = new HubConnectionBuilder().withUrl('/api/learning/hub')
      .configureLogging(LogLevel.None).withAutomaticReconnect().build()
    let disposed = false, retry, timer
    function refresh() {
      if (disposed || timer) return
      timer = setTimeout(()=>{ timer = null; setVersion(v=>v+1) },120)
    }
    function retryLater() {
      if (disposed) return
      clearTimeout(retry)
      retry = setTimeout(start,10000)
    }
    function start() { hub.start().then(refresh,retryLater) }
    hub.on(kind==='questions'?'QuestionsChanged':'SubmissionsChanged',refresh)
    hub.onreconnected(refresh)
    hub.onclose(retryLater)
    const poll = setInterval(()=>{ if (hub.state!=='Connected') refresh() },10000)
    start()
    return ()=>{
      disposed = true
      clearInterval(poll)
      clearTimeout(retry)
      clearTimeout(timer)
      hub.stop()
    }
  },[kind])
  return version
}
