SELECT 'roles' AS tablo, COUNT(*) AS kayit_sayisi FROM roles
UNION ALL SELECT 'users', COUNT(*) FROM users
UNION ALL SELECT 'customers', COUNT(*) FROM customers
UNION ALL SELECT 'customer_contacts', COUNT(*) FROM customer_contacts
UNION ALL SELECT 'contact_channels', COUNT(*) FROM contact_channels
UNION ALL SELECT 'providers', COUNT(*) FROM providers
UNION ALL SELECT 'products', COUNT(*) FROM products
UNION ALL SELECT 'licenses', COUNT(*) FROM licenses
UNION ALL SELECT 'license_assignments', COUNT(*) FROM license_assignments
UNION ALL SELECT 'notification_types', COUNT(*) FROM notification_types
UNION ALL SELECT 'mail_logs', COUNT(*) FROM mail_logs
UNION ALL SELECT 'provider_specialists', COUNT(*) FROM provider_specialists
UNION ALL SELECT 'customer_specialists', COUNT(*) FROM customer_specialists;

SELECT l.license_id,
       c.customer_name,
       p.product_name,
       l.end_date,
       l.end_date - DATE '2026-11-23' AS kalan_gun
FROM licenses l
JOIN customers c ON c.customer_id = l.customer_id
JOIN products  p ON p.product_id  = l.product_id
WHERE l.is_active = TRUE
  AND l.end_date BETWEEN DATE '2026-11-23' AND DATE '2026-12-23'
ORDER BY l.end_date, c.customer_name;

SELECT DISTINCT pr.provider_name
FROM licenses l
JOIN products  p  ON p.product_id   = l.product_id
JOIN providers pr ON pr.provider_id = p.provider_id
ORDER BY pr.provider_name;

SELECT DISTINCT c.customer_id, c.customer_name
FROM mail_logs m
LEFT JOIN licenses l ON l.license_id = m.license_id
JOIN customers c ON c.customer_id = COALESCE(m.customer_id, l.customer_id)
WHERE m.is_success = FALSE
ORDER BY c.customer_id;

SELECT cc.contact_name,
       cc.is_primary AS birincil_yetkili,
       ch.channel_type,
       ch.channel_value,
       ch.is_primary AS birincil_kanal
FROM customer_contacts cc
JOIN contact_channels ch ON ch.contact_id = cc.contact_id
WHERE cc.customer_id = 1
ORDER BY cc.is_primary DESC, cc.contact_name, ch.channel_type;

SELECT channel_id, contact_id, channel_value
FROM contact_channels
WHERE channel_value LIKE '%@%.com.tr'
ORDER BY channel_value;

SELECT mail_log_id, recipient_email, sent_at, error_message
FROM mail_logs
WHERE error_message IS NOT NULL
ORDER BY sent_at DESC;

SELECT product_name, provider_id, annual_list_price
FROM products
WHERE provider_id IN (1, 3)
ORDER BY annual_list_price DESC
LIMIT 3;
