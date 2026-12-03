SELECT customer_id, customer_name, contact_emails
FROM before_norm.raw_customers_1nf
WHERE contact_emails LIKE '%it@%';

SELECT c.customer_id, c.customer_name, cc.contact_name, ch.channel_type, ch.channel_value, ch.is_primary
FROM customers c
JOIN customer_contacts cc ON cc.customer_id = c.customer_id
JOIN contact_channels ch ON ch.contact_id = cc.contact_id
WHERE ch.channel_type = 'EMAIL'
ORDER BY c.customer_id, cc.is_primary DESC, ch.is_primary DESC;

SELECT license_id, license_key, end_date, COUNT(*) AS tekrar_sayisi
FROM before_norm.raw_license_assignments_2nf
GROUP BY license_id, license_key, end_date
HAVING COUNT(*) > 1;

SELECT la.license_id, l.license_key, l.end_date, cc.contact_name, ch.channel_value AS email, la.assignment_role
FROM license_assignments la
JOIN licenses l ON l.license_id = la.license_id
JOIN customer_contacts cc ON cc.contact_id = la.contact_id
LEFT JOIN contact_channels ch ON ch.contact_id = cc.contact_id AND ch.channel_type = 'EMAIL' AND ch.is_primary
ORDER BY la.license_id, cc.contact_id;

SELECT r.license_id, r.product_id, p.product_name,
       r.provider_id AS hatali_provider_id, r.provider_name AS hatali_provider_name,
       pr.provider_id AS gercek_provider_id, pr.provider_name AS gercek_provider_name
FROM before_norm.raw_licenses_3nf r
JOIN products p ON p.product_id = r.product_id
JOIN providers pr ON pr.provider_id = p.provider_id
WHERE r.provider_id <> p.provider_id;

SELECT l.license_id, c.customer_name, pr.provider_name, p.product_name, l.license_key, l.end_date
FROM licenses l
JOIN customers c ON c.customer_id = l.customer_id
JOIN products p ON p.product_id = l.product_id
JOIN providers pr ON pr.provider_id = p.provider_id
ORDER BY l.license_id
LIMIT 12;

SELECT notification_code, reason_description, COUNT(*) AS log_tekrari
FROM before_norm.raw_mail_logs_3nf
GROUP BY notification_code, reason_description
ORDER BY log_tekrari DESC;

SELECT ml.mail_log_id, c.customer_name, nt.code, nt.description, ml.recipient_email, ml.is_success, ml.sent_at
FROM mail_logs ml
LEFT JOIN licenses l ON l.license_id = ml.license_id
LEFT JOIN customers c ON c.customer_id = COALESCE(ml.customer_id, l.customer_id)
LEFT JOIN notification_types nt ON nt.notification_type_id = ml.notification_type_id
ORDER BY ml.sent_at DESC
LIMIT 12;

SELECT user_id, COUNT(DISTINCT provider_id) AS farkli_tedarikci_sayisi
FROM before_norm.raw_support_bcnf
GROUP BY user_id
HAVING COUNT(DISTINCT provider_id) > 1;

SELECT cs.customer_id, c.customer_name, u.full_name AS uzman_adi, pr.provider_name, cs.assigned_at
FROM customer_specialists cs
JOIN customers c ON c.customer_id = cs.customer_id
JOIN provider_specialists ps ON ps.user_id = cs.user_id
JOIN users u ON u.user_id = ps.user_id
JOIN providers pr ON pr.provider_id = ps.provider_id
ORDER BY cs.customer_id, pr.provider_name;
