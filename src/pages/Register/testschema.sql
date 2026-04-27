
-- ============================================
-- SAMPLE TEST DATA
-- ============================================

-- Insert User
INSERT INTO users (first_name, last_name, email, mobile, password_hash)
VALUES ('Rohit', 'Verma', 'rohit@test.com', '9999999999', 'hashed123');

-- Create Application
INSERT INTO applications (user_id)
VALUES (1);

-- Page 1 Data
INSERT INTO personal_info (
application_id, company_name, designation,
category_of_work, company_website,
company_brief, innovation, competitive_analysis,
need_analysis, marketability
)
VALUES (
1, 'Tech Startup', 'Founder',
'IT', 'https://www.test.com',
'We build apps', 'AI-based solution',
'Better than competitors',
'High demand',
'Scalable'
);

-- Page 2 Data
INSERT INTO company_reach (
application_id, business_presence, marketing_strategy, app_details,
website_details, social_media, physical_outlets, future_expansion
)
VALUES (
1, '10k active users and 25k monthly website visitors', 'Digital Marketing', 'Mobile App',
'10k users', 'Instagram 5k',
'2 outlets', 'Global expansion'
);

-- Page 3 Data
INSERT INTO company_details (
application_id, customer_benefit, testimonial,
employee_count, board_of_directors, investors_details,
media_mentions, patents, product_benefits
)
VALUES (
1, 'Saves time', 'Great product!',
10, 'Board A', 'Angel investor',
'Featured in news', 'Patent pending',
'High ROI'
);

-- File Upload Sample
INSERT INTO file_uploads (
application_id, file_type, file_name, file_path
)
VALUES (
1, 'ReachDocs', 'doc1.pdf', '/uploads/doc1.pdf'
);

-- ============================================
-- TEST QUERY
-- ============================================
SELECT u.email, a.status, p.company_name
FROM users u
JOIN applications a ON u.id = a.user_id
JOIN personal_info p ON a.id = p.application_id;
