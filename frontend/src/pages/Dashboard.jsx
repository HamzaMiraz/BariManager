import { useEffect, useState } from 'react'
import { apiGet } from '../api'
import { money } from '../format'

const today = new Date()

function Dashboard() {
  // Which month to show (starts with the current month)
  const [year, setYear] = useState(today.getFullYear())
  const [month, setMonth] = useState(today.getMonth() + 1) // JS months are 0-11

  const [balance, setBalance] = useState(null)
  const [report, setReport] = useState(null)
  const [owing, setOwing] = useState([])
  const [error, setError] = useState('')

  // Runs when the page opens AND every time year or month changes
  useEffect(() => {
    // Promise.all: send the 3 requests at the same time, wait for all of them
    Promise.all([
      apiGet('/api/dashboard/balance'),
      apiGet(`/api/dashboard/monthly?year=${year}&month=${month}`),
      apiGet('/api/dashboard/flat-balances?onlyOwing=true'),
    ])
      .then(([b, r, o]) => {
        setBalance(b)
        setReport(r)
        setOwing(o)
        setError('')
      })
      .catch((err) => setError(err.message))
  }, [year, month])

  if (error) return <p className="error">Error: {error}</p>
  if (!balance || !report) return <p>Loading...</p>

  return (
    <div>
      <h1>Dashboard</h1>

      {/* ---------- The fund ---------- */}
      <div className="cards">
        <div className="card">
          <span>Opening balance</span>
          <strong>{money(balance.openingBalance)}</strong>
        </div>
        <div className="card">
          <span>Total received</span>
          <strong className="in">{money(balance.totalIn)}</strong>
        </div>
        <div className="card">
          <span>Total spent</span>
          <strong className="out">{money(balance.totalOut)}</strong>
        </div>
        <div className="card highlight">
          <span>Fund balance</span>
          <strong>{money(balance.balance)}</strong>
        </div>
      </div>

      {/* ---------- Month picker ---------- */}
      <div className="toolbar">
        <h2>Monthly report</h2>
        {/* "Controlled input": the box shows the state, and typing changes the state */}
        <select value={month} onChange={(e) => setMonth(Number(e.target.value))}>
          {Array.from({ length: 12 }, (_, i) => (
            <option key={i + 1} value={i + 1}>
              {new Date(2000, i).toLocaleString('en', { month: 'long' })}
            </option>
          ))}
        </select>
        <input type="number" value={year} onChange={(e) => setYear(Number(e.target.value))} />
      </div>

      <div className="cards">
        <div className="card">
          <span>Received this month</span>
          <strong className="in">{money(report.received)}</strong>
        </div>
        <div className="card">
          <span>Spent this month</span>
          <strong className="out">{money(report.spent)}</strong>
        </div>
      </div>

      <div className="grid">
        {/* ---------- Where the money went ---------- */}
        <section className="panel">
          <h3>Spent by category</h3>
          {report.spentByCategory.length === 0 ? (
            <p className="muted">No expenses this month.</p>
          ) : (
            <table>
              <tbody>
                {report.spentByCategory.map((c) => (
                  <tr key={c.category}>
                    <td>{c.category}</td>
                    <td className="num">{money(c.total)}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          )}
        </section>

        {/* ---------- Who hasn't paid ---------- */}
        <section className="panel">
          <h3>Unpaid this month</h3>
          {report.unpaidDues.length === 0 ? (
            <p className="muted">Everyone has paid. 🎉</p>
          ) : (
            <table>
              <thead>
                <tr><th>Flat</th><th>For</th><th className="num">Remaining</th></tr>
              </thead>
              <tbody>
                {report.unpaidDues.map((d) => (
                  <tr key={d.flatDueId}>
                    <td>{d.flatNumber}</td>
                    <td>{d.collectionTitle}</td>
                    <td className="num out">{money(d.remaining)}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          )}
        </section>

        {/* ---------- Bills ---------- */}
        <section className="panel">
          <h3>Unpaid bills this month</h3>
          {report.unpaidBills.length === 0 ? (
            <p className="muted">No unpaid bills.</p>
          ) : (
            <table>
              <tbody>
                {report.unpaidBills.map((b) => (
                  <tr key={b.id}>
                    <td>{b.type}</td>
                    <td>due {b.dueDate}</td>
                    <td className="num out">{money(b.amount)}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          )}
        </section>

        {/* ---------- Salaries ---------- */}
        <section className="panel">
          <h3>Staff salaries this month</h3>
          {report.salaries.length === 0 ? (
            <p className="muted">No active staff.</p>
          ) : (
            <table>
              <tbody>
                {report.salaries.map((s) => (
                  <tr key={s.staffId}>
                    <td>{s.name} ({s.role})</td>
                    <td className="num">{money(s.monthlySalary)}</td>
                    <td>{s.isPaid ? <span className="badge paid">Paid</span> : <span className="badge unpaid">Not paid</span>}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          )}
        </section>

        {/* ---------- Who owes money, all months ---------- */}
        <section className="panel">
          <h3>Flats with dues (all months)</h3>
          {owing.length === 0 ? (
            <p className="muted">No flat owes money.</p>
          ) : (
            <table>
              <tbody>
                {owing.map((f) => (
                  <tr key={f.flatId}>
                    <td>{f.flatNumber}</td>
                    <td className="num out">{money(f.outstanding)}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          )}
        </section>
      </div>
    </div>
  )
}

export default Dashboard
