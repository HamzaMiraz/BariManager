import { useEffect, useState } from 'react'
import { apiGet, apiSend } from '../api'

const emptyForm = { name: '', phone: '', type: 'Owner' }

// Props: the parent (Flats page) gives us "flat" and "onClose"
function ResidentsPanel({ flat, onClose }) {
  const [residents, setResidents] = useState([])
  const [form, setForm] = useState(emptyForm)
  const [error, setError] = useState('')

  function loadResidents() {
    return apiGet(`/api/residents?flatId=${flat.id}`)
      .then(setResidents)
      .catch((err) => setError(err.message))
  }

  useEffect(() => {
    loadResidents()
    // Safe to run only once: the Flats page gives this panel a new key for every flat,
    // so a different flat always creates a fresh panel
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [])

  function handleChange(e) {
    setForm({ ...form, [e.target.name]: e.target.value })
  }

  async function handleSubmit(e) {
    e.preventDefault()
    setError('')
    try {
      await apiSend('POST', '/api/residents', { ...form, flatId: flat.id })
      setForm(emptyForm)
      await loadResidents()
    } catch (err) {
      setError(err.message)
    }
  }

  async function toggleActive(r) {
    try {
      await apiSend('PUT', `/api/residents/${r.id}`, {
        name: r.name,
        phone: r.phone,
        type: r.type,
        isActive: !r.isActive,
      })
      await loadResidents()
    } catch (err) {
      setError(err.message)
    }
  }

  return (
    <section className="panel">
      <div className="toolbar">
        <h3>Residents of flat {flat.flatNumber}</h3>
        <button onClick={onClose}>Close</button>
      </div>

      <form className="form" onSubmit={handleSubmit}>
        <input name="name" placeholder="Name" value={form.name} onChange={handleChange} />
        <input name="phone" placeholder="Phone" value={form.phone} onChange={handleChange} />
        <select name="type" value={form.type} onChange={handleChange}>
          <option>Owner</option>
          <option>Tenant</option>
          <option>Manager</option>
        </select>
        <button className="primary" type="submit">Add</button>
      </form>

      {error && <p className="error">{error}</p>}

      {residents.length === 0 ? (
        <p className="muted">No residents yet.</p>
      ) : (
        <table>
          <tbody>
            {residents.map((r) => (
              <tr key={r.id}>
                <td>{r.name}</td>
                <td>{r.phone}</td>
                <td>{r.type}</td>
                <td>{r.isActive ? <span className="badge paid">Living here</span> : <span className="badge unpaid">Moved out</span>}</td>
                <td className="actions">
                  <button onClick={() => toggleActive(r)}>{r.isActive ? 'Moved out' : 'Moved back'}</button>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      )}
    </section>
  )
}

export default ResidentsPanel
