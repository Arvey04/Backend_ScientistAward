import React from 'react';
import { motion } from 'framer-motion';
import './Jury.css';

// Import images from assets
import ashutoshImg from '../../assets/Ashutosh-Pastor-with-round-bg.png';
import meenaImg from '../../assets/meena-ganesh--with-round-bg.png';
import karthikeyanImg from '../../assets/Dr-Karthikeyan-Ponnalagu--with-round-bg.png';
import shubraImg from '../../assets/director_new1--with-round-bg.png';

const Jury = () => {
  const validator = {
    name: "Ashutosh Pastor",
    role: "Sr. Manager, incubated startups - Foundation for Innovation and Technology Transfer, IIT Delhi",
    image: ashutoshImg
  };

  const juryMembers = [
    {
      name: "Meena Ganesh",
      role: "Co-founder & Chairperson, Portea Medical; Trustee, Ashoka Foundation",
      image: meenaImg
    },
    {
      name: "Dr Karthikeyan Ponnalagu",
      role: "Engineering Director & MD, AI Platform, Sanofi India Pvt Ltd",
      image: karthikeyanImg
    },
    {
      name: "Shubhra A. Saraf",
      role: "Director, National Institute of Pharmaceutical Education and Research (NIPER), Raebareli",
      image: shubraImg
    }
  ];

  return (
    <section className="jury-section" id="jury">
      <div className="container">
        <h2 className="section-title">Meet the Jury</h2>

        <div className="validator-section">
          <h3 className="jury-subtitle">Validator</h3>
          <motion.div
            className="jury-card validator-card"
            initial={{ opacity: 0, y: 30 }}
            whileInView={{ opacity: 1, y: 0 }}
            viewport={{ once: true }}
          >
            <div className="jury-image">
              <img src={validator.image} alt={validator.name} />
            </div>
            <div className="jury-info">
              <h4>{validator.name}</h4>
              <p>{validator.role}</p>
            </div>
          </motion.div>
        </div>

        <div className="jury-members-section">
          <h3 className="jury-subtitle">Jury Members</h3>
          <div className="jury-grid">
            {juryMembers.map((member, index) => (
              <motion.div
                key={index}
                className="jury-card"
                initial={{ opacity: 0, y: 30 }}
                whileInView={{ opacity: 1, y: 0 }}
                viewport={{ once: true }}
                transition={{ delay: index * 0.2 }}
              >
                <div className="jury-image">
                  <img src={member.image} alt={member.name} />
                </div>
                <div className="jury-info">
                  <h4>{member.name}</h4>
                  <p>{member.role}</p>
                </div>
              </motion.div>
            ))}
          </div>
        </div>
      </div>
    </section>
  );
};

export default Jury;
