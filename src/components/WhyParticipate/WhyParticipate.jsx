import React from 'react';
import { motion } from 'framer-motion';
import { Award, Gift, Globe } from 'lucide-react';
import './WhyParticipate.css';

const WhyParticipate = () => {
  const reasons = [
    {
      icon: <Globe size={40} />,
      title: "Relationship brand, exposure to OPPI member companies",
    },
    {
      icon: <Gift size={40} />,
      title: "A grant to aid of ₹ 1,00,000/-",
    },
    {
      icon: <Award size={40} />,
      title: "Citation on media releases, OPPI website & social media handles",
    },
  ];

  return (
    <section className="why-section" id="categories">
      <div className="container">
        <h2 className="section-title">Why Participate in Innovation Awards?</h2>
        
        <div className="reasons-grid">
          {reasons.map((reason, index) => (
            <motion.div 
              key={index}
              className="reason-card"
              initial={{ opacity: 0, scale: 0.9 }}
              whileInView={{ opacity: 1, scale: 1 }}
              viewport={{ once: true }}
              transition={{ delay: index * 0.2 }}
            >
              <div className="reason-icon">{reason.icon}</div>
              <p className="reason-title">{reason.title}</p>
            </motion.div>
          ))}
        </div>
      </div>
    </section>
  );
};

export default WhyParticipate;
