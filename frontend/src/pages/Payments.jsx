import { useEffect, useState } from 'react'
import { apiGet } from '../api'
import { money } from '../format'

// Payment history: everyone can see every taka that came in
function Payments() {
  const [flats, setFlats] = useState([])
  const [flatId, setFlatId] = useState('') // '' = all flats
  const [payments, setPayments] = useState([])
  const [error, setError] = useState('')

  useEffect(() => {
    apiGet('/api/flats').then(setFlats).catch((err) => setError(err.message))
  }, [])

  // Reload when the chosen flat changes
  useEffect(() => {
    const url = flatId ? `/api/payments?flatId=${flatId}` : '/api/payments'
    apiGet(url).then(setPayments).catch((err) => setError(err.message))
  }, [flatId])

  const total = payments.reduce((sum, p) => sum + p.amount, 0)

  return (
    <div>
      <div className="toolbar">
        <h1>Payments</h1>
        <select value={flatId} onChange={(e) => setFlatId(e.target.value)}>
          <option value="">All flats</option>
          {flats.map((f) => (
            <option key={f.id} value={f.id}>{f.flatNumber}</option>
          ))}
        </select>
      </div>

      {error && <p className="error">{error}</p>}

      <section className="panel">
        <p>Total: <strong className="in">{money(total)}</strong></p>
        <table>
          <thead>
            <tr><th>Date</th><th>Flat</th><th>For</th><th>Method</th><th>Note</th><th className="num">Amount</th></tr>
          </thead>
          <tbody>
            {payments.map((p) => (
              <tr key={p.id}>
                <td>{p.paidDate}</td>
                <td>{p.flatNumber}</td>
                <td>{p.collectionTitle}</td>
                <td>{p.method}</td>
                <td>{p.note}</td>
                <td className="num in">{money(p.amount)}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </section>
    </div>
  )
}

export default Payments
