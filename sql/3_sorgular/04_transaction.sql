BEGIN;
UPDATE products
SET annual_list_price = 0
WHERE provider_id = 8
RETURNING product_id, product_name, annual_list_price;

ROLLBACK;

SELECT product_id, product_name, annual_list_price
FROM products
WHERE provider_id = 8;

BEGIN;

INSERT INTO customers (customer_name, tax_number, is_active)
VALUES ('Geçici Test Holding A.Ş.', '9999999999', TRUE);

INSERT INTO customer_contacts (customer_id, contact_name, is_primary)
SELECT customer_id, 'Test Yetkili', TRUE FROM customers WHERE tax_number = '9999999999';

INSERT INTO contact_channels (contact_id, channel_type, channel_value, is_primary)
SELECT cc.contact_id, 'EMAIL', 'test@geciciholding.com', TRUE
FROM customer_contacts cc JOIN customers c ON c.customer_id = cc.customer_id
WHERE c.tax_number = '9999999999';

UPDATE customers
SET customer_name = 'Geçici Test Holding A.Ş. (Güncel)', is_active = FALSE
WHERE tax_number = '9999999999';

DELETE FROM customers
WHERE tax_number = '9999999999';

ROLLBACK;
