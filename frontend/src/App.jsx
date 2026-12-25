import { NavLink, Route, Routes } from 'react-router'
import Dashboard from './pages/Dashboard'
import Flats from './pages/Flats'
import Collections from './pages/Collections'
import Payments from './pages/Payments'
import Expenses from './pages/Expenses'
import Bills from './pages/Bills'
import Staff from './pages/Staff'

// The menu: one line per page. To add a page, add it here AND in <Routes> below.
const menu = [
  { to: '/', label: 'Dashboard' },
  { to: '/flats', label: 'Flats' },
  { to: '/collections', label: 'Collections' },
  { to: '/payments', label: 'Payments' },
  { to: '/expenses', label: 'Expenses' },
  { to: '/bills', label: 'Utility Bills' },
  { to: '/staff', label: 'Staff' },
]

function App() {
  return (
    <div className="layout">
      <nav className="sidebar">
        <h2>BariManager</h2>
        {menu.map((item) => (
          // NavLink = a link that changes the page without reloading the browser
          <NavLink key={item.to} to={item.to} end>
            {item.label}
          </NavLink>
        ))}
      </nav>

      <main className="content">
        {/* Routes: show the page that matches the URL */}
        <Routes>
          <Route path="/" element={<Dashboard />} />
          <Route path="/flats" element={<Flats />} />
          <Route path="/collections" element={<Collections />} />
          <Route path="/payments" element={<Payments />} />
          <Route path="/expenses" element={<Expenses />} />
          <Route path="/bills" element={<Bills />} />
          <Route path="/staff" element={<Staff />} />
        </Routes>
      </main>
    </div>
  )
}

export default App
