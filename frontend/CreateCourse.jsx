import React, { useEffect, useLayoutEffect, useRef, useState } from 'react'
import { api } from './client'
import DialogTitle from './DialogTitle'
import Scene from './Scene'

export default function CreateCourse({close}) {
  const dialog = useRef(null)
  const picker = useRef(null)
  const [title,setTitle] = useState('')
  const [description,setDescription] = useState('')
  const [cover,setCover] = useState(null)
  const [url,setUrl] = useState('')
  const [error,setError] = useState('')
  const [busy,setBusy] = useState(false)
  const [draft,setDraft] = useState(null)

  useLayoutEffect(()=>{
    const el = dialog.current
    el.showModal()
    el.querySelector('input[name=title]').focus({preventScroll:true})
    return ()=>el.close()
  },[])
  useEffect(()=>{
    if (!cover) return
    const src = URL.createObjectURL(cover)
    setUrl(src)
    return ()=>URL.revokeObjectURL(src)
  },[cover])

  function changeCover(file) {
    if (file && (!['image/jpeg','image/png','image/webp'].includes(file.type) ||
        !file.size || file.size>5*1024*1024)) {
      setError('กรุณาเลือกรูป JPG, PNG หรือ WebP ขนาดไม่เกิน 5 MiB')
      return
    }
    setError('')
    setCover(file)
    setUrl('')
  }
  function finish(id) {
    close()
    location.hash = 'courses/'+id
  }
  function cancel() {
    if (busy) return
    if (draft) return finish(draft)
    if (!(title || description || cover) || confirm('ทิ้งข้อมูลคอร์สที่ยังไม่ได้บันทึก?')) close()
  }
  async function save(e) {
    e.preventDefault()
    if (busy || !title.trim()) return
    setBusy(true)
    setError('')
    let id = draft
    try {
      if (!id) {
        const created = await api('courses','POST',{title:title.trim(),description:description.trim()})
        id = created.id
        setDraft(id)
      }
      if (cover) {
        const form = new FormData()
        form.append('cover',cover)
        await api('courses/'+id+'/cover','PUT',form)
      }
      finish(id)
    } catch (err) {
      setError((id?'บันทึกฉบับร่างแล้ว แต่อัปโหลดรูปปกไม่สำเร็จ · ':'')+err.message)
      setBusy(false)
    }
  }
  return <dialog className="new-course" ref={dialog} aria-labelledby="create-heading"
    onCancel={e=>{e.preventDefault();cancel()}}>
    <DialogTitle id="create-heading" close={cancel} busy={busy}>{draft?'บันทึกฉบับร่างแล้ว':'สร้างคอร์สใหม่'}</DialogTitle>
    <p>เริ่มจากข้อมูลคอร์ส แล้วเพิ่มบทเรียนก่อนเผยแพร่</p>
    <form onSubmit={save}>
      <fieldset disabled={busy}>
        <div className="course-inputs">
          <label>ชื่อคอร์ส <span>จำเป็น</span>
            <input name="title" required readOnly={!!draft} value={title} placeholder="เช่น เริ่มต้นใช้งาน Arduino"
              onChange={e=>setTitle(e.target.value)} />
          </label>
          <label>คำอธิบาย <span>ไม่บังคับ</span>
            <textarea rows="4" readOnly={!!draft} value={description} onChange={e=>setDescription(e.target.value)}
              placeholder="คอร์สนี้เหมาะกับใคร และเรียนจบแล้วจะทำอะไรได้บ้าง?" />
          </label>
          <div>
            <strong>รูปปก <span>ไม่บังคับ</span></strong>
            <input ref={picker} type="file" hidden accept="image/png,image/jpeg,image/webp"
              onChange={e=>{const file=e.target.files[0];if(file) changeCover(file);e.target.value=''}}/>
            <div className="cover-options">
              <button type="button" onClick={()=>picker.current.click()}>{cover?'เปลี่ยนรูปปก':'เลือกรูปปก'}</button>
              {cover && <button type="button" className="danger" onClick={()=>changeCover(null)}>นำรูปออก</button>}
            </div>
            <small>{cover?.name || 'JPG, PNG หรือ WebP ไม่เกิน 5 MiB · แนะนำ 2:1'}</small>
          </div>
        </div>
        <div className="preview-pane">
          <strong>ตัวอย่างการ์ดคอร์ส</strong>
          <div className="card">
            <div className="cover">{url?<img src={url} alt="ตัวอย่างรูปปก" onError={()=>{
              changeCover(null);setError('เปิดรูปนี้ไม่ได้ กรุณาเลือกรูปใหม่')
            }}/>:<Scene/>}<span className="course-tag">ฉบับร่าง</span></div>
            <div><h3>{title.trim() || 'ชื่อคอร์สของคุณ'}</h3>
              <p>{description.trim() || 'คำอธิบายคอร์สจะแสดงที่นี่'}</p></div>
          </div>
          {!cover && <small>ถ้าไม่เลือกรูป ระบบจะใช้ภาพธีมค่าย</small>}
        </div>
      </fieldset>
      {error && <div role="alert">{error}</div>}
      <div className="course-footer">
        <small>เฉพาะแอดมินเห็นฉบับร่าง</small>
        <div className="tools">
          <button type="button" disabled={busy} onClick={cancel}>{draft?'ข้ามรูปปก':'ยกเลิก'}</button>
          <button className="action" disabled={busy || !title.trim()}>
            {busy?'กำลังบันทึก…':draft?(cover?'อัปโหลดรูปอีกครั้ง':'ไปที่คอร์ส'):'บันทึกฉบับร่าง →'}
          </button>
        </div>
      </div>
    </form>
  </dialog>
}
