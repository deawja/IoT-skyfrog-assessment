import React, { useEffect, useRef, useState } from 'react'
import { api } from './client'
import DialogTitle from './DialogTitle'

export const dayLabel = date => date ? new Date(date+'T00:00:00').toLocaleDateString('th-TH',
  { weekday:'short', day:'numeric', month:'short', year:'numeric' }) : 'ไม่ระบุวันที่'
export const title = s => s.title || 'คาบเรียน '+s.id
export const today = () => new Intl.DateTimeFormat('sv-SE',{timeZone:'Asia/Bangkok'}).format(new Date())

export function Dialog({heading,close,room,children}) {
  const ref = useRef(null)
  React.useLayoutEffect(()=>{
    const dialog = ref.current
    dialog.showModal()
    dialog.querySelector('[role="tab"][aria-selected="true"]')?.focus()
    return ()=>dialog.close()
  },[])
  return <dialog ref={ref} aria-labelledby="modal-title" onCancel={e=>{e.preventDefault(); if (!room.busy) close()}}>
    <DialogTitle id="modal-title" busy={room.busy} close={close}>{heading}</DialogTitle>
    {children}
    {room.error && <p role="alert">{room.error}</p>}
  </dialog>
}

export default function SessionEditor({session,room,close}) {
  const [date,setDate] = useState(session?.sessionDate || today())
  const [query,setQuery] = useState('')
  const [results,setResults] = useState(null)
  const [teacher,setTeacher] = useState(session?.instructorId)
  const day = room.sessions.filter(s=>s.sessionDate===date)
  const fixed = !session && day.length>0
  const active = session?.status==='Active'
  const minimum = session && day.some(s=>s.status!=='Upcoming') ? session.deskCount : 1
  useEffect(()=>{
    const ctrl = new AbortController()
    const timer = setTimeout(async()=>{
      try {
        const data = await api('admin/users?search='+encodeURIComponent(query),'GET',undefined,ctrl.signal)
        if (!ctrl.signal.aborted) setResults(data)
      } catch (err) {
        if (!ctrl.signal.aborted) setResults({error:err.message})
      }
    },250)
    return ()=>{clearTimeout(timer);ctrl.abort()}
  },[query])
  const teachers = results?.users?.filter(u=>u.role==='Ta') || []
  async function submit(e) {
    e.preventDefault()
    const data = new FormData(e.currentTarget)
    const body = { instructorId:teacher, deskCount:Number(data.get('desks')) }
    if (session && body.deskCount>session.deskCount &&
      !confirm('เพิ่มจำนวนโต๊ะเป็น '+body.deskCount+' โต๊ะสำหรับคาบที่ยังไม่จบวันนี้ โดยเก็บที่นั่งที่จองไว้ทั้งหมด?')) return
    if (!session) Object.assign(body,{sessionDate:date,title:data.get('title').trim()})
    if (await room.save(session?'/layout':'',session?'PUT':'POST',body)) close()
  }
  return <Dialog heading={active?'เพิ่มโต๊ะ':session?'แก้ไขผังและผู้สอน':'เพิ่มคาบเรียน'} room={room} close={close}>
    <form onSubmit={submit}>
      {!session && <>
        <label>ชื่อคาบ<input name="title" required pattern=".*\S.*" maxLength={200}/></label>
        <label>วันที่เรียน<input type="date" required value={date} onChange={e=>setDate(e.target.value)}/></label>
      </>}
      <label>จำนวนโต๊ะ · 2 คนต่อโต๊ะ<input key={date+':'+fixed+':'+day[0]?.deskCount}
        name="desks" type="number" required min={minimum} max="1000" readOnly={fixed}
        defaultValue={session?.deskCount || day[0]?.deskCount || 4}/></label>
      <small>{fixed?'ใช้ผังเดิมของวันนี้':'เพิ่มโต๊ะได้โดยไม่ล้างการจอง ใช้กับทุกคาบที่ยังไม่จบวันนี้'}</small>
      {!active && <>
      <label>ค้นหาผู้สอน<input type="search" placeholder="ชื่อหรืออีเมล TA" value={query}
        onChange={e=>{setQuery(e.target.value);setTeacher(null);setResults(null)}}/></label>
      <label>ผู้สอน<select required value={teacher || ''} onChange={e=>setTeacher(Number(e.target.value))}>
        <option value="">เลือก TA</option>
        {session && !teachers.some(t=>t.id===session.instructorId) &&
          <option value={session.instructorId}>{session.instructorName}</option>}
        {teachers.map(t=><option key={t.id} value={t.id}>{t.displayName} · {t.email}</option>)}
      </select></label>
      {!results ? <small>กำลังค้นหา…</small> : results.error ? <span role="alert">{results.error}</span> :
        (results.hasMore || !teachers.length) && <small>ค้นหาด้วยอีเมลเพื่อเจาะจง หรือเพิ่มสิทธิ์ TA ในหน้าจัดการสมาชิก</small>}
      </>}
      <button className="action" disabled={room.busy || !teacher}>บันทึกคาบ</button>
    </form>
  </Dialog>
}
