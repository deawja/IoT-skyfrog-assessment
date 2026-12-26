import React, { useState } from 'react'
import { useCamp } from './useCamp'
import SessionEditor, { Dialog, dayLabel, title, today } from './SessionEditor'
import { StaffQueue, CareList, StudentDialog, StudentHelp, position } from './Help'
import './camp.css'
import Scene from './Scene'
import { theme } from './theme'

const statuses = {Active:'กำลังเรียน',Upcoming:'ยังไม่เปิด',Completed:'จบคาบแล้ว'}

function Schedule({sessions}) {
  const dates = [...new Set(sessions.map(s=>s.sessionDate))].sort()
  const days = [...dates.filter(d=>d>=today()),...dates.filter(d=>!d || d<today()).reverse()]
  const active = sessions.find(s=>s.status==='Active')
  const upcoming = sessions.filter(s=>s.status==='Upcoming').length
  return <>
    <section className="camp-scene">
      <Scene/>
      <div>
        <strong>{theme.name} · {theme.event}</strong>
        <h2>{active ? 'กำลังเรียน · '+title(active) : sessions.length?'ตารางเรียนของค่าย':'ยังไม่มีคาบเรียน'}</h2>
        {active ? <a className="action" href={'#camp/'+active.id}>เข้าห้องเรียน →</a> :
          <p>{sessions.length ? 'ทั้งหมด '+sessions.length+' คาบ · รอเปิด '+upcoming+' คาบ' : 'เมื่อมีการจัดคาบเรียน ตารางและผังที่นั่งจะแสดงที่นี่'}</p>}
      </div>
    </section>
    {days.map(date=><section key={date || 'legacy'}>
    <h2 className="camp-date">{date===today() && 'วันนี้ · '}{dayLabel(date)}</h2>
    {sessions.filter(s=>s.sessionDate===date).reverse().map((s,index)=>
      <a className="lesson-link row" key={s.id} href={'#camp/'+s.id}>
        <span className="period">{String(index+1).padStart(2,'0')}</span>
        <div className="period-info"><strong>{title(s)}</strong><small>ผู้สอน {s.instructorName} · ว่าง {s.availableSeats} ที่</small></div>
        <span className={s.status}>{statuses[s.status]} →</span>
      </a>)}
  </section>)}
  </>
}

function MaterialInput({slides=false, value}) {
  return <label>{slides?'ลิงก์สไลด์ประจำคาบ':'ลิงก์ซอร์สโค้ด (ถ้ามี)'}
    <input name="url" type="url" pattern="https://.+" placeholder="https://…" maxLength={2048}
      defaultValue={value || ''} title="ใช้ลิงก์ที่ขึ้นต้นด้วย https://"/>
  </label>
}

function MaterialEditor({room,round,close}) {
  const url = round ? round.sourceCodeUrl : room.rounds.slidesUrl
  async function submit(e) {
    e.preventDefault()
    const fields = e.currentTarget.elements
    const link = fields.url.value.trim() || null
    const body = round ? {title:fields.title.value.trim(),sourceCodeUrl:link} : {slidesUrl:link}
    if (await room.save(round?'/rounds/'+round.id:'/slides','PUT',body)) close()
  }
  return <Dialog room={room} close={close} heading={round?'แก้ไขโจทย์ที่ '+round.roundNumber:'สไลด์ประจำคาบ'}>
    <form onSubmit={submit}>
      {round && <label>ชื่อโจทย์<input name="title" required pattern=".*\S.*" maxLength={300} defaultValue={round.title}/></label>}
      <MaterialInput slides={!round} value={url}/>
      <small>ใช้ลิงก์ HTTPS ที่นักเรียนเปิดได้{url?' · ล้างช่องลิงก์แล้วบันทึกเพื่อลบ':''}</small>
      {round && <small>การแก้ไขจะเก็บสถานะทำเสร็จของนักเรียนไว้</small>}
      <button className="action" disabled={room.busy}>บันทึก</button>
    </form>
  </Dialog>
}

function RoundTools({round,teach,select}) {
  if (!round.sourceCodeUrl && !teach) return null
  return <div className="material-tools">
    {round.sourceCodeUrl && <a href={round.sourceCodeUrl} target="_blank" rel="noopener noreferrer">เปิดซอร์สโค้ด ↗</a>}
    {teach && <button onClick={()=>select({material:true,round})}>แก้ไขโจทย์</button>}
  </div>
}

function Activity({room,round,teach,student,mine,select}) {
  const {totalStudents} = room.rounds
  const waiting = student && !round?.isCompleted && room.help.some(h=>h.status!=='Closed')
  const active = room.layout.status==='Active'
  const percent = totalStudents && round ? Math.round(round.completedCount*100/totalStudents) : 0
  return <>
    {round && <>
      <small>โจทย์ที่ {round.roundNumber}</small>
      <h2>{round.title}</h2>
      <RoundTools {...{round,teach,select}}/>
      <p aria-live="polite">เสร็จแล้ว {round.completedCount} / {totalStudents} คน · {percent}%</p>
      <progress aria-label="ความคืบหน้าของห้อง" value={percent} max="100"/>
      {student && mine && active && <button className="action" disabled={room.busy || waiting} onClick={()=>
        room.save('/rounds/'+round.id+'/completion',round.isCompleted?'DELETE':'PUT')}>
        {round.isCompleted?'✓ เสร็จแล้ว · ยกเลิก':'ทำโจทย์เสร็จแล้ว'}</button>}
      {waiting && <p role="status">{room.help.some(h=>h.status==='InProgress')?'TA กำลังช่วยอยู่':'กำลังรอ TA รับเรื่อง'} · ยังทำเครื่องหมายว่าเสร็จไม่ได้</p>}
    </>}
    {active && !round && <p>รอผู้สอนเริ่มโจทย์แรก</p>}
    {active && teach && <form key={round?.id} onSubmit={e=>{
      e.preventDefault()
      const title = e.currentTarget.elements.title.value.trim()
      if (title && (!round || confirm('จบโจทย์ปัจจุบันและเริ่มนับใหม่ใช่ไหม?')))
        room.save(round?'/rounds/'+round.id+'/next':'/rounds','POST',{title,sourceCodeUrl:e.currentTarget.elements.url.value.trim() || null})
    }}>
      <label>{round?'ชื่อโจทย์ถัดไป':'ชื่อโจทย์'}<input name="title" required maxLength={300} pattern=".*\S.*"/></label>
      <MaterialInput/>
      <button disabled={room.busy} className="action">{round?'ไปโจทย์ถัดไป':'เริ่มโจทย์แรก'}</button>
    </form>}
  </>
}

function SessionTabs({room,student,mine,active,upcoming,teach,select}) {
  const [history,setHistory] = useState(!active && !upcoming)
  const ended = room.rounds.rounds.filter(r=>r.endedAt)
  const count = room.help.filter(h=>h.status!=='Closed').length
  function navigate(e) {
    if (!['ArrowLeft','ArrowRight','Home','End'].includes(e.key)) return
    e.preventDefault()
    const next = e.key==='Home' ? false : e.key==='End' ? true : !history
    setHistory(next)
    e.currentTarget.children[Number(next)].focus()
  }
  return <>
    <div className="session-tabs" role="tablist" aria-label="ข้อมูลคาบ" onKeyDown={navigate}>
      <button role="tab" id="help-tab" aria-controls="session-help" aria-selected={!history}
        tabIndex={history?-1:0} onClick={()=>setHistory(false)}>
        {student?'ขอความช่วยเหลือ':'คิวช่วยเหลือ'}{count>0 && ' · '+count}
      </button>
      <button role="tab" id="history-tab" aria-controls="session-history" aria-selected={history}
        tabIndex={history?0:-1} onClick={()=>setHistory(true)}>ประวัติโจทย์ · {ended.length}</button>
    </div>
    <div role="tabpanel" id="session-help" aria-labelledby="help-tab" hidden={history}>
      {!student ? <StaffQueue room={room}/> : active && mine ? <StudentHelp room={room}/> :
        <p>{upcoming?'เมื่อเปิดคาบแล้ว คุณจะส่งสถานะและขอความช่วยเหลือได้':active?'เลือกที่นั่งก่อนเข้าร่วมกิจกรรม':'คาบนี้จบแล้ว'}</p>}
    </div>
    <div role="tabpanel" id="session-history" aria-labelledby="history-tab" hidden={!history}>
      {!ended.length && <p>ยังไม่มีโจทย์ที่จบแล้ว</p>}
      {ended.map(r=><div className="case" key={r.id}>
        <strong>{r.roundNumber}. {r.title}</strong>
        <RoundTools round={r} teach={teach} select={select}/>
        <small>เสร็จ {r.completedCount} คน{student && (r.isCompleted?' · คุณทำแล้ว':' · ยังไม่ได้ทำเครื่องหมายว่าเสร็จ')}</small>
      </div>)}
    </div>
  </>
}

function Floor({room,student,mine,locked,round,select}) {
  const {layout} = room
  const canBook = student && layout.status!=='Completed'
  const requests = new Map(room.help.map(h=>[h.studentId,h]))
  const tracking = new Set(room.follow?.map(f=>f.studentId))
  const done = new Set(round?.completedStudentIds)
  function seatButton(seat) {
    const {seatNumber,deskNumber,studentId,isMine,isOccupied} = seat
    const request = studentId && requests.get(studentId)
    const canClick = student ? canBook && !isOccupied : !!studentId
    const label = isMine?'คุณ':isOccupied?seat.displayName || 'จองแล้ว':'ว่าง'
    function choose() {
      if (!student) select(seat)
      else if (confirm((mine?'ย้ายไป':'จอง')+position(seat)+' สำหรับทุกคาบที่ยังไม่จบในวันนี้?'))
        room.save('/my-seat','PUT',{deskNumber,seatNumber})
    }
    const state = isMine?'mine':request?(request.assignedTaId?'assisting':'waiting-help'):done.has(studentId)?'done':''
    return <button key={seatNumber} disabled={!canClick || room.busy} className={state+(tracking.has(studentId)?' tracked':'')} onClick={choose}>
      <svg aria-hidden="true" width="20" height="20" viewBox="0 0 20 20" fill="none" stroke="currentColor" strokeWidth="1.6" strokeLinejoin="round">
        {isOccupied ? <><circle cx="10" cy="6" r="3.5"/><path d="M3 18v-2a7 5 0 0 1 14 0v2Z"/></> :
          <path d="M5 10V3h10v7M3 10h14v4H3zM5 14v4m10-4v4"/>}
      </svg>
      <span className="sr">{position(seat)} </span>{label}
      {request && <small className="seat-flag issue">{request.assignedTaId?'● มี TA แล้ว':'! รอช่วย'}</small>}
      {tracking.has(studentId) && <small className="seat-flag care">★ ติดตาม</small>}
      {done.has(studentId) && <small className="finished">✓ เสร็จ</small>}
    </button>
  }
  return <section className="floor">
    <div className="row"><h2>ผังที่นั่ง</h2><small>ว่าง {layout.availableSeats} / {layout.deskCount*layout.seatsPerDesk} ที่</small></div>
    {student ? <>
      {mine && <div className="row"><strong>คุณอยู่{position(mine)}</strong>
        {!locked && <button className="danger" disabled={room.busy} onClick={()=>{
          if (confirm('ยกเลิกที่นั่งทุกคาบวันนี้?')) room.save('/my-seat','DELETE')
        }}>ยกเลิกที่นั่ง</button>}</div>}
      <p>{canBook ? 'เลือกที่ว่างเพื่อ'+(mine?'ย้าย':'จอง')+'ที่นั่งสำหรับคาบที่เหลือในวันนี้' : 'คาบนี้จบแล้ว'}</p>
    </> : <>
      <p>เลือกชื่อนักเรียนเพื่อดูรายละเอียดหรือแจ้งปัญหา</p>
      <div className="seat-key">
        <span className="waiting-help">! รอความช่วยเหลือ</span>
        <span className="assisting">● มี TA รับเคสแล้ว</span>
        <span className="tracked">★ ดูแลเป็นพิเศษ</span>
      </div>
    </>}
    <div className="front">หน้าห้อง</div>
    <small className="scroll-tip">เลื่อนซ้าย–ขวาเพื่อดูครบทั้ง 4 คอลัมน์</small>
    <div className="floor-scroll" role="region" aria-label="ผังโต๊ะ เลื่อนแนวนอนได้" tabIndex={0}>
      <div className="desks" style={{gridTemplateColumns:'repeat('+layout.columns+',minmax(0,1fr))'}}>
        {layout.desks.map(d=><div className="desk" key={d.deskNumber}>
          <small>โต๊ะ {d.deskNumber}</small><div>{d.seats.map(seatButton)}</div>
        </div>)}
      </div>
    </div>
  </section>
}

function Classroom({room,session:s,user,edit,select}) {
  const admin = user.role==='Admin'
  const student = user.role==='CampStudent'
  const teach = admin || (!student && user.id===s.instructorId)
  const active = s.status==='Active'
  const upcoming = s.status==='Upcoming'
  const locked = room.sessions.some(x=>(s.sessionDate ? x.sessionDate===s.sessionDate : x.id===s.id) && x.status!=='Upcoming')
  const sources = room.sessions.filter(x=>x.sessionDate && x.sessionDate<s.sessionDate && x.availableSeats<x.deskCount*2)
  const mine = room.layout.desks.flatMap(d=>d.seats).find(a=>a.isMine)
  const round = room.rounds.rounds.find(r=>r.id===room.rounds.currentRoundId)
  return <>
    <div className="camp-scene room-heading">
      <Scene/>
      <div><strong className={s.status}>{statuses[s.status]} · {dayLabel(s.sessionDate)}</strong>
      <h1>{title(s)}</h1><p>ผู้สอน {s.instructorName} · {s.deskCount} โต๊ะ · จองแล้ว {s.deskCount*2-s.availableSeats} ที่</p>
      <div className="tools">
        {room.rounds.slidesUrl && <a className="action" href={room.rounds.slidesUrl} target="_blank" rel="noopener noreferrer">เปิดสไลด์ ↗</a>}
        {teach && <button onClick={()=>select({material:true})}>{room.rounds.slidesUrl?'แก้ไขสไลด์':'+ เพิ่มสไลด์'}</button>}
        {admin && (upcoming || active) && <button onClick={edit}>{active?'เพิ่มโต๊ะ':'แก้ไขผังและผู้สอน'}</button>}
        {teach && upcoming && <button className="action" disabled={room.busy} onClick={()=>room.save('/open')}>เปิดคาบ</button>}
        {teach && active && <button className="danger" disabled={room.busy} onClick={()=>{
          if (confirm('ปิดคาบและจบโจทย์ปัจจุบัน? คาบนี้จะเปิดใหม่ไม่ได้')) room.save('/close')
        }}>ปิดคาบ</button>}
      </div>
      </div>
    </div>
    {admin && !locked && sources.length>0 && s.availableSeats===s.deskCount*2 &&
      <details><summary>คัดลอกที่นั่งจากวันก่อน</summary>
        <form onSubmit={e=>{
          e.preventDefault()
          if (confirm('ใช้ที่นั่งจากคาบนี้กับทุกคาบของวันที่เลือก?')) room.save('/copy-seats/'+e.currentTarget.elements.source.value)
        }}>
          <label>คาบต้นทาง<select name="source">{sources.map(x=><option key={x.id} value={x.id}>{dayLabel(x.sessionDate)} · {title(x)}</option>)}</select></label>
          <button disabled={room.busy} className="action">คัดลอกที่นั่ง</button>
        </form>
      </details>}
    <div className="classroom">
      <Floor {...{room,student,mine,locked,select,round}}/>
      <section className="console">
        <div className="console-heading">กิจกรรมในคาบ</div>
        <Activity {...{room,round,teach,student,mine,select}}/>
        <SessionTabs {...{room,student,mine,active,upcoming,teach,select}}/>
        {!student && <CareList room={room} select={select}/>}
      </section>
    </div>
  </>
}

export default function Camp({id,user}) {
  const room = useCamp(id,user.role!=='CampStudent')
  const [modal,setModal] = useState(null)
  const session = room.sessions?.find(s=>s.id===id)
  function change(value) { room.clear();setModal(value) }
  return <div className="camp">
    <div className="row">
      {id ? <a href="#camp">← ตารางเรียน</a> : <h1>ห้องเรียนค่าย</h1>}
      <div className="tools">
        <small className={room.live?'Active':''} role="status">{room.live?'● เชื่อมต่อแล้ว':'กำลังเชื่อมต่อ · โหลดทุก 10 วินาที'}</small>
        <button onClick={room.reload}>รีเฟรช</button>
        {!id && user.role==='Admin' && <button disabled={!room.sessions} className="action" onClick={()=>change('edit')}>+ เพิ่มคาบเรียน</button>}
      </div>
    </div>
    {room.fault && <p role="alert">{room.fault} <button onClick={room.reload}>ลองใหม่</button></p>}
    {!modal && room.error && <p role="alert">{room.error}</p>}
    {!room.sessions ? !room.fault && <p role="status">กำลังโหลดห้องเรียน…</p> :
      !id ? <Schedule sessions={room.sessions}/> : !session ? <p>ไม่พบคาบเรียน</p> :
      <Classroom {...{room,session,user}} edit={()=>change('edit')} select={change}/>}
    {modal==='edit' ? <SessionEditor {...{room,session}} close={()=>change(null)}/> :
      modal?.material ? <MaterialEditor room={room} round={modal.round} close={()=>change(null)}/> :
      modal && <StudentDialog room={room} seat={modal} close={()=>change(null)}/>}
  </div>
}
