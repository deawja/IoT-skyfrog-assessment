import React, { useEffect, useRef, useState } from 'react'
import { api } from './client'
import { theme } from './theme'
import { Feedback, Work } from './Work'
import { useLearningLive } from './useLearningLive'
import Camp from './Camp'

import Scene from './Scene'
import DialogTitle from './DialogTitle'
import CreateCourse from './CreateCourse'

function Editor({ item, close, reload }) {
  const dialog = useRef(null)
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)
  useEffect(() => { dialog.current.showModal() }, [])
  const { type, data = {}, path } = item
  const cover = type === 'รูปปก'
  const exercise = type === 'โจทย์'
  const course = type === 'คอร์ส'
  async function save(event) {
    event.preventDefault()
    const form = new FormData(event.currentTarget)
    const body = Object.fromEntries(form)
    if (body.position) body.position = Number(body.position)
    if (!body.youtubeUrl) delete body.youtubeUrl
    if (cover && body.cover.size > 5 * 1024 * 1024) return setError('ขนาดรูปต้องไม่เกิน 5 MiB')
    setBusy(true)
    try {
      await api(path, cover || data.id ? 'PUT' : 'POST', cover ? form : body)
      close()
      reload()
    } catch (err) { setError(err.message); setBusy(false) }
  }
  return <dialog ref={dialog} onCancel={e => busy ? e.preventDefault() : close()} aria-labelledby="edit-title">
    <DialogTitle id="edit-title" busy={busy} close={close}>{cover ? 'อัปโหลดรูปปก' : (data.id ? 'แก้ไข' : 'เพิ่ม') + type}</DialogTitle>
    <form onSubmit={save}>
      {cover ? <label>JPEG, PNG หรือ WebP สูงสุด 5 MiB<input required type="file" name="cover" accept="image/jpeg,image/png,image/webp" /></label> : <>
        {exercise ? <label>โจทย์<textarea name="prompt" required /></label> :
          <label>ชื่อ{type}<input name="title" required defaultValue={data.title} /></label>}
        {course ? <label>คำอธิบาย<textarea name="description" defaultValue={data.description} /></label> : <>
          <label>ลำดับ<input type="number" min="1" name="position" required defaultValue={data.position || item.position} /></label>
          <label>ลิงก์ YouTube {exercise && '(ถ้ามี)'}<input type="url" required={!exercise} name="youtubeUrl" defaultValue={data.youtubeUrl} /></label>
          {!exercise && <label>เนื้อหา<textarea name="content" defaultValue={data.content} /></label>}
        </>}
      </>}
      {error && <div role="alert">{error}</div>}
      <div className="row"><button type="button" disabled={busy} onClick={close}>ยกเลิก</button>
        <button className="action" disabled={busy}>บันทึก</button></div>
    </form>
  </dialog>
}

function Video({ lesson, onWatch }) {
  const frame = useRef(null)
  const match = lesson.youtubeUrl?.match(/(?:v=|youtu\.be\/|embed\/|shorts\/|live\/)([\w-]{11})/)
  useEffect(() => {
    if (!onWatch) return
    function receive(event) {
      if (event.origin !== 'https://www.youtube.com' || event.source !== frame.current?.contentWindow) return
      let data
      try { data = JSON.parse(event.data) } catch { return }
      if (data.info?.playerState === 1) onWatch()
    }
    window.addEventListener('message', receive)
    return () => window.removeEventListener('message', receive)
  }, [onWatch])
  if (!match) return null
  return <iframe title={lesson.title} ref={frame} allowFullScreen
    onLoad={() => frame.current.contentWindow.postMessage(JSON.stringify({ event: 'listening', id: 1 }), 'https://www.youtube.com')}
    src={'https://www.youtube.com/embed/' + match[1] + '?enablejsapi=1&origin=' + encodeURIComponent(location.origin)} />
}

const nextPosition = list => 1 + Math.max(0, ...list.map(x => x.position))

export default function Learning({ user, route, brand, logout, busy, error, children }) {
  const admin = user?.role === 'Admin'
  const staff = admin || user?.role === 'Ta'
  const student = ['Student', 'CampStudent'].includes(user?.role)
  const [, page, courseId, lessonId, tab] = route.match(/^#(\w+)(?:\/(\d+))?(?:\/(\d+))?(?:\/(\w+))?$/) || []
  const id = Number(courseId)
  const lid = Number(lessonId)
  const [query, setQuery] = useState('')
  const [edit, setEdit] = useState(null)
  const [version, setVersion] = useState(0)
  const [state, setState] = useState({})
  const [fault, setFault] = useState('')
  const [saving, setSaving] = useState(false)
  const savingRef = useRef(false)
  const reload = () => setVersion(v => v + 1)
  const members = staff && page === 'members'
  const canCamp = staff || user?.role === 'CampStudent'
  const camp = canCamp && page === 'camp'
  const queue = user && ['questions', 'submissions'].includes(page)
  const liveVersion = useLearningLive(queue ? page : user && page==='courses' &&
    (tab==='questions' ? 'questions' : tab==='exercises' && 'submissions'))
  const key = [id, lid, !!queue, members, camp].join('/')
  useEffect(()=>{
    if (!student || tab!=='exercises' || !liveVersion || state.key!==key || state.error) return
    const controller = new AbortController()
    api('me/courses','GET',undefined,controller.signal).then(mine=>{
      if (!controller.signal.aborted) setState(current=>current.key===key ? {...current,mine} : current)
    }).catch(err=>{ if (!controller.signal.aborted) setFault(err.message) })
    return ()=>controller.abort()
  },[student,tab,liveVersion,key,state.key,state.error])
  useEffect(() => {
    setEdit(null)
    setFault('')
    setQuery('')
  }, [route])
  useEffect(() => {
    if (members || queue || camp) return
    const controller = new AbortController()
    const get = path => api(path, 'GET', undefined, controller.signal)
    Promise.all([get('courses'), student ? get('me/courses') : [],
    id ? get('courses/' + id + '/lessons') : [], lid ? get('lessons/' + lid + '/exercises') : []])
      .then(([courses, mine, lessons, exercises]) => {
        if (controller.signal.aborted) return
        if (id && !lid && lessons.length) {
          location.replace('#courses/' + id + '/' + lessons[0].id)
          return
        }
        setState({ key, courses, mine, lessons, exercises })
      }).catch(err => {
        if (!controller.signal.aborted) setState({ key, error: err.message })
      })
    return () => controller.abort()
  }, [key, version, student])
  async function mutate(path, method, to) {
    if (savingRef.current) return
    savingRef.current = true
    setSaving(true)
    setFault('')
    try {
      await api(path, method)
      if (to) location.hash = to
      reload()
    } catch (err) { setFault(err.message) }
    finally { savingRef.current = false; setSaving(false) }
  }
  function remove(path, name, to) {
    if (confirm('ลบ “' + name + '” ออกจากหน้าเรียนและเก็บประวัติงานไว้ใช่ไหม?')) mutate(path, 'DELETE', to)
  }
  const { courses = [], mine = [], lessons = [], exercises = [] } = state
  const progress = mine.find(c => c.id === id)
  const course = courses.find(c => c.id === id)
  const gap = lessons.findIndex((lesson, index) => lesson.position !== index + 1)
  const ready = lessons.length > 0 && gap === -1
  const lesson = lessons.find(l => l.id === lid)
  const watched = progress?.lessons.find(l => l.id === lid)
  const base = 'courses/' + id
  const lessonPath = 'lessons/' + lid
  const href = '#' + base + '/' + lid
  const login = id ? '#login/' + base + (lid ? '/' + lid : '') : '#login'
  const onlyMine = student && page === 'mine'
  const list = (onlyMine ? mine : courses).filter(c => c.title.toLowerCase().includes(query.trim().toLowerCase()))
  const links = [['courses', 'คอร์สทั้งหมด']]
  if (student) links.push(['mine', 'คอร์สของฉัน'])
  if (user) links.push(['submissions', staff ? 'ตรวจงาน' : 'ประวัติการส่งงาน'], ['questions', staff ? 'ตอบคำถาม' : 'คำถามของฉัน'])
  if (canCamp) links.push(['camp', 'ห้องเรียนค่าย'])
  if (staff) links.push(['members', 'จัดการสมาชิก'])
  const needsEnroll = student && !progress
  const prompt = useRef(null)
  const [intent, setIntent] = useState(null)
  function askLogin(action, destination) {
    setIntent({ action, destination })
    prompt.current.showModal()
  }
  const enroll = needsEnroll && <button className="action" disabled={saving}
    onClick={() => mutate(base + '/enroll', 'POST')}>ลงทะเบียนเรียน</button>
  return <>
    <div className="bar"><div className="wrap row">
      <a href="#courses">{brand}</a>
      <nav aria-label="เมนูหลัก">{links.map(([target, label]) => <a key={target} aria-current={(page || 'courses') === target ? 'page' : undefined} href={'#' + target}>{label}</a>)}</nav>
      {user ? <div className="account"><span>{user.displayName} · {({Ta:'TA',Student:'นักเรียนทั่วไป',CampStudent:'นักเรียนค่าย',Admin:'ผู้ดูแลระบบ'})[user.role]}</span>
        <button disabled={busy} onClick={logout}>ออกจากระบบ</button></div> : <a className="action" href={login}>เข้าสู่ระบบ</a>}
    </div></div>
    <div className="wrap body" role="main">
      {(fault || error) && <p role="alert">{fault || error}</p>}
      {camp ? <Camp key={courseId || 'schedule'} id={Number(courseId) || null} user={user} /> :
        members ? children : queue ? <Feedback key={page} kind={page} staff={staff} version={liveVersion}/> :
          state.key !== key ? <p role="status">กำลังโหลด…</p> :
            state.error ? <p role="alert">{state.error} <button onClick={reload}>ลองอีกครั้ง</button> <a href="#courses">กลับหน้าคอร์ส</a></p> :
              !id ? <>
                <section className="banner"><Scene /><div>
                  <strong>{theme.name} · {theme.event}</strong>
                  <h1>{onlyMine ? 'คอร์สของฉัน' : 'คอร์สทั้งหมด'}</h1>
                  <input type="search" aria-label="ค้นหาคอร์ส" placeholder="ค้นหาคอร์ส…" value={query} onChange={e => setQuery(e.target.value)} />
                </div></section>
                <div className="row"><h2>{query ? 'ผลการค้นหา' : onlyMine ? 'ลงทะเบียนแล้ว' : 'คอร์สที่เปิดสอน'} · {list.length}</h2>
                  {admin && <button className="action" onClick={() => setEdit({ type: 'createCourse' })}>+ เพิ่มคอร์ส</button>}</div>
                {!list.length && <div className="empty">{query ? 'ไม่พบคอร์สที่ค้นหา' : onlyMine ? 'ยังไม่ได้ลงทะเบียนเรียน' : 'ยังไม่มีคอร์สที่เปิดสอน'}
                  {onlyMine && <a href="#courses"> ดูคอร์สทั้งหมด →</a>}</div>}
                <div className="cards">{list.map(c => {
                  const enrolled = mine.find(m => m.id === c.id)
                  return <section key={c.id} className="card">
                    <div className="cover">{c.coverUrl ? <img src={c.coverUrl + '?v=' + version} alt="" /> : <Scene />}
                      <span className="course-tag">{admin && !c.isPublished ? 'ฉบับร่าง' : enrolled ?
                        enrolled.progressPercent === 100 ? '✓ เรียนครบแล้ว' : 'ลงทะเบียนแล้ว' : 'คอร์สออนไลน์'}</span>
                    </div>
                    <div><h2>{c.title}</h2><p>{c.description}</p>
                      {enrolled && <Progress data={enrolled} />}
                      <div className="row card-actions">
                        <a href={'#courses/' + c.id} aria-label={'ดูบทเรียน ' + c.title}>ดูบทเรียน →</a>
                        {!staff && !enrolled && <button className="action" disabled={saving}
                          onClick={() => user ? mutate('courses/' + c.id + '/enroll', 'POST') : askLogin('ลงทะเบียนเรียน', 'courses/' + c.id)}>
                          ลงทะเบียนเรียน
                        </button>}
                      </div>
                    </div>
                  </section>
                })}</div>
              </> : !course || (lid && !lesson) ? <a href="#courses">ไม่พบเนื้อหา · กลับหน้าคอร์ส</a> :
                <>
                  <div className="course-head">
                    <div>
                      <a href="#courses">← คอร์สทั้งหมด</a>
                      <div className="course-title">
                        <h1>{course.title}</h1>
                        {admin && !course.isPublished && <span>ฉบับร่าง</span>}
                      </div>
                      {(!tab || !lesson) && enroll}
                      {course.description && <p>{course.description}</p>}
                      {progress && <Progress data={progress} />}
                      {admin && <div className="tools">
                        {course.isPublished ?
                          <button disabled={saving} onClick={() => {
                            if (confirm('ซ่อนคอร์สจากผู้เรียนจนกว่าจะเผยแพร่อีกครั้ง?')) mutate(base + '/draft', 'PUT')
                          }}>กลับเป็นฉบับร่าง</button> : ready &&
                          <button className="action" disabled={saving} onClick={() => mutate(base + '/publish', 'PUT')}>เผยแพร่คอร์ส</button>}
                        <button onClick={() => setEdit({ type: 'คอร์ส', data: course, path: base })}>แก้ไขคอร์ส</button>
                        <button onClick={() => setEdit({ type: 'รูปปก', path: base + '/cover' })}>เปลี่ยนรูปปก</button>
                        <button className="danger" disabled={saving} onClick={() => remove(base, course.title, 'courses')}>ลบคอร์ส</button>
                      </div>}
                    </div>
                    <div className="cover">{course.coverUrl ? <img src={course.coverUrl + '?v=' + version} alt="" /> : <Scene />}</div>
                  </div>
                  {admin && !lessons.length ? <section className="first-lesson">
                    <div><h2>คอร์สนี้ยังไม่มีบทเรียน</h2>
                      <p>ใส่ชื่อบทเรียนและลิงก์ YouTube ในขั้นตอนถัดไป แล้วคุณจะเผยแพร่คอร์สได้</p>
                    </div>
                    <button className="action" onClick={()=>setEdit({type:'บทเรียน',path:base+'/lessons',position:1})}>+ เพิ่มบทเรียนแรก</button>
                  </section> : <div className="reader"><section className="outline">
                    <h2>บทเรียน · {lessons.length}</h2>
                    {admin && !course.isPublished && gap>=0 && <p role="status">ขาดบทที่ {gap+1} เพิ่มบทนี้เพื่อให้ลำดับต่อเนื่องก่อนเผยแพร่</p>}
                    {lessons.map(l => <a key={l.id} aria-current={l.id === lid ? 'page' : undefined} href={'#' + base + '/' + l.id}>
                      <span>{String(l.position).padStart(2, '0')}</span>
                      <div>{l.title} {progress?.lessons.find(x => x.id === l.id)?.watched && '✓'}</div></a>)}
                    {!lessons.length && <p>ยังไม่มีบทเรียน</p>}
                    {admin && <button onClick={() => setEdit({ type: 'บทเรียน', path: base + '/lessons', position: gap < 0 ? nextPosition(lessons) : gap + 1 })}>+ เพิ่มบทเรียน</button>}
                  </section>
                    {!lesson ? <section>{course.coverUrl && <img className="poster" src={course.coverUrl + '?v=' + version} alt="" />}
                    </section> :
                      <section key={lid} className="lesson-panel">
                        <small>บทที่ {lesson.position} จาก {lessons.length}</small>
                        <div className="row"><h2>{lesson.title}</h2>
                          {admin && <div className="tools"><button onClick={() => setEdit({ type: 'บทเรียน', path: lessonPath, data: lesson })}>แก้ไขบทเรียน</button>
                            <button className="danger" disabled={saving} onClick={() => remove(lessonPath, lesson.title, base)}>ลบบทเรียน</button></div>}</div>
                        <nav><a aria-current={!tab ? 'page' : undefined} href={href}>เนื้อหา</a>
                          <a aria-current={tab === 'exercises' ? 'page' : undefined} href={href + '/exercises'}>แบบฝึกหัด ({exercises.length})</a>
                          <a aria-current={tab === 'questions' ? 'page' : undefined} href={href + '/questions'}
                            onClick={event => {
                              if (user) return
                              event.preventDefault()
                              askLogin('ถามคำถาม', href.slice(1) + '/questions')
                            }}>คำถาม</a></nav>
                        {tab === 'questions' && user ? staff || progress ? <Feedback kind="questions" lessonId={lid} staff={staff} version={liveVersion}/> : enroll :
                          tab === 'exercises' ? <>
                            {enroll}
                            {admin && <button onClick={() => setEdit({ type: 'โจทย์', path: lessonPath + '/exercises', position: nextPosition(exercises) })}>+ เพิ่มโจทย์</button>}
                            {!exercises.length && <p>ยังไม่มีแบบฝึกหัด</p>}
                            {exercises.map(e => <Work key={e.id} exercise={e} staff={staff} progress={watched?.exercises.find(x => x.id === e.id)}
                              onGuestAttempt={!user ? () => askLogin('ทำแบบฝึกหัด', href.slice(1) + '/exercises') : null}
                              version={liveVersion} remove={admin ? () => remove('exercises/' + e.id, e.prompt) : null} />)}
                          </> : <>
                            <Video lesson={lesson} onWatch={watched && !watched.watched && !fault ? () => mutate(lessonPath + '/watched', 'PUT') : null} />
                            <p className="copy">{lesson.content}</p>
                            {watched && (watched.watched ? <p>✓ ดูแล้ว</p> :
                              <button disabled={saving} onClick={() => mutate(lessonPath + '/watched', 'PUT')}>บันทึกว่าดูแล้ว</button>)}
                            <div className="row lesson-steps">
                              {lessons.filter(l => Math.abs(l.position - lesson.position) === 1).map(l =>
                                <a key={l.id} href={'#' + base + '/' + l.id}>{l.position < lesson.position ? '← บทก่อนหน้า' : 'บทถัดไป →'}</a>)}
                            </div>
                          </>}
                      </section>}
                  </div>}
                </>}
      {edit?.type==='createCourse' ? <CreateCourse close={()=>setEdit(null)} /> :
        edit && <Editor item={edit} close={() => setEdit(null)} reload={reload} />}
      <dialog ref={prompt} aria-labelledby="login-heading" aria-describedby="login-message">
        <DialogTitle id="login-heading" close={()=>prompt.current.close()}>กรุณาเข้าสู่ระบบก่อน</DialogTitle>
        <p id="login-message">เข้าสู่ระบบเพื่อ{intent?.action}ในคอร์สนี้</p>
        <form method="dialog" className="login-actions">
          <button>ยกเลิก</button>
          <a className="action" href={'#login/' + intent?.destination}>เข้าสู่ระบบ</a>
        </form>
      </dialog>
    </div>
  </>
}

function Progress({ data }) {
  return <div className="progress"><progress max="100" value={data.progressPercent} aria-label="ความคืบหน้า" />
    ดูแล้ว {data.watchedLessons}/{data.totalLessons} บท · {data.progressPercent}%</div>
}
