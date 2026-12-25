import React, { useEffect, useState } from 'react'
import {api} from './client'

const labels = {NotSubmitted:'ยังไม่ได้ส่ง',Pending:'รอตรวจ',Passed:'ผ่าน',Failed:'ไม่ผ่าน'}

function Send({path, label, children, done, upload=false, review=false}) {
  const [busy,setBusy] = useState(false)
  const [error,setError] = useState('')
  async function submit(event) {
    event.preventDefault()
    const form = event.currentTarget
    const fields = new FormData(form)
    const body = Object.fromEntries(fields)
    if (upload && body.media.size > 25*1024*1024) return setError('ไฟล์ใหญ่เกิน 25 MiB')
    if (review) body.passed = body.passed === 'true'
    setBusy(true)
    setError('')
    try {
      await api(path,'POST',upload ? fields : body)
      form.reset()
      done()
    } catch(err) { setError(err.message) }
    finally { setBusy(false) }
  }
  return <form onSubmit={submit}>
    <fieldset disabled={busy}>{children}
      {error && <div role="alert">{error}</div>}
      <button className="action">{busy?'กำลังส่ง…':label}</button>
    </fieldset>
  </form>
}

export function Work({exercise,staff,progress,reload,remove,onGuestAttempt}) {
  const [version,setVersion] = useState(0)
  return <section className="work">
    <div className="row"><b>ข้อ {exercise.position} {progress && ' · '+labels[progress.status]}</b>
      {remove && <button className="danger" onClick={remove}>ลบโจทย์</button>}</div>
    <p className="copy">{exercise.prompt}</p>
    {onGuestAttempt && <button className="action" onClick={onGuestAttempt}>ทำแบบฝึกหัด</button>}
    {exercise.youtubeUrl && <a target="_blank" rel="noopener noreferrer" href={exercise.youtubeUrl}>ดูคลิปโจทย์ ↗</a>}
    {progress && <Send upload path={'exercises/'+exercise.id+'/submissions'} label={progress.attemptNumber?'ส่งงานแก้ไข':'ส่งคำตอบ'}
      done={()=>{setVersion(n=>n+1);reload()}}>
      <label>โค้ดคำตอบ<textarea required name="answer" rows="6" spellCheck="false"/></label>
      <label>รูปหรือคลิปผลงาน · JPEG, PNG, WebP หรือ MP4 สูงสุด 25 MiB
        <input type="file" required name="media" accept="image/jpeg,image/png,image/webp,video/mp4"/></label>
    </Send>}
    {(staff || progress) && <Feedback kind="submissions" exerciseId={exercise.id} staff={staff} version={version}/>}
  </section>
}

export function Feedback({kind,lessonId,exerciseId,staff,version}) {
  const questions = kind==='questions'
  const [items,setItems] = useState(null)
  const [error,setError] = useState('')
  const [pending,setPending] = useState(false)
  const [revision,setRevision] = useState(0)
  const reload = ()=>setRevision(n=>n+1)
  const path = kind+(lessonId?'?lessonId='+lessonId:exerciseId?'?exerciseId='+exerciseId:'')
  useEffect(()=>{
    const controller = new AbortController()
    setError('')
    api(path,'GET',undefined,controller.signal).then(data=>{
      if (!controller.signal.aborted) setItems(data)
    }).catch(err=>{if (!controller.signal.aborted) setError(err.message)})
    return ()=>controller.abort()
  },[path,revision,version])
  const visible = items?.filter(item=>!pending || (questions?!item.replies.length:!item.review))
  return <section>
    {lessonId && !staff && <Send path={'lessons/'+lessonId+'/questions'} label="ส่งคำถาม" done={reload}>
      <label>ถามทีม TA<textarea required name="body"/></label>
    </Send>}
    <div className="row">
      <h2>{questions?(staff?'คำถามจากนักเรียน':'คำถามของฉัน'):(staff?'ตรวจงาน':'ประวัติการส่งงาน')}</h2>
      {staff && <label><input type="checkbox" checked={pending} onChange={e=>setPending(e.target.checked)}/>
        {questions?'เฉพาะที่รอตอบ':'เฉพาะที่รอตรวจ'}</label>}
      <button onClick={reload}>รีเฟรช</button>
    </div>
    {error && <p role="alert">{error}</p>}
    {!error && !items && <p role="status">กำลังโหลด…</p>}
    {visible?.length===0 && <p role="status">ยังไม่มีรายการ</p>}
    {visible?.map(item=><section className="entry" key={item.id}>
      <small>{staff && <><strong>{item.studentName}</strong> · </>}
        {questions?'บทเรียน #'+item.lessonId:'โจทย์ #'+item.exerciseId+' · ครั้งที่ '+item.attemptNumber}
        {' · '+new Date(item.askedAt || item.submittedAt).toLocaleString('th-TH')}</small>
      {questions ? <>
        <p className="copy">{item.body}</p>
        {item.replies.map(r=><blockquote key={r.id}>ตอบโดย {r.authorName}<p className="copy">{r.body}</p></blockquote>)}
        {staff && <Send label="ตอบคำถาม" path={'questions/'+item.id+'/replies'} done={reload}>
          <label>คำตอบ<textarea required name="body"/></label>
        </Send>}
      </> : <>
        <pre>{item.answer}</pre>
        {item.mediaUrl && <a href={item.mediaUrl} target="_blank" rel="noopener noreferrer">เปิดไฟล์ผลงาน ↗</a>}
        {item.review ? <blockquote>{item.review.passed==null?'ตรวจแล้ว':item.review.passed?'ผ่าน':'ไม่ผ่าน'}
          <small>ตรวจโดย {item.review.reviewerName}</small>
          <p className="copy">{item.review.feedback}</p></blockquote> :
          staff ? <Send review path={'submissions/'+item.id+'/review'} label="บันทึกผลตรวจ" done={reload}>
            <label>ผลการตรวจ<select required name="passed" defaultValue="">
              <option disabled value="">เลือกผลตรวจ</option><option value="true">ผ่าน</option><option value="false">ไม่ผ่าน</option>
            </select></label>
            <label>ข้อเสนอแนะ<textarea name="feedback"/></label>
          </Send> : <p>รอตรวจ</p>}
      </>}
    </section>)}
  </section>
}
