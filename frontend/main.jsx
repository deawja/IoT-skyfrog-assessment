import React, { useEffect, useRef, useState } from 'react'
import { createRoot } from 'react-dom/client'
import { theme } from './theme'
import './styles.css'

import { api } from './client'
import Learning from './Learning'
import './learning.css'
import Scene from './Scene'
import NightSky from './NightSky'

function Icon({ name }) {
  const paths = {
    mail: 'M3 5h18v14H3z M3 6l9 7 9-7',
    lock: 'M5 10h14v11H5z M8 10V7a4 4 0 018 0v3 M12 14v3',
    user: 'M5 21v-2a7 5 0 0114 0v2 M16 7a4 4 0 11-8 0 4 4 0 018 0',
    eye: 'M2 12Q12 -3 22 12Q12 27 2 12 M15 12a3 3 0 11-6 0 3 3 0 016 0',
    arrow: 'M4 12h16m-7-7 7 7-7 7',
  }
  return <svg width="20" height="20" viewBox="0 0 24 24" stroke="currentColor" strokeWidth="1.7" fill="none" strokeLinejoin="round" strokeLinecap="round" aria-hidden="true">
    <path d={paths[name] || paths.eye} />{name === 'hide' && <path d="M3 3l18 18" />}
  </svg>
}

function Auth({ onLogin, notice }) {
  const [signup, setSignup] = useState(false)
  const [visible, setVisible] = useState(false)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  const [message, setMessage] = useState(notice)
  const password = useRef(null)
  async function submit(event) {
    event.preventDefault()
    if (busy) return
    const data = Object.fromEntries(new FormData(event.currentTarget))
    setError('')
    setBusy(true)
    try {
      if (signup) {
        await api('auth/signup', 'POST', data)
        setSignup(false)
        setMessage('สร้างบัญชีแล้ว กรุณาเข้าสู่ระบบ')
        password.current.value = ''
        setVisible(false)
      } else onLogin(await api('auth/login', 'POST', data))
    } catch (err) { setError(err.message) }
    finally { setBusy(false) }
  }
  return <section className="auth">
    <div className="auth-modes" role="group" aria-label="เลือกวิธีเข้าใช้งาน">
      {['เข้าสู่ระบบ','สมัครสมาชิก'].map((label,index)=>
        <button key={label} type="button" aria-pressed={signup===Boolean(index)} disabled={busy}
          onClick={()=>{
            if (signup===Boolean(index)) return
            setSignup(Boolean(index))
            setVisible(false)
            setError('')
            setMessage('')
            password.current.value = ''
          }}>{label}</button>)}
    </div>
    {message && <p role="status">{message}</p>}
    <form onSubmit={submit}>
      {signup && <label>ชื่อที่แสดง<div className="field"><Icon name="user" />
        <input name="displayName" autoComplete="nickname" required maxLength={100} pattern=".*\S.*" placeholder="ชื่อเล่นของคุณ" />
      </div></label>}
      <label>อีเมล<div className="field"><Icon name="mail" />
        <input name="email" type="email" autoComplete="email" required maxLength={254} placeholder="you@example.com" />
      </div></label>
      <div><label htmlFor="password">รหัสผ่าน</label>
        <div className="field"><Icon name="lock" />
          <input ref={password} id="password" name="password" type={visible ? 'text' : 'password'} required
            minLength={signup ? 12 : 1} maxLength={128} autoComplete={signup ? 'new-password' : 'current-password'}
            placeholder={signup ? '12–128 ตัวอักษร' : 'กรอกรหัสผ่าน'} />
          <button type="button" aria-label={visible ? 'ซ่อนรหัสผ่าน' : 'แสดงรหัสผ่าน'} onClick={() => setVisible(!visible)}>
            <Icon name={visible ? 'hide' : 'eye'} />
          </button>
        </div>
      </div>
      {error && <div role="alert">{error}</div>}
      <button className="primary" disabled={busy}>{busy ? 'กำลังดำเนินการ…' : signup ? 'สร้างบัญชี' : 'เข้าสู่ระบบ'} <Icon name="arrow" /></button>
    </form>
  </section>
}

const roles = {
  Student:['นักเรียนทั่วไป','student'], CampStudent:['นักเรียนค่าย','camp-student'],
  Ta:['TA','ta'], Admin:['Admin']
}

function Member({person,admin,busy,change}) {
  const [role,setRole] = useState(person.role)
  return <li>
    <div className="identity">
      <span aria-hidden="true">{Array.from(person.displayName)[0]}</span>
      <div><strong>{person.displayName}</strong><small>{person.email}</small></div>
    </div>
    <span className={'role-label '+person.role}>{roles[person.role][0]}</span>
    {person.role!=='Admin' && <div className="role-edit">
      <select aria-label={'สิทธิ์ของ '+person.displayName} value={role} disabled={busy}
        onChange={e=>setRole(e.target.value)}>
        {Object.entries(roles).filter(([key])=>key!=='Admin' && (admin || key!=='Ta'))
          .map(([key,[label]])=><option key={key} value={key}>{label}</option>)}
      </select>
      <button className="action" disabled={busy || role===person.role} onClick={()=>change(person,role)}>บันทึก</button>
    </div>}
  </li>
}

function Members({ expired,admin }) {
  const [health,setHealth] = useState('')
  async function checkHealth() {
    setHealth('กำลังตรวจสอบ…')
    try {
      const result = await api('health')
      setHealth(result.status==='ok' ? 'เชื่อมต่อฐานข้อมูลได้' : 'ฐานข้อมูลไม่พร้อมใช้งาน')
    } catch { setHealth('ตรวจสอบการเชื่อมต่อไม่ได้') }
  }
  const [search, setSearch] = useState('')
  const [result, setResult] = useState(null)
  const [refresh, setRefresh] = useState(0)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  const [message, setMessage] = useState('')
  useEffect(() => {
    const controller = new AbortController()
    setResult(null)
    setError('')
    const timer = setTimeout(async () => {
      try {
        const data = await api('admin/users?search=' + encodeURIComponent(search), 'GET', undefined, controller.signal)
        if (!controller.signal.aborted) setResult(data)
      } catch (err) {
        if (controller.signal.aborted) return
        if ([401, 403].includes(err.status)) expired()
        else setError(err.message)
      }
    }, 250)
    return () => { clearTimeout(timer); controller.abort() }
  }, [search, refresh, expired])

  async function changeRole(person, role) {
    const [name,path] = roles[role]
    if (!window.confirm('เปลี่ยนสิทธิ์ ' + person.displayName + ' (' + person.email + ') จาก ' + roles[person.role][0] + ' เป็น ' + name + ' ใช่ไหม?')) return
    setBusy(true)
    setMessage('')
    try {
      await api('admin/users/' + person.id + '/' + path, 'PUT')
      setMessage(person.displayName + ' ได้รับสิทธิ์ ' + name + ' แล้ว ให้เข้าสู่ระบบใหม่เพื่อใช้สิทธิ์')
      setRefresh(n => n + 1)
    } catch (err) {
      if (err.status===401) expired()
      else if (err.status===403) setError('ไม่มีสิทธิ์เปลี่ยนบัญชีนี้ กรุณาโหลดรายชื่อใหม่')
      else setError(err.message)
    } finally { setBusy(false) }
  }

  return <section className="members">
    <div className="banner"><Scene/><div>
      <strong>{theme.name} · {admin?'Admin':'TA'}</strong>
      <h1>จัดการสมาชิก</h1>
      <p>{admin?'กำหนดสิทธิ์นักเรียนและทีมงาน':'สลับสิทธิ์นักเรียนทั่วไปและนักเรียนค่าย'}</p>
    <input className="search" aria-label="ค้นหาสมาชิก" type="search" value={search} disabled={busy}
      onChange={event => setSearch(event.target.value)} placeholder="ค้นหาชื่อหรืออีเมล" />
    </div></div>
    <div className="row">
      <h2>รายชื่อ{admin?'สมาชิก':'นักเรียน'} {result && '· '+result.users.length+(result.hasMore?'+':'')}</h2>
      {admin && <div className="tools">
        <small role="status">{health}</small>
        <button disabled={health==='กำลังตรวจสอบ…'} onClick={checkHealth}>ตรวจสอบระบบ</button>
      </div>}
    </div>
    {message && <p role="status">{message}</p>}
    {error ? <div role="alert">{error} <button onClick={() => setRefresh(n => n + 1)}>ลองใหม่</button></div>
      : !result ? <p role="status">กำลังค้นหา…</p>
        : !result.users.length ? <p>ไม่พบสมาชิก</p>
          : <><ul>{result.users.map(person => <Member key={person.id} {...{person,admin,busy}} change={changeRole}/>)}</ul>
            {result.hasMore && <p>แสดง 50 คนแรก ค้นหาด้วยอีเมลเพื่อเจาะจงสมาชิก</p>}</>}
  </section>
}

function App() {
  const [route, setRoute] = useState(location.hash)
  const canvas = useRef(null)
  const [user, setUser] = useState(undefined)
  const [error, setError] = useState('')
  const [notice, setNotice] = useState('')
  const [busy, setBusy] = useState(false)
  const expired = React.useCallback(() => {
    setUser(null)
    location.hash = 'login'
    setNotice('กรุณาเข้าสู่ระบบใหม่เพื่อตรวจสอบสิทธิ์')
  }, [])
  async function restore() {
    setError('')
    try { setUser(await api('auth/me')) }
    catch (err) { setError(err.message) }
  }
  useEffect(() => {
    document.title = theme.name + ' • ' + theme.event
    const navigate = () => { setRoute(location.hash); window.scrollTo(0, 0) }
    window.addEventListener('hashchange', navigate)
    window.addEventListener('sessionexpired', expired)
    restore()
    return () => {
      window.removeEventListener('hashchange', navigate)
      window.removeEventListener('sessionexpired', expired)
    }
  }, [expired])
  useEffect(() => {
    if (canvas.current) theme.draw(canvas.current, theme.colors)
  }, [route, user])
  async function logout() {
    setBusy(true)
    setError('')
    try {
      await api('auth/logout', 'POST')
      setNotice('')
      location.hash = 'courses'
      setUser(null)
    } catch (err) { setError(err.message) }
    finally { setBusy(false) }
  }
  const style = Object.fromEntries(Object.entries(theme.colors).map(([key,value]) => ['--'+key,value]))
  const brand = <span className="brand"><svg viewBox="0 0 16 12" width="40" aria-hidden="true">
        <path fill="#adeb87" d="M2 0h4v1h1v2h2V1h1V0h4v1h1v4h1v5h-2v2H2v-2H0V5h1V1h1z" />
        <path fill="#16293a" d="M3 2h2v3H3zm8 0h2v3h-2zM4 7h1v1h6V7h1v2H4z" />
      </svg>{theme.name}</span>
  if (user === undefined) return <main style={style}><NightSky/><section className="waiting">
    {error ? <div role="alert">{error} <button onClick={restore}>ลองใหม่</button></div> : 'กำลังตรวจสอบบัญชี…'}
  </section></main>

  if (!user && route.startsWith('#login')) {
    return <main className="auth-page" style={style}>
      <NightSky/>
      <div className="auth-card">
      <div className="auth-art"><canvas ref={canvas} width="240" height="300" aria-hidden="true"/>
        <h1>{brand}</h1><div className="event">{theme.event}</div></div>
      <div className="panel">
        <Auth notice={notice} onLogin={account => {
          location.hash = route.match(/^#login\/(courses\/\d+(?:\/\d+(?:\/(?:questions|exercises))?)?)$/)?.[1] || 'courses'
          setUser(account)
        }}/>
        <a className="back" href="#courses">← ดูคอร์สทั้งหมด</a>
      </div></div>
    </main>
  }
  return <div className="school" style={style}>
    <NightSky/>
    <Learning key={user?.id ?? 'guest'} user={user} route={route} brand={brand}
      logout={logout} busy={busy} error={error}>
      {['Admin','Ta'].includes(user?.role) && <Members admin={user.role==='Admin'} expired={expired}/>}
    </Learning>
  </div>
}

createRoot(document.getElementById('root')).render(<App />)

