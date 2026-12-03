INSERT INTO licenses (customer_id, product_id, license_key, start_date, end_date)
VALUES (99, 1, 'TEST-FK-99', '2026-12-01', '2027-12-01');

INSERT INTO customers (customer_name, tax_number)
VALUES ('Deneme Ltd.', '1112223334');

INSERT INTO products (provider_id, product_name)
VALUES (1, NULL);

UPDATE licenses
SET seat_count = 0
WHERE license_id = 8;

TRUNCATE TABLE licenses;

INSERT INTO customer_specialists (customer_id, user_id) VALUES (1, 9);

INSERT INTO provider_specialists (user_id, provider_id) VALUES (3, 2);

INSERT INTO licenses (customer_id, product_id, provider_id, license_key, start_date, end_date)
VALUES (7, 7, 1, 'TUTARSIZ-KAYIT-BUG', '2026-04-01', '2027-04-01');

INSERT INTO mail_logs (customer_id, license_id, notification_type_id, recipient_email, subject, html_body)
VALUES (2, 1, 3, 'x@x.com', 'Test', '<p>Test</p>');

INSERT INTO contact_channels (contact_id, channel_type, channel_value, is_primary)
VALUES (1, 'EMAIL', 'ahmet.yilmaz@anadolutek.com.tr', TRUE);

INSERT INTO licenses (customer_id, product_id, license_key, start_date, end_date)
VALUES (1, 1, 'TARIH-HATASI', '2027-01-01', '2026-01-01');

INSERT INTO license_assignments (license_id, contact_id) VALUES (1, 3);

INSERT INTO mail_logs (customer_id, recipient_email, subject, html_body)
VALUES (1, 'x@x.com', 'Türsüz mail', '<p>Test</p>');
