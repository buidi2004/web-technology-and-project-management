import { createRoot } from 'react-dom/client'
import { BrowserRouter } from 'react-router-dom'
import { Demo } from './Demo'

createRoot(document.getElementById('root')!).render(<BrowserRouter><Demo /></BrowserRouter>)
