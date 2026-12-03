CREATE UNIQUE INDEX uq_customer_contacts_primary
    ON customer_contacts (customer_id) WHERE is_primary = TRUE;
CREATE UNIQUE INDEX uq_contact_channels_primary
    ON contact_channels (contact_id, channel_type) WHERE is_primary = TRUE;
CREATE INDEX ix_licenses_customer_id ON licenses (customer_id);
CREATE INDEX ix_licenses_end_date    ON licenses (end_date) WHERE is_active = TRUE;
CREATE INDEX ix_mail_logs_sent_at    ON mail_logs (sent_at DESC);

CREATE VIEW customer_notification_emails AS
SELECT cc.customer_id,
       ch.channel_value AS contact_email
FROM customer_contacts cc
JOIN contact_channels ch ON ch.contact_id = cc.contact_id
WHERE cc.is_primary = TRUE
  AND ch.channel_type = 'EMAIL'
  AND ch.is_primary = TRUE;

CREATE FUNCTION fn_check_license_assignment_customer()
RETURNS TRIGGER AS $$
BEGIN
    IF NOT EXISTS (
        SELECT 1
        FROM licenses l
        JOIN customer_contacts cc ON cc.customer_id = l.customer_id
        WHERE l.license_id = NEW.license_id
          AND cc.contact_id = NEW.contact_id
    ) THEN
        RAISE EXCEPTION 'Lisans % yalnızca kendi müşterisinin yetkilisine atanabilir.', NEW.license_id;
    END IF;
    RETURN NEW;
END;
$$ LANGUAGE plpgsql;

CREATE TRIGGER trg_license_assignments_same_customer
    BEFORE INSERT OR UPDATE ON license_assignments
    FOR EACH ROW EXECUTE FUNCTION fn_check_license_assignment_customer();

CREATE FUNCTION fn_check_customer_specialist_provider()
RETURNS TRIGGER AS $$
BEGIN
    IF EXISTS (
        SELECT 1
        FROM customer_specialists cs
        JOIN provider_specialists ps_old ON ps_old.user_id = cs.user_id
        JOIN provider_specialists ps_new ON ps_new.user_id = NEW.user_id
        WHERE cs.customer_id = NEW.customer_id
          AND cs.user_id <> NEW.user_id
          AND ps_old.provider_id = ps_new.provider_id
    ) THEN
        RAISE EXCEPTION 'Müşteri % için bu tedarikçiye zaten bir uzman atanmış.', NEW.customer_id;
    END IF;
    RETURN NEW;
END;
$$ LANGUAGE plpgsql;

CREATE TRIGGER trg_customer_specialists_one_per_provider
    BEFORE INSERT OR UPDATE ON customer_specialists
    FOR EACH ROW EXECUTE FUNCTION fn_check_customer_specialist_provider();
