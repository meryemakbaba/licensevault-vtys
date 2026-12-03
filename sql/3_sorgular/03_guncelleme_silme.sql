SELECT license_id, license_key, start_date, end_date, notes
FROM licenses
WHERE license_id = 7;

UPDATE licenses
SET end_date = DATE '2027-11-24',
    notes    = '23.11.2026 tarihinde 1 yıl yenilendi.'
WHERE license_id = 7
RETURNING license_id, license_key, start_date, end_date, notes;

SELECT license_id, license_key, end_date, is_active
FROM licenses
WHERE is_active = TRUE
  AND end_date < DATE '2026-11-23'
ORDER BY license_id;

UPDATE licenses
SET is_active = FALSE
WHERE is_active = TRUE
  AND end_date < DATE '2026-11-23'
RETURNING license_id, license_key, end_date, is_active;

SELECT product_id, product_name, annual_list_price
FROM products
WHERE provider_id = 5
ORDER BY product_id;

UPDATE products
SET annual_list_price = ROUND(annual_list_price * 1.10, 2)
WHERE provider_id = 5
RETURNING product_id, product_name, annual_list_price;

SELECT mail_log_id, recipient_email, subject, sent_at, is_success
FROM mail_logs
WHERE notification_type_id = 7
ORDER BY mail_log_id;

DELETE FROM mail_logs
WHERE notification_type_id = 7
  AND is_success = FALSE
RETURNING mail_log_id, recipient_email, sent_at, error_message;

SELECT la.license_id, la.contact_id, cc.contact_name, la.assignment_role
FROM license_assignments la
JOIN customer_contacts cc ON cc.contact_id = la.contact_id
WHERE la.license_id = 1
ORDER BY la.contact_id;

DELETE FROM license_assignments
WHERE license_id = 1
  AND contact_id = 2
RETURNING license_id, contact_id, assignment_role;
