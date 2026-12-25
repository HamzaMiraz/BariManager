import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import { BrowserRouter } from 'react-router'
import './index.css'
import App from './App.jsx'

createRoot(document.getElementById('root')).render(
  <StrictMode>
    {/* BrowserRouter: lets the app read the URL and switch pages */}
    <BrowserRouter>
      <App />
    </BrowserRouter>
  </StrictMode>,
)
