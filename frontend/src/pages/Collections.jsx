import { useEffect, useState } from 'react'
import { apiGet, apiSend } from '../api'
import { money } from '../format'
import CollectionDetail from '../components/CollectionDetail'

const now = new Date()
const emptyForm = {
  title: '',
  type: 'Monthly',
  month: now.getMonth() + 1,
  year: now.getFullYear(),
  totalAmount: '',
  dueDate: '',
}

function Collections() {
  const [collections, setCollections] = useState([])
  const [form, setForm] = useState(emptyForm)
  const [selectedId, setSelectedId] = useState(null)
  const [error, setError] = useState('')

  function loadCollections() {
    return apiGet('/api/collections').then(setCollections).catch((err) => setError(err.message))
  }

  useEffect(() => {
    loadCollections()
  }, [])

  function handleChange(e) {
    setForm({ ...form, [e.target.name]: e.target.value })
  }

  async function handleSubmit(e) {
    e.preventDefault()
    setError('')
    try {
      const created = await apiSend('POST', '/api/collections', {
        title: form.title,
        type: form.type,
        month: Number(form.month),
        year: Number(form.year),
        totalAmount: form.type === 'Special' ? Number(form.totalAmount) : null,
        dueDate: form.dueDate,
      })
      setForm(emptyForm)
      await loadCollections()
      setSelectedId(created.id) // open the new collection right away
    } catch (err) {
      setError(err.message)
    }
  }

  async function handleDelete(c) {
    if (!confirm(`Delete "${c.title}"?`)) return
    try {
      await apiSend('DELETE', `/api/collections/${c.id}`)
      if (selectedId === c.id) setSelectedId(null)
      await loadCollections()
    } catch (err) {
      setError(err.message)
    }
  }

  return (
    <div>
      <h1>Collections</h1>

      <form className="panel form" onSubmit={handleSubmit}>
        <h3>New collection</h3>
        <input name="title" placeholder="Title (e.g. January service charge)" value={form.title} onChange={handleChange} />
        <select name="type" value={form.type} onChange={handleChange}>
          <option value="Monthly">Monthly charge</option>
          <option value="Special">Special (split equally)</option>
        </select>
        {/* Only a Special collection needs a total amount */}
        {form.type === 'Special' && (
          <input name="totalAmount" type="number" placeholder="Total amount" value={form.totalAmount} onChange={handleChange} />
        )}
        <input name="month" type="number" min="1" max="12" value={form.month} onChange={handleChange} />
        <input name="year" type="number" value={form.year} onChange={handleChange} />
        <label>
          Due date <input name="dueDate" type="date" value={form.dueDate} onChange={handleChange} />
        </label>
        <button className="primary" type="submit">Create</button>
      </form>

      {error && <p className="error">{error}</p>}

      <section className="panel">
        <table>
          <thead>
            <tr><th>Title</th><th>Type</th><th>Month</th><th className="num">Total due</th><th className="num">Collected</th><th></th></tr>
          </thead>
          <tbody>
            {collections.map((c) => (
              <tr key={c.id} className={selectedId === c.id ? 'selected' : ''}>
                <td>{c.title}</td>
                <td>{c.type}</td>
                <td>{c.month}/{c.year}</td>
                <td className="num">{money(c.totalDue)}</td>
                <td className="num in">{money(c.totalPaid)}</td>
                <td className="actions">
                  <button onClick={() => setSelectedId(c.id)}>Open</button>
                  {c.totalPaid === 0 && <button onClick={() => handleDelete(c)}>Delete</button>}
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </section>

      {selectedId && (
        <CollectionDetail
          key={selectedId}
          id={selectedId}
          onChanged={loadCollections} // after a payment, the list's "Collected" must update too
          onClose={() => setSelectedId(null)}
        />
      )}
    </div>
  )
}

export default Collections
