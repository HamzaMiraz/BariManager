import { useEffect, useState } from 'react'
import { apiGet, apiSend } from '../api'
import { money } from '../format'
import ResidentsPanel from '../components/ResidentsPanel'

const emptyForm = { flatNumber: '', floor: '', monthlyServiceCharge: '' }

function Flats() {
  const [flats, setFlats] = useState([])
  const [form, setForm] = useState(emptyForm) // what is typed in the form
  const [editingId, setEditingId] = useState(null) // null = adding a new flat
  const [selected, setSelected] = useState(null) // flat whose residents are shown
  const [error, setError] = useState('')

  // Load the list (used when the page opens, and after every save)
  function loadFlats() {
    return apiGet('/api/flats').then(setFlats).catch((err) => setError(err.message))
  }

  useEffect(() => {
    loadFlats()
  }, [])

  // One function for every input: copy the form, change one field
  function handleChange(e) {
    setForm({ ...form, [e.target.name]: e.target.value })
  }

  async function handleSubmit(e) {
    e.preventDefault() // stop the browser from reloading the page
    setError('')

    const body = {
      flatNumber: form.flatNumber,
      floor: Number(form.floor),
      monthlyServiceCharge: Number(form.monthlyServiceCharge),
    }

    try {
      if (editingId === null) {
        await apiSend('POST', '/api/flats', body)
      } else {
        const flat = flats.find((f) => f.id === editingId)
        await apiSend('PUT', `/api/flats/${editingId}`, { ...body, isActive: flat.isActive })
      }
      setForm(emptyForm)
      setEditingId(null)
      await loadFlats()
    } catch (err) {
      setError(err.message) // e.g. "Flat 3B already exists."
    }
  }

  // Fill the form with a flat's values, to edit it
  function startEdit(flat) {
    setEditingId(flat.id)
    setForm({
      flatNumber: flat.flatNumber,
      floor: flat.floor,
      monthlyServiceCharge: flat.monthlyServiceCharge,
    })
  }

  function cancelEdit() {
    setEditingId(null)
    setForm(emptyForm)
  }

  // Active ↔ inactive (we never delete a flat)
  async function toggleActive(flat) {
    try {
      await apiSend('PUT', `/api/flats/${flat.id}`, { ...flat, isActive: !flat.isActive })
      await loadFlats()
    } catch (err) {
      setError(err.message)
    }
  }

  return (
    <div>
      <h1>Flats</h1>

      {/* ---------- Add / edit form ---------- */}
      <form className="panel form" onSubmit={handleSubmit}>
        <h3>{editingId === null ? 'Add a flat' : 'Edit flat'}</h3>
        <input name="flatNumber" placeholder="Flat number (e.g. 3B)" value={form.flatNumber} onChange={handleChange} />
        <input name="floor" type="number" placeholder="Floor" value={form.floor} onChange={handleChange} />
        <input name="monthlyServiceCharge" type="number" placeholder="Monthly charge" value={form.monthlyServiceCharge} onChange={handleChange} />
        <button className="primary" type="submit">{editingId === null ? 'Add' : 'Save'}</button>
        {editingId !== null && <button type="button" onClick={cancelEdit}>Cancel</button>}
      </form>

      {error && <p className="error">{error}</p>}

      {/* ---------- The list ---------- */}
      <section className="panel">
        <table>
          <thead>
            <tr><th>Flat</th><th>Floor</th><th className="num">Monthly charge</th><th>Status</th><th></th></tr>
          </thead>
          <tbody>
            {flats.map((f) => (
              <tr key={f.id} className={selected?.id === f.id ? 'selected' : ''}>
                <td>{f.flatNumber}</td>
                <td>{f.floor}</td>
                <td className="num">{money(f.monthlyServiceCharge)}</td>
                <td>{f.isActive ? <span className="badge paid">Active</span> : <span className="badge unpaid">Inactive</span>}</td>
                <td className="actions">
                  <button onClick={() => setSelected(f)}>Residents</button>
                  <button onClick={() => startEdit(f)}>Edit</button>
                  <button onClick={() => toggleActive(f)}>{f.isActive ? 'Deactivate' : 'Activate'}</button>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </section>

      {/* ---------- Residents of the selected flat ---------- */}
      {/* key={selected.id}: a new flat = a fresh panel (its old state is thrown away) */}
      {selected && <ResidentsPanel key={selected.id} flat={selected} onClose={() => setSelected(null)} />}
    </div>
  )
}

export default Flats
