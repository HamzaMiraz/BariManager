import { useEffect, useState } from 'react'
import { apiGet, apiSend } from '../api'
import { money } from '../format'

const emptyForm = { name: '', role: '', phone: '', monthlySalary: '' }

// Same pattern as Flats.jsx: add / edit / activate-deactivate
function Staff() {
  const [staff, setStaff] = useState([])
  const [form, setForm] = useState(emptyForm)
  const [editingId, setEditingId] = useState(null)
  const [error, setError] = useState('')

  function loadStaff() {
    return apiGet('/api/staff').then(setStaff).catch((err) => setError(err.message))
  }

  useEffect(() => {
    loadStaff()
  }, [])

  function handleChange(e) {
    setForm({ ...form, [e.target.name]: e.target.value })
  }

  async function handleSubmit(e) {
    e.preventDefault()
    setError('')
    const body = { ...form, monthlySalary: Number(form.monthlySalary) }
    try {
      if (editingId === null) {
        await apiSend('POST', '/api/staff', body)
      } else {
        const person = staff.find((s) => s.id === editingId)
        await apiSend('PUT', `/api/staff/${editingId}`, { ...body, isActive: person.isActive })
      }
      setForm(emptyForm)
      setEditingId(null)
      await loadStaff()
    } catch (err) {
      setError(err.message)
    }
  }

  function startEdit(s) {
    setEditingId(s.id)
    setForm({ name: s.name, role: s.role, phone: s.phone, monthlySalary: s.monthlySalary })
  }

  async function toggleActive(s) {
    try {
      await apiSend('PUT', `/api/staff/${s.id}`, { ...s, isActive: !s.isActive })
      await loadStaff()
    } catch (err) {
      setError(err.message)
    }
  }

  return (
    <div>
      <h1>Staff</h1>

      <form className="panel form" onSubmit={handleSubmit}>
        <h3>{editingId === null ? 'Add staff' : 'Edit staff'}</h3>
        <input name="name" placeholder="Name" value={form.name} onChange={handleChange} />
        <input name="role" placeholder="Role (e.g. Darwan)" value={form.role} onChange={handleChange} />
        <input name="phone" placeholder="Phone" value={form.phone} onChange={handleChange} />
        <input name="monthlySalary" type="number" placeholder="Monthly salary" value={form.monthlySalary} onChange={handleChange} />
        <button className="primary" type="submit">{editingId === null ? 'Add' : 'Save'}</button>
        {editingId !== null && (
          <button type="button" onClick={() => { setEditingId(null); setForm(emptyForm) }}>Cancel</button>
        )}
      </form>

      {error && <p className="error">{error}</p>}

      <section className="panel">
        <table>
          <thead>
            <tr><th>Name</th><th>Role</th><th>Phone</th><th className="num">Salary</th><th>Status</th><th></th></tr>
          </thead>
          <tbody>
            {staff.map((s) => (
              <tr key={s.id}>
                <td>{s.name}</td>
                <td>{s.role}</td>
                <td>{s.phone}</td>
                <td className="num">{money(s.monthlySalary)}</td>
                <td>{s.isActive ? <span className="badge paid">Active</span> : <span className="badge unpaid">Left</span>}</td>
                <td className="actions">
                  <button onClick={() => startEdit(s)}>Edit</button>
                  <button onClick={() => toggleActive(s)}>{s.isActive ? 'Mark left' : 'Activate'}</button>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </section>
    </div>
  )
}

export default Staff
