import React from 'react';
import { Link } from 'react-router-dom';
import { motion } from 'framer-motion';
import { ArrowRight } from 'lucide-react';
import Countdown from './Countdown';
import './Hero.css';

const Hero = () => {
  return (
    <section className="hero">
      <div className="hero-bg-accent"></div>
      <div className="container hero-container">
        <motion.div 
          className="hero-content"
          initial={{ opacity: 0, y: 30 }}
          animate={{ opacity: 1, y: 0 }}
          transition={{ duration: 0.8 }}
        >
          <h1 className="hero-title">
            Excellence in<br />Healthcare
            <span className="hero-title-bold">Innovation Awards</span>
          </h1>
          
          <motion.div 
            initial={{ opacity: 0 }}
            animate={{ opacity: 1 }}
            transition={{ delay: 0.5, duration: 0.8 }}
          >
            <Link to="/register" className="btn-primary hero-btn">
              APPLY NOW <ArrowRight size={20} />
            </Link>
            <p className="hero-deadline">
              <span className="deadline-line"></span>
              Submit the entry before 15th July
              <span className="deadline-line"></span>
            </p>
          </motion.div>
        </motion.div>

        <motion.div 
          className="countdown-wrapper"
          initial={{ opacity: 0, scale: 0.9 }}
          animate={{ opacity: 1, scale: 1 }}
          transition={{ delay: 0.8, duration: 0.8 }}
        >
          <Countdown />
        </motion.div>
      </div>
    </section>
  );
};

export default Hero;
