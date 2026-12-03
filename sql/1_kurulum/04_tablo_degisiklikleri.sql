ALTER TABLE licenses
    ADD COLUMN notes VARCHAR(500);

ALTER TABLE licenses
    ADD CONSTRAINT ck_licenses_date_range CHECK (end_date > start_date);

ALTER TABLE customers
    ALTER COLUMN tax_number TYPE VARCHAR(10);

ALTER TABLE customers
    ADD CONSTRAINT ck_customers_tax_number CHECK (tax_number ~ '^[0-9]{10}$');
