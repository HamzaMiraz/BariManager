// All calls to our backend live in this one file.

// GET: read data, e.g. apiGet('/api/flats')
export async function apiGet(url) {
  const res = await fetch(url)
  if (!res.ok) throw new Error(await readError(res))
  return res.json()
}

// POST / PUT / DELETE: send data, e.g. apiSend('POST', '/api/flats', { flatNumber: '3B', ... })
export async function apiSend(method, url, body) {
  const res = await fetch(url, {
    method,
    headers: { 'Content-Type': 'application/json' },
    body: body === undefined ? undefined : JSON.stringify(body),
  })
  if (!res.ok) throw new Error(await readError(res))
  return res.status === 204 ? null : res.json()
}

// Turn the backend's error into a short, readable message
async function readError(res) {
  const text = await res.text()
  try {
    const data = JSON.parse(text)
    // Validation errors ([Required], [Range]...) come as { errors: { Field: ["message"] } }
    if (data.errors) return Object.values(data.errors).flat().join(' ')
    return data.title || text
  } catch {
    // Our own messages (e.g. "Flat 3B already exists.") are plain text
    return text || `Request failed (${res.status})`
  }
}
