import { useEffect, useState } from 'react'
import { apiGet, apiSend } from '../api'
import { money } from '../format'

const today = new Date().toISOString().slice(0, 10) // "2027-01-05"
const badgeClass = { Paid: 'paid', Partial: 'partial', Unpaid: 'unpaid' }

// One collection: every flat's due, and a form to record a payment
function CollectionDetail({ id, onChanged, onClose }) {
  const [detail, setDetail] = useState(null)
  const [paying, setPaying] = useState(null) // the due being paid right now
  const [payment, setPayment] = useState({ amount: '', paidDate: today, method: 'Cash', note: '' })
  const [error, setError] = useState('')

  function loadDetail() {
    return apiGet(`/api/collections/${id}`).then(setDetail).catch((err) => setError(err.message))
  }

  useEffect(() => {
    loadDetail()
    // runs once: the parent gives a new key when another collection is opened
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [])

  function startPay(due) {
    setPaying(due)
    setPayment({ amount: due.remaining, paidDate: today, method: 'Cash', note: '' }) // default: pay it all
  }

  async function handlePay(e) {
    e.preventDefault()
    setError('')
    try {
      await apiSend('POST', '/api/payments', {
        flatDueId: paying.id,
        amount: Number(payment.amount),
        paidDate: payment.paidDate,
        method: payment.method,
        note: payment.note || null,
      })
      setPaying(null)
      await loadDetail() // this box: the status changes
      onChanged()        // the parent's list: "Collected" changes
    } catch (err) {
      setError(err.message) // e.g. "Only 1500 is left to pay on this due."
    }
  }

  if (!detail) return <section className="panel">Loading...</section>

  return (
    <section className="panel">
      <div className="toolbar">
        <h3>{detail.title} — due {detail.dueDate}</h3>
        <button onClick={onClose}>Close</button>
      </div>

      {error && <p className="error">{error}</p>}

      <table>
        <thead>
          <tr><th>Flat</th><th className="num">Due</th><th className="num">Paid</th><th className="num">Remaining</th><th>Status</th><th></th></tr>
        </thead>
        <tbody>
          {detail.dues.map((d) => (
            <tr key={d.id}>
              <td>{d.flatNumber}</td>
              <td className="num">{money(d.amount)}</td>
              <td className="num in">{money(d.paid)}</td>
              <td className="num out">{money(d.remaining)}</td>
              <td><span className={`badge ${badgeClass[d.status]}`}>{d.status}</span></td>
              <td className="actions">
                {d.status !== 'Paid' && <button onClick={() => startPay(d)}>Pay</button>}
              </td>
            </tr>
          ))}
        </tbody>
      </table>

      {paying && (
        <form className="form pay-form" onSubmit={handlePay}>
          <h3>Payment for flat {paying.flatNumber} (remaining {money(paying.remaining)})</h3>
          <input type="number" value={payment.amount} onChange={(e) => setPayment({ ...payment, amount: e.target.value })} />
          <input type="date" value={payment.paidDate} onChange={(e) => setPayment({ ...payment, paidDate: e.target.value })} />
          <select value={payment.method} onChange={(e) => setPayment({ ...payment, method: e.target.value })}>
            <option>Cash</option>
            <option>Bkash</option>
            <option>Bank</option>
          </select>
          <input placeholder="Note (e.g. TrxID)" value={payment.note} onChange={(e) => setPayment({ ...payment, note: e.target.value })} />
          <button className="primary" type="submit">Save payment</button>
          <button type="button" onClick={() => setPaying(null)}>Cancel</button>
        </form>
      )}
    </section>
  )
}

export default CollectionDetail
