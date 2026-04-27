import React, { useState } from 'react';
import { Link } from 'react-router-dom';
import Navbar from '../../components/Navbar/Navbar';
import Footer from '../../components/Footer/Footer';
import './ForgotPassword.css';
import trophyImg from '../../assets/thropy.jpg';

const ForgotPassword = () => {
  const [email, setEmail] = useState('');
  const [isSubmitted, setIsSubmitted] = useState(false);

  const handleSubmit = (e) => {
    e.preventDefault();
    console.log('Password reset request for:', email);
    setIsSubmitted(true);
    // Add real password reset logic here
  };

  return (
    <div className="forgot-password-page">
      <Navbar />
      <div className="forgot-password-container">
        <div className="forgot-password-content-wrapper">
          <div className="forgot-password-card">
            <div className="forgot-password-image-section">
              <img src={trophyImg} alt="OPPI Excellence in Innovation Award" className="forgot-password-trophy" />
            </div>
            
            <div className="forgot-password-form-section">
              {!isSubmitted ? (
                <>
                  <div className="forgot-password-header">
                    <h2>Forgot Password?</h2>
                    <p>Enter your email address and we'll send you a link to reset your password.</p>
                  </div>

                  <form onSubmit={handleSubmit} className="forgot-password-form">
                    <div className="form-group">
                      <label>Email Id <span className="required">*</span></label>
                      <input 
                        type="email" 
                        name="email" 
                        placeholder="name@example.com"
                        value={email}
                        onChange={(e) => setEmail(e.target.value)}
                        required 
                      />
                    </div>

                    <div className="form-footer">
                      <button type="submit" className="btn-reset">SEND RESET LINK</button>
                    </div>

                    <div className="back-to-login">
                      <Link to="/login" className="login-link">Back to Login</Link>
                    </div>
                  </form>
                </>
              ) : (
                <div className="success-message">
                  <div className="success-icon">✓</div>
                  <h2>Check Your Email</h2>
                  <p>We've sent a password reset link to <strong>{email}</strong>. Please check your inbox.</p>
                  <Link to="/login" className="btn-login-back">BACK TO LOGIN</Link>
                </div>
              )}
            </div>
          </div>
        </div>
      </div>
      <Footer />
    </div>
  );
};

export default ForgotPassword;
