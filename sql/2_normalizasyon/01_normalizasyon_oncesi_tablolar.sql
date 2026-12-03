CREATE SCHEMA IF NOT EXISTS before_norm;

DROP TABLE IF EXISTS before_norm.raw_support_bcnf;
DROP TABLE IF EXISTS before_norm.raw_mail_logs_3nf;
DROP TABLE IF EXISTS before_norm.raw_licenses_3nf;
DROP TABLE IF EXISTS before_norm.raw_license_assignments_2nf;
DROP TABLE IF EXISTS before_norm.raw_customers_1nf;

CREATE TABLE before_norm.raw_customers_1nf (
    customer_id    INT PRIMARY KEY,
    customer_name  VARCHAR(150) NOT NULL,
    contact_emails TEXT NOT NULL,
    contact_phones TEXT NOT NULL,
    is_active      BOOLEAN NOT NULL
);

INSERT INTO before_norm.raw_customers_1nf
    (customer_id, customer_name, contact_emails, contact_phones, is_active)
VALUES
    (1,  'Anadolu Teknoloji A.Ş.',      'bilgi@anadolutek.com.tr, it@anadolutek.com.tr',                       '+90 212 555 1001, +90 532 101 2001', TRUE),
    (2,  'Marmara Lojistik Ltd.',       'destek@marmaralojistik.com, satin-alma@marmaralojistik.com',          '+90 216 444 2020, +90 533 202 3002', TRUE),
    (3,  'Ege Yazılım ve Bilişim A.Ş.', 'admin@egeyazilim.com, lisans@egeyazilim.com, muhasebe@egeyazilim.com', '+90 232 333 4040, +90 542 303 4003', TRUE),
    (4,  'Boğaziçi Finans Danışmanlık', 'it@bogazicifinans.com, guvenlik@bogazicifinans.com',                  '+90 212 222 5050',                   TRUE),
    (5,  'Kuzey Enerji Mühendislik',    'sysadmin@kuzeyenerji.com.tr, ik@kuzeyenerji.com.tr',                  '+90 312 410 6060, +90 505 404 5004', TRUE),
    (6,  'Akdeniz Sağlık Hizmetleri',   'bt@akdenizsaglik.org, fatura@akdenizsaglik.org',                      '+90 242 250 7070, +90 535 505 6005', TRUE),
    (7,  'Başkent Savunma Bilişim',     'ops@baskentsavunma.com.tr, tedarik@baskentsavunma.com.tr',            '+90 312 590 8080, +90 530 606 7006', TRUE),
    (8,  'Trakya Otomotiv Sanayi',      'erp@trakyaoto.com, helpdesk@trakyaoto.com',                           '+90 282 710 9090',                   TRUE),
    (9,  'Karadeniz Liman İşletmeleri', 'bilgi@karadenizliman.com, it@karadenizliman.com',                     '+90 462 320 1122, +90 544 707 8007', FALSE),
    (10, 'Çukurova Tekstil A.Ş.',       'bt@cukurovail.com, yonetim@cukurovail.com',                           '+90 322 430 3344, +90 536 808 9008', TRUE);

CREATE TABLE before_norm.raw_license_assignments_2nf (
    license_id    INT          NOT NULL,
    contact_id    INT          NOT NULL,
    license_key   VARCHAR(100) NOT NULL,
    end_date      DATE         NOT NULL,
    contact_name  VARCHAR(120) NOT NULL,
    contact_email VARCHAR(150) NOT NULL,
    assigned_at   DATE         NOT NULL,
    PRIMARY KEY (license_id, contact_id)
);

INSERT INTO before_norm.raw_license_assignments_2nf
    (license_id, contact_id, license_key, end_date, contact_name, contact_email, assigned_at)
VALUES
    (1, 1, 'MS365-ANADOLU-2026', '2026-11-24', 'Ahmet Yılmaz',   'it@anadolutek.com.tr',              '2025-11-25'),
    (1, 2, 'MS365-ANADOLU-2026', '2026-11-24', 'Elif Demir',     'bilgi@anadolutek.com.tr',           '2025-11-25'),
    (2, 1, 'JB-ALL-ANADOLU-01',  '2026-12-03', 'Ahmet Yılmaz',   'it@anadolutek.com.tr',              '2026-01-10'),
    (3, 3, 'ADB-CC-MARMARA-09',  '2026-12-18', 'Mehmet Kaya',    'destek@marmaralojistik.com',        '2025-12-19'),
    (3, 4, 'ADB-CC-MARMARA-09',  '2026-12-18', 'Zeynep Arslan',  'satin-alma@marmaralojistik.com',    '2025-12-19'),
    (4, 5, 'ATL-JIRA-EGE-2026',  '2027-01-15', 'Caner Öztürk',   'admin@egeyazilim.com',              '2026-01-15'),
    (4, 6, 'ATL-JIRA-EGE-2026',  '2027-01-15', 'Selin Şahin',    'lisans@egeyazilim.com',             '2026-01-15'),
    (5, 5, 'VMW-VSPHERE-EGE-77', '2026-12-01', 'Caner Öztürk',   'admin@egeyazilim.com',              '2025-12-01'),
    (6, 7, 'ORC-DB-FINANS-2026', '2026-11-15', 'Burak Aydın',    'it@bogazicifinans.com',             '2025-11-15'),
    (6, 8, 'ORC-DB-FINANS-2026', '2026-11-15', 'Deniz Çelik',    'guvenlik@bogazicifinans.com',       '2025-11-15'),
    (7, 9, 'CAD-AUTO-KUZEY-32',  '2027-03-01', 'Emre Koç',       'sysadmin@kuzeyenerji.com.tr',       '2026-03-01'),
    (8, 9, 'SAP-B1-KUZEY-90',    '2026-11-28', 'Emre Koç',       'sysadmin@kuzeyenerji.com.tr',       '2025-11-28');

CREATE TABLE before_norm.raw_licenses_3nf (
    license_id    INT PRIMARY KEY,
    customer_id   INT          NOT NULL,
    product_id    INT          NOT NULL,
    provider_id   INT          NOT NULL,
    provider_name VARCHAR(150) NOT NULL,
    license_key   VARCHAR(100) NOT NULL,
    start_date    DATE         NOT NULL,
    end_date      DATE         NOT NULL,
    is_active     BOOLEAN      NOT NULL
);

INSERT INTO before_norm.raw_licenses_3nf
    (license_id, customer_id, product_id, provider_id, provider_name, license_key, start_date, end_date, is_active)
VALUES
    (1,  1, 1,  1, 'Microsoft', 'MS365-ANADOLU-2026',  '2025-11-25', '2026-11-24', TRUE),
    (2,  1, 7,  3, 'JetBrains', 'JB-ALL-ANADOLU-01',   '2026-01-10', '2026-12-03', TRUE),
    (3,  2, 3,  2, 'Adobe',     'ADB-CC-MARMARA-09',   '2025-12-19', '2026-12-18', TRUE),
    (4,  3, 12, 5, 'Atlassian', 'ATL-JIRA-EGE-2026',   '2026-01-15', '2027-01-15', TRUE),
    (5,  3, 18, 7, 'VMware',    'VMW-VSPHERE-EGE-77',  '2025-12-01', '2026-12-01', TRUE),
    (6,  4, 9,  4, 'Oracle',    'ORC-DB-FINANS-2026',  '2025-11-15', '2026-11-15', TRUE),
    (7,  5, 16, 6, 'Autodesk',  'CAD-AUTO-KUZEY-32',   '2026-03-01', '2027-03-01', TRUE),
    (8,  5, 20, 8, 'SAP',       'SAP-B1-KUZEY-90',     '2025-11-28', '2026-11-28', TRUE),
    (9,  6, 2,  1, 'Microsoft', 'MS-AZR-AKDENIZ-44',   '2026-02-01', '2027-02-01', TRUE),
    (10, 7, 7,  1, 'Microsoft', 'TUTARSIZ-KAYIT-BUG',  '2026-04-01', '2027-04-01', TRUE),
    (11, 8, 4,  2, 'Adobe',     'ADB-ACRO-TRAKYA-11',  '2026-05-10', '2027-05-10', TRUE),
    (12, 10, 8, 3, 'JetBrains', 'JB-PYCHARM-CUKUROVA',   '2026-06-01', '2027-06-01', TRUE);

CREATE TABLE before_norm.raw_mail_logs_3nf (
    mail_log_id        INT PRIMARY KEY,
    license_id         INT,
    customer_id        INT          NOT NULL,
    customer_name      VARCHAR(150) NOT NULL,
    recipient_email    VARCHAR(150) NOT NULL,
    notification_code  VARCHAR(40)  NOT NULL,
    reason_description VARCHAR(250) NOT NULL,
    sent_at            TIMESTAMP    NOT NULL,
    is_success         BOOLEAN      NOT NULL
);

INSERT INTO before_norm.raw_mail_logs_3nf
    (mail_log_id, license_id, customer_id, customer_name, recipient_email, notification_code, reason_description, sent_at, is_success)
VALUES
    (1,  1, 1, 'Anadolu Teknoloji A.Ş.',      'it@anadolutek.com.tr',       'WARN_30', 'Lisans bitişine 30 gün kala otomatik uyarı', '2026-10-25 00:01:12', TRUE),
    (2,  1, 1, 'Anadolu Teknoloji A.Ş.',      'it@anadolutek.com.tr',       'WARN_10', 'Lisans bitişine 10 gün kala otomatik uyarı', '2026-11-14 00:01:08', TRUE),
    (3,  1, 1, 'Anadolu Teknoloji A.Ş.',      'it@anadolutek.com.tr',       'WARN_1',  'Lisans bitişine 1 gün kala kritik uyarı',   '2026-11-23 00:01:05', TRUE),
    (4,  2, 1, 'Anadolu Teknoloji A.Ş.',      'it@anadolutek.com.tr',       'WARN_10', 'Lisans bitişine 10 gün kala otomatik uyarı', '2026-11-23 00:01:09', TRUE),
    (5,  3, 2, 'Marmara Lojistik Ltd.',       'destek@marmaralojistik.com', 'WARN_30', 'Lisans bitişine 30 gün kala otomatik uyarı', '2026-11-18 00:01:14', TRUE),
    (6,  6, 4, 'Boğaziçi Finans Danışmanlık', 'it@bogazicifinans.com',      'EXPIRED', 'Lisans süresi dolduğunda gönderilen bildirim','2026-11-16 00:01:22', TRUE),
    (7,  4, 3, 'Ege Yazılım ve Bilişim A.Ş.', 'admin@egeyazilim.com',       'ASSIGN',  'Yeni yazılım lisansı tanımlama bildirimi',   '2026-01-15 10:15:00', TRUE),
    (8,  5, 3, 'Ege Yazılım ve Bilişim A.Ş.', 'admin@egeyazilim.com',       'WARN_10', 'Lisans bitişine 10 gün kala otomatik uyarı', '2026-11-21 00:01:11', TRUE),
    (9,  7, 5, 'Kuzey Enerji Mühendislik',    'sysadmin@kuzeyenerji.com.tr','WELCOME', 'Yeni müşteri hoş geldiniz bilgilendirmesi',  '2026-03-01 09:00:00', TRUE),
    (10, 8, 5, 'Kuzey Enerji Mühendislik',    'sysadmin@kuzeyenerji.com.tr','WARN_10', 'Lisans bitişine 10 gün kala otomatik uyarı', '2026-11-18 00:01:19', FALSE),
    (11, 9, 6, 'Akdeniz Sağlık Hizmetleri',   'bt@akdenizsaglik.org',       'ASSIGN',  'Yeni yazılım lisansı tanımlama bildirimi',   '2026-02-01 11:20:00', TRUE),
    (12, 11,8, 'Trakya Otomotiv Sanayi',      'erp@trakyaoto.com',          'WARN_30', 'Lisans bitişine 30 gün kala otomatik uyarı', '2026-11-20 00:01:07', TRUE);

CREATE TABLE before_norm.raw_support_bcnf (
    customer_id INT NOT NULL,
    provider_id INT NOT NULL,
    user_id     INT NOT NULL,
    PRIMARY KEY (customer_id, provider_id)
);

INSERT INTO before_norm.raw_support_bcnf (customer_id, provider_id, user_id)
VALUES
    (1, 1, 3),
    (2, 1, 3),
    (6, 1, 3),
    (2, 2, 4),
    (8, 2, 4),
    (1, 3, 5),
    (10,3, 5),
    (4, 4, 6),
    (7, 4, 6),
    (3, 5, 7),
    (5, 6, 8),
    (3, 7, 8);
