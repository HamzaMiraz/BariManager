import { useEffect, useState } from 'react'
import { apiGet, apiSend } from '../api'
import { money } from '../format'

const today = () => new Date().toISOString().slice(0, 10)

// Utility is not here: utility expenses are made by "Pay" on the Bills page
const categories = ['Salary', 'Repair', 'Cleaning', 'Other']

// Where the manager spent the money
function Expenses() {
  const now = new Date()
  const [year, setYear] = useState(now.getFullYear())
  const [month, setMonth] = useState(now.getMonth() + 1)
  const [expenses, setExpenses] = useState([])
  const [staff, setStaff] = useState([])
  const [form, setForm] = useState({ category: 'Repair', description: '', amount: '', date: today(), staffId: '' })
  const [error, setError] = useState('')

  function loadExpenses() {
    return apiGet(`/api/expenses?year=${year}&month=${month}`)
      .then(setExpenses)
      .catch((err) => setError(err.message))
  }

  useEffect(() => {
    apiGet('/api/staff').then(setStaff).catch((err) => setError(err.message))
  }, [])

  useEffect(() => {
    loadExpenses()
    // eslint-disable-next-line react-hooks/exhaustive-deps -- reload only when year/month change
  }, [year, month])

  function handleChange(e) {
    setForm({ ...form, [e.target.name]: e.target.value })
  }

  // Picking a staff member fills in the salary and description for you
  function handleStaffChange(e) {
    const person = staff.find((s) => s.id === Number(e.target.value))
    setForm({
      ...form,
      staffId: e.target.value,
      amount: person ? person.monthlySalary : '',
      description: person ? `${person.role} salary - ${person.name}` : '',
    })
  }

  async function handleSubmit(e) {
    e.preventDefault()
    setError('')
    try {
      await apiSend('POST', '/api/expenses', {
        category: form.category,
        description: form.description,
        amount: Number(form.amount),
        date: form.date,
        month,
        year,
        staffId: form.category === 'Salary' ? Number(form.staffId) : null,
      })
      setForm({ ...form, description: '', amount: '', staffId: '' })
      await loadExpenses()
    } catch (err) {
      setError(err.message) // e.g. "Salary already paid for this month."
    }
  }

  const total = expenses.reduce((sum, x) => sum + x.amount, 0)

  return (
    <div>
      <div className="toolbar">
        <h1>Expenses</h1>
        <input type="number" value={year} onChange={(e) => setYear(Number(e.target.value))} />
        <input type="number" min="1" max="12" value={month} onChange={(e) => setMonth(Number(e.target.value))} />
      </div>

      <form className="panel form" onSubmit={handleSubmit}>
        <h3>Add an expense for {month}/{year}</h3>
        <select name="category" value={form.category} onChange={handleChange}>
          {categories.map((c) => <option key={c}>{c}</option>)}
        </select>

        {form.category === 'Salary' && (
          <select value={form.staffId} onChange={handleStaffChange}>
            <option value="">Choose staff…</option>
            {staff.filter((s) => s.isActive).map((s) => (
              <option key={s.id} value={s.id}>{s.name} ({s.role})</option>
            ))}
          </select>
        )}

        <input name="description" placeholder="Description" value={form.description} onChange={handleChange} />
        <input name="amount" type="number" placeholder="Amount" value={form.amount} onChange={handleChange} />
        <input name="date" type="date" value={form.date} onChange={handleChange} />
        <button className="primary" type="submit">Add</button>
      </form>

      {error && <p className="error">{error}</p>}

      <section className="panel">
        <p>Total spent: <strong className="out">{money(total)}</strong></p>
        <table>
          <thead>
            <tr><th>Date</th><th>Category</th><th>Description</th><th className="num">Amount</th></tr>
          </thead>
          <tbody>
            {expenses.map((x) => (
              <tr key={x.id}>
                <td>{x.date}</td>
                <td>{x.category}</td>
                <td>{x.description}</td>
                <td className="num out">{money(x.amount)}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </section>
    </div>
  )
}

export default Expenses
