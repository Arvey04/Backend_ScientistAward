import React, { useState } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import Navbar from '../../components/Navbar/Navbar';
import Footer from '../../components/Footer/Footer';
import { api } from '../../services/api';
import './Register.css';
import trophyImg from '../../assets/thropy.jpg';

const Register = () => {
  const navigate = useNavigate();
  const [formData, setFormData] = useState({
    firstName: '',
    lastName: '',
    mobileNumber: '',
    emailId: '',
    createPassword: '',
    confirmPassword: '',
  });
  const [isSubmitting, setIsSubmitting] = useState(false);
  const [message, setMessage] = useState('');
  const [error, setError] = useState('');

  const handleChange = (e) => {
    const { name, value } = e.target;
    setFormData(prevState => ({
      ...prevState,
      [name]: value
    }));
  };

  const handleSubmit = async (e) => {
    e.preventDefault();
    setError('');
    setMessage('');
    setIsSubmitting(true);

    try {
      await api.register(formData);
      setMessage('Registration successful. Redirecting to login...');
      setTimeout(() => navigate('/login', { replace: true }), 800);
    } catch (err) {
      setError(err.message || 'Registration failed. Please try again.');
    } finally {
      setIsSubmitting(false);
    }
  };

  return (
    <div className="register-page">
      <Navbar />
      <div className="register-container">
        <div className="register-content-wrapper">
          <div className="register-card">
            <div className="register-image-section">
              <img src={trophyImg} alt="OPPI Excellence in Innovation Award" className="register-trophy" />
            </div>
            
            <div className="register-form-section">
              <div className="register-header">
                <h2>Register</h2>
                <p>Already Registered? <Link to="/login" className="login-link">Log In</Link></p>
              </div>

              <form onSubmit={handleSubmit} className="register-form">
                {message && <p className="form-success">{message}</p>}
                {error && <p className="form-error">{error}</p>}
                <div className="form-row">
                  <div className="form-group">
                    <label>First Name <span className="required">*</span></label>
                    <input 
                      type="text" 
                      name="firstName" 
                      placeholder="e.g. Clara"
                      value={formData.firstName}
                      onChange={handleChange}
                      required 
                    />
                  </div>
                  <div className="form-group">
                    <label>Last Name <span className="required">*</span></label>
                    <input 
                      type="text" 
                      name="lastName" 
                      placeholder="e.g. Rodricks"
                      value={formData.lastName}
                      onChange={handleChange}
                      required 
                    />
                  </div>
                </div>

                <div className="form-row">
                  <div className="form-group">
                    <label>Mobile Number <span className="required">*</span></label>
                    <div className="mobile-input-group">
                      <div className="country-code">
                        <span className="flag-icon">🇮🇳</span>
                        <select className="code-select">
                          <option value="+91">+91</option>
                        </select>
                      </div>
                      <input 
                        type="tel" 
                        name="mobileNumber" 
                        placeholder="00000 00000"
                        value={formData.mobileNumber}
                        onChange={handleChange}
                        required 
                      />
                    </div>
                  </div>
                  <div className="form-group">
                    <label>Email Id <span className="required">*</span></label>
                    <input 
                      type="email" 
                      name="emailId" 
                      placeholder="name@example.com"
                      value={formData.emailId}
                      onChange={handleChange}
                      required 
                    />
                  </div>
                </div>

                <div className="form-group">
                  <label>Create Password <span className="required">*</span></label>
                  <input 
                    type="password" 
                    name="createPassword" 
                    value={formData.createPassword}
                    onChange={handleChange}
                    required 
                  />
                </div>

                <div className="form-group">
                  <label>Confirm Password <span className="required">*</span></label>
                  <input 
                    type="password" 
                    name="confirmPassword" 
                    value={formData.confirmPassword}
                    onChange={handleChange}
                    required 
                  />
                </div>

                <div className="form-footer">
                  <div className="recaptcha-placeholder">
                    {/* Placeholder for actual Google reCAPTCHA component */}
                    <div className="recaptcha-mock">
                      <input type="checkbox" id="robot" required />
                      <label htmlFor="robot">I'm not a robot</label>
                      <img src="https://www.gstatic.com/recaptcha/api2/logo_48.png" alt="reCAPTCHA logo" width="32" />
                    </div>
                  </div>
                  <button type="submit" className="btn-register" disabled={isSubmitting}>
                    {isSubmitting ? 'REGISTERING...' : 'REGISTER'}
                  </button>
                </div>
              </form>
            </div>
          </div>
        </div>
      </div>
      <Footer />
    </div>
  );
};

export default Register;
