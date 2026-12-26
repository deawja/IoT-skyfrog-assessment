import React, { useEffect, useState } from 'react'
import {api} from './client'
import Scene from './Scene'
import {theme} from './theme'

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

export function Work({exercise,staff,progress,version,remove,onGuestAttempt}) {
  return <section className="work">
    <div className="row"><b>ข้อ {exercise.position} {progress && ' · '+labels[progress.status]}</b>
      {remove && <button className="danger" onClick={remove}>ลบโจทย์</button>}</div>
    <p className="copy">{exercise.prompt}</p>
    {onGuestAttempt && <button className="action" onClick={onGuestAttempt}>ทำแบบฝึกหัด</button>}
    {exercise.youtubeUrl && <a target="_blank" rel="noopener noreferrer" href={exercise.youtubeUrl}>ดูคลิปโจทย์ ↗</a>}
    {progress && <Send upload path={'exercises/'+exercise.id+'/submissions'} label={progress.attemptNumber?'ส่งงานแก้ไข':'ส่งคำตอบ'}
      done={()=>{location.hash='submissions'}}>
      <label>โค้ดคำตอบ<textarea required name="answer" rows="6" spellCheck="false"/></label>
      <label>รูปหรือคลิปผลงาน · JPEG, PNG, WebP หรือ MP4 สูงสุด 25 MiB
        <input type="file" required name="media" accept="image/jpeg,image/png,image/webp,video/mp4"/></label>
    </Send>}
    {staff && <Feedback kind="submissions" exerciseId={exercise.id} staff={staff} version={version}/>}
  </section>
}

export function Feedback({kind,lessonId,exerciseId,staff,version}) {
  const questions = kind==='questions'
  const [items,setItems] = useState(null)
  const [error,setError] = useState('')
  const [filter,setFilter] = useState('all')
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
  const standalone = !lessonId && !exerciseId
  const heading = questions ? (staff?'คำถามจากนักเรียน':'คำถามของฉัน') : (staff?'ตรวจงาน':'ประวัติการส่งงาน')
  const waiting = questions?'รอตอบ':'รอตรวจ'
  const finished = questions?'ตอบแล้ว':'ตรวจแล้ว'
  const isPending = item=>questions?!item.replies.length:!item.review
  const count = items?.filter(isPending).length
  const visible = items?.filter(item=>filter==='all' || isPending(item)===(filter==='pending'))
  return <section className="feedback">
    {standalone ? <div className="banner"><Scene/><div>
      <strong>{theme.name} · {theme.event}</strong>
      <h1>{heading}</h1>
      {items && <p>{waiting} {count} รายการ · {finished} {items.length-count} รายการ</p>}
    </div></div> : <h2>{heading}</h2>}
    {lessonId && !staff && <Send path={'lessons/'+lessonId+'/questions'} label="ส่งคำถาม" done={reload}>
      <label>ถามทีม TA<textarea required name="body" placeholder="ติดตรงไหน ลองทำอะไรไปแล้วบ้าง?"/></label>
    </Send>}
    <div className="row feedback-bar">
      <div role="group" aria-label={'กรอง'+heading}>
        {[['all','ทั้งหมด',items?.length],['pending',waiting,count],['done',finished,items && items.length-count]].map(([key,text,total])=>
          <button key={key} aria-pressed={filter===key} onClick={()=>setFilter(key)}>{text} <b>{total??'–'}</b></button>)}
      </div>
      <button onClick={reload}><span aria-hidden="true">↻ </span>รีเฟรช</button>
    </div>
    {error && <p role="alert">{error}</p>}
    {!error && !items && <p role="status">กำลังโหลด…</p>}
    {!error && visible?.length===0 && <div className="feedback-empty" role="status">
      <strong>{filter==='pending'?'ไม่มีรายการ'+waiting:filter==='done'?'ยังไม่มีรายการที่'+finished:questions?'ยังไม่มีคำถาม':'ยังไม่มีงานที่ส่ง'}</strong>
      {filter!=='all' && <button onClick={()=>setFilter('all')}>ดูทั้งหมด</button>}
    </div>}
    {visible?.map(item=><section className="entry" key={item.id}>
      <div className="row feedback-meta">
        <div className="identity">
          <span aria-hidden="true">{staff && item.studentName?Array.from(item.studentName)[0]:questions?'?':'</>'}</span>
          <div><strong>{staff?item.studentName:questions?'คำถามของฉัน':'งานของฉัน'}</strong>
            <small>{questions?'บทเรียน #'+item.lessonId:(item.lesson?item.lesson.title+' · ข้อ '+item.lesson.position:'โจทย์ #'+item.exerciseId)+' · ครั้งที่ '+item.attemptNumber}
              {' · '+new Date(item.askedAt || item.submittedAt).toLocaleString('th-TH',{dateStyle:'medium',timeStyle:'short'})}</small>
          </div>
        </div>
        <span className={'feedback-status '+(isPending(item)?'pending':item.review?.passed===false?'failed':'done')}>
          {isPending(item)?waiting:item.review?.passed==null?finished:item.review.passed?'ผ่าน':'ไม่ผ่าน'}
        </span>
      </div>
      {questions ? <>
        <p className="copy">{item.body}</p>
        {item.replies.map(r=><blockquote key={r.id}><strong>ตอบโดย {r.authorName}</strong><p className="copy">{r.body}</p></blockquote>)}
        {staff && <Send label="ตอบคำถาม" path={'questions/'+item.id+'/replies'} done={reload}>
          <label>คำตอบ<textarea required name="body" placeholder="อธิบายวิธีแก้หรือแนะนำขั้นตอนถัดไป"/></label>
        </Send>}
      </> : <>
        {!staff && item.lesson && <a href={'#courses/'+item.lesson.courseId+'/'+item.lesson.id+'/exercises'}>กลับไปทำแบบฝึกหัด →</a>}
        <div className="row answer-label"><strong>โค้ดคำตอบ</strong>
          {item.mediaUrl && <a href={item.mediaUrl} target="_blank" rel="noopener noreferrer">เปิดไฟล์ผลงาน ↗</a>}
        </div>
        <pre>{item.answer}</pre>
        {item.review ? <blockquote><strong>ตรวจโดย {item.review.reviewerName}</strong>
          <p className="copy">{item.review.feedback}</p></blockquote> :
          staff ? <Send review path={'submissions/'+item.id+'/review'} label="บันทึกผลตรวจ" done={reload}>
            <label>ผลการตรวจ<select required name="passed" defaultValue="">
              <option disabled value="">เลือกผลตรวจ</option><option value="true">ผ่าน</option><option value="false">ไม่ผ่าน</option>
            </select></label>
            <label>ข้อเสนอแนะ<textarea name="feedback" placeholder="จุดที่ทำได้ดีหรือส่วนที่ควรแก้ไข"/></label>
          </Send> : null}
      </>}
    </section>)}
  </section>
}
