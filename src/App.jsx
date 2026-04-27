import React from 'react'
import { Navigate, Routes, Route } from 'react-router-dom'
import Home from './pages/Home/Home'
import Register from './pages/Register/Register'
import Login from './pages/Login/Login'
import ForgotPassword from './pages/ForgotPassword/ForgotPassword'
import ApplicationForm from './pages/ApplicationForm/ApplicationForm'
import { getSession } from './services/api'
import './App.css'

function ProtectedRoute({ children }) {
  return getSession()?.token ? children : <Navigate to="/login" replace />
}

function App() {
  return (
    <Routes>
      <Route path="/" element={<Navigate to="/application" replace />} />
      <Route path="/register" element={<Register />} />
      <Route path="/login" element={<Login />} />
      <Route path="/forgot-password" element={<ForgotPassword />} />
      <Route path="/application" element={<ProtectedRoute><ApplicationForm /></ProtectedRoute>} />
      <Route path="/home" element={<Home />} />
    </Routes>
  )
}

export default App
