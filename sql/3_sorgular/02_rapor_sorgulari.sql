SELECT pr.provider_name,
       COUNT(l.license_id) AS aktif_lisans_sayisi,
       COALESCE(SUM(l.seat_count), 0) AS toplam_koltuk,
       COALESCE(SUM(l.seat_count * p.annual_list_price), 0) AS tahmini_yillik_tutar
FROM providers pr
JOIN products p ON p.provider_id = pr.provider_id
JOIN licenses l ON l.product_id = p.product_id
WHERE l.is_active = TRUE
GROUP BY pr.provider_id, pr.provider_name
HAVING COUNT(l.license_id) >= 1
ORDER BY aktif_lisans_sayisi DESC, tahmini_yillik_tutar DESC;

SELECT l.license_id,
       c.customer_name,
       pr.provider_name,
       p.product_name,
       l.license_key,
       l.end_date,
       (l.end_date - CURRENT_DATE) AS kalan_gun
FROM licenses l
JOIN customers c ON c.customer_id = l.customer_id
JOIN products p ON p.product_id = l.product_id
JOIN providers pr ON pr.provider_id = p.provider_id
WHERE l.is_active = TRUE
  AND l.end_date BETWEEN CURRENT_DATE AND (CURRENT_DATE + INTERVAL '30 days')
ORDER BY l.end_date ASC;

SELECT c.customer_id,
       c.customer_name,
       COUNT(l.license_id) AS aktif_lisans_adedi,
       SUM(l.seat_count) AS toplam_kullanici_koltugu
FROM customers c
JOIN licenses l ON l.customer_id = c.customer_id
WHERE l.is_active = TRUE
GROUP BY c.customer_id, c.customer_name
HAVING COUNT(l.license_id) > 1
ORDER BY aktif_lisans_adedi DESC, toplam_kullanici_koltugu DESC;

SELECT l.license_id,
       c.customer_name,
       ne.contact_email,
       pr.provider_name,
       p.product_name,
       l.end_date,
       EXISTS (SELECT 1 FROM mail_logs m
               JOIN notification_types nt ON nt.notification_type_id = m.notification_type_id
               WHERE m.license_id = l.license_id AND nt.code = 'EXPIRED') AS sure_doldu_maili_gonderildi
FROM licenses l
JOIN customers c ON c.customer_id = l.customer_id
LEFT JOIN customer_notification_emails ne ON ne.customer_id = c.customer_id
JOIN products p ON p.product_id = l.product_id
JOIN providers pr ON pr.provider_id = p.provider_id
WHERE l.is_active = TRUE AND l.end_date < CURRENT_DATE
ORDER BY l.end_date ASC;

SELECT c.customer_name,
       COUNT(ch.channel_id) AS toplam_iletisim_kanali,
       COUNT(*) FILTER (WHERE ch.channel_type = 'EMAIL') AS email_sayisi,
       COUNT(*) FILTER (WHERE ch.channel_type = 'PHONE') AS telefon_sayisi
FROM customers c
JOIN customer_contacts cc ON cc.customer_id = c.customer_id
JOIN contact_channels ch ON ch.contact_id = cc.contact_id
GROUP BY c.customer_id, c.customer_name
HAVING COUNT(ch.channel_id) >= 2
ORDER BY toplam_iletisim_kanali DESC;

SELECT l.license_key,
       c.customer_name,
       pr.provider_name,
       p.product_name,
       cc.contact_name,
       ch.channel_value AS email,
       la.assignment_role,
       la.assigned_at
FROM license_assignments la
JOIN licenses l ON l.license_id = la.license_id
JOIN customer_contacts cc ON cc.contact_id = la.contact_id
LEFT JOIN contact_channels ch ON ch.contact_id = cc.contact_id AND ch.channel_type = 'EMAIL' AND ch.is_primary
JOIN customers c ON c.customer_id = l.customer_id
JOIN products p ON p.product_id = l.product_id
JOIN providers pr ON pr.provider_id = p.provider_id
ORDER BY c.customer_name, l.license_id;

SELECT nt.code,
       nt.title,
       COUNT(ml.mail_log_id) AS toplam_gonderim,
       COUNT(*) FILTER (WHERE ml.is_success = TRUE) AS basarili_sayisi,
       COUNT(*) FILTER (WHERE ml.is_success = FALSE) AS hatali_sayisi
FROM notification_types nt
LEFT JOIN mail_logs ml ON ml.notification_type_id = nt.notification_type_id
GROUP BY nt.notification_type_id, nt.code, nt.title
HAVING COUNT(ml.mail_log_id) > 0
ORDER BY toplam_gonderim DESC;

SELECT ml.mail_log_id,
       c.customer_name,
       l.license_key,
       ml.recipient_email,
       ml.subject,
       ml.sent_at,
       ml.error_message
FROM mail_logs ml
LEFT JOIN licenses l ON l.license_id = ml.license_id
LEFT JOIN customers c ON c.customer_id = COALESCE(ml.customer_id, l.customer_id)
WHERE ml.is_success = FALSE
ORDER BY ml.sent_at DESC;

SELECT u.full_name AS uzman_ad_soyad,
       r.role_name,
       pr.provider_name,
       c.customer_name,
       cs.assigned_at
FROM customer_specialists cs
JOIN provider_specialists ps ON ps.user_id = cs.user_id
JOIN users u ON u.user_id = ps.user_id
JOIN roles r ON r.role_id = u.role_id
JOIN providers pr ON pr.provider_id = ps.provider_id
JOIN customers c ON c.customer_id = cs.customer_id
ORDER BY pr.provider_name, u.full_name, c.customer_name;

SELECT u.username,
       u.full_name,
       r.role_name,
       COUNT(l.license_id) AS olusturdugu_lisans_sayisi,
       COALESCE(SUM(l.seat_count * p.annual_list_price), 0) AS yonetilen_toplam_tutar
FROM users u
JOIN roles r ON r.role_id = u.role_id
LEFT JOIN licenses l ON l.created_by_user_id = u.user_id
LEFT JOIN products p ON p.product_id = l.product_id
GROUP BY u.user_id, u.username, u.full_name, r.role_name
HAVING COUNT(l.license_id) > 0
ORDER BY olusturdugu_lisans_sayisi DESC;

SELECT pr.provider_name,
       p.product_id,
       p.product_name,
       p.category,
       p.annual_list_price
FROM products p
JOIN providers pr ON pr.provider_id = p.provider_id
LEFT JOIN licenses l ON l.product_id = p.product_id
WHERE l.license_id IS NULL
ORDER BY pr.provider_name, p.product_name;

SELECT TO_CHAR(DATE_TRUNC('month', end_date), 'YYYY-MM') AS donem,
       COUNT(*) AS biten_lisans_sayisi,
       SUM(seat_count) AS etkilenen_koltuk
FROM licenses
WHERE end_date BETWEEN (DATE_TRUNC('month', CURRENT_DATE) - INTERVAL '2 months')
                   AND (DATE_TRUNC('month', CURRENT_DATE) + INTERVAL '4 months' - INTERVAL '1 day')
GROUP BY DATE_TRUNC('month', end_date)
ORDER BY DATE_TRUNC('month', end_date);
