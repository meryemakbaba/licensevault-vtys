CREATE TABLE mail_logs_archive AS
SELECT *
FROM mail_logs
WHERE sent_at < TIMESTAMP '2026-10-01 00:00:00';

SELECT COUNT(*) AS arsivdeki_kayit FROM mail_logs_archive;

TRUNCATE TABLE mail_logs_archive;

SELECT COUNT(*) AS arsivdeki_kayit FROM mail_logs_archive;

DROP TABLE IF EXISTS mail_logs_archive;

SELECT to_regclass('public.mail_logs_archive') AS tablo;
