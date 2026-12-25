import { useEffect, useState } from 'react'
import { apiGet, apiSend } from '../api'
import { money } from '../format'

const today = () => new Date().toISOString().slice(0, 10) // "2026-12-25"

// Utility bills: add a bill when it arrives, press "Pay" when it is paid
function Bills() {
  const now = new Date()
  const [year, setYear] = useState(now.getFullYear())
  const [month, setMonth] = useState(now.getMonth() + 1)
  const [bills, setBills] = useState([])
  const [form, setForm] = useState({ type: 'Electricity', amount: '', dueDate: today() })
  const [error, setError] = useState('')

  function loadBills() {
    return apiGet(`/api/utility-bills?year=${year}&month=${month}`)
      .then(setBills)
      .catch((err) => setError(err.message))
  }

  useEffect(() => {
    loadBills()
    // eslint-disable-next-line react-hooks/exhaustive-deps -- reload only when year/month change
  }, [year, month])

  function handleChange(e) {
    setForm({ ...form, [e.target.name]: e.target.value })
  }

  async function handleSubmit(e) {
    e.preventDefault()
    setError('')
    try {
      await apiSend('POST', '/api/utility-bills', {
        type: form.type,
        month,
        year,
        amount: Number(form.amount),
        dueDate: form.dueDate,
      })
      setForm({ ...form, amount: '' })
      await loadBills()
    } catch (err) {
      setError(err.message) // e.g. "Electricity bill for 12/2026 already exists."
    }
  }

  // The server creates the matching Expense for us
  async function payBill(bill) {
    setError('')
    try {
      await apiSend('POST', `/api/utility-bills/${bill.id}/pay`, { paidDate: today() })
      await loadBills()
    } catch (err) {
      setError(err.message)
    }
  }

  async function deleteBill(bill) {
    if (!confirm(`Delete the ${bill.type} bill?`)) return
    try {
      await apiSend('DELETE', `/api/utility-bills/${bill.id}`)
      await loadBills()
    } catch (err) {
      setError(err.message)
    }
  }

  return (
    <div>
      <div className="toolbar">
        <h1>Utility bills</h1>
        <input type="number" value={year} onChange={(e) => setYear(Number(e.target.value))} />
        <input type="number" min="1" max="12" value={month} onChange={(e) => setMonth(Number(e.target.value))} />
      </div>

      <form className="panel form" onSubmit={handleSubmit}>
        <h3>Add a bill for {month}/{year}</h3>
        <select name="type" value={form.type} onChange={handleChange}>
          <option>Electricity</option>
          <option>Water</option>
          <option>Gas</option>
        </select>
        <input name="amount" type="number" placeholder="Amount" value={form.amount} onChange={handleChange} />
        <label>Due <input name="dueDate" type="date" value={form.dueDate} onChange={handleChange} /></label>
        <button className="primary" type="submit">Add</button>
      </form>

      {error && <p className="error">{error}</p>}

      <section className="panel">
        <table>
          <thead>
            <tr><th>Type</th><th>Due date</th><th className="num">Amount</th><th>Status</th><th></th></tr>
          </thead>
          <tbody>
            {bills.map((b) => (
              <tr key={b.id}>
                <td>{b.type}</td>
                <td>{b.dueDate}</td>
                <td className="num">{money(b.amount)}</td>
                <td>
                  {b.isPaid
                    ? <span className="badge paid">Paid {b.paidDate}</span>
                    : <span className="badge unpaid">Unpaid</span>}
                </td>
                <td className="actions">
                  {!b.isPaid && <button className="primary" onClick={() => payBill(b)}>Pay</button>}
                  {!b.isPaid && <button onClick={() => deleteBill(b)}>Delete</button>}
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </section>
    </div>
  )
}

export default Bills
