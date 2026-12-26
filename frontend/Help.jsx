import React from 'react'
import { Dialog } from './SessionEditor'

const reasons = {Error:'เกิดข้อผิดพลาด', RaisedHand:'ยกมือแล้ว TA ยังไม่เห็น', Other:'ปัญหาอื่น ๆ', StaffObservation:'ทีมงานแจ้งแทน'}
export const position = seat => 'โต๊ะ '+seat.deskNumber+' · ที่ '+seat.seatNumber

export function StudentHelp({room}) {
  const latest = room.help[0]
  if (latest && latest.status!=='Closed') return <p role="status">
    {latest.status==='Waiting'?'ส่งคำขอแล้ว · รอ TA รับเรื่อง':'TA รับเรื่องแล้ว กำลังมาช่วย'}</p>
  return <details>
    <summary>{latest?'เคสปิดแล้ว · ขอความช่วยเหลืออีกครั้ง':'ขอความช่วยเหลือ'}</summary>
    <form onSubmit={async e=>{
      e.preventDefault()
      await room.save('/help','POST',Object.fromEntries(new FormData(e.currentTarget)))
    }}>
      <label>ปัญหาที่พบ<select name="reason">
        {['Error','RaisedHand','Other'].map(key=><option key={key} value={key}>{reasons[key]}</option>)}
      </select></label>
      <label>รายละเอียดเพิ่มเติม<textarea name="details" maxLength={2000}/></label>
      <button className="action" disabled={room.busy}>แจ้ง TA</button>
    </form>
  </details>
}

function RequestDetails({room,request:h}) {
  const mine = room.help.find(item=>item.isMine)
  const blocked = mine || h.myOtherSessionId
  const act = action=>room.save('/help/'+h.requestId+'/'+action)
  const staffReport = h.reason==='StaffObservation'
  const reason = staffReport ? h.studentReason : h.reason
  const message = staffReport ? h.studentDetails : h.details
  return <div className="request-details">
    <div className="request-meta">
      <strong className={h.assignedTaId?'assisting':'waiting-help'} role="status">
        {h.assignedTaId?'● กำลังช่วยโดย '+(h.assignedName || 'TA'):'! รอ TA รับเคส'}
      </strong>
      <time dateTime={h.createdAt}>{new Date(h.createdAt).toLocaleTimeString('th-TH',{hour:'2-digit',minute:'2-digit'})} น.</time>
    </div>
    {reason && <div className="request-message">
      <strong>นักเรียน · {reasons[reason]}</strong>
      <p>{message || 'ไม่ได้ระบุรายละเอียดเพิ่มเติม'}</p>
    </div>}
    {staffReport && <div className="request-message staff-report">
      <strong>ทีมงานแจ้งแทน</strong>
      <p>{h.details || 'ไม่ได้ระบุรายละเอียดเพิ่มเติม'}</p>
    </div>}
    {!h.assignedTaId && <>
      {blocked && <small>ปิดเคสหรือคืนคิวก่อนรับเคสใหม่ · {mine ? 'กำลังช่วย '+mine.studentName :
        <a href={'#camp/'+h.myOtherSessionId}>ไปยังคาบที่รับเคสไว้ →</a>}</small>}
      <button className="action" disabled={room.busy || !!blocked} onClick={()=>act('claim')}>รับเคส</button>
    </>}
    {h.isMine && <div className="tools">
      <button className="action" disabled={room.busy} onClick={()=>act('close')}>ช่วยเสร็จแล้ว</button>
      <button disabled={room.busy} onClick={()=>act('release')}>คืนคิว</button>
    </div>}
  </div>
}

export function StaffQueue({room}) {
  return <>
    {!room.help.length && <p>ยังไม่มีคำขอ</p>}
    {room.help.map(h=><div className="case" key={h.requestId}>
      <strong>{h.studentName}{h.seat && ' · '+position(h.seat)}</strong>
      <RequestDetails room={room} request={h}/>
    </div>)}
  </>
}

export function CareList({room,select}) {
  const seats = new Map(room.layout.desks.flatMap(d=>d.seats).map(s=>[s.studentId,s]))
  return <details>
      <summary>★ ดูแลเป็นพิเศษ · {room.follow.length}</summary>
      <small>เฉพาะทีมงาน · ติดตามข้ามคาบจนกว่าจะเลิกติดตาม</small>
      {!room.follow.length && <p>ยังไม่มีนักเรียนที่ติดตามในคาบนี้</p>}
      {room.follow.map(f=><div className="case" key={f.studentId}>
        <strong>{f.studentName}</strong>
        <small>{seats.has(f.studentId)?position(seats.get(f.studentId)):'ยังไม่มีที่นั่ง'}</small>
        <p>{f.note}</p><small>บันทึกโดย {f.recordedBy}</small>
        <div><button onClick={()=>select({studentId:f.studentId,displayName:f.studentName,openCare:true})}>จัดการการติดตาม</button></div>
      </div>)}
  </details>
}

export function StudentDialog({room,seat,close}) {
  const [tab,setTab] = React.useState(seat.openCare || room.layout.status!=='Active'?'care':'help')
  const current = room.layout.desks.flatMap(d=>d.seats).find(s=>s.studentId===seat.studentId)
  const follow = room.follow.find(f=>f.studentId===seat.studentId)
  const request = room.help.find(h=>h.studentId===seat.studentId)
  function switchTab(next) {
    if (room.busy || next===tab) return
    room.clear()
    setTab(next)
  }
  function navigate(e) {
    const next = {ArrowLeft:tab==='help'?'care':'help',ArrowRight:tab==='help'?'care':'help',Home:'help',End:'care'}[e.key]
    if (!next || room.busy) return
    e.preventDefault()
    switchTab(next)
    e.currentTarget.querySelector('#tab-'+next).focus()
  }
  async function send(action,method,note) {
    if (await room.save('/students/'+seat.studentId+'/'+action,method,method==='DELETE'?undefined:{note})) close()
  }
  return <Dialog heading={seat.displayName} room={room} close={close}>
    <small>{current?position(current):'ยังไม่มีที่นั่ง'} · เฉพาะทีมงาน</small>
    {follow && <div className="care-summary">
      <strong>★ ดูแลเป็นพิเศษ</strong>
      <small>บันทึกโดย {follow.recordedBy}</small>
    </div>}
    <div className="student-tabs" role="tablist" aria-label="ดูแลนักเรียน" onKeyDown={navigate}>
      {['help','care'].map(key=><button key={key} type="button" id={'tab-'+key} role="tab"
        aria-controls={'panel-'+key} aria-selected={tab===key} tabIndex={tab===key?0:-1}
        disabled={room.busy} onClick={()=>switchTab(key)}>
        {key==='help'?'แจ้งปัญหา':'ดูแลเป็นพิเศษ'}
      </button>)}
    </div>
    <div role="tabpanel" id="panel-help" aria-labelledby="tab-help" hidden={tab!=='help'}>
    {request ? <RequestDetails room={room} request={request}/> :
      room.layout.status!=='Active' ? <p>แจ้งปัญหาได้ระหว่างเปิดคาบ</p> :
      !current ? <p>นักเรียนต้องเลือกที่นั่งก่อนแจ้งปัญหา</p> :
      <form onSubmit={e=>{e.preventDefault();send('help','POST',e.currentTarget.elements.note.value)}}>
        <label>ปัญหาที่สังเกตเห็น<textarea name="note" maxLength={2000} placeholder="เช่น ต่อวงจรแล้วไฟไม่ติด"/></label>
        <small>ส่งเข้าคิวเพื่อให้ TA เข้ามาช่วยในคาบนี้</small>
        <button className="action" disabled={room.busy}>แจ้งปัญหาแทนนักเรียน</button>
      </form>}
    {follow?.note && <div className="request-message care-note"><strong>บันทึกการดูแล</strong><p>{follow.note}</p></div>}
    </div>
    <div role="tabpanel" id="panel-care" aria-labelledby="tab-care" hidden={tab!=='care'}>
    <form onSubmit={e=>{e.preventDefault();send('follow-up','PUT',e.currentTarget.elements.note.value)}}>
      <label>บันทึกสำหรับทีมงาน<textarea name="note" defaultValue={follow?.note} maxLength={2000} placeholder="เรื่องที่อยากให้ทีมงานช่วยทบทวนกับน้อง"/></label>
      <small>ทีมงานจะเห็นดาวที่ที่นั่งของน้องทุกคาบ จนกว่าจะกดเลิกติดตาม</small>
      <div className="tools">
        <button className="action" disabled={room.busy}>{follow?'แก้ไขบันทึก':'★ เริ่มติดตาม'}</button>
        {follow && <button className="danger" type="button" disabled={room.busy} onClick={()=>send('follow-up','DELETE')}>เลิกติดตาม</button>}
      </div>
    </form>
    </div>
  </Dialog>
}
