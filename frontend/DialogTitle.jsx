import React from 'react'

export default function DialogTitle({id, children, close, busy}) {
  return <div className="dialog-title">
    <h2 id={id}>{children}</h2>
    <button className="dialog-close" type="button" aria-label="ปิด" disabled={busy} onClick={close}>
      <svg aria-hidden="true" width="22" height="22" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round">
        <path d="M5 5l14 14M19 5L5 19"/>
      </svg>
    </button>
  </div>
}
