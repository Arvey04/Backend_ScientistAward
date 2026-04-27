import React from 'react';
import { motion } from 'framer-motion';
import { ChevronRight } from 'lucide-react';
import './Rules.css';

const Rules = () => {
  const rules = [
    "The entity should be registered under the Ministry of Corporate Affairs.",
    "Participation in the Excellence in Innovation Award is voluntary.",
    "By participating in the Excellence in Innovation Award, the startups, nominator, ecosystem enablers agree to the OPPI's and its partners use of its name, URL, photos and videos for promotional purposes on its website and other promotional material.",
    "Any false information provided within the context of the Excellence in Innovation Award by any entity concerning identity, mailing address, telephone number, email address, ownership of right, or non-compliance with these rules or any terms and conditions or the like may result in the immediate elimination of the entity from the Awards process.",
    "OPPI reserves the right at its sole discretion to cancel, terminate, modify, or suspend the Excellence in Innovation Award or not award any entity in any sector or sub-sector.",
    "OPPI reserves the right to disqualify any candidate/entity that tampers with the submission process, commits fraud or is in violation of criminal and/or civil laws.",
    "The decisions of the Jury and the implementation committee shall be final and binding.",
  ];

  return (
    <section className="rules-section" id="eligibility">
      <div className="rules-bg-overlay"></div>
      <div className="container rules-wrapper">
        <motion.h2
          className="rules-title"
          initial={{ opacity: 0, y: -20 }}
          whileInView={{ opacity: 1, y: 0 }}
          viewport={{ once: true }}
          transition={{ duration: 0.6 }}
        >
          Rules of Application
        </motion.h2>

        <div className="rules-content">
          <ul className="rules-list">
            {rules.map((rule, index) => (
              <motion.li
                key={index}
                className="rule-card"
                initial={{ opacity: 0, x: -20 }}
                whileInView={{ opacity: 1, x: 0 }}
                viewport={{ once: true }}
                transition={{ delay: index * 0.1 }}
              >
                <span className="rule-chevron">
                  <ChevronRight size={18} />
                </span>
                <span>{rule}</span>
              </motion.li>
            ))}
          </ul>
        </div>
      </div>
    </section>
  );
};

export default Rules;
