export async function api(path, method = 'GET', body, signal) {
  const response = await fetch('/api/' + path, {
    method, signal, credentials: 'same-origin',
    headers: body && !(body instanceof FormData) ? { 'Content-Type': 'application/json' } : {},
    body: body instanceof FormData ? body : body && JSON.stringify(body),
  }).catch(error => {
    if (signal?.aborted) throw error
    throw new Error('เชื่อมต่อไม่ได้ กรุณาลองอีกครั้ง')
  })
  if (response.status === 204) return null
  const data = await response.json().catch(() => null)
  if (!response.ok || !data) {
    if (response.status === 401 && !path.startsWith('auth/')) window.dispatchEvent(new Event('sessionexpired'))
    const fallback = response.status === 400 ? 'กรุณาตรวจสอบข้อมูลอีกครั้ง' : 'เกิดข้อผิดพลาด กรุณาลองใหม่'
    throw Object.assign(new Error(data?.message || fallback), { status: response.status })
  }
  return data
}
